using System.Net;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

/// <summary>
/// Uploaded media lives under <c>wwwroot/Uploads</c> and is read by browsers from a different
/// origin than the Api (the storefront and the admin panel). Production answered 401 for
/// <c>GET /Uploads/seed/*.svg</c> because the Api's fallback authorization policy also covers
/// requests that match no endpoint, and a static file is not an endpoint. These checks pin the
/// intended contract: media is public read, a missing file is a plain 404, and the fallback policy
/// still guards everything that is not media.
/// </summary>
[Collection(IntegrationCollection.Name)]
public sealed class StaticMediaTests
{
    private const string SeedMedia = "category-zaferan.svg";

    private readonly ApiFixture _api;

    public StaticMediaTests(ApiFixture api) => _api = api;

    [Fact]
    public async Task A_seeded_media_file_is_publicly_readable()
    {
        PublishSeedMedia();

        using var response = await _api.Anonymous.Client.GetAsync($"/Uploads/seed/{SeedMedia}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/svg+xml", response.Content.Headers.ContentType?.MediaType);
        // The story viewer draws these images to a canvas and exports a frame, so the response has
        // to be readable cross-origin; the API-wide default is same-site.
        Assert.Equal("cross-origin", response.Headers.GetValues("Cross-Origin-Resource-Policy").Single());
        Assert.Equal("public, max-age=86400", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task A_missing_media_file_answers_404_not_401()
    {
        // A 401 here reads as "you may not see this folder" and sends the owner hunting for folder
        // permissions. The file simply is not there, so say so.
        using var response = await _api.Anonymous.Client.GetAsync("/Uploads/seed/does-not-exist.svg");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_unknown_route_outside_uploads_still_requires_authentication()
    {
        // Opening up /Uploads must not open up anything else: the fallback policy stays in force.
        using var response = await _api.Anonymous.Client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// The test host serves a throw-away web root, so the seed file has to be copied in. The file
    /// itself is the one the publish output ships, which is what production serves.
    /// </summary>
    private static void PublishSeedMedia()
    {
        var relative = Path.Combine("Uploads", "seed", SeedMedia);
        var source = Path.Combine(RepositoryRoot(), "Presentations", "Api", "wwwroot", relative);
        var target = Path.Combine(TestApiFactory.WebRootPath, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(source, target, overwrite: true);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OnlineShop.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("OnlineShop.slnx was not found above the test binary.");
    }
}
