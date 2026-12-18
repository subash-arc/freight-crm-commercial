namespace Trident.Crm.Models.Common;

/// <summary>Audit and optimistic-locking columns present on every CRM_ table.</summary>
public abstract class AuditedEntity
{
    [ReadOnlyColumn] public long? CreatedById { get; set; }
    [ReadOnlyColumn] public DateTime? CreatedAt { get; set; }
    [ReadOnlyColumn] public long? UpdatedById { get; set; }
    [ReadOnlyColumn] public DateTime? UpdatedAt { get; set; }

    /// <summary>Send back the value you read; the save fails with 409 if someone changed the row meanwhile.</summary>
    public int? RowVersion { get; set; }
}
