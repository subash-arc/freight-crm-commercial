namespace Trident.Crm.DataAccess.Core;

public sealed class OracleOptions
{
    public const string Section = "Oracle";

    /// <summary>ODP.NET connection string, e.g. "User Id=crm;Password=...;Data Source=//host:1521/SERVICE".</summary>
    public string ConnectionString { get; set; } = "";

    /// <summary>Time zone of work that belongs to no legal entity, such as webhook delivery.</summary>
    public string DefaultTimeZone { get; set; } = "Asia/Dubai";

    /// <summary>Command timeout in seconds.</summary>
    public int CommandTimeoutSeconds { get; set; } = 30;
}
