using Core.Auditing;
using Core.Exceptions;
using Infrastructure;
using Microsoft.AspNetCore.Localization;
using Services.DependencyInjection;
using WebApi.Auditing;
using WebApi.Middlewares;
using WebApi.Responses;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers(ApiErrorResponses.ConfigureModelBinding)
    .AddJsonOptions(options => options.AllowInputFormatterExceptionMessages = false)
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = ApiErrorResponses.FromModelState;
    });
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpCurrentUser>();
builder.Services.AddApplicationServices();

var connectionString = builder.Configuration.GetConnectionString("AppDb");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Configure the AppDb connection string.");
}

builder.Services.AddInfrastructure(connectionString, builder.Environment.ContentRootPath);

var app = builder.Build();

var localization = new RequestLocalizationOptions
{
    RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()]
}
    .SetDefaultCulture("en")
    .AddSupportedCultures("en")
    .AddSupportedUICultures("en", "ar");
app.UseRequestLocalization(localization);
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = GlobalExceptionHandler.HandleAsync,
    AllowStatusCode404Response = true,
    SuppressDiagnosticsCallback = context => context.Exception is CustomException and
        not (ExternalServiceException or ServiceUnavailableException)
});
app.UseStatusCodePages(context => ApiErrorResponses.WriteAsync(context.HttpContext));

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();
