namespace Trident.Crm.Models.Common;

public static class VersionStatus
{
    public const string Draft = "DRAFT";
    public const string PendingApproval = "PENDING_APPROVAL";
    public const string Released = "RELEASED";
    public const string Sent = "SENT";
    public const string Countered = "COUNTERED";
    public const string Superseded = "SUPERSEDED";
    public const string Accepted = "ACCEPTED";
    public const string Declined = "DECLINED";
    public const string Expired = "EXPIRED";
    public const string Withdrawn = "WITHDRAWN";

    /// <summary>Versions the customer currently holds and can still accept.</summary>
    public static readonly string[] Live = [Sent, Countered];
    /// <summary>Versions still being worked on internally.</summary>
    public static readonly string[] Internal = [Draft, PendingApproval, Released];
}

public static class HeaderStatus
{
    public const string Open = "OPEN";
    public const string InPreparation = "IN_PREPARATION";
    public const string Quoted = "QUOTED";
    public const string Negotiating = "NEGOTIATING";
    public const string Won = "WON";
    public const string HandedOver = "HANDED_OVER";
    public const string Lost = "LOST";
    public const string Expired = "EXPIRED";
    public const string Cancelled = "CANCELLED";

    /// <summary>Nothing more happens to these, except that a lost or cancelled quote can be reopened. An expired one is still open: it can be revised.</summary>
    public static readonly string[] Closed = [HandedOver, Lost, Cancelled];
}

public static class LostReason
{
    public static readonly string[] All = ["PRICE", "TRANSIT_TIME", "SERVICE", "NO_RESPONSE", "CUSTOMER_CANCELLED", "COMPETITOR", "OTHER"];
}

public static class CancelReason
{
    public static readonly string[] All = ["CUSTOMER_WITHDREW", "NO_CAPACITY", "COMPLIANCE", "CREDIT", "DUPLICATE", "OTHER"];
}

public static class ApprovalStatus
{
    public const string NotSubmitted = "NOT_SUBMITTED";
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Returned = "RETURNED";
    public const string NotRequired = "NOT_REQUIRED";
}

public static class ApprovalDecision
{
    public const string Pending = "PENDING";
    public const string Approved = "APPROVED";
    public const string Rejected = "REJECTED";
    public const string Returned = "RETURNED";
    /// <summary>Passed up to the role that approves whole quotations, instead of being decided.</summary>
    public const string Forwarded = "FORWARDED";
    public const string Cancelled = "CANCELLED";
}

public static class RoleCodes
{
    public const string Executive = "EXECUTIVE";
    public const string Manager = "MANAGER";
    public const string Hod = "HOD";
    public const string Gm = "GM";
    public const string Admin = "ADMIN";
}

/// <summary>How the costs of other companies are sold on a managed logistics quote.</summary>
public static class PriceModel
{
    /// <summary>The customer pays what the provider charges us; we earn the management fee.</summary>
    public const string OpenBook = "OPEN_BOOK";
    /// <summary>The customer sees our price only, and the provider costs are ordinary buy rates.</summary>
    public const string FixedPrice = "FIXED_PRICE";
}

public static class BillingBehaviour
{
    public const string Margin = "MARGIN";
    public const string AtCost = "AT_COST";
    public const string Disbursement = "DISBURSEMENT";
}

public static class ChargeBasis
{
    public const string PctOfValue = "PCT_OF_VALUE";
    public const string PctOfFreight = "PCT_OF_FREIGHT";
    public static bool IsPercentage(string basis) => basis is PctOfValue or PctOfFreight;
}

/// <summary>How often a rate is charged. Empty = each time it happens, with the quantity expected per month on a contract.</summary>
public static class RatePeriod
{
    public const string Day = "DAY";
    public const string Week = "WEEK";
    public const string Month = "MONTH";
    public const string Once = "ONCE";

    private const decimal DaysPerMonth = 30m;

    /// <summary>What one month costs of a rate with this period; a one-off rate counts once.</summary>
    public static decimal PerMonth(string? period, decimal amount) => period switch
    {
        Day => amount * DaysPerMonth,
        Week => amount * 52m / 12m,
        _ => amount
    };

    /// <summary>A rate per day, week or month only has a total when the contract term is known.</summary>
    public static bool NeedsTerm(string? period) => period is Day or Week or Month;
}

/// <summary>Webhook event names published to subscribers (Operations, CRM, finance, notifications).</summary>
public static class CrmEvents
{
    public const string QuoteCreated = "quote.created";
    public const string VersionSubmitted = "quote.version.submitted";
    public const string ApprovalRequested = "quote.approval.requested";
    public const string ApprovalDecided = "quote.approval.decided";
    public const string VersionReleased = "quote.version.released";
    public const string VersionSent = "quote.version.sent";
    public const string VersionRevised = "quote.version.revised";
    public const string CustomerCountered = "quote.version.countered";
    public const string QuoteAccepted = "quote.accepted";
    public const string QuoteLost = "quote.lost";
    public const string QuoteExpired = "quote.expired";
    public const string QuoteCancelled = "quote.cancelled";
    public const string QuoteReopened = "quote.reopened";
    public const string VersionWithdrawn = "quote.version.withdrawn";
    public const string HandoverRequested = "quote.handover.requested";
    public const string RateBatchReceived = "rate.batch.received";
    public const string RateBatchPublished = "rate.batch.published";
    public const string ContractExpiring = "contract.expiring";
}
