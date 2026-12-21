using FerroDesign.Web;
using FerroDesign.Web.Email;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FerroDesign.Tests;

public class SettingsTests
{
    [Fact]
    public async Task Environment_variables_override_the_settings_file()
    {
        var variables = new Dictionary<string, string>
        {
            ["Email__Host"] = "smtp.example.com",
            ["Email__Port"] = "2525",
            ["Email__UserName"] = "user",
            ["Email__Password"] = "test-password",
            ["Email__From"] = "from@example.com",
        };
        try
        {
            foreach (var (name, value) in variables) Environment.SetEnvironmentVariable(name, value);
            await using var site = new WebApplicationFactory<SharedResource>();

            var email = site.Services.GetRequiredService<IOptions<EmailOptions>>().Value;

            Assert.Equal("smtp.example.com", email.Host);
            Assert.Equal(2525, email.Port);
            Assert.Equal("user", email.UserName);
            Assert.Equal("test-password", email.Password);
            Assert.Equal("from@example.com", email.From);
        }
        finally
        {
            foreach (var name in variables.Keys) Environment.SetEnvironmentVariable(name, null);
        }
    }
}
