using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace RobotStore.Order.Api.Tests.Security;

/// <summary>Issues Entra ID-shaped access tokens signed with a test key.</summary>
internal static class TestTokens
{
    public const string TenantId = "11111111-1111-1111-1111-111111111111";
    public const string OtherTenantId = "99999999-9999-9999-9999-999999999999";
    public const string Audience = "22222222-2222-2222-2222-222222222222";
    public const string AccessRole = "Api.Access";

    public static readonly string Issuer = IssuerFor(TenantId);

    /// <summary>Key the API under test trusts, standing in for Entra ID's published signing keys.</summary>
    public static readonly SecurityKey SigningKey = new RsaSecurityKey(RSA.Create(2048)) { KeyId = "trusted" };

    public static readonly SecurityKey UntrustedSigningKey = new RsaSecurityKey(RSA.Create(2048)) { KeyId = "untrusted" };

    public static string IssuerFor(string tenantId) => $"https://login.microsoftonline.com/{tenantId}/v2.0";

    public static string Create(
        string[] roles,
        string? issuer = null,
        string audience = Audience,
        SecurityKey? signingKey = null,
        DateTime? expires = null)
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddHours(1);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer ?? Issuer,
            Audience = audience,
            Subject = new ClaimsIdentity([new Claim("oid", Guid.NewGuid().ToString())]),
            Claims = new Dictionary<string, object> { ["roles"] = roles },
            NotBefore = expiresAt.AddHours(-2),
            IssuedAt = expiresAt.AddHours(-2),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(signingKey ?? SigningKey, SecurityAlgorithms.RsaSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
