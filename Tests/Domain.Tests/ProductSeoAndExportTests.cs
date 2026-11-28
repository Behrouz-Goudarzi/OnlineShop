using OnlineShop.Services.Catalog.Domain.Categories.StronglyTypeds;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Shared.Seedwork.Export;
using OnlineShop.Shared.Seedwork.Text;
using OnlineShop.Shared.Seedwork.Time;
using Xunit;

namespace OnlineShop.Domain.Tests;

/// <summary>
/// §13: the units the Round 3 §10 slice introduced — the product address and its history, the Persian
/// text folding, the Tehran day window and the CSV writer whose whole job is to make a spreadsheet
/// treat a product name as text. Each test names the probe it replaces.
/// </summary>
public sealed class ProductSeoAndExportTests
{
    [Fact] // P-SEO-01, T-SEO-101: a product derives its readable address from its name.
    public void Create_derives_a_slug_from_the_name()
    {
        var product = Product.CreateByPiece("آلو بخارا یک کیلوگرمی", "توضیح", 250_000m,
            categoryId: CategoryId.New());

        Assert.Equal("آلو-بخارا-یک-کیلوگرمی", product.Slug);
    }

    [Fact] // P-SEO-03, T-SEO-103: a rename retires the old address instead of breaking the link.
    public void RenameSlug_keeps_the_previous_address_in_history()
    {
        var product = Product.CreateByPiece("کشمش پلویی", "توضیح", 180_000m, categoryId: CategoryId.New());
        var previous = product.Slug;
        var at = new DateTimeOffset(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);

        product.RenameSlug("کشمش-درجه-یک", at);

        Assert.Equal("کشمش-درجه-یک", product.Slug);
        var retired = Assert.Single(product.SlugHistory);
        Assert.Equal(previous, retired.Slug);
        Assert.Equal(at, retired.RetiredAt);
    }

    [Fact] // the same address twice is not a rename.
    public void RenameSlug_to_the_same_address_does_not_add_history()
    {
        var product = Product.CreateByPiece("زعفران سرگل", "توضیح", 900_000m, categoryId: CategoryId.New());

        product.RenameSlug(product.Slug, DateTimeOffset.UtcNow);

        Assert.Empty(product.SlugHistory);
    }

    [Fact] // P-SEO-04, T-SEO-104: the search fields are trimmed and capped, and an empty one is null.
    public void SetMerchandising_normalizes_and_caps_the_fields()
    {
        var product = Product.CreateByPiece("عسل طبیعی", "توضیح", 500_000m, categoryId: CategoryId.New());

        product.SetMerchandising("  ", "  ", "  ", null, "   ");
        Assert.Null(product.Sku);
        Assert.Null(product.Brand);
        Assert.Null(product.SeoTitle);
        Assert.Null(product.SeoDescription);
        Assert.Null(product.CanonicalUrl);

        product.SetMerchandising(" sku-1 ", "برند", new string('ا', 260), "توضیح سئو", "/products/x");
        Assert.Equal("sku-1", product.Sku);
        Assert.Equal("برند", product.Brand);
        Assert.Equal(200, product.SeoTitle!.Length);
        Assert.Equal("توضیح سئو", product.SeoDescription);
        Assert.Equal("/products/x", product.CanonicalUrl);
    }

    [Fact] // an archived product is history; its catalogue facts must not move.
    public void An_archived_product_refuses_seo_edits()
    {
        var product = Product.CreateByPiece("خرما مضافتی", "توضیح", 220_000m, categoryId: CategoryId.New());
        product.Archive();

        Assert.Throws<InvalidOperationException>(() =>
            product.SetMerchandising("sku-9", null, null, null, null));
        Assert.Throws<InvalidOperationException>(() => product.RenameSlug("نشانی-نو", DateTimeOffset.UtcNow));
    }

    [Theory] // T-SEO-110: the keyboard's yeh, kaf and digits fold to one spelling.
    [InlineData("علي", "علی")]
    [InlineData("كتاب", "کتاب")]
    [InlineData("۵۰ گرم", "50 گرم")]
    [InlineData("٤٥", "45")]
    public void PersianText_Normalize_folds_the_letters_and_the_digits(string input, string expected) =>
        Assert.Equal(expected, PersianText.Normalize(input));

    [Fact] // the zero-width non-joiner is a separator for search, never a different word.
    public void PersianText_ForSearch_strips_the_non_joiner_and_collapses_spaces()
    {
        Assert.Equal("نیمه آماده", PersianText.ForSearch("نیمه\u200Cآماده"));
        Assert.Equal("آلو بخارا", PersianText.ForSearch("  آلو   بخارا  "));
        Assert.Equal("علی", PersianText.ForSearch("عَلي".Replace("َ", "")));
    }

    [Fact] // a slug is letters, digits and single dashes, and never empty.
    public void PersianText_Slugify_keeps_letters_and_collapses_separators()
    {
        Assert.Equal("پسته-اکبری-۱".Replace("۱", "1"), PersianText.Slugify("پسته اکبری ۱"));
        Assert.Equal("item", PersianText.Slugify("   "));
        Assert.Equal("a-b", PersianText.Slugify("a...b"));
    }

    [Fact] // P-REP-02, T-REP-102: a Tehran day is a bounded UTC window.
    public void TehranClock_day_bounds_are_a_half_open_utc_window()
    {
        // A winter day: Iran has had no daylight saving since 2022, so the offset is +03:30 all year.
        var day = new DateOnly(2026, 1, 15);

        var start = TehranClock.StartOfDayUtc(day);
        var end = TehranClock.EndOfDayExclusiveUtc(day);

        Assert.Equal(new DateTime(2026, 1, 14, 20, 30, 0, DateTimeKind.Utc), start.UtcDateTime);
        Assert.Equal(new DateTime(2026, 1, 15, 20, 30, 0, DateTimeKind.Utc), end.UtcDateTime);
        Assert.Equal(TimeSpan.FromHours(24), end - start);
    }

    [Fact] // the Jalali form is what a Persian reader expects in an export.
    public void TehranClock_ToJalali_formats_a_tehran_instant()
    {
        var jalali = TehranClock.ToJalali(new DateTimeOffset(2026, 11, 28, 9, 30, 0, TimeSpan.Zero));

        Assert.Matches(@"^\d{4}/\d{2}/\d{2}$", jalali);
        Assert.Equal("1405/09/07", jalali);
    }

    [Theory] // P-REP-03, T-REP-103: a formula in a cell is neutralised, not executed.
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+SUM(A1)", "'+SUM(A1)")]
    [InlineData("-2", "'-2")]
    [InlineData("@x", "'@x")]
    [InlineData("عادی", "عادی")]
    public void CsvWriter_escapes_formula_cells(string input, string expected) =>
        Assert.Equal(expected, CsvWriter.Escape(input));

    [Fact] // quoting follows RFC 4180.
    public void CsvWriter_quotes_only_when_it_must()
    {
        Assert.Equal("\"a,b\"", CsvWriter.Escape("a,b"));
        Assert.Equal("\"say \"\"hi\"\"\"", CsvWriter.Escape("say \"hi\""));
        Assert.Equal("\"a\nb\"", CsvWriter.Escape("a\nb"));
        Assert.Equal("plain", CsvWriter.Escape("plain"));
        Assert.Equal(string.Empty, CsvWriter.Escape(null));
    }

    [Fact] // the file a spreadsheet opens carries a UTF-8 BOM and CRLF rows.
    public void CsvWriter_document_is_utf8_with_bom_and_crlf()
    {
        var document = CsvWriter.Document(["نام", "قیمت"], [new string?[] { "آلو", "۱۲۳" }]);

        Assert.Equal("نام,قیمت\r\nآلو,۱۲۳\r\n", document);
        var bytes = CsvWriter.ToUtf8WithBom(document);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes.Take(3));
    }

    [Fact] // a value that both needs quoting and starts a formula gets both treatments.
    public void CsvWriter_applies_quoting_and_formula_escaping_together()
    {
        Assert.Equal("\"'=A1,B1\"", CsvWriter.Escape("=A1,B1"));
        Assert.Equal("'=x,'=y", CsvWriter.Row("=x", "=y"));
    }
}
