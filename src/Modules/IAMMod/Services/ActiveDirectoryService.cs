using System.DirectoryServices.Protocols;
using System.Net;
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
    private static readonly string[] Attributes = ["objectGUID", "sAMAccountName", "mail", "displayName", "description"];
    private sealed record Account(byte[]? Id, string? Name, string? Email, string? DisplayName, string? Description);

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
        Account? account;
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
            throw new BusinessException("ActiveDirectoryUnavailable", StatusCodes.Status503ServiceUnavailable);
        }

        if (account?.Id is not { Length: 16 } || account.Name is null
            || !string.Equals(name, account.Name, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }
        cancellationToken.ThrowIfCancellationRequested();
        var user = await users.ResolveAdUserAsync(options.DomainId, account.Name, new Guid(account.Id),
            account.Email, account.DisplayName, account.Description, options.AutoProvision, cancellationToken);
        return user is null ? null : UserDetailDto.FromEntity(user);
    }

    private Account? BindAndRead(string bindName, string password, string filter)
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
        return new(
            entry["objectGUID"]?.GetValues(typeof(byte[]))[0] as byte[],
            entry["sAMAccountName"]?[0] as string,
            entry["mail"]?[0] as string,
            entry["displayName"]?[0] as string,
            entry["description"]?[0] as string);
    }
}
