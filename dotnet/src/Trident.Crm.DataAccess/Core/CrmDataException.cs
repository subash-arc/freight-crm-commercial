using Oracle.ManagedDataAccess.Client;

namespace Trident.Crm.DataAccess.Core;

public enum CrmDataErrorKind
{
    NotFound,
    Conflict,          // stale row version
    RuleViolation,     // ORA-20003 or a CHECK / NOT NULL constraint
    Frozen,            // quote version already sent
    Duplicate,         // unique key
    MissingReference,  // FK parent not found
    InUse,             // FK child rows exist
    Unknown
}

/// <summary>Database error translated into something the API can map to an HTTP status.</summary>
public sealed class CrmDataException(CrmDataErrorKind kind, string message, Exception? inner = null)
    : Exception(message, inner)
{
    public CrmDataErrorKind Kind { get; } = kind;

    public static Exception From(OracleException ex)
    {
        var text = FirstLine(ex.Message);
        return ex.Number switch
        {
            20001 => new CrmDataException(CrmDataErrorKind.NotFound, StripCode(text), ex),
            20002 => new CrmDataException(CrmDataErrorKind.Conflict, StripCode(text), ex),
            20003 => new CrmDataException(CrmDataErrorKind.RuleViolation, StripCode(text), ex),
            20004 => new CrmDataException(CrmDataErrorKind.Frozen, StripCode(text), ex),
            1 => new CrmDataException(CrmDataErrorKind.Duplicate, $"A record with the same key already exists ({Constraint(text)}).", ex),
            2291 => new CrmDataException(CrmDataErrorKind.MissingReference, $"A referenced record does not exist ({Constraint(text)}).", ex),
            2292 => new CrmDataException(CrmDataErrorKind.InUse, $"The record is in use and cannot be deleted ({Constraint(text)}).", ex),
            2290 => new CrmDataException(CrmDataErrorKind.RuleViolation, $"A value is not allowed ({Constraint(text)}).", ex),
            1400 => new CrmDataException(CrmDataErrorKind.RuleViolation, $"A required value is missing: {After(text, "insert NULL into")}", ex),
            1407 => new CrmDataException(CrmDataErrorKind.RuleViolation, $"A required value is missing: {After(text, "to NULL")}", ex),
            _ => ex
        };
    }

    private static string FirstLine(string s) => s.Split('\n')[0].Trim();
    private static string StripCode(string s) => s.StartsWith("ORA-") && s.IndexOf(':') > 0 ? s[(s.IndexOf(':') + 1)..].Trim() : s;
    private static string Constraint(string s)
    {
        var open = s.IndexOf('(');
        var close = open >= 0 ? s.IndexOf(')', open) : -1;
        return open >= 0 && close > open ? s[(open + 1)..close] : s;
    }
    private static string After(string s, string marker)
    {
        var i = s.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        return i >= 0 ? s[(i + marker.Length)..].Trim() : s;
    }
}
