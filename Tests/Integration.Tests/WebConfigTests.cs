using System.Xml.Linq;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// The Api's <c>web.config</c> is read by IIS before any request reaches the application, so a
/// mistake in it turns every endpoint into an HTML 500.19 page. That happened once: three
/// <c>fileExtension</c> keys IIS already ships were added without a <c>remove</c> first, and the
/// whole section became invalid. These checks are pure file inspection, so they need no host and
/// no database.
/// </summary>
public sealed class WebConfigTests
{
    private static readonly XDocument Config = XDocument.Load(WebConfigPath());

    [Fact]
    public void Every_denied_file_extension_is_removed_before_it_is_added()
    {
        var fileExtensions = Config.Descendants()
            .Where(element => element.Name.LocalName == "fileExtensions")
            .Single();

        var removed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var element in fileExtensions.Elements())
        {
            var extension = element.Attribute("fileExtension")?.Value;
            if (extension is null) continue;
            if (element.Name.LocalName == "remove")
            {
                removed.Add(extension);
                continue;
            }

            // IIS already lists .config, .cs and .csproj, so a bare <add> of one of them makes the
            // section invalid and every request answers 500.19.
            Assert.True(removed.Contains(extension),
                $"<add fileExtension=\"{extension}\" /> needs a <remove fileExtension=\"{extension}\" /> before it.");
        }
    }

    [Fact]
    public void No_section_that_IIS_locks_at_server_level_is_set_here()
    {
        // hiddenSegments is overrideModeDefault="Deny" in the default IIS configuration, so setting
        // it from web.config fails the whole site with "This configuration section cannot be used at
        // this path". The extension deny plus UseStaticFiles (wwwroot only) already cover the risk.
        Assert.DoesNotContain(Config.Descendants(), element => element.Name.LocalName == "hiddenSegments");
    }

    [Fact]
    public void The_sitemap_endpoint_is_not_blocked_by_request_filtering()
    {
        // GET /api/seo/sitemap.xml is a real endpoint, and request filtering runs before the ASP.NET
        // Core handler, so denying .xml would answer 404.7 for it.
        var denied = Config.Descendants()
            .Where(element => element.Name.LocalName == "add"
                              && element.Attribute("fileExtension") is not null
                              && string.Equals(element.Attribute("allowed")?.Value, "false", StringComparison.OrdinalIgnoreCase))
            .Select(element => element.Attribute("fileExtension")!.Value)
            .ToArray();
        Assert.DoesNotContain(".xml", denied, StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_upload_route_keeps_its_larger_body_limit()
    {
        var uploads = Config.Descendants()
            .Where(element => element.Name.LocalName == "location"
                              && string.Equals(element.Attribute("path")?.Value, "api/admin/uploads",
                                  StringComparison.OrdinalIgnoreCase))
            .Single();
        var limit = uploads.Descendants().Single(element => element.Name.LocalName == "requestLimits");
        Assert.Equal("62914560", limit.Attribute("maxAllowedContentLength")?.Value);
    }

    /// <summary>
    /// Walks up from the test binary to the repository root, so the check works from any build
    /// configuration without hard-coding a machine path.
    /// </summary>
    private static string WebConfigPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "Presentations", "Api", "web.config");
            if (File.Exists(candidate)) return candidate;
            directory = directory.Parent;
        }

        throw new FileNotFoundException("Presentations/Api/web.config was not found above the test binary.");
    }
}
