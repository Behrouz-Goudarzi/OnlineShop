using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using static OnlineShop.Storefront.Components.UI.SfChartGeometry;

namespace OnlineShop.Storefront.Components.UI;

/// <summary>Dependency-free SVG chart with a visible data table alternative. All coordinates use invariant culture.</summary>
public class SfChart : ComponentBase
{
    [Parameter] public string Title { get; set; } = "Chart";
    [Parameter] public string Description { get; set; } = "";
    [Parameter] public string DataLabel { get; set; } = "View data";
    [Parameter] public string EmptyText { get; set; } = "No data";
    [Parameter] public string SeriesLabel { get; set; } = "Series";
    [Parameter] public string CategoryLabel { get; set; } = "Category";
    [Parameter] public string ValueLabel { get; set; } = "Value";
    [Parameter] public SfChartKind Kind { get; set; }
    [Parameter] public IReadOnlyList<SfChartSeries> Series { get; set; } = [];
    [Parameter] public IReadOnlyList<SfSankeyLink> Links { get; set; } = [];
    [Parameter] public string? Class { get; set; }
    private readonly string id = $"sf-chart-{Guid.NewGuid():N}";
    [Parameter] public IReadOnlyList<string>? Palette { get; set; }
    private IReadOnlyList<string> Colors => Palette is { Count: > 0 } ? Palette : DefaultPalette;
    private static readonly string[] DefaultPalette = ["#579881", "#8a80bf", "#d4a16d", "#629db5", "#bd778e", "#91aa64"];
    private IReadOnlyList<SfChartSeries> clean = [];
    private string Color(SfChartSeries series, int i) => series.Color ?? Colors[i % Colors.Count];
    protected override void BuildRenderTree(RenderTreeBuilder b)
    {
        clean = Series.Select(s => s with { Points = s.Points.Where(p => double.IsFinite(p.Value) && (!p.X.HasValue || double.IsFinite(p.X.Value)) && (!p.Y.HasValue || double.IsFinite(p.Y.Value))).ToArray() }).ToArray();
        b.OpenElement(0, "figure"); b.AddAttribute(1, "class", $"sf-surface sf-chart {Class}");
        b.OpenElement(2, "figcaption"); b.AddContent(3, Title); b.CloseElement();
        b.OpenElement(4, "svg"); b.AddAttribute(5, "viewBox", "0 0 600 320"); b.AddAttribute(6, "role", "img"); b.AddAttribute(7, "aria-labelledby", id);
        b.OpenElement(8, "title"); b.AddAttribute(9, "id", id); b.AddContent(10, Title); b.CloseElement();
        b.OpenElement(11, "desc"); b.AddContent(12, Description); b.CloseElement();
        if (Kind == SfChartKind.Sankey) Sankey(b);
        else if (!clean.Any(s => s.Points.Count > 0)) Text(b, 300, 150, EmptyText, "middle");
        else switch (Kind) {
            case SfChartKind.Pie: case SfChartKind.Donut: case SfChartKind.Rose: Radial(b); break;
            case SfChartKind.Radar: Radar(b); break;
            case SfChartKind.HeatMap: HeatMap(b); break;
            default: Cartesian(b); break;
        }
        b.CloseElement();
        b.OpenElement(13, "ul"); b.AddAttribute(14, "class", "sf-chart-legend");
        foreach (var entry in Legend()) { b.OpenElement(15, "li"); b.OpenElement(16, "span"); b.AddAttribute(17, "style", $"background:{entry.Color}"); b.CloseElement(); b.AddContent(18, entry.Label); b.CloseElement(); }
        b.CloseElement();
        b.OpenElement(19, "details"); b.OpenElement(20, "summary"); b.AddContent(21, DataLabel); b.CloseElement();
        b.OpenElement(22, "div"); b.AddAttribute(23, "class", "sf-table-scroll");
        b.OpenElement(24, "table"); b.AddAttribute(25, "class", "sf-table");
        b.OpenElement(26, "caption"); b.AddContent(27, Title); b.CloseElement();
        b.OpenElement(28, "thead"); b.OpenElement(29, "tr");
        if (Kind == SfChartKind.Sankey) { Header(b, "Source"); Header(b, "Target"); Header(b, ValueLabel); }
        else { Header(b, SeriesLabel); Header(b, CategoryLabel); Header(b, "X"); Header(b, ValueLabel); }
        b.CloseElement(); b.CloseElement();
        b.OpenRegion(30);
        b.OpenElement(28, "tbody");
        if (Kind != SfChartKind.Sankey) foreach (var series in clean) for (var i = 0; i < series.Points.Count; i++) {
            var p = series.Points[i];
            b.OpenElement(29, "tr"); Cell(b, series.Name); Cell(b, p.Label); Cell(b, Number(X(p, i))); Cell(b, Number(p.Y ?? p.Value)); b.CloseElement();
        }
        if (Kind == SfChartKind.Sankey) foreach (var link in Links) { b.OpenElement(30, "tr"); Cell(b, link.Source); Cell(b, link.Target); Cell(b, Number(link.Value)); b.CloseElement(); }
        b.CloseElement(); b.CloseRegion(); b.CloseElement(); b.CloseElement(); b.CloseElement(); b.CloseElement();
    }
    private IEnumerable<(string Label, string Color)> Legend() {
        var radial = Kind is SfChartKind.Pie or SfChartKind.Donut or SfChartKind.Rose;
        for (var si = 0; si < clean.Count; si++) {
            var s = clean[si];
            if (radial) { for (var i = 0; i < s.Points.Count; i++) if (s.Points[i].Value > 0) yield return (clean.Count > 1 ? $"{s.Name}: {s.Points[i].Label}" : s.Points[i].Label, Color(s, clean.Count > 1 ? si : i)); }
            else yield return (s.Name, Color(s, si));
        }
    }
    private static void Header(RenderTreeBuilder b, string value) { b.OpenElement(0, "th"); b.AddAttribute(1, "scope", "col"); b.AddContent(2, value); b.CloseElement(); }
    private static void Cell(RenderTreeBuilder b, string value) { b.OpenElement(0, "td"); b.AddContent(1, value); b.CloseElement(); }
    private static void Shape(RenderTreeBuilder b, string tag, string color, string label, params (string Key, string Value)[] attrs) {
        b.OpenElement(0, tag); b.AddAttribute(1, "fill", color);
        foreach (var (key, value) in attrs) b.AddAttribute(2, key, value);
        b.OpenElement(3, "title"); b.AddContent(4, label); b.CloseElement(); b.CloseElement();
    }
    private static void Text(RenderTreeBuilder b, double x, double y, string text, string anchor = "start") {
        b.OpenElement(0, "text"); b.AddAttribute(1, "x", Number(x)); b.AddAttribute(2, "y", Number(y)); b.AddAttribute(3, "text-anchor", anchor); b.AddContent(4, text); b.CloseElement();
    }
    private void Cartesian(RenderTreeBuilder b) {
        var count = Math.Max(1, clean.Max(s => s.Points.Count));
        var stacked = Kind == SfChartKind.StackedBar;
        var yValues = clean.SelectMany(s => s.Points.Select(p => p.Y ?? p.Value));
        if (stacked) yValues = Enumerable.Range(0, count).SelectMany(i => new[] { clean.Sum(s => i < s.Points.Count ? Math.Max(0, s.Points[i].Value) : 0), clean.Sum(s => i < s.Points.Count ? Math.Min(0, s.Points[i].Value) : 0) });
        var yRange = Range(yValues, true);
        var xRange = Range(clean.SelectMany(s => s.Points.Select((p, i) => X(p, i))));
        double Y(double v) => Scale(v, yRange, 270, -240);
        double PX(SfChartPoint p, int i) => Scale(X(p, i), xRange, 58, 510);
        var baseline = Y(0);
        Shape(b, "path", "none", "", ("d", $"M50,25V270H580"), ("stroke", "var(--secondary)"), ("opacity", ".4"));
        for (var tick = 0; tick <= 4; tick++) {
            var value = yRange.Min + (yRange.Max - yRange.Min) * tick / 4;
            Text(b, 44, Y(value) + 4, Number(value), "end");
        }
        var positive = new double[count]; var negative = new double[count];
        for (var si = 0; si < clean.Count; si++) {
            var s = clean[si]; var color = Color(s, si);
            var points = s.Points.Select((p, i) => (Point: p, Index: i));
            if (Kind == SfChartKind.TimeSeries) points = points.OrderBy(v => X(v.Point, v.Index));
            if (Kind is SfChartKind.Line or SfChartKind.TimeSeries) {
                var path = string.Join(" ", points.Select((v, i) => $"{(i == 0 ? "M" : "L")}{Number(PX(v.Point, v.Index))},{Number(Y(v.Point.Y ?? v.Point.Value))}"));
                Shape(b, "path", "none", s.Name, ("d", path), ("stroke", color), ("stroke-width", "3"), ("stroke-linejoin", "round"));
            }
            foreach (var (p, i) in points) {
                var label = $"{s.Name}: {p.Label} — {p.Y ?? p.Value}";
                if (Kind is SfChartKind.Bar or SfChartKind.StackedBar) {
                    var groupWidth = 510d / count; var width = groupWidth * .75 / (stacked ? 1 : Math.Max(1, clean.Count));
                    var x = 55 + i * groupWidth + (stacked ? 0 : si * width);
                    var from = stacked ? p.Value >= 0 ? positive[i] : negative[i] : 0;
                    var to = from + p.Value;
                    if (p.Value >= 0) positive[i] = to; else negative[i] = to;
                    Shape(b, "rect", color, label, ("x", Number(x)), ("y", Number(Math.Min(Y(from), Y(to)))), ("width", Number(Math.Max(1, width - 2))), ("height", Number(Math.Abs(Y(to) - Y(from)))), ("rx", "4"));
                } else Shape(b, "circle", color, label, ("cx", Number(PX(p, i))), ("cy", Number(Y(p.Y ?? p.Value))), ("r", "4"));
                if (si == 0 && i % Math.Max(1, (int)Math.Ceiling(count / 6d)) == 0) Text(b, Kind is SfChartKind.Bar or SfChartKind.StackedBar ? 55 + (i + .35) * 510 / count : PX(p, i), 296, p.Label, "middle");
            }
        }
        if (Kind == SfChartKind.Scatter) {
            Text(b, 58, 315, Number(xRange.Min)); Text(b, 568, 315, Number(xRange.Max), "end");
        }
    }
    private double X(SfChartPoint p, int index) {
        if (p.X is not null) return p.X.Value;
        if (Kind == SfChartKind.TimeSeries && DateTimeOffset.TryParse(p.Label, System.Globalization.CultureInfo.InvariantCulture, out var date)) return date.ToUnixTimeMilliseconds();
        return index;
    }
    private void Radial(RenderTreeBuilder b) {
        var points = clean.SelectMany((s, si) => s.Points.Select((p, i) => (p, color: Color(s, clean.Count > 1 ? si : i)))).Where(x => x.p.Value > 0).ToArray();
        var total = points.Sum(x => x.p.Value);
        if (total <= 0) { Text(b, 300, 150, EmptyText, "middle"); return; }
        var angle = -Math.PI / 2;
        foreach (var item in points) {
            var sweep = Kind == SfChartKind.Rose ? Math.Tau / points.Length : item.p.Value / total * Math.Tau;
            var radius = Kind == SfChartKind.Rose ? Math.Sqrt(item.p.Value / points.Max(p => p.p.Value)) * 120 : 120;
            Shape(b, "path", item.color, $"{item.p.Label}: {item.p.Value}", ("d", Sector(300, 150, radius, angle, sweep, Kind == SfChartKind.Donut ? 78 : 0)), ("opacity", ".85"));
            angle += sweep;
        }
    }
    private void Radar(RenderTreeBuilder b) {
        var count = clean.Max(s => s.Points.Count);
        if (count < 3) { Text(b, 300, 150, "Radar requires at least three axes", "middle"); return; }
        var max = Math.Max(1, clean.SelectMany(s => s.Points).Max(p => Math.Max(0, p.Value)));
        for (var i = 0; i < count; i++) {
            var p = Polar(300, 150, 112, i * Math.Tau / count - Math.PI / 2);
            Shape(b, "path", "none", "", ("d", $"M300,150L{Number(p.X)},{Number(p.Y)}"), ("stroke", "var(--secondary)"), ("opacity", ".3"));
            var label = Polar(300, 150, 135, i * Math.Tau / count - Math.PI / 2);
            Text(b, label.X, label.Y, clean.SelectMany(s => s.Points.Skip(i).Take(1)).First().Label, "middle");
        }
        for (var si = 0; si < clean.Count; si++) {
            var s = clean[si];
            var coords = Enumerable.Range(0, count).Select(i => Polar(300, 150, 112 * (i < s.Points.Count ? Math.Max(0, s.Points[i].Value) : 0) / max, i * Math.Tau / count - Math.PI / 2));
            Shape(b, "polygon", Color(s, si), s.Name, ("points", string.Join(" ", coords.Select(p => $"{Number(p.X)},{Number(p.Y)}"))), ("fill-opacity", ".18"), ("stroke", Color(s, si)), ("stroke-width", "2"));
        }
    }
    private void HeatMap(RenderTreeBuilder b) {
        var count = Math.Max(1, clean.Max(s => s.Points.Count));
        var range = Range(clean.SelectMany(s => s.Points.Select(p => p.Value)));
        for (var si = 0; si < clean.Count; si++) {
            var s = clean[si]; var height = 230d / Math.Max(1, clean.Count);
            Text(b, 95, 40 + si * height + height / 2, s.Name, "end");
            for (var i = 0; i < s.Points.Count; i++) {
                var p = s.Points[i]; var width = 460d / count;
                Shape(b, "rect", Color(s, si), $"{s.Name}: {p.Label} — {p.Value}", ("x", Number(105 + i * width)), ("y", Number(30 + si * height)), ("width", Number(Math.Max(1, width - 3))), ("height", Number(Math.Max(1, height - 3))), ("opacity", Number(.15 + .85 * (p.Value - range.Min) / (range.Max - range.Min))), ("rx", "5"));
                if (si == 0 && i % Math.Max(1, count / 6) == 0) Text(b, 105 + (i + .5) * width, 290, p.Label, "middle");
            }
        }
    }
    private void Sankey(RenderTreeBuilder b) {
        var links = Links.Where(l => double.IsFinite(l.Value) && l.Value > 0).ToArray();
        if (links.Length == 0) { Text(b, 300, 150, EmptyText, "middle"); return; }
        var layers = SankeyLayers(links);
        if (layers is null) { Text(b, 300, 150, "Sankey requires acyclic links", "middle"); return; }
        var maxLayer = Math.Max(1, layers.Values.Max());
        var weights = layers.Keys.ToDictionary(n => n, n => Math.Max(links.Where(l => l.Source == n).Sum(l => l.Value), links.Where(l => l.Target == n).Sum(l => l.Value)));
        var groups = layers.GroupBy(p => p.Value).ToArray();
        var unit = groups.Min(g => (220 - (g.Count() - 1) * 12) / g.Sum(n => weights[n.Key]));
        // Dense graphs get a larger viewBox rather than negative node sizes.
        if (unit <= 0) { Text(b, 300, 150, "Too many nodes for this chart", "middle"); return; }
        var rects = new Dictionary<string, (double X, double Y, double Height)>();
        foreach (var group in groups) {
            var y = 40d;
            foreach (var node in group) { rects[node.Key] = (35 + 510d * node.Value / maxLayer, y, weights[node.Key] * unit); y += weights[node.Key] * unit + 12; }
        }
        var sourceOffset = layers.Keys.ToDictionary(n => n, _ => 0d); var targetOffset = layers.Keys.ToDictionary(n => n, _ => 0d);
        foreach (var l in links) {
            var a = rects[l.Source]; var z = rects[l.Target]; var h = l.Value * unit;
            var ay = a.Y + sourceOffset[l.Source] + h / 2; var zy = z.Y + targetOffset[l.Target] + h / 2;
            var mid = (a.X + 14 + z.X) / 2;
            Shape(b, "path", "none", $"{l.Source} → {l.Target}: {l.Value}", ("d", $"M{Number(a.X + 14)},{Number(ay)}C{Number(mid)},{Number(ay)} {Number(mid)},{Number(zy)} {Number(z.X)},{Number(zy)}"), ("stroke", Colors[layers[l.Source] % Colors.Count]), ("stroke-width", Number(h)), ("stroke-opacity", ".35"));
            sourceOffset[l.Source] += h; targetOffset[l.Target] += h;
        }
        foreach (var (node, r) in rects) { Shape(b, "rect", Colors[layers[node] % Colors.Count], node, ("x", Number(r.X)), ("y", Number(r.Y)), ("width", "14"), ("height", Number(r.Height)), ("rx", "4")); Text(b, r.X, r.Y - 7, node); }
    }
}
public class SfBarChart : SfChart { public SfBarChart() { Kind = SfChartKind.Bar; } }
public class SfDonutChart : SfChart { public SfDonutChart() { Kind = SfChartKind.Donut; } }
public class SfHeatMapChart : SfChart { public SfHeatMapChart() { Kind = SfChartKind.HeatMap; } }
public class SfLineChart : SfChart { public SfLineChart() { Kind = SfChartKind.Line; } }
public class SfPieChart : SfChart { public SfPieChart() { Kind = SfChartKind.Pie; } }
public class SfRadarChart : SfChart { public SfRadarChart() { Kind = SfChartKind.Radar; } }
public class SfRoseChart : SfChart { public SfRoseChart() { Kind = SfChartKind.Rose; } }
public class SfSankeyChart : SfChart { public SfSankeyChart() { Kind = SfChartKind.Sankey; } }
public class SfScatterPlotChart : SfChart { public SfScatterPlotChart() { Kind = SfChartKind.Scatter; } }
public class SfStackedBarChart : SfChart { public SfStackedBarChart() { Kind = SfChartKind.StackedBar; } }
public class SfTimeSeriesChart : SfChart { public SfTimeSeriesChart() { Kind = SfChartKind.TimeSeries; } }
public class SfUniversalChart : SfChart { }

