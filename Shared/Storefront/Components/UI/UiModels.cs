using Microsoft.AspNetCore.Components;

namespace OnlineShop.Storefront.Components.UI;

public record SfOption(string Value, string Label, bool Disabled = false);
public record SfIconItem(string Key, string Label, string Group);
public record SfNavItem(string Label, string? Href = null, string? Icon = null, IReadOnlyList<SfNavItem>? Children = null);
public record SfTabItem(string Label, RenderFragment Content, bool Disabled = false);
public record SfStepItem(string Label, RenderFragment Content, bool Optional = false);
public record SfTreeNode(string Id, string Label, IReadOnlyList<SfTreeNode>? Children = null);
public record SfTimelineItem(string Title, string? Description = null, string? Time = null);
public record SfSlide(string Image, string Alt, string? Caption = null);
public record SfColumn<T>(string Title, Func<T, object?> Value, bool Sortable = true, RenderFragment<T>? Template = null);
public record SfChartPoint(string Label, double Value, double? X = null, double? Y = null);
public record SfChartSeries(string Name, IReadOnlyList<SfChartPoint> Points, string? Color = null);
public record SfSankeyLink(string Source, string Target, double Value);
public enum SfChartKind { Bar, Donut, HeatMap, Line, Pie, Radar, Rose, Sankey, Scatter, StackedBar, TimeSeries }
public enum SfBreakpoint { Xs, Sm, Md, Lg, Xl }
public record SfViewport(int Width, SfBreakpoint Breakpoint);
