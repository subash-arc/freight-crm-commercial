namespace Trident.Crm.Models.Templates;

public static class TemplateScope
{
    /// <summary>Shared with everyone in the legal entity (or in all entities); maintained by roles with the Standard templates permission.</summary>
    public const string Standard = "STANDARD";
    /// <summary>One user's own template; also visible to those who maintain the standard ones.</summary>
    public const string Custom = "CUSTOM";
}

public static class TemplatePrices
{
    public const string All = "ALL";
    public const string ExceptFreight = "EXCEPT_FREIGHT";
    public const string None = "NONE";
}
