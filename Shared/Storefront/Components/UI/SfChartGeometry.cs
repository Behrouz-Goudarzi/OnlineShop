using System.Globalization;
namespace OnlineShop.Storefront.Components.UI;

public static class SfChartGeometry
{
    public static string Number(double value) => (double.IsFinite(value) ? value : 0).ToString("0.###", CultureInfo.InvariantCulture);
    public static (double Min, double Max) Range(IEnumerable<double> values, bool includeZero = false) {
        var numbers = values.Where(double.IsFinite).ToArray();
        if (numbers.Length == 0) return (0, 1);
        var min = numbers.Min(); var max = numbers.Max();
        if (includeZero) { min = Math.Min(0, min); max = Math.Max(0, max); }
        if (min == max) { var pad = Math.Max(1, Math.Abs(min) * .1); min -= pad; max += pad; }
        return (min, max);
    }
    public static double Scale(double value, (double Min, double Max) range, double start, double size) =>
        start + (value - range.Min) / (range.Max - range.Min) * size;
    public static (double X, double Y) Polar(double cx, double cy, double radius, double angle) =>
        (cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle));
    public static string Sector(double cx, double cy, double radius, double start, double sweep, double inner = 0) {
        if (!double.IsFinite(radius) || !double.IsFinite(sweep) || radius <= 0 || sweep <= 0) return "";
        sweep = Math.Min(sweep, Math.Tau - .00001);
        var a = Polar(cx, cy, radius, start); var z = Polar(cx, cy, radius, start + sweep);
        var large = sweep > Math.PI ? 1 : 0;
        if (inner <= 0) return $"M{Number(cx)},{Number(cy)} L{Number(a.X)},{Number(a.Y)} A{Number(radius)},{Number(radius)} 0 {large} 1 {Number(z.X)},{Number(z.Y)} Z";
        var iz = Polar(cx, cy, inner, start + sweep); var ia = Polar(cx, cy, inner, start);
        return $"M{Number(a.X)},{Number(a.Y)} A{Number(radius)},{Number(radius)} 0 {large} 1 {Number(z.X)},{Number(z.Y)} L{Number(iz.X)},{Number(iz.Y)} A{Number(inner)},{Number(inner)} 0 {large} 0 {Number(ia.X)},{Number(ia.Y)} Z";
    }
    public static IReadOnlyDictionary<string, int>? SankeyLayers(IReadOnlyList<SfSankeyLink> links) {
        var nodes = links.SelectMany(l => new[] { l.Source, l.Target }).Distinct().ToArray();
        var remaining = nodes.ToHashSet(); var layers = new Dictionary<string, int>();
        while (remaining.Count > 0) {
            var ready = remaining.Where(n => links.Where(l => l.Target == n).All(l => layers.ContainsKey(l.Source))).ToArray();
            if (ready.Length == 0) return null;
            foreach (var n in ready) {
                layers[n] = links.Where(l => l.Target == n).Select(l => layers[l.Source] + 1).DefaultIfEmpty(0).Max();
                remaining.Remove(n);
            }
        }
        return layers;
    }
}
