// Generated from the CRM_ schema; extend with partial classes rather than editing columns by hand.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Trident.Crm.Models.Common;

namespace Trident.Crm.Models.MasterData;

[CrmTable("CRM_DOC_SEQUENCE", "CRM_MASTER_PKG", "DOC_SEQUENCE")]
public partial class DocSequence : AuditedEntity
{
    [CrmKey] public long? DocSequenceId { get; set; }
    public long LegalEntityId { get; set; }
    [Required, MaxLength(20), AllowedValues("QUOTE", "CONTRACT", "RFQ", "RATE_BATCH", "PARTY")] public string DocType { get; set; } = "";
    [Required, MaxLength(20)] public string Prefix { get; set; } = "";
    public int SeqYear { get; set; }
    public long LastNo { get; set; }
    public int PadLength { get; set; }
}
