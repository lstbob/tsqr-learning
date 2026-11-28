using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace TSQR.Learning.IntegrationTests;

public static class TestTokens
{
    public const string Issuer = "tsqr-autheo";
    public const string Audience = "tsqr-learning";
    public const string KeyId = "tsqr-autheo-v1";

    private static readonly RSA SigningKey = RSA.Create(2048);

    public static string PublicKeyPem => SigningKey.ExportSubjectPublicKeyInfoPem();

    public static string For(Learner learner) =>
        Create(learner.Sub.ToString(), learner.CommunityId.ToString());

    public static string Create(
        string? sub,
        string? communityId,
        string audience = Audience,
        RSA? signingKey = null)
    {
        var claims = new Dictionary<string, object>();
        if (sub is not null) claims["sub"] = sub;
        if (communityId is not null) claims["community_id"] = communityId;

        var now = DateTime.UtcNow;
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = Issuer,
            Audience = audience,
            NotBefore = now.AddMinutes(-1),
            Expires = now.AddMinutes(5),
            Claims = claims,
            SigningCredentials = new SigningCredentials(
                new RsaSecurityKey(signingKey ?? SigningKey) { KeyId = KeyId },
                SecurityAlgorithms.RsaSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
