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

// Catches every email the site sends; nothing reaches real people.
var mailpit = builder.AddMailPit("mailpit");
var smtp = mailpit.GetEndpoint("smtp");

builder.AddDotnetProject("web", "../FerroDesign.Web/FerroDesign.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Email__Host", smtp.Property(EndpointProperty.Host))
    .WithEnvironment("Email__Port", smtp.Property(EndpointProperty.Port))
    .WithEnvironment("Email__UseStartTls", "false")
    .WithEnvironment("Email__From", "site@ferrodesign.test")
    .WaitFor(mailpit);

builder.Build().Run();
