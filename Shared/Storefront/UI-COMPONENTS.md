# Storefront UI components

General-purpose Blazor components live in `OnlineShop.Storefront.Components.UI`.
They are separate from grocery-specific controls and require no backend configuration
or `AddStorefront` registration. Reference the RCL, add the namespace to your host's
`_Imports.razor`, and include `_content/OnlineShop.Storefront/css/storefront.css`.
Interactive browser components load their small JS module automatically on first
interactive render and remove event listeners/timers when disposed.

Open `/components` in the reference WebApp for the Persian, RTL interactive gallery.
The gallery is implemented in `Presentations/WebApp/Pages/ComponentsGallery.razor`.
Pages and demo data belong to the host; the RCL contains no routes. The host
Router scans its own assembly, as described in README.md.

## Appearance

The seventh CSS layer, `ui.css`, makes the glass/neumorphism system borderless,
including existing store panels and selected controls. Selection still has a tinted
surface, inset depth and semantic ARIA state. Keyboard focus remains visible.
Use the existing light/dark/system theme control in the reference host.

Motion tokens:
- `--sf-motion-fast: 360ms`: small feedback changes.
- `--sf-motion: 620ms`: hover, color, depth and toggles.
- `--sf-motion-slow: 850ms`: entry, tabs and expansion.
- `--sf-ease`: soft deceleration; skeleton shimmer takes 2.8 seconds.

Reduced-motion preferences disable transitions and animations. Browsers without
backdrop-filter keep solid readable surfaces. The framework does not disable
text selection.

## Inventory

Names below have the `Sf` prefix. Layout components share `Class`, `Style`,
`ChildContent` and forwarded HTML attributes. Structural children use normal
HTML (for example `li` inside List and `thead/tbody/tr` inside SimpleTable).

| Family | Components |
| --- | --- |
| Feedback | Alert, Badge, Progress, Skeleton, Snackbar |
| Surfaces and layout | AppBar, Card, Container, Divider, Element, Grid, Paper, Spacer, SplitPanel, Stack, ToolBar |
| Text and media | Avatar, Highlighter, Icons, Image, Link, Typography |
| Actions | Button, ButtonFab, ButtonFabMenu, ButtonGroup, IconButton, ToggleIconButton |
| Navigation | Breadcrumbs, Chips, ChipSet, Collapse, ExpansionPanel, ExpansionPanels, List, Menu, NavMenu, Pagination, Stepper, Tabs, Timeline, TreeView |
| Forms | Autocomplete, CheckBox, Field, FileUpload, Form, NumericField, Radio, Select, Slider, Switch, TextField, ToggleGroup |
| Pickers | ColorPicker, DatePicker, DateRangePicker, TimePicker |
| Media upload | ImageUploader, ImageHints |
| Data | DataGrid, SimpleTable, Table |
| Layers | Dialog, Drawer, FocusTrap, MessageBox, Overlay, Popover, Tooltip |
| Browser utilities | BreakpointProvider, ExitPrompt, Hidden, Hotkey, ScrollToTop, SwipeArea |
| Charts | BarChart, DonutChart, HeatMapChart, LineChart, PieChart, RadarChart, RoseChart, SankeyChart, ScatterPlotChart, StackedBarChart, TimeSeriesChart, UniversalChart; shared engine: Chart |

## Binding and forms

Use normal Blazor `@bind-Value` / `ValueChanged` patterns. Field labels are
parameters so the consumer can localize them. TextField, Select, NumericField,
CheckBox, Radio and DatePicker participate in EditContext validation through
Blazor's InputBase/native input components. Supply `ValueExpression` when wiring
Value and ValueChanged manually; `@bind-Value` supplies it automatically.

```razor
@using OnlineShop.Storefront.Components.UI
@using System.ComponentModel.DataAnnotations

<SfForm Model="@model" OnValidSubmit="Save">
    <SfTextField Label="نام" @bind-Value="model.Name" />
    <SfNumericField TValue="int" Label="تعداد" min="1" @bind-Value="model.Count" />
    <SfSelect Label="نوع" Options="@options" @bind-Value="model.Kind" />
    <SfButton Type="submit">ذخیره</SfButton>
</SfForm>

@code {
    private readonly InputModel model = new();
    private readonly SfOption[] options = [new("daily", "روزانه"), new("weekly", "هفتگی")];
    private Task Save() => Task.CompletedTask;
    public sealed class InputModel {
        [Required] public string? Name { get; set; }
        [Range(1, 100)] public int Count { get; set; } = 1;
        public string? Kind { get; set; }
    }
}
```

Other pickers, Slider, Switch and Autocomplete provide typed bindings without
EditContext validation. Use Field for custom help/error content. DateRangePicker
has independent `@bind-Start` / `@bind-End` DateTime? values and constrains the
range. TimePicker binds TimeOnly?. DatePicker binds DateTime?. These use native
browser Gregorian calendar/time/color controls; a Jalali calendar is not included.
Autocomplete uses a native datalist and permits free text.

FileUpload and DropZone raise InputFileChangeEventArgs; they never upload files
automatically. The caller controls stream size limits, file validation, transport,
loading and error handling. Accept is a browser selection hint. Multiple selection
is enabled with Multiple. The gallery reads file names only.

## Image upload

`SfImageUploader` owns the whole upload interaction: drop zone, local type/size
check, uploading, success and error states, a preview, the stored URL in a
read-only input, the file name, an alt-text field and a clear action. The host
supplies the transfer through `Upload`, so the component never references a
backend:

```razor
<SfImageUploader @bind-Value="imageUrl" @bind-Alt="imageAlt" Upload="UploadAsync" />
<SfImageHints Kind="product" />

@code {
    private async Task<string> UploadAsync(IBrowserFile file, CancellationToken ct) =>
        (await Uploads.UploadImageAsync(file, ct)).Url;
}
```

`SfImageHints` renders the Persian guidance for `Kind="product"`, `"category"`
or `"catalog"`, including the recommended pixel dimensions and alt-text advice.
Both components are presentation only; authorization and storage belong to the
host endpoint.

## Data and navigation

```razor
<SfDataGrid TItem="ProductRow" Label="محصولات" Items="@rows"
    Columns="@columns" PageSize="10" Selectable="true" @bind-Selected="selected" />

@code {
    public record ProductRow(string Name, decimal Price);
    private ProductRow? selected;
    private ProductRow[] rows = [new("سیب", 45), new("شیر", 60)];
    private SfColumn<ProductRow>[] columns = [
        new("نام", p => p.Name),
        new("قیمت", p => p.Price)
    ];
}
```

DataGrid performs client-side search, stable typed sorting, pagination and optional
single-row selection. Column Template supports custom RenderFragment<TItem>.
Table shares that engine; SimpleTable accepts native table markup. Server paging,
virtualization, spreadsheet editing and column drag/drop are not included.

Tabs accepts SfTabItem(Label, Content, Disabled), binds Index and supports arrow/
Home/End keyboard activation. Stepper accepts SfStepItem and binds Index; the
consumer decides validation rules before advancing. ChipSet supports multiple or
single selection; ToggleGroup is a single choice. Selected state uses color/depth
without a border. TreeView requires unique node IDs, binds Selected, and supports
expansion and keyboard traversal. Menu is a disclosure with normal buttons, not
an ARIA application menu. Popover closes on outside click and Escape. Carousel
supports previous/next and horizontal swipe; it does not auto-advance.

## Dialogs and browser behavior

```razor
<SfButton OnClick="() => open = true">باز کردن</SfButton>
<SfDialog @bind-Open="open" Title="جزئیات" CloseLabel="بستن">
    <p>محتوای پنجره</p>
</SfDialog>
@code { private bool open; }
```

Dialog uses native showModal: Escape/backdrop dismissal invokes OpenChanged,
Tab stays inside, background is inert, and focus returns to the opener. Drawer
uses the same modal behavior on the inline end. MessageBox adds confirmation/
cancellation buttons and OnResult; dismissal via Escape is OpenChanged(false).
Overlay is a visual layer; use Dialog for modal semantics. FocusTrap can be used
independently; set Active to your visibility condition when embedding it in
conditional panels. Snackbar binds Open; Duration is milliseconds, zero disables
auto-dismiss.

SplitPanel binds a percentage Value (15–85), supports pointer dragging and arrow/
Home/End keys, and follows RTL direction. BreakpointProvider reports SfViewport
(width plus Xs <600, Sm <960, Md <1280, Lg <1920, Xl). Hidden hides content below
its Below breakpoint. BreakpointProvider starts at width 0 until interactive render.

Hotkey binds Key/Ctrl/Alt/Shift and raises OnPressed; it ignores editable elements,
IME composition and key repeat. Ctrl also recognizes macOS Command. ExitPrompt
wraps NavigationLock with a confirmation when Enabled; external navigation uses
the browser's own confirmation text. ScrollToTop respects reduced motion.
Tooltips reveal on hover/focus. `SfIcons` provides a dependency-free catalog for
storefront, admin and inventory scenarios (cart, products, warehouse, barcode,
analytics, orders, users, settings and more). Use `SfIconCatalog.Names` to enumerate
names, `SfIconCatalog.GetPath(name)` to resolve a path, or `SfIconGallery` for a
searchable, selectable visual catalog. `SfIconCatalog.Items` adds the display label and
group for every icon; the `Legumes` package (lentil, chickpea, mung-bean, kidney-bean,
split-pea, soybean, peanut, bean-pod) is listed first and the rest sit in `General`.
`SfIconPicker` binds `Value`/`ValueChanged` and renders a select list where each option
shows the icon with its name; the closed field shows the chosen icon and its name.
Examples: `<SfIcons Name="warehouse" />`, `<SfIconPicker Label="Icon" @bind-Value="icon" />` and
`<SfIcons Name="barcode" Size="20" />`. `Data` accepts a custom SVG path and
`Label` makes a standalone icon accessible. IconButton requires a meaningful accessible Label.

## Charts

```razor
<SfLineChart Title="روند" Series="@series" />
<SfUniversalChart Title="نمایش انتخابی" Kind="SfChartKind.Bar" Series="@series" />
@code {
    private SfChartSeries[] series = [
        new("امسال", [new("A", 12), new("B", 20), new("C", 15)]),
        new("پارسال", [new("A", 8), new("B", 18), new("C", 11)])
    ];
}
```

All chart variants use one dependency-free SVG engine and include a data table
alternative. SfChartSeries supplies a name, points and optional CSS color.
SfChartPoint supplies Label, Value and optional numeric X/Y. Scatter uses X/Y;
TimeSeries uses numeric X or parses an invariant ISO date label, preserving uneven
time spacing. Grouped and stacked bars handle positive/negative values; circular
charts use positive values only; radar requires at least three axes and treats
negative values as zero. Nonfinite points are ignored. HeatMap uses columns as
point indices and rows as series.

Sankey accepts positive SfSankeyLink(Source, Target, Value) flows in a DAG, positions
nodes by topological layer, and sizes links by value. Cycles and excessively dense
layouts show an explanation. SVG points expose native titles on hover. Full data
remains available in the table. Zoom/pan, drag selection, streaming decimation and
advanced interactive chart editing are not included.

## Verification

Run:
```powershell
dotnet build Presentations/WebApp/WebApp.csproj -c Release
dotnet test Tests/Storefront.Tests/Storefront.Tests.csproj -c Release
node --test Tests/Storefront.Tests/ui.test.mjs Tests/Storefront.Tests/theme.test.mjs Tests/Storefront.Tests/service-worker.test.mjs
```

Automated coverage includes interactive Blazor form submission and grid handlers,
selection, chart empty/invalid/negative/culture cases, Sankey cycle handling,
focus-trap visibility, modal focus return, keyboard shortcuts, RTL split resizing,
swipe, breakpoint notifications, timer and event listener cleanup. These are
automated renderer/DOM-stub checks; real browser visual and device QA is separate.

### Focus and subtle button feedback

Text fields and admin search inputs retain their background color on focus. A soft,
borderless focus shadow identifies the active field; grouped search icons and text
share that focus cue. Text inputs have no light sweep or validation glow. Validation
messages, invalid classes and ARIA state still work. Selects retain their existing
light treatment. Forced-colors uses the system keyboard indicator.

Shared `press-feedback.css/js` applies only to button-like controls: native buttons
(excluding select fields/options), summaries, role buttons, button inputs and links
styled as buttons. Held feedback uses a 1px translation, .99 scale and a shallow inset
shadow. Previous active transforms are overridden to avoid stacking the press depth.
Checkbox/radio/rating labels, plain links and text inputs retain native interaction.
Pointer activation remains native click after release. Button Enter/Space activates
once on keyup; cancellation, blur and focus loss clear held feedback. Reduced-motion
removes movement. Popover/select outside dismissal still waits for click release.

Behavior checks are in `press-feedback.test.mjs` and `field-light.test.mjs` alongside
UI/theme tests. These renderer/DOM-stub checks are separate from real browser visual QA.
