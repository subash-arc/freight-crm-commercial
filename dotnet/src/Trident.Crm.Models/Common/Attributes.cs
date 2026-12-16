namespace Trident.Crm.Models.Common;

/// <summary>
/// Maps an entity to its CRM_ table and the package that holds its SAVE_/GET_/LIST_/DELETE_ procedures.
/// Procedure names follow the convention {Package}.{Verb}_{Name}; parameters are p_{COLUMN_NAME}.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class CrmTableAttribute(string table, string package, string name) : Attribute
{
    public string Table { get; } = table;
    public string Package { get; } = package;
    public string Name { get; } = name;
    /// <summary>Foreign-key column that LIST_ filters on, e.g. QUOTE_VERSION_ID.</summary>
    public string? Parent { get; init; }
    public bool Deletable { get; init; }
    public bool HasActiveFilter { get; init; }
}

/// <summary>Primary key (identity) property.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class CrmKeyAttribute : Attribute;

/// <summary>Column maintained by dedicated procedures (status, totals); not sent to SAVE_.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ReadOnlyColumnAttribute : Attribute;

/// <summary>CLOB column; bound as OracleDbType.Clob.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ClobAttribute : Attribute;
