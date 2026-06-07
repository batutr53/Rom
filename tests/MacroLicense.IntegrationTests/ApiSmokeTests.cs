using MacroLicense.Application.Security;
using MacroLicense.Infrastructure.Crypto;
using MacroLicense.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace MacroLicense.IntegrationTests;

public sealed class ApiSmokeTests
{
    [Fact]
    public async Task Swagger_json_is_available_in_development()
    {
        Environment.SetEnvironmentVariable("MACRO_LICENSE_PEPPER", "integration-test-pepper-with-enough-entropy");
        Environment.SetEnvironmentVariable("MACRO_LICENSE_JWT_SIGNING_KEY", new string('j', 64));

        await using var factory = new TestFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/v1/swagger.json");

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }
}

internal sealed class TestFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<ISessionTokenSigner>();
            services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString("N")));
            services.AddSingleton<ISessionTokenSigner, TestSessionTokenSigner>();
        });
    }
}

internal sealed class TestSessionTokenSigner : ISessionTokenSigner
{
    public SignedLicenseSession Sign(LicenseSessionDescriptor descriptor)
    {
        return new SignedLicenseSession("test-session", descriptor.SessionTokenId, descriptor.ExpiresAtUtc, descriptor.OfflineGraceUntilUtc);
    }
}
