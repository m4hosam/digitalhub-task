using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Core.Auditing;
using Core.Exceptions;
using Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;
using Services.DependencyInjection;
using WebApi.Authentication;
using WebApi.Auditing;
using WebApi.Middlewares;
using WebApi.Responses;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddOpenApi(options => options
    .AddDocumentTransformer((document, _, _) =>
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Opaque access token from login or refresh."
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
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
        }
        else if (context.Description.HttpMethod == HttpMethods.Post &&
                 context.Description.RelativePath?.StartsWith($"{AuthRequestSecurity.Route}/", StringComparison.OrdinalIgnoreCase) == true)
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                In = ParameterLocation.Header,
                Name = AuthRequestSecurity.RequiredHeader,
                Required = true,
                Description = $"Set to {AuthRequestSecurity.HeaderValue}.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String, Enum = [AuthRequestSecurity.HeaderValue] }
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

var app = builder.Build();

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
app.UseRouting();
app.UseCors(FrontendCorsPolicy);
app.UseWhen(context => context.Request.Path.StartsWithSegments($"/{AuthRequestSecurity.Route}"),
    branch => branch.UseMiddleware<AuthRequestSecurity>((object)frontendOrigins));

if (app.Environment.IsDevelopment())
{
    await DevelopmentAccounts.InitializeAsync(app);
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
app.MapControllers();
await app.RunAsync();
