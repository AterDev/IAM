#Requires -Version 7.0
param([Parameter(Mandatory)][uri]$BaseUri)

$ErrorActionPreference = 'Stop'
$catalogs = @{}
foreach ($culture in 'zh-CN', 'en-US') {
    [xml]$xml = Get-Content "$PSScriptRoot/../src/Definition/Share/Localizer.$culture.resx" -Raw
    $messages = @{}
    foreach ($item in $xml.root.data) {
        if (!$item.value.Trim() -or $messages.ContainsKey($item.name)) {
            throw "Empty or duplicate message $culture $($item.name)"
        }
        $messages[$item.name] = $item.value
    }
    $catalogs[$culture] = $messages
}
if (Compare-Object @($catalogs['zh-CN'].Keys) @($catalogs['en-US'].Keys)) {
    throw 'The English and Chinese message keys differ.'
}

$cases = @(
    @{ Path='/connect/interaction/device?userCode='; Status=400; Key='IAM_OAuthDeviceUserCodeRequired'; Title='TitleInvalidRequest' }
    @{ Path='/api/Authorization'; Status=401; Key='HttpUnauthorized' }
    @{ Path='/api/Account/register'; Status=400; Key='HttpInvalidRequest'; Body='{'; Type='application/json' }
    @{ Path='/api/Account/register'; Status=415; Key='HttpMedia'; Body='bad'; Type='text/plain' }
    @{ Path='/connect/token'; Status=400; Key='IAM_GrantTypeRequired'; Body='scope=openid'; Type='application/x-www-form-urlencoded'; Code='invalid_request' }
    @{ Path='/connect/token'; Status=400; Key='IAM_OAuthUnsupportedGrantType'; Body='grant_type=unknown'; Type='application/x-www-form-urlencoded'; Code='unsupported_grant_type' }
    @{ Path='/Account/Login?ad=invalid'; Status=404; Key='BrowserDomainLoginInvalid'; Html=$true }
)
foreach ($language in 'zh-CN', 'en-US', 'en', 'zh-TW', 'en-GB', 'zh;q=0.3,en;q=0.9', 'fr', '') {
    $culture = if ($language -match '^en|en;q=0.9') { 'en-US' } else { 'zh-CN' }
    foreach ($case in $cases) {
        $request = @{ Uri=[uri]::new($BaseUri, $case.Path); Headers=@{}; SkipHttpErrorCheck=$true; TimeoutSec=10 }
        if ($language) { $request.Headers['Accept-Language'] = $language }
        if ($case.Body) {
            $request.Method = 'POST'
            $request.Body = $case.Body
            $request.ContentType = $case.Type
        }
        $response = Invoke-WebRequest @request
        $text = if ($response.Content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($response.Content) } else { $response.Content }
        $expected = $catalogs[$culture][$case.Key]
        if ($case.Html) {
            $matchesMessage = [Net.WebUtility]::HtmlDecode($text).Contains($expected)
        } else {
            $json = $text | ConvertFrom-Json
            $matchesMessage = if ($case.Code) {
                $json.error -ceq $case.Code -and $json.error_description -ceq $expected
            } else {
                $json.detail -ceq $expected -and (!$case.Title -or $json.title -ceq $catalogs[$culture][$case.Title])
            }
        }
        if (!$matchesMessage -or $response.StatusCode -ne $case.Status) {
            throw "Unexpected response for [$language] $($case.Path) HTTP $($response.StatusCode), expected $expected"
        }
    }
    Write-Output "[$language] $($cases.Count) passed"
}
