namespace Trident.Crm.Business.Pricing;

/// <summary>Chargeable quantity rules per mode. Divisors and factors come from SERVICE_TYPE or the leg.</summary>
public static class ChargeableWeightCalculator
{
    /// <summary>Volume of one cargo line in m³: the stated volume, else L×W×H (cm) × packages.</summary>
    public static decimal LineVolumeCbm(decimal? volumeCbm, decimal? lengthCm, decimal? widthCm, decimal? heightCm, int? packages)
    {
        if (volumeCbm is > 0) return volumeCbm.Value;
        if (lengthCm is > 0 && widthCm is > 0 && heightCm is > 0)
            return lengthCm.Value * widthCm.Value * heightCm.Value / 1_000_000m * Math.Max(packages ?? 1, 1);
        return 0m;
    }

    /// <summary>Volumetric weight in kg: m³ × 1,000,000 / divisor (air 6000, courier 5000).</summary>
    public static decimal VolumetricWeightKg(decimal cbm, decimal divisor)
    {
        if (divisor <= 0) throw new ArgumentOutOfRangeException(nameof(divisor));
        return cbm * 1_000_000m / divisor;
    }

    /// <summary>Air and courier: the higher of actual and volumetric weight, rounded up to the next 0.5 kg (IATA practice).</summary>
    public static decimal AirChargeableKg(decimal actualKg, decimal cbm, decimal divisor = 6000m)
    {
        var chargeable = Math.Max(actualKg, VolumetricWeightKg(cbm, divisor));
        return Math.Ceiling(chargeable * 2m) / 2m;
    }

    /// <summary>LCL revenue tons (W/M): the higher of m³ and metric tonnes, with a minimum of 1.</summary>
    public static decimal LclRevenueTons(decimal actualKg, decimal cbm, decimal minimum = 1m)
    {
        var wm = Math.Max(cbm, actualKg / 1000m);
        return Math.Max(Math.Ceiling(wm * 100m) / 100m, minimum);
    }

    /// <summary>Road groupage: the higher of actual kg and m³ × factor (often 333 kg per m³).</summary>
    public static decimal RoadChargeableKg(decimal actualKg, decimal cbm, decimal kgPerCbm = 333m) =>
        Math.Ceiling(Math.Max(actualKg, cbm * kgPerCbm));
}
