namespace OnlineShop.Storefront.Components.Admin;

public record AdminNavItem(string Label, string Href, string Icon = "home", string Group = "", string? Badge = null);
public record AdminActivity(string Title, string Detail, string Time, string Icon = "check", string Tone = "cyan");
