using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using PIQ.Domain.Security;
using PIQ.WebAPI.Security;

namespace PIQ.IntegrationTests.Security;

/// <summary>
/// Boots the API with the <c>PIQ.EntraId</c> scheme enabled and backed by a local symmetric key, so the Entra
/// branch of the pipeline (scheme routing → JWT validation → capability authorization) is exercised without a
/// real tenant. PIQ uses the local development issuer as its stand-in identity provider in development and
/// testing; a real tenant is deferred (DEC-017).
/// </summary>
public sealed class MockEntraWebApplicationFactory : PiqWebApplicationFactory
{
    /// <summary>Issuer the mocked Entra tokens carry. Deliberately different from the local development issuer.</summary>
    public const string Issuer = "https://login.microsoftonline.com/piq-mock-tenant/v2.0";

    /// <summary>Audience the mocked Entra tokens carry.</summary>
    public const string Audience = "api://piq-mock";

    /// <summary>Signing key used to mint and validate the mocked Entra tokens.</summary>
    public const string EntraSigningKey = "piq-mock-entra-signing-key-at-least-32-characters";

    /// <summary>Principal name carried by the mocked Entra token.</summary>
    public const string UserName = "entra.analyst@piq.mock";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:EntraId:Enabled"] = "true",
                ["Authentication:EntraId:Authority"] = Issuer,
                ["Authentication:EntraId:Audience"] = Audience,
                ["Authentication:EntraId:RequireHttpsMetadata"] = "false",
            });
        });

        builder.ConfigureTestServices(services =>
        {
            services.PostConfigure<JwtBearerOptions>(PiqAuthenticationSchemes.EntraId, options =>
            {
                // No OIDC discovery, no network: validate against the mocked issuer and symmetric key.
                options.Authority = null!;
                options.MetadataAddress = null!;
                options.RequireHttpsMetadata = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = Issuer,
                    ValidateAudience = true,
                    ValidAudience = Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(EntraSigningKey)),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = PiqClaims.Roles,
                };
            });
        });
    }

    /// <summary>Mints a token from the mocked Entra issuer carrying the supplied capabilities.</summary>
    /// <param name="capabilities">Capability claims to embed.</param>
    /// <param name="name">Principal name to embed.</param>
    /// <param name="lifetime">Optional lifetime; defaults to five minutes.</param>
    /// <returns>The signed bearer token.</returns>
    public static string CreateToken(
        IEnumerable<string> capabilities,
        string name = UserName,
        TimeSpan? lifetime = null)
    {
        ArgumentNullException.ThrowIfNull(capabilities);

        var now = DateTime.UtcNow;
        var claims = new List<Claim>
        {
            new(PiqClaims.PrincipalId, Guid.NewGuid().ToString()),
            new(PiqClaims.PrincipalType, SecurityPrincipalType.User.ToString()),
            new(PiqClaims.Tenant, "piq-mock"),
            new(PiqClaims.Subscription, SubscriptionLevel.Developer.ToString()),
            new(ClaimTypes.Name, name),
            new(PiqClaims.Subject, Guid.NewGuid().ToString()),
        };

        claims.AddRange(capabilities.Select(capability => new Claim(PiqClaims.Capability, capability)));

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: now,
            expires: now.Add(lifetime ?? TimeSpan.FromMinutes(5)),
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(EntraSigningKey)),
                SecurityAlgorithms.HmacSha256));

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
