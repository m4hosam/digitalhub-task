using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Core.Exceptions;
using Infrastructure;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Microsoft.OpenApi;
using WebApi.Middlewares;
using WebApi.Responses;

var builder = WebApplication.CreateBuilder(args);

const string FrontendCorsPolicy = "Frontend";
var frontendOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCorsPolicy, policy => policy
        .WithOrigins(frontendOrigins)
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
builder.Services.AddOpenApi(options => options.AddOperationTransformer((operation, _, _) =>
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

    return Task.CompletedTask;
}));

var connectionString = builder.Configuration.GetConnectionString("AppDb");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure the AppDb connection string.");
}

builder.Services.AddInfrastructure(connectionString, builder.Environment.ContentRootPath);

var app = builder.Build();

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

if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await database.Database.MigrateAsync();

    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "DigitalHub API";
        options.SwaggerEndpoint("../openapi/v1.json", "DigitalHub API v1");
    });
}

app.MapControllers();
app.Run();
