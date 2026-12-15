using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Core.Auditing;
using Core.Exceptions;
using Infrastructure;
using Infrastructure.Persistence.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;
using Services.DependencyInjection;
using WebApi.Authentication;
using WebApi.Auditing;
using WebApi.Middlewares;
using WebApi.Responses;

var builder = WebApplication.CreateBuilder(args);

var knownProxy = builder.Configuration["ReverseProxy:KnownProxy"];
if (!string.IsNullOrWhiteSpace(knownProxy))
{
    var proxyAddress = IPAddress.Parse(knownProxy);
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
        options.KnownProxies.Add(proxyAddress);
    });
}

var keyPath = builder.Configuration["DataProtection:KeyPath"];
if (!string.IsNullOrWhiteSpace(keyPath))
{
    builder.Services.AddDataProtection()
        .SetApplicationName("DigitalHub")
        .PersistKeysToFileSystem(new DirectoryInfo(keyPath));
}

const string FrontendCorsPolicy = "Frontend";
var frontendOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
if (frontendOrigins.Any(origin => !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
    uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 || origin.Contains('*') ||
    !string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase)))
{
    throw new InvalidOperationException("Cors:AllowedOrigins must contain exact HTTPS origins without a trailing slash.");
}

builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(frontendOrigins)
        .AllowCredentials()
        .AllowAnyHeader()
        .AllowAnyMethod()
        .WithExposedHeaders(HeaderNames.Location)));

builder.Services.AddControllers(ApiErrorResponses.ConfigureModelBinding)
    .AddJsonOptions(options =>
    {
        options.AllowInputFormatterExceptionMessages = false;

        var jsonOptions = options.JsonSerializerOptions;
        jsonOptions.TypeInfoResolver = jsonOptions.TypeInfoResolver!.WithAddedModifier(static typeInfo =>
        {
            foreach (var property in typeInfo.Properties)
            {
                // MVC can detect omission when the property can hold null. Honor explicit JSON requirements.
                if (property.IsRequired &&
                    property.AttributeProvider is { } attributes &&
                    attributes.IsDefined(typeof(RequiredMemberAttribute), inherit: false) &&
                    attributes.IsDefined(typeof(RequiredAttribute), inherit: true) &&
                    !attributes.IsDefined(typeof(JsonRequiredAttribute), inherit: false) &&
                    (!property.PropertyType.IsValueType || Nullable.GetUnderlyingType(property.PropertyType) is not null))
                {
                    property.IsRequired = false;
                }
            }
        });
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = ApiErrorResponses.FromModelState;
    });
const string SessionSecurityScheme = "SessionCookie";
builder.Services.AddOpenApi(options => options
    .AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SessionSecurityScheme] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = SessionCookieEvents.CookieName,
            Description = "Browser-managed session cookie set by login."
        };
        return Task.CompletedTask;
    })
    .AddOperationTransformer((operation, context, _) =>
    {
        const JsonSchemaType IntegerOrString = JsonSchemaType.Integer | JsonSchemaType.String;

        // MVC binds URL parameters independently of JSON number handling.
        foreach (var parameter in operation.Parameters ?? [])
        {
            if (parameter is OpenApiParameter
                {
                    In: ParameterLocation.Path or ParameterLocation.Query,
                    Schema: OpenApiSchema { Type: IntegerOrString } schema
                } urlParameter)
            {
                var integerSchema = (OpenApiSchema)schema.CreateShallowCopy();
                integerSchema.Type = JsonSchemaType.Integer;
                integerSchema.Pattern = null;
                urlParameter.Schema = integerSchema;
            }
        }

        if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference(SessionSecurityScheme, context.Document)] = []
            });
        }

        if (context.Description.HttpMethod is { } method && CsrfProtection.RequiresToken(method))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                In = ParameterLocation.Header,
                Name = CsrfProtection.HeaderName,
                Required = true,
                Description = "Request token from GET /api/auth/csrf. Fetch it again after login or logout.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }

        return Task.CompletedTask;
    }));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddApplicationServices();

var connectionString = builder.Configuration.GetConnectionString("AppDb");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure the AppDb connection string.");
}

builder.Services.AddInfrastructure(connectionString, builder.Environment.ContentRootPath);
builder.Services.AddDigitalHubAuthentication();
builder.Services.AddHealthChecks();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
}

await DemoAccounts.SeedAsync(app);

if (!string.IsNullOrWhiteSpace(knownProxy))
{
    app.UseForwardedHeaders();
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = GlobalExceptionHandler.HandleAsync,
    AllowStatusCode404Response = true,
    SuppressDiagnosticsCallback = context => context.Exception is CustomException and
        not (ExternalServiceException or ServiceUnavailableException)
});
app.UseStatusCodePages(context => ApiErrorResponses.WriteAsync(context.HttpContext));

var serveFrontend = app.Environment.WebRootFileProvider.GetFileInfo("index.html").Exists;
if (serveFrontend)
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseRouting();
app.UseCors(FrontendCorsPolicy);
app.UseWhen(context => context.Request.Path.StartsWithSegments("/api"),
    branch => branch.UseMiddleware<AuthRequestSecurity>());

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("OpenApi:Enabled"))
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "DigitalHub API";
        options.SwaggerEndpoint("../openapi/v1.json", "DigitalHub API v1");
    });
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<CsrfProtection>((object)frontendOrigins);
app.MapHealthChecks("/healthz").AllowAnonymous();
app.MapControllers();

if (serveFrontend)
{
    // Keep missing API and diagnostic endpoints on the normal HTTP error path.
    app.MapFallbackToFile("{*path:nonfile:regex(^(?!(api|healthz|openapi|swagger)(/|$)))}", "index.html")
        .AllowAnonymous();
}

await app.RunAsync();
