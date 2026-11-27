namespace OnlineShop.Storefront.Components.UI;

/// <summary>Names and SVG paths for the built-in, dependency-free storefront icon set.</summary>
public static class SfIconCatalog
{
    private static readonly IReadOnlyDictionary<string, string> Paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["activity"] = "M3 12h4l2-7 4 14 2-7h6",
        ["analytics"] = "M4 19V5M4 19h16M8 16v-4M12 16V8M16 16v-6M20 16v-9",
        ["arrow-down"] = "M12 4v16m-7-7 7 7 7-7",
        ["arrow-left"] = "M20 12H4m7-7-7 7 7 7",
        ["arrow-right"] = "M4 12h16m-7-7 7 7-7 7",
        ["arrow-up"] = "M12 20V4m7 7-7-7-7 7",
        ["back"] = "M19 12H5m7-7-7 7 7 7",
        ["bag"] = "M5 8h14l-1 12H6L5 8Zm3 0a4 4 0 0 1 8 0",
        ["barcode"] = "M4 5v14M7 5v14M10 5v14M14 5v14M17 5v14M20 5v14",
        ["basket"] = "m4 9 2 10h12l2-10M3 9h18M8 9l4-6 4 6",
        ["bell"] = "M6 17h12l-1.5-2v-4a4.5 4.5 0 0 0-9 0v4L6 17m4 3h4",
        ["bold"] = "M7 5h5.5a3.5 3.5 0 0 1 0 7H7V5Zm0 7h6.5a3.5 3.5 0 0 1 0 7H7v-7Z",
        ["box"] = "m3 7 9-4 9 4-9 4-9-4Zm0 0v10l9 4 9-4V7m-9 4v10",
        ["calendar"] = "M5 4v3m14-3v3M4 9h16M5 5h14a1 1 0 0 1 1 1v13H4V6a1 1 0 0 1 1-1Z",
        ["card"] = "M3 6h18v12H3zM3 10h18",
        ["cart"] = "M3 4h2l2 12h11l2-8H6m3 12h.01m8 0h.01",
        ["chart"] = "M4 19V5m0 14h16M8 16v-5m4 5V7m4 9v-8",
        ["check"] = "M5 12l4 4L19 6",
        ["chevron"] = "M9 5l7 7-7 7",
        ["chevron-down"] = "m6 9 6 6 6-6",
        ["chevron-up"] = "m6 15 6-6 6 6",
        ["clipboard"] = "M8 4h8v3H8zM6 6H4v15h16V6h-2M8 12h8m-8 4h5",
        ["clock"] = "M12 21a9 9 0 1 0 0-18 9 9 0 0 0 0 18Zm0-14v5l3 2",
        ["close"] = "M6 6l12 12M18 6 6 18",
        ["code"] = "m8 8-4 4 4 4m8-8 4 4-4 4",
        ["copy"] = "M8 8h11v12H8zM5 16H4V4h12v1",
        ["dashboard"] = "M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z",
        ["download"] = "M12 3v12m-5-5 5 5 5-5M4 20h16",
        ["edit"] = "m4 16-1 5 5-1L20 8l-4-4L4 16Zm10-10 4 4",
        ["email"] = "M3 6h18v13H3zM3 7l9 7 9-7",
        ["error"] = "M12 3 2 21h20L12 3Zm0 6v5m0 3h.01",
        ["eye"] = "M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Zm10 3a3 3 0 1 0 0-6 3 3 0 0 0 0 6Z",
        ["filter"] = "M4 5h16l-6 7v6l-4 2v-8L4 5Z",
        ["gift"] = "M4 10h16v10H4zM3 7h18v3H3zm9 0v13M12 7H8a2 2 0 1 1 2-2c2 0 2 2 2 2Zm0 0h4a2 2 0 1 0-2-2c-2 0-2 2-2 2Z",
        ["grid"] = "M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h6v6h-6z",
        ["heading"] = "M6 4v16M18 4v16M6 12h12",
        ["heart"] = "M20 8.5C20 14 12 19 12 19S4 14 4 8.5A4.5 4.5 0 0 1 12 6a4.5 4.5 0 0 1 8 2.5Z",
        ["help"] = "M9.5 9a2.5 2.5 0 1 1 4.1 1.9c-1.1.8-1.6 1.3-1.6 2.6M12 17h.01M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0Z",
        ["home"] = "M3 11l9-8 9 8M5 10v11h14V10M9 21v-8h6v8",
        ["image"] = "M4 5h16v14H4zM8 10a1.5 1.5 0 1 0 0-.01M4 16l4-4 3 3 2-2 7 5",
        ["info"] = "M12 17v-5m0-4h.01M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0Z",
        ["inventory"] = "M4 5h16v15H4zM8 5V3h8v2M8 10h8m-8 4h5",
        ["italic"] = "M15 4h-5m4 0-4 16m0 0H5m9-16h1",
        ["layers"] = "m12 3 9 5-9 5-9-5 9-5Zm-9 9 9 5 9-5m-18 4 9 5 9-5",
        ["pause"] = "M7 4v16M17 4v16",
        ["play"] = "M7 4l12 8-12 8V4Z",
        ["link"] = "m10 13 4-4m-7 8H5a4 4 0 0 1 0-8h3m8-1h2a4 4 0 0 1 0 8h-3",
        ["lentil"] = "M12 8a5 4 0 1 0 0 8a5 4 0 1 0 0-8ZM9 12h6",
        ["chickpea"] = "M12 4a8 8 0 1 0 0 16a8 8 0 1 0 0-16ZM9 9l3 3-3 3",
        ["mung-bean"] = "M8 6c3 0 5 2.5 5 6s-2 6-5 6-5-2.5-5-6 2-6 5-6ZM8 10v4",
        ["kidney-bean"] = "M9 5c4 0 7 3 7 7s-3 7-7 7c-2 0-3-1.2-3-3 0-2 2-2.4 2-4s-2-2-2-4c0-1.8 1-3 3-3Z",
        ["split-pea"] = "M5 13a7 7 0 0 1 14 0ZM9 10h.01M12 8h.01M15 10h.01",
        ["soybean"] = "M8 8a2 2 0 1 0 0 4 2 2 0 0 0 0-4ZM14 8a2 2 0 1 0 0 4 2 2 0 0 0 0-4ZM11 13a2 2 0 1 0 0 4 2 2 0 0 0 0-4Z",
        ["peanut"] = "M9 6a3 3 0 1 0 0 6 3 3 0 0 0 0-6ZM15 11a3 3 0 1 0 0 6 3 3 0 0 0 0-6ZM11 11l2 1",
        ["bean-pod"] = "M4 14c0-5 5-9 10-9 3 0 4 2 4 4 0 5-5 9-10 9-3 0-4-2-4-4ZM9 13h.01M12 11h.01M15 9h.01",
        ["list"] = "M9 6h11M9 12h11M9 18h11M4 6h.01M4 12h.01M4 18h.01",
        ["location"] = "M20 10c0 5-8 11-8 11S4 15 4 10a8 8 0 1 1 16 0Zm-5 0a3 3 0 1 1-6 0 3 3 0 0 1 6 0Z",
        ["lock"] = "M6 10h12v10H6zM8 10V7a4 4 0 0 1 8 0v3",
        ["logout"] = "M10 4H5v16h5m5-4 4-4-4-4m4 4H9",
        ["login"] = "M14 4h5v16h-5m-5-4-4-4 4-4m-4 4h10",
        ["menu"] = "M4 6h16M4 12h16M4 18h16",
        ["megaphone"] = "M3 11v2l12 4V7L3 11Zm12-4v10m0-8h3a3 3 0 0 1 0 6h-3M6 14l1 5h3l-1-4",
        ["minus"] = "M5 12h14",
        ["moon"] = "M20 15.5A8.5 8.5 0 0 1 8.5 4 8.5 8.5 0 1 0 20 15.5Z",
        ["package"] = "m3 7 9-4 9 4-9 4-9-4Zm0 0v10l9 4 9-4V7m-9 4v10",
        ["percent"] = "M19 5 5 19M7 7h.01M17 17h.01",
        ["phone"] = "M6 3h3l2 5-2 1a12 12 0 0 0 6 6l1-2 5 2v3c0 2-2 3-4 3C10 20 4 14 4 7c0-2 0-4 2-4Z",
        ["plus"] = "M12 4v16M4 12h16",
        ["print"] = "M6 9V4h12v5M6 17H4V9h16v8h-2M6 14h12v6H6z",
        ["qr"] = "M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h2v2h-2zm4 0h2v6h-6v-2h4z",
        ["quote"] = "M9 7H5v5h4c0 3-1.6 4.2-3.6 5M19 7h-4v5h4c0 3-1.6 4.2-3.6 5",
        ["receipt"] = "M6 3h12v18l-2-1-2 1-2-1-2 1-2-1-2 1V3Zm3 5h6m-6 4h6m-6 4h4",
        ["refresh"] = "M20 11a8 8 0 0 0-14-4L3 10m0 0V5m0 5h5M4 13a8 8 0 0 0 14 4l3-3m0 0v5m0-5h-5",
        ["save"] = "M5 3h12l2 2v16H5V3Zm3 0v6h8V3M8 15h8",
        ["search"] = "M21 21l-6-6M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0",
        ["settings"] = "M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8Zm0-5v2m0 14v2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4M3 12h2m14 0h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4",
        ["share"] = "M18 8a3 3 0 1 0 0-6 3 3 0 0 0 0 6ZM6 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6Zm12 7a3 3 0 1 0 0-6 3 3 0 0 0 0 6ZM8.7 10.5l6.6-3.2m-6.6 6.4 6.6 3.2",
        ["sparkles"] = "m12 3 1.2 4.8L18 9l-4.8 1.2L12 15l-1.2-4.8L6 9l4.8-1.2L12 3Zm7 12 .6 2.4L22 18l-2.4.6L19 21l-.6-2.4L16 18l2.4-.6L19 15Z",
        ["shop"] = "M4 10h16v10H4zM3 10l2-6h14l2 6M9 20v-6h6v6",
        ["sort"] = "M6 5h12M6 12h8M6 19h4",
        ["star"] = "m12 3 2.8 5.7 6.2.9-4.5 4.4 1.1 6.2-5.6-3-5.6 3 1.1-6.2L3 9.6l6.2-.9L12 3Z",
        ["tag"] = "M4 4h7l9 9-7 7-9-9V4Zm4 4h.01",
        ["tags"] = "m4 4h7l9 9-7 7-9-9V4Zm4 4h.01m-4 4h3",
        ["trash"] = "M5 7h14m-9 4v6m4-6v6M9 7V4h6v3m-9 0 1 14h10l1-14",
        ["truck"] = "M3 6h11v11H3zM14 10h4l3 3v4h-7M7 20a2 2 0 1 0 0-4 2 2 0 0 0 0 4Zm11 0a2 2 0 1 0 0-4 2 2 0 0 0 0 4Z",
        ["unlock"] = "M6 10h12v10H6zM8 10V7a4 4 0 0 1 7.5-2",
        ["upload"] = "M12 15V3m-5 5 5-5 5 5M4 20h16",
        ["user"] = "M20 21a8 8 0 0 0-16 0m12-13a4 4 0 1 1-8 0 4 4 0 0 1 8 0Z",
        ["users"] = "M16 20a6 6 0 0 0-12 0m9-10a3 3 0 1 1-6 0 3 3 0 0 1 6 0Zm2-1a3 3 0 0 1 3 3m-2 8a5 5 0 0 0-3-4",
        ["warehouse"] = "m3 10 9-7 9 7v10H3V10Zm4 10v-6h10v6M7 10h10",
        ["warning"] = "M12 3 2 21h20L12 3Zm0 6v5m0 3h.01",
        ["x"] = "M6 6l12 12M18 6 6 18",
        ["zoom-in"] = "M21 21l-5.2-5.2M11 17a6 6 0 1 0 0-12 6 6 0 0 0 0 12Zm0-9v6m-3-3h6",
        ["zoom-out"] = "M21 21l-5.2-5.2M11 17a6 6 0 1 0 0-12 6 6 0 0 0 0 12ZM8 11h6",
        ["sun"] = "M12 2v2M12 20v2M2 12h2M20 12h2M5 5l2 2M17 17l2 2M5 19l2-2M17 7l2-2M16 12a4 4 0 1 1-8 0 4 4 0 0 1 8 0"
    };

    private static readonly (string Key, string Label)[] LegumeIcons =
    [
        ("lentil", "عدس"),
        ("chickpea", "نخود"),
        ("mung-bean", "ماش"),
        ("kidney-bean", "لوبیا قرمز"),
        ("split-pea", "لپه"),
        ("soybean", "سویا"),
        ("peanut", "بادام‌زمینی"),
        ("bean-pod", "غلاف لوبیا")
    ];

    public static IReadOnlyList<string> Names { get; } = Paths.Keys.OrderBy(x => x).ToArray();

    /// <summary>Every icon with the name shown to an editor, grouped so a picker can list a package first.</summary>
    public static IReadOnlyList<SfIconItem> Items { get; } =
        LegumeIcons.Select(icon => new SfIconItem(icon.Key, icon.Label, "Legumes"))
            .Concat(Names.Where(name => !LegumeIcons.Any(icon => icon.Key == name))
                .Select(name => new SfIconItem(name, name, "General")))
            .ToArray();

    public static IReadOnlyList<string> Groups { get; } = ["Legumes", "General"];

    public static string GetLabel(string? key) =>
        Items.FirstOrDefault(item => string.Equals(item.Key, key, StringComparison.OrdinalIgnoreCase))?.Label
        ?? key
        ?? string.Empty;

    public static string GetPath(string? name) => name is not null && Paths.TryGetValue(name, out var path)
        ? path
        : Paths["check"];
}
