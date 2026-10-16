namespace OnlineShop.Storefront.Components.UI;

public static class SfDataQuery
{
    public static IReadOnlyList<T> Apply<T>(IEnumerable<T> items, IReadOnlyList<SfColumn<T>> columns, string? search, SfColumn<T>? sort = null, bool descending = false)
    {
        var rows = items;
        if (!string.IsNullOrWhiteSpace(search))
            rows = rows.Where(row => columns.Any(c => Convert.ToString(c.Value(row), System.Globalization.CultureInfo.CurrentCulture)?.Contains(search, StringComparison.CurrentCultureIgnoreCase) == true));
        if (sort is not null) rows = descending ? rows.OrderByDescending(sort.Value, ValueComparer.Instance) : rows.OrderBy(sort.Value, ValueComparer.Instance);
        return rows.ToArray();
    }
    private sealed class ValueComparer : IComparer<object?>
    {
        public static readonly ValueComparer Instance = new();
        public int Compare(object? x, object? y) {
            if (ReferenceEquals(x, y)) return 0;
            if (x is null) return -1;
            if (y is null) return 1;
            if (x.GetType() == y.GetType() && x is IComparable comparable) return comparable.CompareTo(y);
            return StringComparer.CurrentCultureIgnoreCase.Compare(x.ToString(), y.ToString());
        }
    }
}
public class SfTable<TItem> : SfDataGrid<TItem> { }
