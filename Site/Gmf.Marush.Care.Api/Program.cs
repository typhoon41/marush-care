#pragma warning disable CA1506 // Avoid excessive class coupling - this is a startup file and it is expected to have a lot of dependencies
using System.Resources;
using Autofac;
using Gmf.Marush.Care.Api.Initialization;
using Gmf.Marush.Care.Api.Services;
using Gmf.Marush.Care.Infrastructure.Data;
using Gmf.Marush.Care.Infrastructure.Data.Seeding;
using Gmf.Marush.Care.Infrastructure.Injection.Modules;
using GMForce.Bricks;
using GMForce.Bricks.Configuration;
using GMForce.Bricks.Initialization;
using GMForce.Bricks.Initialization.Converters;
using GMForce.Bricks.Initialization.Documentation;
using GMForce.Bricks.Initialization.Injection;
using GMForce.Bricks.Initialization.Middlewares;
using GMForce.Bricks.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Serilog;

[assembly: ApiController]
[assembly: NeutralResourcesLanguage("sr")]
var openApiSettings = new OpenApiSettings
{
    Email = "office@marushcare.com",
    Location = "https://marushcare.com",
    ApiDetails = new ApiDetails { Description = "Marush - Space of care API V1", Version = "v1" },
    Title = "Marush - Space of care API",
    Description = "API supports all requests needed for \"Marush - Space of care\" website to work properly."
};

new ApiRunner()
    .ConfigureServices(ServiceCallback)
    .ConfigureContainer(ContainerCallback)
    .ConfigureApplication(ApplicationCallback, FrontEndSetupCallback)
    .RunWith(new WebApplicationOptions
    {
        ApplicationName = typeof(Program).Assembly.FullName,
        ContentRootPath = Path.GetFullPath(Directory.GetCurrentDirectory()),
        WebRootPath = "dist/browser",
        Args = args
    });

void FrontEndSetupCallback(WebApplicationBuilder builder, WebApplication application)
{
    _ = application.UseDefaultFiles();
    _ = application.UseStaticFiles();
}

void ApplicationCallback(WebApplicationBuilder builder, WebApplication application)
{
    _ = application.UseMiddleware<LocalizationMiddleware>();
    var site = ConfigurationModule.GetSiteSettings(builder.Configuration);
    _ = application.UseCors(policy => policy
        .WithOrigins(site.Origin)
        .AllowAnyMethod()
        .AllowAnyHeader());
    _ = application.UseRateLimiter();
    _ = application.UseAuthentication();
    _ = application.UseAuthorization();
    application.MapApiDocumentation(openApiSettings.ApiDetails);
    _ = application.UseSerilogRequestLogging();
}

static void ContainerCallback(WebApplicationBuilder appBuilder, ContainerBuilder builder)
{
    builder.RegisterModules();
}

void ServiceCallback(WebApplicationBuilder builder)
{
    var marushAssembly = new AssemblyFinder("Gmf.Marush.Care");

    // Had to use this method over Aspire's AddSqlServerDbContext because it adds Context with pools. This results with different instances of DbContext in filters...
    _ = builder.Services.AddDbContext<MarushCareContext>((sp, options) =>
    {
        var connectionString = builder.Configuration.ResolveFrom<string>("ConnectionStrings:MarushCare");
        _ = options.UseSqlServer(connectionString);
        if (builder.Environment.IsDevelopment())
        {
            _ = options.UseAsyncSeeding(new DevelopmentData(TimeProvider.System).Seed);
        }
    });

    _ = builder.Services.AddCors();
    _ = builder.Services.AddScoped(provider => new ValidateCaptchaAttribute(provider.GetRequiredService<IHttpClientFactory>(),
            provider.GetRequiredService<CaptchaSettings>(), builder.Environment, provider.GetRequiredService<ILogger<ValidateCaptchaAttribute>>()));
    builder.AddRateLimits();
    builder.AddAuthentication();
    _ = builder.Services.AddAuthorization();
    _ = builder.Services.AddMvc([filters => filters.Add<AbandonedRequestFilter>()], [new DateOnlyJsonConverter()], marushAssembly.Api);

    if (builder.Environment.IsDevelopment())
    {
        _ = builder.Services.AddHostedService<DevelopmentDatabaseMigrator>();
    }
    else
    {
        _ = builder.Services.AddHostedService<NodeJsRunnerService>();
    }

    _ = builder.Services.AddHostedService<AuditLoggingService>();
    _ = builder.Services.AddOpenApi(openApiSettings.ApiDetails.Version, options => options
        .DescribeWith(openApiSettings)
        .SecureWithBearer());
}
