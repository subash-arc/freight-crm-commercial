using System.ComponentModel.DataAnnotations;
using Trident.Crm.Models.Templates;

namespace Trident.Crm.Models.Dtos;

/// <summary>A whole quotation template; read and saved in one piece.</summary>
public sealed class TemplateBundle
{
    public QuoteTemplate Template { get; set; } = new();
    public List<TemplateLegBundle> Legs { get; set; } = [];
    public List<TemplateTerm> Terms { get; set; } = [];
}

/// <summary>One service of a template with its containers or trucks and its charge lines.</summary>
public sealed class TemplateLegBundle
{
    public TemplateLeg Leg { get; set; } = new();
    public List<TemplateEquipment> Equipment { get; set; } = [];
    public List<TemplateCharge> Charges { get; set; } = [];
}

public sealed class TemplateFromVersionRequest
{
    [Required, MaxLength(150)] public string TemplateName { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
    /// <summary>STANDARD (everyone, needs the Standard templates permission) or CUSTOM (my own).</summary>
    [Required, AllowedValues("STANDARD", "CUSTOM")] public string TemplateScope { get; set; } = "CUSTOM";
    /// <summary>Offer the template only for this quote's customer, and keep the customer's addresses, payment terms and importer details.</summary>
    public bool ForThisCustomer { get; set; }
    /// <summary>Which prices to keep: ALL, EXCEPT_FREIGHT (freight and surcharges are left empty) or NONE.</summary>
    [Required, AllowedValues(TemplatePrices.All, TemplatePrices.ExceptFreight, TemplatePrices.None)] public string Prices { get; set; } = TemplatePrices.ExceptFreight;
}

public sealed record TemplateCopyRequest([Required, MaxLength(150)] string TemplateName);
public sealed record TemplateActiveRequest(bool IsActive, int RowVersion);
