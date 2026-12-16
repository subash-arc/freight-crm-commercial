namespace Trident.Crm.Business.Common;

public static class Money
{
    public static decimal Round(decimal value, int decimals = 2) => Math.Round(value, decimals, MidpointRounding.AwayFromZero);
    public static decimal? Round(decimal? value, int decimals = 2) => value is null ? null : Round(value.Value, decimals);
}
