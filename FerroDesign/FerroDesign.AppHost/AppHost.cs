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

// First password of the local backoffice user (admin@ferrodesign.test). Aspire makes it up once, keeps it in
// this project's user secrets and shows it on the dashboard under Parameters.
var backofficePassword = builder.AddParameter("backoffice-password",
    new GenerateParameterDefault { MinLength = 16, MinLower = 1, MinUpper = 1, MinNumeric = 1, MinSpecial = 1 },
    secret: true, persist: true);

builder.AddDotnetProject("web", "../FerroDesign.Web/FerroDesign.Web.csproj")
    .WithExternalHttpEndpoints()
    .WithHttpHealthCheck("/health")
    .WithReference(database)
    .WaitFor(database)
    .WithEnvironment("Email__Host", smtp.Property(EndpointProperty.Host))
    .WithEnvironment("Email__Port", smtp.Property(EndpointProperty.Port))
    .WithEnvironment("Email__UseStartTls", "false")
    .WithEnvironment("Email__From", "site@ferrodesign.test")
    .WaitFor(mailpit)
    .WithEnvironment("Backoffice__Email", "admin@ferrodesign.test")
    .WithEnvironment("Backoffice__Password", backofficePassword);

builder.Build().Run();
