using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Trident.Crm.Business.Common;
using Trident.Crm.Business.Pricing;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class MeController(ICurrentUserAccessor currentUser) : ControllerBase
{
    /// <summary>The signed-in CRM user, entity and roles (the UI uses this to show or hide actions).</summary>
    [HttpGet("me")]
    public Task<CurrentUser> Me(CancellationToken ct) => currentUser.GetAsync(ct);

    /// <summary>Chargeable weight preview for the cargo form.</summary>
    [HttpGet("calc/chargeable")]
    public IActionResult Chargeable([FromQuery] decimal kg, [FromQuery] decimal cbm, [FromQuery] decimal divisor = 6000m) => Ok(new
    {
        volumetricKg = Money.Round(ChargeableWeightCalculator.VolumetricWeightKg(cbm, divisor)),
        airChargeableKg = ChargeableWeightCalculator.AirChargeableKg(kg, cbm, divisor),
        lclRevenueTons = ChargeableWeightCalculator.LclRevenueTons(kg, cbm)
    });
}
