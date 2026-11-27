using System.Text.RegularExpressions;
using Markdig;

namespace OnlineShop.Storefront.Components.Admin;

/// <summary>
/// Renders the Markdown an editor writes into the HTML the storefront displays.
/// Raw HTML is disabled in the pipeline, so a pasted &lt;script&gt; is shown as text
/// instead of reaching the page.
/// </summary>
public static class MarkdownPreview
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UseAdvancedExtensions()
        .Build();

    // Older pages were saved as raw HTML. The preview still shows them as HTML, but it drops
    // the tags and attributes that could run code inside the admin session.
    private static readonly Regex DangerousBlock = new(
        @"<\s*(script|style|iframe|object|embed|link|meta)\b[^>]*>.*?<\s*/\s*\1\s*>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex DangerousVoid = new(
        @"<\s*(script|style|iframe|object|embed|link|meta)\b[^>]*/?>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex EventAttribute = new(
        @"\son[a-z]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex ScriptUrl = new(
        @"(href|src)\s*=\s*(""\s*javascript:[^""]*""|'\s*javascript:[^']*')",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string ToHtml(string? markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return string.Empty;
        return Markdown.ToHtml(markdown, Pipeline);
    }

    /// <summary>HTML saved by the older content form, with active content removed.</summary>
    public static string ToSafeHtml(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return string.Empty;
        var html = DangerousBlock.Replace(body, string.Empty);
        html = DangerousVoid.Replace(html, string.Empty);
        html = EventAttribute.Replace(html, string.Empty);
        return ScriptUrl.Replace(html, "$1=\"#\"");
    }

    /// <summary>
    /// Older pages were saved as raw HTML. The storefront keeps rendering those as HTML, so
    /// the editor shows them as they are instead of flattening them into text.
    /// </summary>
    public static bool LooksLikeHtml(string? body)
    {
        if (string.IsNullOrWhiteSpace(body)) return false;
        var trimmed = body.TrimStart();
        return trimmed.StartsWith('<') && trimmed.Contains('>');
    }
}
