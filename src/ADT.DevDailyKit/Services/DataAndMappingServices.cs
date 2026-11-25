using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Reflection;

namespace DDKit;

/// <summary>Default implementation of <see cref="IDataTableService"/>.</summary>
public sealed class DataTableService : IDataTableService
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> WritablePropsCache = new();
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> ReadablePropsCache = new();

    /// <inheritdoc />
    public List<T> ToList<T>(DataTable table) where T : new()
    {
        ArgumentNullException.ThrowIfNull(table);

        var result = new List<T>(table.Rows.Count);
        var props = WritablePropsCache.GetOrAdd(
            typeof(T),
            static t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0)
                .ToArray());

        var columnMap = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var prop in props)
        {
            if (table.Columns.Contains(prop.Name))
                columnMap[prop.Name] = prop;
        }

        foreach (DataRow row in table.Rows)
        {
            var item = new T();
            foreach (var kvp in columnMap)
            {
                object raw = row[kvp.Key];
                if (raw is null || raw == DBNull.Value)
                    continue;

                object? converted = ConvertValue(raw, kvp.Value.PropertyType);
                kvp.Value.SetValue(item, converted);
            }
            result.Add(item);
        }

        return result;
    }

    /// <inheritdoc />
    public DataTable ToDataTable<T>(IEnumerable<T> items, string tableName = "Data")
    {
        ArgumentNullException.ThrowIfNull(items);

        var table = new DataTable(string.IsNullOrWhiteSpace(tableName) ? "Data" : tableName);
        var props = ReadablePropsCache.GetOrAdd(
            typeof(T),
            static t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .ToArray());

        foreach (var prop in props)
        {
            Type colType = Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType;
            table.Columns.Add(prop.Name, colType);
        }

        foreach (var item in items)
        {
            var row = table.NewRow();
            foreach (var prop in props)
            {
                object? val = item is null ? null : prop.GetValue(item);
                row[prop.Name] = val ?? DBNull.Value;
            }
            table.Rows.Add(row);
        }

        return table;
    }

    internal static object? ConvertValue(object value, Type targetType)
    {
        Type nonNullable = Nullable.GetUnderlyingType(targetType) ?? targetType;

        if (nonNullable.IsInstanceOfType(value))
            return value;

        if (nonNullable.IsEnum)
        {
            if (value is string s)
                return Enum.Parse(nonNullable, s, ignoreCase: true);
            return Enum.ToObject(nonNullable, value);
        }

        if (nonNullable == typeof(Guid) && value is string guidStr)
            return Guid.Parse(guidStr);

        return Convert.ChangeType(value, nonNullable, CultureInfo.InvariantCulture);
    }
}

/// <summary>Default implementation of <see cref="IMappingService"/>.</summary>
public sealed class MappingService : IMappingService
{
    private readonly record struct MapPairKey(Type Source, Type Destination);
    private static readonly ConcurrentDictionary<MapPairKey, (PropertyInfo SourceProp, PropertyInfo DestProp)[]> MapCache = new();

    /// <inheritdoc />
    public TDestination Map<TSource, TDestination>(TSource source) where TDestination : new()
    {
        var dest = new TDestination();
        return Map(source, dest);
    }

    /// <inheritdoc />
    public TDestination Map<TSource, TDestination>(TSource source, TDestination destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (source is null)
            return destination;

        var key = new MapPairKey(typeof(TSource), typeof(TDestination));
        var pairs = MapCache.GetOrAdd(key, static k =>
        {
            var srcProps = k.Source.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.GetIndexParameters().Length == 0)
                .ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

            return k.Destination.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && p.GetIndexParameters().Length == 0 && srcProps.ContainsKey(p.Name))
                .Select(p => (srcProps[p.Name], p))
                .ToArray();
        });

        foreach (var (srcProp, destProp) in pairs)
        {
            object? val = srcProp.GetValue(source);
            if (val is null)
            {
                if (!destProp.PropertyType.IsValueType || Nullable.GetUnderlyingType(destProp.PropertyType) is not null)
                    destProp.SetValue(destination, null);
                continue;
            }

            object? converted = DataTableService.ConvertValue(val, destProp.PropertyType);
            destProp.SetValue(destination, converted);
        }

        return destination;
    }

    /// <inheritdoc />
    public List<TDestination> MapList<TSource, TDestination>(IEnumerable<TSource> source) where TDestination : new()
    {
        ArgumentNullException.ThrowIfNull(source);

        var list = source is ICollection<TSource> col ? new List<TDestination>(col.Count) : new List<TDestination>();
        foreach (var item in source)
        {
            list.Add(Map<TSource, TDestination>(item));
        }
        return list;
    }
}