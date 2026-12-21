using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithPgAdmin();

// Keeps local data between runs. Tests turn this off so they never touch it.
if (builder.Configuration.GetValue("UseVolumes", true))
{
    postgres.WithDataVolume("ferro-postgres-data");
}

var database = postgres.AddDatabase("ferrodb");

builder.AddDotnetProject("web", "../FerroDesign.Web/FerroDesign.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(database)
    .WaitFor(database);

builder.Build().Run();
