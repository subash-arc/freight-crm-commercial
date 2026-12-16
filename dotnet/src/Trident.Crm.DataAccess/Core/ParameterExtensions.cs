using System.Data;
using Oracle.ManagedDataAccess.Client;

namespace Trident.Crm.DataAccess.Core;

public static class ParameterExtensions
{
    public static OracleParameter In(this OracleCommand cmd, string name, object? value, bool clob = false)
    {
        var p = cmd.Parameters.Add(name, TypeFor(value, clob));
        p.Direction = ParameterDirection.Input;
        p.Value = ToDb(value);
        return p;
    }

    public static OracleParameter InOut(this OracleCommand cmd, string name, OracleDbType type, object? value)
    {
        var p = cmd.Parameters.Add(name, type);
        p.Direction = ParameterDirection.InputOutput;
        p.Value = ToDb(value);
        return p;
    }

    public static OracleParameter Out(this OracleCommand cmd, string name, OracleDbType type, int size = 0)
    {
        var p = cmd.Parameters.Add(name, type);
        p.Direction = ParameterDirection.Output;
        if (size > 0) p.Size = size;
        return p;
    }

    public static OracleParameter Cursor(this OracleCommand cmd, string name) => cmd.Out(name, OracleDbType.RefCursor);

    public static long? AsLong(this OracleParameter p) =>
        p.Value is null || p.Value is DBNull || (p.Value is Oracle.ManagedDataAccess.Types.INullable n && n.IsNull)
            ? null : System.Convert.ToInt64(p.Value.ToString());

    public static string? AsString(this OracleParameter p) =>
        p.Value is null || p.Value is DBNull || (p.Value is Oracle.ManagedDataAccess.Types.INullable n && n.IsNull)
            ? null : p.Value.ToString();

    private static object ToDb(object? value) => value switch
    {
        null => DBNull.Value,
        bool b => b ? (short)1 : (short)0,
        DateTimeOffset d => d.UtcDateTime,
        _ => value
    };

    private static OracleDbType TypeFor(object? value, bool clob) => value switch
    {
        _ when clob => OracleDbType.Clob,
        long => OracleDbType.Int64,
        int => OracleDbType.Int32,
        short => OracleDbType.Int16,
        bool => OracleDbType.Int16,
        decimal => OracleDbType.Decimal,
        double => OracleDbType.Double,
        DateTime => OracleDbType.TimeStamp,
        DateTimeOffset => OracleDbType.TimeStamp,
        _ => OracleDbType.Varchar2
    };
}
