using Trident.Crm.Models.Common;

namespace Trident.Crm.Business.Common;

public static class PermissionChecks
{
    /// <summary>What a function is about, for the message a user gets when a role does not allow it.</summary>
    private static readonly Dictionary<string, string> Subject = new()
    {
        [AppFunctions.Quote] = "quotations",
        [AppFunctions.QuoteAll] = "other people's quotations",
        [AppFunctions.QuoteCost] = "buy rates",
        [AppFunctions.QuoteApproval] = "quotations",
        [AppFunctions.Template] = "quotation templates",
        [AppFunctions.TemplateStandard] = "standard templates or other people's templates",
        [AppFunctions.SupplierRate] = "supplier rate uploads",
        [AppFunctions.Contract] = "contracts",
        [AppFunctions.Party] = "customers, suppliers and contacts",
        [AppFunctions.Lead] = "sales leads",
        [AppFunctions.MarginRule] = "margin targets and approval rules",
        [AppFunctions.MasterData] = "master data"
    };

    // functions with a single tick
    private static readonly Dictionary<string, string> Task = new()
    {
        [AppFunctions.QuoteSend] = "send quotations to the customer",
        [AppFunctions.QuoteAnswer] = "record the customer's answer",
        [AppFunctions.QuoteClose] = "mark quotations as lost or cancel them",
        [AppFunctions.QuoteHandover] = "hand quotations over to Operations"
    };

    /// <summary>Stops with 403 and a message the user can pass on to the administrator.</summary>
    public static void Require(this CurrentUser user, string function, PermissionAction action, long? legalEntityId = null)
    {
        if (user.Can(function, action, legalEntityId)) return;
        if (!user.IsHere(legalEntityId))
            throw new ForbiddenException($"This belongs to another legal entity than {user.EntityCode}. Switch legal entity in the menu to work on it.");
        throw new ForbiddenException($"Your role does not let you {Describe(function, action)}. Ask your administrator if you need it.");
    }

    private static string Describe(string function, PermissionAction action) => Task.TryGetValue(function, out var task) ? task
        : $"{(action == PermissionAction.Edit ? "change" : action.ToString().ToLowerInvariant())} {Subject.GetValueOrDefault(function, function)}";
}
