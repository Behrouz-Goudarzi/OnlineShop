# Admin components

Reusable components in `Components/Admin`, namespace
`OnlineShop.Storefront.Components.Admin`. No admin routes, demo records or host references
are compiled into the library. Components compose `Components/UI` primitives and require
normal Blazor navigation/JS services; no `AddStorefront` or backend registration is needed.

Load in this order:

```html
<link rel="stylesheet" href="_content/OnlineShop.Storefront/css/storefront.css" />
<link rel="stylesheet" href="_content/OnlineShop.Storefront/css/admin.css" />
```

Add `admin-host` to the body for ambient backgrounds; `AdminShell` scopes component tokens
under `admin-root`. Apply the same class to any separately rendered admin overlay container.
Restore `data-theme` before loading CSS as shown in BackOffice's index.html.

| Component | Main parameters / slots |
| --- | --- |
| AdminShell | Brand, Caption, Navigation (`AdminNavItem`), Direction/Language, HeaderContent, SidebarFooter, Footer, ChildContent |
| AdminSidebar | Brand, Caption, Items, Footer |
| AdminTopBar | Title, Subtitle, UserName, UserRole, Initials, ChildContent actions |
| AdminThemeSwitcher | LightLabel, DarkLabel, SystemLabel; shared persisted light/dark/system preference |
| AdminPageHeader | Eyebrow, Title, Description, Actions |
| AdminPanel | Title, Description, Class, Actions, ChildContent |
| AdminMetricCard | Label, Value, Unit, Trend, Description, Icon, Tone, Positive, Sparkline |
| AdminStatusBadge | Label, Tone (`success/warning/danger/info/neutral`), Dot |
| AdminDataTable<TItem> | Items, Columns (`SfColumn<TItem>`), PageSize, Searchable, Selectable, Selected/SelectedChanged and translated labels |
| AdminFilterBar | Search/SearchChanged, SearchLabel, ChildContent filters, Actions |
| AdminActivityFeed | Items (`AdminActivity`: title, detail, time, icon, tone) |
| AdminEmptyState | Title, Description, Icon, Actions |
| AdminFormSection | Title, Description, ChildContent, Actions |
| AdminChartCard | Title, Description, Kind, Series, Links, Palette, Actions and translated labels |

```razor
@using OnlineShop.Storefront.Components.Admin
@using OnlineShop.Storefront.Components.UI
<AdminShell Brand="My store" Navigation="@items">
    <HeaderContent><AdminTopBar Title="Operations" /></HeaderContent>
    <ChildContent>
        <AdminPageHeader Title="Dashboard" />
        <AdminMetricCard Label="Orders" Value="24" Icon="receipt" Tone="violet" />
    </ChildContent>
</AdminShell>
@code {
    private AdminNavItem[] items = [new("Dashboard", "", "dashboard")];
}
```

Metric/activity tones are cyan, violet, pink and lime. Customize `--neon-*` and
`--neon-glow` under `.admin-root`. AdminChartCard supplies a neon palette;
explicit `SfChartSeries.Color` overrides it. Generic SfChart also accepts an optional
Palette and retains its original default colors elsewhere.

Tables search/sort/page in memory. Charts use native SVG with a readable data table.
Hosts own fetching, permissions, mutations, validation and persistence.
See [BackOffice](../../Presentations/BackOffice/README.md) for complete usage examples.
