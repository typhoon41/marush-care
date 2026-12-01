var builder = DistributedApplication.CreateBuilder(args);

// A persistent container on a fixed port keeps development data between runs and lets SSMS connect to
// localhost,14330. Aspire generates the sa password once and keeps it in this project's user secrets.
var sql = builder.AddSqlServer("sql", port: 14330)
                 .WithLifetime(ContainerLifetime.Persistent)
                 .WithDataVolume()
                 .AddDatabase("MarushCare");

// Kept in this project's user secrets after the first run, so a fresh clone needs no hand-made JWT key.
var jwtKey = builder.AddParameter("jwt-key", new GenerateParameterDefault { MinLength = 44, Special = false },
    secret: true, persist: true);

// The https profile serves the API on https://localhost:7251, the address the Angular app is built against.
// The API migrates and seeds before it listens, so a healthy /health means the app can start using it.
var api = builder.AddDotnetProject("marush-care-api", "../Site/Gmf.Marush.Care.Api/Gmf.Marush.Care.Api.csproj",
        options => options.LaunchProfileName = "https")
    .WithReference(sql)
    .WaitFor(sql)
    .WithEnvironment("Jwt__Key", jwtKey)
    .WithHttpHealthCheck("/health", endpointName: "https");
builder.AddJavaScriptApp("marush-care-app", "../Site/Gmf.Marush.Care.App", "start:aspire")
    .WithNpm()
    .WithReference(api)
    .WaitFor(api)
    .WithHttpEndpoint(port: 4200, env: "PORT")
    .WithExternalHttpEndpoints();

builder.Build().Run();
