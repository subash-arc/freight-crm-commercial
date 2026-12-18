using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Trident.Crm.Api.Auth;

/// <summary>
/// DEVELOPMENT ONLY: trusts an "X-Dev-User: clerk.dxb" header so the React app and Scalar can be used before
/// single sign-on is wired up. Registered only when ASPNETCORE_ENVIRONMENT=Development.
/// </summary>
public sealed class DevHeaderAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DevHeader";
    public const string Header = "X-Dev-User";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var login = Request.Headers[Header].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(login)) return Task.FromResult(AuthenticateResult.NoResult());
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, login)], SchemeName);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
    }
}
