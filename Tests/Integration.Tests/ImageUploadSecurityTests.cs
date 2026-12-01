using System.Net;
using System.Net.Http.Headers;
using System.Text;
using OnlineShop.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineShop.Integration.Tests;

[Collection(IntegrationCollection.Name)]
public sealed class ImageUploadSecurityTests(ApiFixture fixture)
{
    [Fact]
    public async Task Rejects_svg_and_serves_an_accepted_image_with_browser_security_headers()
    {
        using var svgForm = new MultipartFormDataContent();
        using var svg = new ByteArrayContent(Encoding.UTF8.GetBytes("<svg onload=alert(1)></svg>"));
        svg.Headers.ContentType = new MediaTypeHeaderValue("image/svg+xml");
        svgForm.Add(svg, "file", "attack.svg");
        using var rejected = await fixture.BackOffice.SendAsync(HttpMethod.Post,
            "/api/admin/uploads/images", svgForm);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        using var pngForm = new MultipartFormDataContent();
        using var png = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0]);
        png.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        pngForm.Add(png, "file", "safe.png");
        using var accepted = await fixture.BackOffice.SendAsync(HttpMethod.Post,
            "/api/admin/uploads/images", pngForm);
        await accepted.ExpectAsync(HttpStatusCode.OK, "upload a PNG with a matching signature");
        var imageUrl = (await accepted.JsonAsync()).GetProperty("url").GetString()!;

        using var served = await fixture.Anonymous.GetAsync(new Uri(imageUrl).AbsolutePath);
        await served.ExpectAsync(HttpStatusCode.OK, "serve the uploaded image");
        Assert.Equal("image/png", served.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", served.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("default-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:; media-src 'self'",
            served.Headers.GetValues("Content-Security-Policy").Single());
    }
}
