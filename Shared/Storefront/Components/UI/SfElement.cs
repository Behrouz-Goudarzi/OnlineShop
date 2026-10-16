using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace OnlineShop.Storefront.Components.UI;

/// <summary>Semantic, attribute-forwarding foundation. Child content is always HTML encoded by Blazor.</summary>
public class SfElement : ComponentBase
{
    [Parameter] public string Tag { get; set; } = "div";
    [Parameter] public string? Class { get; set; }
    [Parameter] public string? Style { get; set; }
    [Parameter] public RenderFragment? ChildContent { get; set; }
    [Parameter(CaptureUnmatchedValues = true)] public IReadOnlyDictionary<string, object>? AdditionalAttributes { get; set; }
    protected virtual string Css => "sf-element";
    protected virtual string DefaultTag => Tag;
    protected override void BuildRenderTree(RenderTreeBuilder b)
    {
        // Keep arbitrary tag names from introducing executable/script elements.
        var tag = DefaultTag;
        if (!AllowedTags.Contains(tag)) throw new ArgumentException("Unsupported semantic tag.", nameof(Tag));
        b.OpenElement(0, tag);
        b.AddMultipleAttributes(1, AdditionalAttributes);
        b.AddAttribute(2, "class", $"{Css} {Class}");
        b.AddAttribute(3, "style", Style);
        b.AddContent(4, ChildContent);
        b.CloseElement();
    }
    private static readonly HashSet<string> AllowedTags = new(StringComparer.OrdinalIgnoreCase)
    { "div", "span", "section", "article", "aside", "header", "footer", "main", "nav", "p", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "li", "table", "strong", "small" };
}
public class SfContainer : SfElement { protected override string Css => "sf-container"; }
public class SfPaper : SfElement { protected override string Css => "sf-surface sf-paper"; }
public class SfCard : SfPaper { protected override string DefaultTag => "article"; protected override string Css => "sf-surface sf-card"; }
public class SfAppBar : SfPaper { protected override string DefaultTag => "header"; protected override string Css => "sf-surface sf-app-bar"; }
public class SfToolBar : SfElement { protected override string Css => "sf-stack sf-tool-bar"; }
public class SfStack : SfElement
{
    [Parameter] public bool Horizontal { get; set; }
    protected override string Css => $"sf-stack {(Horizontal ? "sf-horizontal" : "")}";
}
public class SfGrid : SfElement { protected override string Css => "sf-grid"; }
public class SfSpacer : SfElement { protected override string Css => "sf-spacer"; }
public class SfTypography : SfElement { protected override string DefaultTag => Tag == "div" ? "p" : Tag; protected override string Css => "sf-typography"; }
public class SfButtonGroup : SfElement { protected override string Css => "sf-button-group"; }
public class SfList : SfElement { protected override string DefaultTag => "ul"; protected override string Css => "sf-list"; }
public class SfSimpleTable : SfElement { protected override string DefaultTag => "table"; protected override string Css => "sf-table"; }
public class SfExpansionPanels : SfElement { protected override string Css => "sf-expansion-panels"; }
