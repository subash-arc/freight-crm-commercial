namespace Trident.Crm.Models.Common;

public enum PermissionAction { View, Create, Edit, Approve }

/// <summary>What the user's roles together allow for one function in one legal entity.</summary>
public sealed record PermissionGrant(string FunctionCode, long LegalEntityId, bool CanView, bool CanCreate, bool CanEdit, bool CanApprove)
{
    public bool Allows(PermissionAction action) => action switch
    {
        PermissionAction.View => CanView,
        PermissionAction.Create => CanCreate,
        PermissionAction.Edit => CanEdit,
        _ => CanApprove
    };
}

/// <summary>
/// The functions in CRM_APP_FUNCTION. A new one needs a constant here, a row in db/seed/role_permissions.sql and a check in
/// the service that does the work. A new role needs none of that: it is data.
/// </summary>
public static class AppFunctions
{
    public const string Quote = "QUOTE";
    /// <summary>Extends <see cref="Quote"/> from the user's own and team's quotations to all of the entity.</summary>
    public const string QuoteAll = "QUOTE_ALL";
    public const string QuoteCost = "QUOTE_COST";
    public const string QuoteApproval = "QUOTE_APPROVAL";
    public const string QuoteSend = "QUOTE_SEND";
    public const string QuoteAnswer = "QUOTE_ANSWER";
    public const string QuoteClose = "QUOTE_CLOSE";
    /// <summary>Take back an offer that is with the customer, or reopen a lost or cancelled quote.</summary>
    public const string QuoteReopen = "QUOTE_REOPEN";
    public const string QuoteHandover = "QUOTE_HANDOVER";
    public const string Template = "TEMPLATE";
    public const string TemplateStandard = "TEMPLATE_STANDARD";
    public const string SupplierRate = "SUPPLIER_RATE";
    public const string Contract = "CONTRACT";
    public const string Party = "PARTY";
    public const string Lead = "LEAD";
    public const string MarginRule = "MARGIN_RULE";
    public const string MasterData = "MASTER_DATA";
}
