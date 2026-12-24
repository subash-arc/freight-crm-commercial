using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Security.Cryptography;
using Trident.Crm.Api.Auth;

namespace Trident.Crm.Api.Tests;

/// <summary>Which access tokens open the API. Tokens are signed with a local key that stands in for Microsoft's.</summary>
public class EntraTokenTests
{
    private const string Tenant = "11111111-1111-1111-1111-111111111111", Client = "22222222-2222-2222-2222-222222222222";
    private const string IssuerV2 = $"https://login.microsoftonline.com/{Tenant}/v2.0", IssuerV1 = $"https://sts.windows.net/{Tenant}/";
    private static readonly RsaSecurityKey Microsoft = new(RSA.Create(2048)) { KeyId = "ms" }, Stranger = new(RSA.Create(2048)) { KeyId = "ms" };

    [Theory]
    [InlineData(IssuerV2, Client, "preferred_username")]
    [InlineData(IssuerV1, $"api://{Client}", "upn")]
    [InlineData(IssuerV1, $"api://{Client}", "unique_name")]
    public async Task Accepts_our_tokens_in_both_versions_and_keeps_the_user_name(string issuer, string audience, string claim)
    {
        var (status, body) = await Call(Token(issuer, audience, claim: claim), claim);
        Assert.Equal((HttpStatusCode.OK, "user@example.com"), (status, body));
    }

    [Fact]
    public async Task Refuses_another_tenant() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(Token(IssuerV2.Replace(Tenant, Client), Client))).Status);

    [Fact]
    public async Task Refuses_a_token_for_another_app() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(Token(IssuerV2, "00000003-0000-0000-c000-000000000000"))).Status);

    [Theory]
    [InlineData("User.Read")]
    [InlineData(null)]
    public async Task Refuses_a_token_without_our_scope(string? scope) =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(Token(IssuerV2, Client, scope))).Status);

    [Fact]
    public async Task Refuses_a_foreign_signature_and_an_expired_token()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(Token(IssuerV2, Client, key: Stranger))).Status);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Call(Token(IssuerV2, Client, expires: DateTime.UtcNow.AddHours(-1)))).Status);
    }

    [Fact]
    public void Does_not_start_without_the_ids() =>
        Assert.Throws<InvalidOperationException>(() => EntraTokens.Configure(new JwtBearerOptions(), "<tenant-id>", null));

    private static string Token(string issuer, string audience, string? scope = "access_as_user", string claim = "preferred_username",
        SecurityKey? key = null, DateTime? expires = null)
    {
        var claims = new Dictionary<string, object> { [claim] = "user@example.com" };
        if (scope is not null) claims["scp"] = scope;
        var end = expires ?? DateTime.UtcNow.AddHours(1);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer, Audience = audience, Claims = claims, NotBefore = end.AddHours(-2), IssuedAt = end.AddHours(-2), Expires = end,
            SigningCredentials = new SigningCredentials(key ?? Microsoft, SecurityAlgorithms.RsaSha256)
        });
    }

    private static async Task<(HttpStatusCode Status, string Body)> Call(string token, string claim = "preferred_username")
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAuthorization();
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            EntraTokens.Configure(o, Tenant, Client);
            o.Configuration = new OpenIdConnectConfiguration { Issuer = IssuerV2, SigningKeys = { Microsoft } };
        });
        await using var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapGet("/", (HttpContext c) => c.User.FindFirstValue(claim)).RequireAuthorization();
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await client.GetAsync("/");
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
