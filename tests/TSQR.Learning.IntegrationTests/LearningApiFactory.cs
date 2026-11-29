using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using TSQR.Learning.WebApi.Controllers;

namespace TSQR.Learning.IntegrationTests;

public sealed class LearningApiFactory(string connectionString) : WebApplicationFactory<DecksController>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        builder.UseSetting("Jwt:PublicKey", TestTokens.PublicKeyPem);
        builder.UseSetting("Jwt:KeyId", TestTokens.KeyId);
        builder.UseSetting("Jwt:Issuer", TestTokens.Issuer);
        builder.UseSetting("Jwt:Audience", TestTokens.Audience);
    }
}
