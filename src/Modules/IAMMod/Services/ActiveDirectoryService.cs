using System.DirectoryServices.Protocols;
using System.Net;
using System.Text;
using IAMMod.Managers;
using IAMMod.Models.UserDtos;
using Microsoft.AspNetCore.Http;
using Share.Exceptions;

namespace IAMMod.Services;

public sealed class ActiveDirectoryService(
    ActiveDirectoryOptions options,
    UserManager users,
    ILogger<ActiveDirectoryService> logger)
{
    private static readonly string[] Attributes =
    [
        "objectGUID", "sAMAccountName", "mailNickname", "employeeID", "mail",
        "displayName", "description", "title", "distinguishedName",
    ];

    public async Task<UserDetailDto?> AuthenticateAsync(
        string name, string password, CancellationToken cancellationToken)
    {
        // Only accept a short sAMAccountName. Never accept a caller-supplied domain or LDAP filter.
        if (!options.Available || name.Length is 0 or > 20
            || name.Any(c => !char.IsLetterOrDigit(c) && c is not ('.' or '-' or '_'))
            || string.IsNullOrWhiteSpace(password) || password.Contains('\0'))
        {
            return null;
        }

        var bindName = $"{options.NetBiosName}\\{name}";
        var filter = $"(&(objectCategory=person)(objectClass=user)(sAMAccountName={name}))";
        AdAccountDto? account;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds));
            account = await Task.Run(() => BindAndRead(bindName, password, filter), timeout.Token).WaitAsync(timeout.Token);
        }
        catch (LdapException ex) when (ex.ErrorCode == 49)
        {
            return null;
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("LDAP operation failed (TLS: {EnableTLS}): {Failure}, code {Code}",
                options.EnableTLS, ex.GetType().Name, (ex as LdapException)?.ErrorCode);
            throw new BusinessException(Localizer.ActiveDirectoryUnavailable, StatusCodes.Status503ServiceUnavailable);
        }

        if (account is null || !string.Equals(name, account.SamAccountName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.ResolveAdUserAsync(options.DomainId, account, options.AutoProvision, cancellationToken);
        return user is null ? null : UserDetailDto.FromEntity(user);
    }

    private AdAccountDto? BindAndRead(string bindName, string password, string filter)
    {
        using var connection = new LdapConnection(
            new LdapDirectoryIdentifier(options.Server, options.EffectivePort, true, false),
            new NetworkCredential(bindName, password), System.DirectoryServices.Protocols.AuthType.Basic)
        {
            AutoBind = false,
            Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds)
        };
        connection.SessionOptions.ProtocolVersion = 3;
        connection.SessionOptions.SecureSocketLayer = options.EnableTLS;
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        connection.Bind();
        var search = new SearchRequest(options.BaseDn, filter, SearchScope.Subtree, Attributes) { SizeLimit = 2 };
        search.Controls.Add(new DomainScopeControl());
        var result = (SearchResponse)connection.SendRequest(search);
        if (result.Entries.Count != 1)
        {
            return null;
        }
        var entry = result.Entries[0].Attributes;
        string? Read(string key) => entry[key]?[0] is string value && !string.IsNullOrWhiteSpace(value)
            ? value.Trim() : null;

        if (entry["objectGUID"]?.GetValues(typeof(byte[]))[0] is not byte[] { Length: 16 } id
            || Read("sAMAccountName") is not { } samAccountName)
        {
            return null;
        }

        var distinguishedName = Read("distinguishedName") ?? result.Entries[0].DistinguishedName;
        return new AdAccountDto(
            new Guid(id),
            samAccountName,
            Read("mailNickname") ?? Read("employeeID") ?? samAccountName,
            Read("mail"),
            Read("displayName"),
            Read("description"),
            Read("title"),
            string.IsNullOrWhiteSpace(distinguishedName) ? null : ParseOrganizationalUnits(distinguishedName));
    }

    /// <summary>Returns OU components from the DN in hierarchy order, root first.</summary>
    internal static IReadOnlyList<string> ParseOrganizationalUnits(string? distinguishedName)
    {
        if (string.IsNullOrWhiteSpace(distinguishedName))
        {
            return [];
        }

        var components = SplitDn(distinguishedName, ',');
        var organizationalUnits = new List<string>();
        for (var index = components.Count - 1; index >= 0; index--)
        {
            foreach (var rdn in SplitDn(components[index], '+'))
            {
                var separator = FindUnescaped(rdn, '=');
                if (separator <= 0 || !rdn[..separator].Trim().Equals("OU", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var value = DecodeDnValue(rdn[(separator + 1)..].Trim());
                if (!string.IsNullOrWhiteSpace(value))
                {
                    organizationalUnits.Add(value);
                }
            }
        }

        return organizationalUnits;
    }

    private static List<string> SplitDn(string value, char separator)
    {
        var parts = new List<string>();
        var start = 0;
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] == '\\')
            {
                index++;
                continue;
            }

            if (value[index] == separator)
            {
                parts.Add(value[start..index]);
                start = index + 1;
            }
        }

        parts.Add(value[start..]);
        return parts;
    }

    private static int FindUnescaped(string value, char separator)
    {
        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] == '\\')
            {
                index++;
                continue;
            }

            if (value[index] == separator)
            {
                return index;
            }
        }

        return -1;
    }

    private static string DecodeDnValue(string value)
    {
        var result = new StringBuilder(value.Length);
        var escapedBytes = new List<byte>();
        void FlushEscapedBytes()
        {
            if (escapedBytes.Count == 0) return;
            result.Append(Encoding.UTF8.GetString(escapedBytes.ToArray()));
            escapedBytes.Clear();
        }

        for (var index = 0; index < value.Length; index++)
        {
            if (value[index] != '\\' || index + 1 >= value.Length)
            {
                FlushEscapedBytes();
                result.Append(value[index]);
                continue;
            }

            if (index + 2 < value.Length && IsHex(value[index + 1]) && IsHex(value[index + 2]))
            {
                escapedBytes.Add((byte)((Hex(value[index + 1]) << 4) | Hex(value[index + 2])));
                index += 2;
                continue;
            }

            FlushEscapedBytes();
            result.Append(value[++index]);
        }

        FlushEscapedBytes();
        return result.ToString();
    }

    private static bool IsHex(char value) => value is >= '0' and <= '9'
        or >= 'a' and <= 'f' or >= 'A' and <= 'F';

    private static int Hex(char value) => value is >= '0' and <= '9'
        ? value - '0' : value is >= 'a' and <= 'f' ? value - 'a' + 10 : value - 'A' + 10;
}
