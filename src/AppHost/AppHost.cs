using AppHost;
using Aspire.Hosting.Python;
using Microsoft.Extensions.Configuration;
using Perigon.AspNetCore.Constants;

var builder = DistributedApplication.CreateBuilder(args);
var aspireSetting = AppSettingsHelper.LoadAspireSettings(builder.Configuration);
var isTesting = builder.Configuration["ASPIRE_ENVIRONMENT"]?.ToLowerInvariant() == "testing";
var publicOrigin = builder.AddParameter("public-origin");

IResourceBuilder<IResourceWithConnectionString>? database = null;
IResourceBuilder<IResourceWithConnectionString>? cache = null;

var externalDatabase = builder.Configuration.GetConnectionString(AppConst.Default);
var externalCache = builder.Configuration.GetConnectionString(AppConst.Cache);

if (!string.IsNullOrWhiteSpace(externalDatabase))
{
    database = builder.AddConnectionString(AppConst.Default);
}

if (!string.IsNullOrWhiteSpace(externalCache))
{
    cache = builder.AddConnectionString(AppConst.Cache);
}

#region containers
// 未提供外部连接串时，回退到本地容器资源，便于开发环境开箱即用。
var defaultName = isTesting ? "IAM_test" : "IAM_dev";
var devPassword = builder.AddParameter(
    "sql-password",
    value: aspireSetting.DevPassword,
    secret: true
);

if (database is null)
{
    database = builder
        .AddPostgres(name: "db", password: devPassword, port: aspireSetting.DbPort)
        .WithImageTag("18-alpine")
        .WithDataVolume()
        .AddDatabase(AppConst.Default, databaseName: defaultName);
}

if (cache is null)
{
    _ = aspireSetting.CacheType?.ToLowerInvariant() switch
    {
        "memory" => null,
        _ => cache = builder
            .AddRedis(AppConst.Cache, password: devPassword, port: aspireSetting.CachePort)
            .WithImageTag("8.2-alpine")
            .WithDataVolume()
            .WithPersistence(interval: TimeSpan.FromMinutes(5)),
    };
}

#endregion

var apiService = builder.AddDotnetProject("ApiService", "../Services/ApiService/ApiService.csproj")
    .WithExternalHttpEndpoints();

if (builder.ExecutionContext.IsRunMode)
{
    var issuer = apiService.GetEndpoint("https");
    apiService.WithEnvironment("Authentication__Issuer", issuer);
    apiService.WithEnvironment("Authentication__Jwt__ValidIssuer", issuer);
}
else
{
    apiService.WithEnvironment("Authentication__Issuer", publicOrigin);
    apiService.WithEnvironment("Authentication__Jwt__ValidIssuer", publicOrigin);
}

var adminApp = builder.AddJavaScriptApp("AdminApp", "../ClientApp/WebApp", "start")
    .WithPnpm()
    .WithReference(apiService)
    .WaitFor(apiService);

apiService.PublishWithContainerFiles(adminApp, "./wwwroot");

if (builder.ExecutionContext.IsRunMode)
{
    var apiSampleService = builder.AddDotnetProject("ApiSampleService", "../Services/ApiSampleService/ApiSampleService.csproj")
        .WithReference(apiService)
        .WithEnvironment("Authentication__OAuth__Authority", apiService.GetEndpoint("https"));

    builder.AddJavaScriptApp("FrontSampleService", "../Services/FrontSampleService", "start")
        .WithPnpm()
        .WithReference(apiService)
        .WithReference(apiSampleService)
        .WaitFor(apiService)
        .WaitFor(apiSampleService)
        .WithUrl("http://localhost:4201");

    var reactApi = builder.AddDotnetProject("ReactApiSampleService", "../Services/ReactApiSampleService/ReactApiSampleService.csproj")
        .WithReference(apiService)
        .WithEnvironment("Authentication__OAuth__Authority", apiService.GetEndpoint("https"))
        .WaitFor(apiService);

    // 本地运行使用公开的开发测试密钥，供 IAM 种子和 FastAPI BFF 共享；
    // 可通过 FastApi:ClientSecret / FastApi:SessionSecret 覆盖，已有客户端密钥不一致时无需改代码。
    var fastApiClientSecret = builder.AddParameter(
        "fastapi-client-secret",
        value: builder.Configuration["FastApi:ClientSecret"] ?? "FastApiBffSample_Dev_Secret_2026",
        secret: true);
    var fastApiSessionSecret = builder.AddParameter(
        "fastapi-session-secret",
        value: builder.Configuration["FastApi:SessionSecret"] ?? "FastApiBffSample_Dev_Session_2026",
        secret: true);
    apiService.WithEnvironment("FastApi__ClientSecret", fastApiClientSecret);
    builder.AddUvicornApp("FastApiSampleService", "../Services/FastApiSampleService", "app:app")
        .WithHttpEndpoint(port: 4301, env: "PORT")
        .WithEndpoint("http", endpoint => endpoint.UriScheme = "https")
        .WithExternalHttpEndpoints()
        .WithEnvironment("HOST", "0.0.0.0")
        .WithEnvironment("IAM_ISSUER", apiService.GetEndpoint("https"))
        .WithEnvironment("IAM_CLIENT_ID", "FastApiBffSampleClient")
        .WithEnvironment("IAM_CLIENT_SECRET", fastApiClientSecret)
        .WithEnvironment("IAM_SCOPE", "openid profile email ReactSampleAPI")
        .WithEnvironment("API_URL", reactApi.GetEndpoint("https"))
        .WithEnvironment("APP_ORIGIN", "https://localhost:4301")
        .WithEnvironment("IAM_POST_LOGOUT_REDIRECT_URI", "https://localhost:4301/")
        .WithEnvironment("SESSION_SECRET", fastApiSessionSecret)
        .WithEnvironment("COOKIE_SECURE", "true")
        .WithEnvironment("API_VERIFY_TLS", "false")
        .WithReference(apiService)
        .WithReference(reactApi)
        .WaitFor(apiService)
        .WaitFor(reactApi);

    builder.AddJavaScriptApp("ReactSampleService", "../Services/ReactSampleService", "start")
        .WithPnpm()
        .WithReference(apiService)
        .WithReference(reactApi)
        .WaitFor(apiService)
        .WaitFor(reactApi)
        .WithUrl("http://127.0.0.1:4202");

    adminApp.WithUrl("http://localhost:4200");

    if (database != null)
    {
        apiSampleService.WithReference(database);
    }
}

if (database != null)
{
    apiService.WithReference(database).WaitFor(database);
}
if (cache != null)
{
    apiService.WithReference(cache).WaitFor(cache);
}

builder.Build().Run();
