using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using System.Globalization;

#nullable enable

namespace OnlineShop.Services.Catalog.Persistence.Migrations;

[DbContext(typeof(CatalogDbContext))]
[Migration("20261102120000_SeedGroceryCatalog")]
public partial class SeedGroceryCatalog : Migration
{
    private const string Schema = "Catalog";
    private static readonly DateTimeOffset SeededAt = new(2026, 11, 2, 0, 0, 0, TimeSpan.Zero);

    private sealed record CategorySeed(string Name, string Slug, string Icon, string Description, int Order, string? Parent);
    private sealed record ProductSeed(string Name, string Description, string Category, int Unit, decimal Price);

    private static readonly CategorySeed[] Categories =
    [
        new("خواروبار", "grocery", "basket", "مواد غذایی و اقلام روزمرهٔ آشپزخانه", 10, null),
        new("برنج", "rice", "grain", "انواع برنج ایرانی و خارجی", 1, "grocery"),
        new("حبوبات", "legumes", "seedling", "حبوبات پرمصرف و مقوی", 2, "grocery"),
        new("غلات و ماکارونی", "grains-pasta", "wheat", "غلات، رشته و ماکارونی", 3, "grocery"),
        new("روغن و چاشنی", "oil-condiments", "bottle", "روغن‌های خوراکی و چاشنی‌های پایه", 4, "grocery"),
        new("قند و شیرین‌کننده", "sugar-sweeteners", "cube", "قند، شکر و شیرین‌کننده", 5, "grocery"),
        new("کنسرو و غذای آماده", "canned-food", "can", "کنسروها و غذاهای آمادهٔ ماندگار", 6, "grocery"),
        new("آرد و لوازم پخت", "flour-baking", "wheat", "آرد و مواد پایهٔ پخت‌وپز", 7, "grocery"),
        new("چای و دمنوش", "tea-infusions", "cup", "چای و دمنوش برای مصرف روزانه", 8, "grocery"),
        new("خشکبار", "nuts-dried-fruit", "nut", "آجیل، مغزها و میوه‌های خشک", 20, null),
        new("آجیل و مغزها", "nuts", "nut", "مغزها و آجیل تازه", 1, "nuts-dried-fruit"),
        new("میوهٔ خشک", "dried-fruit", "fruit", "میوه‌های خشک و برگه‌ها", 2, "nuts-dried-fruit"),
        new("خرما و انجیر", "dates-figs", "fruit", "خرما و انجیر خشک", 3, "nuts-dried-fruit"),
        new("تخمه", "seeds", "seed", "انواع تخمه و دانهٔ خوراکی", 4, "nuts-dried-fruit"),
        new("ادویه‌جات", "spices", "spice", "ادویه‌های معطر و چاشنی غذا", 30, null),
        new("ادویهٔ تکی", "single-spices", "spice", "ادویه‌های خالص و تکی", 1, "spices"),
        new("ترکیبات ادویه", "spice-blends", "mortar", "ترکیب‌های آمادهٔ ادویه", 2, "spices"),
        new("سبزی خشک و گیاهان معطر", "dried-herbs", "leaf", "سبزی خشک و گیاهان معطر", 3, "spices")
    ];

    private static readonly ProductSeed[] Products =
    [
        new("برنج طارم هاشمی", "برنج ایرانی خوش‌عطر، عرضه به‌صورت فله‌ای.", "rice", 1, 1_450_000m),
        new("برنج شیرودی", "برنج ایرانی مناسب مصرف روزانه، عرضه به‌صورت فله‌ای.", "rice", 1, 950_000m),
        new("برنج باسماتی", "برنج باسماتی دانه‌بلند، بستهٔ ۵ کیلوگرمی.", "rice", 3, 4_200_000m),
        new("عدس سبز", "عدس پاک‌شده و یکدست، عرضه به‌صورت فله‌ای.", "legumes", 1, 380_000m),
        new("نخود", "نخود درشت و پاک‌شده، عرضه به‌صورت فله‌ای.", "legumes", 1, 320_000m),
        new("لوبیا چیتی", "لوبیا چیتی مرغوب، عرضه به‌صورت فله‌ای.", "legumes", 1, 520_000m),
        new("لپه", "لپهٔ ایرانی پاک‌شده، عرضه به‌صورت فله‌ای.", "legumes", 1, 420_000m),
        new("ماکارونی رشته‌ای", "ماکارونی گندم دوروم، بستهٔ ۷۰۰ گرمی.", "grains-pasta", 3, 950_000m),
        new("جو پرک", "جو پرک صبحانه و آش، بستهٔ ۵۰۰ گرمی.", "grains-pasta", 3, 480_000m),
        new("روغن زیتون فرابکر", "روغن زیتون فرابکر، بطری ۵۰۰ میلی‌لیتری.", "oil-condiments", 3, 2_800_000m),
        new("روغن کنجد", "روغن کنجد تصفیه‌شده، بطری ۵۰۰ میلی‌لیتری.", "oil-condiments", 3, 1_900_000m),
        new("شکر سفید", "شکر سفید تصفیه‌شده، عرضه به‌صورت فله‌ای.", "sugar-sweeteners", 1, 850_000m),
        new("رب گوجه‌فرنگی", "رب گوجه‌فرنگی، قوطی ۸۰۰ گرمی.", "canned-food", 3, 720_000m),
        new("تن ماهی", "تن ماهی در روغن، قوطی ۱۸۰ گرمی.", "canned-food", 3, 1_150_000m),
        new("آرد گندم", "آرد گندم برای پخت نان و شیرینی، عرضه به‌صورت فله‌ای.", "flour-baking", 1, 180_000m),
        new("چای سیاه", "چای سیاه برای دم‌آوری روزانه، عرضه به‌صورت فله‌ای.", "tea-infusions", 1, 1_400_000m),
        new("چای سبز", "چای سبز برای دم‌آوری، بستهٔ ۲۰۰ گرمی.", "tea-infusions", 3, 780_000m),
        new("پستهٔ اکبری", "پستهٔ اکبری تازه و ممتاز، عرضه به‌صورت فله‌ای.", "nuts", 1, 8_500_000m),
        new("مغز بادام درختی", "مغز بادام خام و تازه، عرضه به‌صورت فله‌ای.", "nuts", 1, 5_800_000m),
        new("گردو", "مغز گردوی ایرانی، عرضه به‌صورت فله‌ای.", "nuts", 1, 4_800_000m),
        new("کشمش سبز", "کشمش سبز آفتابی، عرضه به‌صورت فله‌ای.", "dried-fruit", 1, 1_600_000m),
        new("توت خشک", "توت خشک شیرین و تازه، عرضه به‌صورت فله‌ای.", "dried-fruit", 1, 2_100_000m),
        new("برگه زردآلو", "برگهٔ زردآلو نرم و خوش‌طعم، عرضه به‌صورت فله‌ای.", "dried-fruit", 1, 1_900_000m),
        new("خرمای مضافتی", "خرمای مضافتی، بستهٔ یک‌کیلوگرمی.", "dates-figs", 3, 1_250_000m),
        new("انجیر خشک", "انجیر خشک برای میان‌وعده و پذیرایی، عرضه به‌صورت فله‌ای.", "dates-figs", 1, 2_600_000m),
        new("تخمه آفتابگردان", "تخمهٔ آفتابگردان خام، عرضه به‌صورت فله‌ای.", "seeds", 1, 580_000m),
        new("تخمه کدو", "تخمهٔ کدو گوشتی، عرضه به‌صورت فله‌ای.", "seeds", 1, 1_350_000m),
        new("زعفران نگین", "زعفران نگین خالص، بستهٔ یک‌گرمی.", "single-spices", 3, 1_800_000m),
        new("زردچوبه", "زردچوبهٔ آسیاب‌شده، عرضه به‌صورت فله‌ای.", "single-spices", 1, 950_000m),
        new("فلفل سیاه", "فلفل سیاه آسیاب‌شده، عرضه به‌صورت فله‌ای.", "single-spices", 1, 2_400_000m),
        new("دارچین", "دارچین آسیاب‌شده و معطر، عرضه به‌صورت فله‌ای.", "single-spices", 1, 1_650_000m),
        new("زیره سبز", "زیرهٔ سبز برای غذا و دم‌نوش، عرضه به‌صورت فله‌ای.", "single-spices", 1, 1_750_000m),
        new("پودر زنجبیل", "پودر زنجبیل برای غذا و نوشیدنی، عرضه به‌صورت فله‌ای.", "single-spices", 1, 1_500_000m),
        new("پودر گشنیز", "پودر تخم گشنیز برای چاشنی غذا، عرضه به‌صورت فله‌ای.", "single-spices", 1, 850_000m),
        new("ادویه پلویی", "ترکیب معطر ادویهٔ پلویی، عرضه به‌صورت فله‌ای.", "spice-blends", 1, 1_400_000m),
        new("ادویه کاری", "ترکیب ادویهٔ کاری ملایم، عرضه به‌صورت فله‌ای.", "spice-blends", 1, 1_250_000m),
        new("سبزی خشک قورمه", "ترکیب سبزی خشک قورمه‌سبزی، عرضه به‌صورت فله‌ای.", "dried-herbs", 1, 1_100_000m),
        new("نعناع خشک", "نعناع خشک معطر، عرضه به‌صورت فله‌ای.", "dried-herbs", 1, 1_300_000m)
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        var categoryIds = Categories.ToDictionary(x => x.Slug, x => Id("category:" + x.Slug));
        foreach (var category in Categories)
        {
            var parentId = category.Parent is null ? "NULL" : Q(categoryIds[category.Parent].ToString());
            migrationBuilder.Sql($"INSERT INTO [{Schema}].[Categories] ([Id],[Name],[Slug],[Icon],[ImageUrl],[ImageAlternativeText],[Description],[ParentId],[DisplayOrder],[IsActive]) VALUES ({Q(categoryIds[category.Slug].ToString())},{Q(category.Name)},{Q(category.Slug)},{Q(category.Icon)},NULL,NULL,{Q(category.Description)},{parentId},{category.Order},1);");
        }

        for (var index = 0; index < Products.Length; index++)
        {
            var product = Products[index];
            var productId = Id($"product:{index}");
            var unitQuantity = product.Unit == 1 ? 100m : 1m;
            // The domain factory accepts per-kilogram prices but stores the gram unit price.
            var storedUnitPrice = product.Unit == 1 ? product.Price / 1000m : product.Price;
            var price = storedUnitPrice.ToString(CultureInfo.InvariantCulture);
            var quantity = unitQuantity.ToString(CultureInfo.InvariantCulture);
            migrationBuilder.Sql($"INSERT INTO [{Schema}].[Products] ([Id],[Name],[Description],[PricingPolicy_SalesUnit],[PricingPolicy_PricePerUnit],[PricingPolicy_MinimumOrderQuantity],[PricingPolicy_OrderIncrement],[Status],[CategoryId]) VALUES ({Q(productId.ToString())},{Q(product.Name)},{Q(product.Description)},{product.Unit},{price},{quantity},{quantity},1,{Q(categoryIds[product.Category].ToString())});");
            migrationBuilder.Sql($"INSERT INTO [{Schema}].[ProductPriceHistory] ([Id],[SalesUnit],[PricePerUnit],[EffectiveFrom],[EffectiveTo],[Reason],[CatalogProductId]) VALUES ({Q(Id($"price:{index}").ToString())},{product.Unit},{price},{Q(SeededAt.ToString("yyyy-MM-ddTHH:mm:ss.fffffffzzz", CultureInfo.InvariantCulture))},NULL,{Q("قیمت نمونه؛ پیش از انتشار با قیمت مصوب جایگزین شود")},{Q(productId.ToString())});");
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var product in Products.Select((value, index) => (value, index)))
        {
            migrationBuilder.Sql($"DELETE FROM [{Schema}].[ProductPriceHistory] WHERE [Id] = {Q(Id($"price:{product.index}").ToString())};");
            migrationBuilder.Sql($"DELETE FROM [{Schema}].[Products] WHERE [Id] = {Q(Id($"product:{product.index}").ToString())};");
        }

        foreach (var category in Categories)
            migrationBuilder.Sql($"DELETE FROM [{Schema}].[Categories] WHERE [Id] = {Q(Id("category:" + category.Slug).ToString())};");
    }

    private static string Q(string value) => "N'" + value.Replace("'", "''", StringComparison.Ordinal) + "'";

    private static Guid Id(string key) => Guid.Parse(key switch
    {
        "category:grocery" => "9be30000-0000-4000-8000-000000000001",
        "category:rice" => "9be30000-0000-4000-8000-000000000002",
        "category:legumes" => "9be30000-0000-4000-8000-000000000003",
        "category:grains-pasta" => "9be30000-0000-4000-8000-000000000004",
        "category:oil-condiments" => "9be30000-0000-4000-8000-000000000005",
        "category:sugar-sweeteners" => "9be30000-0000-4000-8000-000000000006",
        "category:canned-food" => "9be30000-0000-4000-8000-000000000007",
        "category:flour-baking" => "9be30000-0000-4000-8000-000000000016",
        "category:tea-infusions" => "9be30000-0000-4000-8000-000000000017",
        "category:nuts-dried-fruit" => "9be30000-0000-4000-8000-000000000008",
        "category:nuts" => "9be30000-0000-4000-8000-000000000009",
        "category:dried-fruit" => "9be30000-0000-4000-8000-000000000010",
        "category:dates-figs" => "9be30000-0000-4000-8000-000000000018",
        "category:seeds" => "9be30000-0000-4000-8000-000000000011",
        "category:spices" => "9be30000-0000-4000-8000-000000000012",
        "category:single-spices" => "9be30000-0000-4000-8000-000000000013",
        "category:spice-blends" => "9be30000-0000-4000-8000-000000000014",
        "category:dried-herbs" => "9be30000-0000-4000-8000-000000000015",
        _ => "9be30000-0000-4000-8000-" + (key.StartsWith("product:") ? "10000000" + int.Parse(key[8..]).ToString("D4") : "20000000" + int.Parse(key[6..]).ToString("D4"))
    });
}
