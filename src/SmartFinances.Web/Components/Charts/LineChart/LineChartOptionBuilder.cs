using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Linq.Expressions;

namespace SmartFinances.Web.Components.Charts.LineChart;

internal static class LineChartOptionBuilder
{
    private static readonly ConcurrentDictionary<(Type RowType, string PropertyName), Func<object, object?>> AccessorCache = new();

    public static LineChartOption Build(
        object data,
        string xAxisDataKey,
        IReadOnlyList<LineSeriesDefinition> seriesDefinitions,
        LineTooltip? tooltip = null,
        LineGrid? grid = null)
    {
        var rows = GetRows(data);

        var seriesOptions = seriesDefinitions
            .Select(s => new LineChartSeriesOption
            {
                Type = "line",
                Name = s.Name,
                Smooth = s.Smooth,
                Data = ExtractNumberColumn(rows, s.DataKey),
                ShowSymbol = false,
                Z = s.Highlighted ? 3 : 1,
                LineStyle = new LineChartLineStyleOption
                {
                    Width = s.Highlighted ? 3 : 2,
                    Color = s.Color,
                    Opacity = 1,
                },
                AreaStyle = new LineChartAreaStyleOption
                {
                    Opacity = s.Highlighted ? 0.35 : 0.15,
                    Color = s.Color,
                },
                ItemStyle = new LineChartItemStyleOption
                {
                    Color = s.Color,
                },
                Emphasis = new LineChartStateOption
                {
                    Focus = "none",
                    LineStyle = new LineChartLineStyleOption
                    {
                        Width = s.Highlighted ? 3 : 2,
                        Color = s.Color,
                        Opacity = 1,
                    },
                    AreaStyle = new LineChartAreaStyleOption
                    {
                        Opacity = s.Highlighted ? 0.35 : 0.15,
                        Color = s.Color,
                    },
                },
                Blur = new LineChartStateOption
                {
                    LineStyle = new LineChartLineStyleOption
                    {
                        Width = s.Highlighted ? 3 : 2,
                        Color = s.Color,
                        Opacity = 1,
                    },
                    AreaStyle = new LineChartAreaStyleOption
                    {
                        Opacity = s.Highlighted ? 0.35 : 0.15,
                        Color = s.Color,
                    },
                },
            })
            .ToList();

        var gridOption = grid is not null
            ? new LineChartGridOption
            {
                Top = grid.Top,
                Right = grid.Right,
                Bottom = grid.Bottom,
                Left = grid.Left,
                ContainLabel = grid.ContainLabel,
            }
            : null;

        return new LineChartOption
        {
            Animation = false,
            Grid = gridOption,
            Tooltip = tooltip is not null
                ? new LineChartTooltipOption
                {
                    Trigger = "axis",
                    Confine = true,
                    AppendToBody = true,
                    Show = tooltip.Show,
                    ShowContent = tooltip.ShowContent,
                    AxisPointer = new LineChartAxisPointerOption
                    {
                        Type = "line",
                        Show = true,
                        LineStyle = new LineChartLineStyleOption
                        {
                            Width = 1,
                            Color = "var(--muted-foreground)",
                            Opacity = 0.6,
                        },
                    },
                }
                : null,
            XAxis = new LineChartAxisOption
            {
                Type = "category",
                Data = ExtractObjectColumn(rows, xAxisDataKey),
            },
            YAxis = new LineChartAxisOption
            {
                Type = "value",
                SplitLine = new LineChartSplitLineOption
                {
                    Show = true,
                    LineStyle = new LineChartLineStyleOption
                    {
                        Width = 1,
                        Color = "var(--muted-foreground)",
                        Opacity = 0.28,
                    },
                },
            },
            Series = seriesOptions,
        };
    }

    private static List<object> GetRows(object data)
    {
        if (data is string)
            throw new InvalidOperationException("LineChart Data must be an enumerable row collection, not a string.");

        if (data is not IEnumerable enumerable)
            throw new InvalidOperationException("LineChart Data must implement IEnumerable.");

        var rows = new List<object>();
        foreach (var item in enumerable)
        {
            if (item is not null)
                rows.Add(item);
        }

        return rows;
    }

    internal static List<object?> ExtractObjectColumn(IReadOnlyList<object> rows, string propertyName)
    {
        var values = new List<object?>(rows.Count);

        foreach (var row in rows)
        {
            var accessor = GetAccessor(row.GetType(), propertyName);
            values.Add(accessor(row));
        }

        return values;
    }

    internal static List<double?> ExtractNumberColumn(IReadOnlyList<object> rows, string propertyName)
    {
        var values = new List<double?>(rows.Count);

        foreach (var row in rows)
        {
            var accessor = GetAccessor(row.GetType(), propertyName);
            values.Add(ConvertToNullableDouble(accessor(row), propertyName));
        }

        return values;
    }

    private static Func<object, object?> GetAccessor(Type rowType, string propertyName)
    {
        return AccessorCache.GetOrAdd((rowType, propertyName), static key =>
        {
            var property = key.PropertyName is not null
                ? key.RowType.GetProperty(key.PropertyName)
                : null;

            if (property is null)
                throw new InvalidOperationException($"LineChart could not find property '{key.PropertyName}' on row type '{key.RowType.Name}'.");

            var instance = Expression.Parameter(typeof(object), "instance");
            var typedInstance = Expression.Convert(instance, key.RowType);
            var propertyAccess = Expression.Property(typedInstance, property);
            var boxed = Expression.Convert(propertyAccess, typeof(object));

            return Expression.Lambda<Func<object, object?>>(boxed, instance).Compile();
        });
    }

    private static double? ConvertToNullableDouble(object? value, string propertyName)
    {
        if (value is null)
            return null;

        try
        {
            return value switch
            {
                double d => d,
                float f => f,
                decimal m => (double)m,
                long l => l,
                int i => i,
                short s => s,
                byte b => b,
                ulong ul => ul,
                uint ui => ui,
                ushort us => us,
                sbyte sb => sb,
                string text when double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out var parsed) => parsed,
                IConvertible convertible => convertible.ToDouble(CultureInfo.InvariantCulture),
                _ => throw new InvalidOperationException(),
            };
        }
        catch (Exception)
        {
            throw new InvalidOperationException($"LineChart property '{propertyName}' contains non-numeric value '{value}' ({value.GetType().Name}).");
        }
    }
}

internal sealed record LineSeriesDefinition(
    string DataKey,
    string Name,
    string Color,
    bool Smooth,
    bool Highlighted);

internal sealed class LineChartOption
{
    public bool Animation { get; init; }
    public LineChartGridOption? Grid { get; init; }
    public LineChartTooltipOption? Tooltip { get; init; }
    public required LineChartAxisOption XAxis { get; init; }
    public required LineChartAxisOption YAxis { get; init; }
    public required List<LineChartSeriesOption> Series { get; init; }
}

internal sealed class LineChartGridOption
{
    public int? Top { get; init; }
    public int? Right { get; init; }
    public int? Bottom { get; init; }
    public int? Left { get; init; }
    public bool ContainLabel { get; init; }
}

internal sealed class LineChartTooltipOption
{
    public required string Trigger { get; init; }
    public bool Confine { get; init; }
    public bool AppendToBody { get; init; }
    public bool Show { get; init; } = true;
    public bool ShowContent { get; init; } = true;
    public required LineChartAxisPointerOption AxisPointer { get; init; }
}

internal sealed class LineChartAxisPointerOption
{
    public required string Type { get; init; }
    public bool Show { get; init; }
    public LineChartLineStyleOption? LineStyle { get; init; }
}

internal sealed class LineChartAxisOption
{
    public required string Type { get; init; }
    public List<object?>? Data { get; init; }
    public LineChartSplitLineOption? SplitLine { get; init; }
}

internal sealed class LineChartSplitLineOption
{
    public bool Show { get; init; }
    public required LineChartLineStyleOption LineStyle { get; init; }
}

internal sealed class LineChartSeriesOption
{
    public required string Type { get; init; }
    public required string Name { get; init; }
    public bool Smooth { get; init; }
    public required List<double?> Data { get; init; }
    public bool ShowSymbol { get; init; }
    public int Z { get; init; }
    public required LineChartLineStyleOption LineStyle { get; init; }
    public required LineChartAreaStyleOption AreaStyle { get; init; }
    public required LineChartItemStyleOption ItemStyle { get; init; }
    public required LineChartStateOption Emphasis { get; init; }
    public required LineChartStateOption Blur { get; init; }
}

internal sealed class LineChartStateOption
{
    public string? Focus { get; init; }
    public required LineChartLineStyleOption LineStyle { get; init; }
    public required LineChartAreaStyleOption AreaStyle { get; init; }
}

internal sealed class LineChartLineStyleOption
{
    public int Width { get; init; }
    public required string Color { get; init; }
    public double Opacity { get; init; } = 1;
}

internal sealed class LineChartAreaStyleOption
{
    public double Opacity { get; init; }
    public required string Color { get; init; }
}

internal sealed class LineChartItemStyleOption
{
    public required string Color { get; init; }
}
