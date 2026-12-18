using Microsoft.AspNetCore.Builder;
using ApiService.Extension;
using ApiService.Serialization;
using ApiService.Browser;
using ApiService.Workers;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 共享基础服务:health check, service discovery, opentelemetry, http retry etc.
builder.AddServiceDefaults();

// 框架依赖服务:options, cache, dbContext
builder.AddFrameworkServices();

builder.Services.AddIamCacheSerializers();
builder.Services.AddOpenApi(options =>
{
    options.OpenApiVersion = Microsoft.OpenApi.OpenApiSpecVersion.OpenApi3_1;
    options.AddSchemaTransformer<ApiService.OpenApi.EnumSchemaTransformer>();
    options.CreateSchemaReferenceId = ApiService.OpenApi.OpenApiSchemaNames.CreateReferenceId;
    options.AddOperationTransformer<ApiService.OpenApi.OperationIdTransformer>();
});
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiService.ApiJsonSerializerContext.Default));

builder.Services.AddManagers();
builder.AddModules();
builder.Services.AddHostedService<DatabaseInitializationWorker>();
builder.Services.AddAntiforgery();
builder.Services.AddSingleton<BrowserFlowState>();

WebApplication app = builder.Build();
ApiService.AuthenticationIssuer.Configure(app);

app.MapOpenApi();
if (app.Environment.IsDevelopment())
{
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "IAM API v1");
        options.RoutePrefix = "swagger";
    });
}
app.MapEndpointGroups();
app.MapBrowserEndpoints();
app.UseIAMModServices();

await app.RunAsync();
