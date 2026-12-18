using System.Collections.Concurrent;
using System.ComponentModel.DataAnnotations.Schema;
using System.Reflection;
using System.Text;
using Trident.Crm.Models.Common;

namespace Trident.Crm.DataAccess.Core;

/// <summary>A property mapped to a column: PascalCase property ⇄ UPPER_SNAKE column ⇄ p_lower_snake parameter.</summary>
public sealed record ColumnMap(PropertyInfo Property, string Column, bool IsKey, bool ReadOnly, bool IsClob)
{
    public string Parameter => "p_" + Column.ToLowerInvariant();
}

/// <summary>Reflection metadata for one entity, cached.</summary>
public sealed class EntityMap
{
    private static readonly ConcurrentDictionary<Type, EntityMap> Cache = new();

    public required CrmTableAttribute Table { get; init; }
    public required ColumnMap Key { get; init; }
    public required IReadOnlyList<ColumnMap> Columns { get; init; }
    public IEnumerable<ColumnMap> Saveable => Columns.Where(c => !c.IsKey && !c.ReadOnly && c.Column != "ROW_VERSION");

    public string Procedure(string verb) => $"{Table.Package}.{verb}_{Table.Name}";

    public static EntityMap For<T>() => For(typeof(T));

    public static EntityMap For(Type type) => Cache.GetOrAdd(type, t =>
    {
        var table = t.GetCustomAttribute<CrmTableAttribute>()
                    ?? throw new InvalidOperationException($"{t.Name} has no [CrmTable] attribute.");
        var cols = t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite)
            .Select(p => new ColumnMap(p,
                p.GetCustomAttribute<ColumnAttribute>()?.Name ?? ToSnake(p.Name),
                p.GetCustomAttribute<CrmKeyAttribute>() is not null,
                p.GetCustomAttribute<ReadOnlyColumnAttribute>() is not null,
                p.GetCustomAttribute<ClobAttribute>() is not null))
            .ToList();
        return new EntityMap
        {
            Table = table,
            Key = cols.Single(c => c.IsKey),
            Columns = cols
        };
    });

    public static string ToSnake(string pascal)
    {
        var sb = new StringBuilder(pascal.Length + 8);
        for (var i = 0; i < pascal.Length; i++)
        {
            var ch = pascal[i];
            if (char.IsUpper(ch) && i > 0) sb.Append('_');
            sb.Append(char.ToUpperInvariant(ch));
        }
        return sb.ToString();
    }
}
