using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using System.Reflection;
using Oracle.ManagedDataAccess.Client;

namespace Trident.Crm.DataAccess.Core;

/// <summary>Maps REF CURSOR rows onto any class by column name (UPPER_SNAKE ⇄ PascalCase).</summary>
public static class RowMapper
{
    private static readonly ConcurrentDictionary<Type, Dictionary<string, PropertyInfo>> Props = new();

    public static async Task<List<T>> ReadAllAsync<T>(DbDataReader reader, CancellationToken ct = default) where T : new()
    {
        if (reader is OracleDataReader odr) odr.SuppressGetDecimalInvalidCastException = true;
        var map = Props.GetOrAdd(typeof(T), t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite)
            .ToDictionary(p => p.GetCustomAttribute<ColumnAttribute>()?.Name ?? EntityMap.ToSnake(p.Name),
                          StringComparer.OrdinalIgnoreCase));

        var ordinals = new (int Ordinal, PropertyInfo Prop)[reader.FieldCount];
        var n = 0;
        for (var i = 0; i < reader.FieldCount; i++)
            if (map.TryGetValue(reader.GetName(i), out var p)) ordinals[n++] = (i, p);

        var list = new List<T>();
        while (await reader.ReadAsync(ct))
        {
            var item = new T();
            for (var k = 0; k < n; k++)
            {
                var (ord, prop) = ordinals[k];
                if (await reader.IsDBNullAsync(ord, ct)) continue;
                prop.SetValue(item, Convert(reader.GetValue(ord), prop.PropertyType));
            }
            list.Add(item);
        }
        return list;
    }

    public static object? Convert(object value, Type target)
    {
        var t = Nullable.GetUnderlyingType(target) ?? target;
        if (t == typeof(bool)) return System.Convert.ToInt32(value) == 1;
        if (t == typeof(DateTime) && value is DateTimeOffset dto) return dto.DateTime;
        if (t.IsInstanceOfType(value)) return value;
        return System.Convert.ChangeType(value, t, System.Globalization.CultureInfo.InvariantCulture);
    }
}
