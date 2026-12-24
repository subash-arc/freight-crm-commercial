using Microsoft.AspNetCore.Authentication.JwtBearer;

namespace Trident.Crm.Api.Auth;

/// <summary>
/// Which Microsoft Entra ID tokens the API accepts: issued by our tenant, for our app registration, for a signed-in person.
/// Entra writes the issuer and audience in two ways, depending on "requestedAccessTokenVersion" in the app's manifest
/// (empty or 1: sts.windows.net and api://client-id; 2: login.microsoftonline.com and client-id). Both are ours, so both are accepted.
/// </summary>
public static class EntraTokens
{
    public const string Scope = "access_as_user";

    public static void Configure(JwtBearerOptions o, string? tenantId, string? clientId)
    {
        if (!Guid.TryParse(tenantId, out _) || !Guid.TryParse(clientId, out _))
            throw new InvalidOperationException("Set Auth:TenantId and Auth:ClientId to the IDs of the Entra app registration.");
        o.Authority = $"https://login.microsoftonline.com/{tenantId}/v2.0";
        o.TokenValidationParameters.ValidIssuers = [$"https://login.microsoftonline.com/{tenantId}/v2.0", $"https://sts.windows.net/{tenantId}/"];
        o.TokenValidationParameters.ValidAudiences = [clientId, $"api://{clientId}"];
        o.MapInboundClaims = false; // keep the names Entra uses: preferred_username, upn, unique_name, scp
        o.Events = new JwtBearerEvents
        {
            OnTokenValidated = ctx =>
            {
                var scopes = ctx.Principal?.FindFirst("scp")?.Value.Split(' ') ?? [];
                if (!scopes.Contains(Scope)) ctx.Fail($"The token does not carry the scope {Scope}.");
                return Task.CompletedTask;
            }
        };
    }
}
