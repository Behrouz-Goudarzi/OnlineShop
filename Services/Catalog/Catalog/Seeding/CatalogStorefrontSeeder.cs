using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Catalog.Domain.Categories;
using OnlineShop.Services.Catalog.Domain.Products;
using OnlineShop.Services.Catalog.Domain.Products.Entities;
using OnlineShop.Services.Catalog.Domain.Products.Enumerations;
using OnlineShop.Services.Catalog.Domain.Products.ValueObjects;
using OnlineShop.Services.Catalog.Persistence;

namespace OnlineShop.Services.Catalog.Seeding;

/// <summary>
/// Replaces the catalog with the real storefront assortment: خوار و بار، خشکبار، ادویه‌جات and
/// the cooking-ingredient packages that the recipe stories sell. Everything is created through the
/// aggregate factories, so publication rules (category, default image with alt text, price policy)
/// are enforced exactly as they are for an editor working in the back office.
/// </summary>
/// <remarks>
/// The applied version lives in <c>Catalog.SeedHistory</c>; a restart therefore never deletes data
/// that an editor has changed since the seed ran. Re-seeding is an explicit, configured action.
/// </remarks>
public static class CatalogStorefrontSeeder
{
    public const int CurrentVersion = 1;

    private const string SeedHistoryTable = "[Catalog].[SeedHistory]";

    public static async Task<int> GetAppliedVersionAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<CatalogDbContext>();
        await EnsureSeedHistoryAsync(db, cancellationToken);
        var versions = await db.Database
            .SqlQueryRaw<int>($"SELECT ISNULL(MAX([Version]), 0) AS [Value] FROM {SeedHistoryTable}")
            .ToListAsync(cancellationToken);
        return versions.Count == 0 ? 0 : versions[0];
    }

    public static async Task<CatalogSeedResult> SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<CatalogDbContext>();
        await EnsureSeedHistoryAsync(db, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await PurgeAsync(db, cancellationToken);
        var result = await InsertAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Records the applied version. It is written after every module finished seeding, so a failure
    /// in a later step leaves the version untouched and the next start retries the whole seed.
    /// </summary>
    public static async Task MarkAppliedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<CatalogDbContext>();
        await EnsureSeedHistoryAsync(db, cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            $"INSERT INTO {SeedHistoryTable} ([Version], [AppliedAt]) VALUES ({CurrentVersion}, SYSDATETIMEOFFSET());",
            cancellationToken);
    }

    private static async Task EnsureSeedHistoryAsync(CatalogDbContext db, CancellationToken cancellationToken)
    {
        // The ledger is bookkeeping for this seeder, not domain data, so it is created on demand and
        // stays outside the EF model.
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID(N'Catalog.SeedHistory', N'U') IS NULL
            CREATE TABLE [Catalog].[SeedHistory]
            (
                [Id]        int            IDENTITY(1,1) NOT NULL CONSTRAINT [PK_SeedHistory] PRIMARY KEY,
                [Version]   int            NOT NULL,
                [AppliedAt] datetimeoffset NOT NULL
            );
            """,
            cancellationToken);
    }

    private static async Task PurgeAsync(CatalogDbContext db, CancellationToken cancellationToken)
    {
        // Child tables first so the result does not depend on cascade settings.
        foreach (var statement in new[]
                 {
                     "DELETE FROM [Catalog].[ProductQuantityDiscountTiers];",
                     "DELETE FROM [Catalog].[ProductTags];",
                     "DELETE FROM [Catalog].[RelatedProducts];",
                     "DELETE FROM [Catalog].[ProductDiscountPolicies];",
                     "DELETE FROM [Catalog].[ProductPriceHistory];",
                     "DELETE FROM [Catalog].[ProductBundleItems];",
                     "DELETE FROM [Catalog].[ProductImages];",
                     "DELETE FROM [Catalog].[Products];",
                     "DELETE FROM [Catalog].[Categories];"
                 })
        {
            await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
        }
    }

    private static async Task<CatalogSeedResult> InsertAsync(CatalogDbContext db, CancellationToken cancellationToken)
    {
        var categories = new Dictionary<string, Category>(StringComparer.Ordinal);
        var products = new Dictionary<string, Product>(StringComparer.Ordinal);
        var stock = new Dictionary<string, decimal>(StringComparer.Ordinal);

        Category AddCategory(string key, string name, string slug, string icon, string description,
            string? parentKey, int displayOrder)
        {
            var parent = parentKey is null ? null : categories[parentKey];
            var category = Category.Create(name, slug, icon,
                $"/Uploads/seed/category-{slug}.svg",
                $"تصویر دستهٔ {name}",
                description,
                parent?.Id,
                displayOrder);
            categories.Add(key, category);
            return category;
        }

        // ── خوار و بار ────────────────────────────────────────────────────────────────
        AddCategory("khavar-o-bar", "خوار و بار", "khavar-o-bar", "basket",
            "برنج، حبوبات، روغن، رب و اقلام روزانهٔ آشپزخانه؛ خرید گرمی و کیلویی با قیمت شفاف.", null, 1);
        AddCategory("hobubat", "حبوبات", "hobubat", "lentil",
            "عدس، نخود، لوبیا، لپه و ماش؛ پاک‌شده و یک‌دست برای خورش، آش و عدسی.", "khavar-o-bar", 1);
        AddCategory("berenj-va-ghalat", "برنج و غلات", "berenj-va-ghalat", "box",
            "برنج ایرانی و پاکستانی، بلغور و جو پرک با وزن دقیق و بدون افت.", "khavar-o-bar", 2);
        AddCategory("roghan-rob-konserv", "روغن، رب و کنسرو", "roghan-rob-konserv", "package",
            "روغن مایع، رب گوجه‌فرنگی و کنسروهای آماده برای پخت روزانه.", "khavar-o-bar", 3);
        AddCategory("ghand-shekar-chai", "قند، شکر و چای", "ghand-shekar-chai", "sparkles",
            "شکر، قند شکسته و چای سیاه قلم برای پذیرایی همیشگی خانه.", "khavar-o-bar", 4);
        AddCategory("sabzi-khoshk-reshte", "سبزی خشک و رشته آشی", "sabzi-khoshk-reshte", "bean-pod",
            "سبزی خشک قورمه‌سبزی و آش، رشته آشی و کشک؛ همهٔ مایهٔ یک آش حسابی.", "khavar-o-bar", 5);

        // ── خشکبار ────────────────────────────────────────────────────────────────────
        AddCategory("khoshkbar", "خشکبار", "khoshkbar", "peanut",
            "آجیل، مغزها، کشمش، خرما و میوهٔ خشک؛ تازه، روغن‌نزده و با وزن دقیق.", null, 2);
        AddCategory("ajil-va-maghzha", "آجیل و مغزها", "ajil-va-maghzha", "peanut",
            "پسته، بادام، گردو و آجیل مخلوط برای مهمانی و شب‌های طولانی.", "khoshkbar", 1);
        AddCategory("keshmesh-va-mive-khoshk", "کشمش و میوه خشک", "keshmesh-va-mive-khoshk", "bean-pod",
            "کشمش پلویی، زرشک، برگه و انجیر خشک با شیرینی طبیعی.", "khoshkbar", 2);
        AddCategory("khorma-va-toot", "خرما و توت", "khorma-va-toot", "gift",
            "خرمای مضافتی بم و توت خشک؛ شیرینی سالم برای چای عصرانه.", "khoshkbar", 3);

        // ── ادویه‌جات ─────────────────────────────────────────────────────────────────
        AddCategory("advieh-jat", "ادویه‌جات", "advieh-jat", "sparkles",
            "زعفران، زردچوبه، دارچین و ادویه‌های پخت؛ آسیاب‌شده و خوش‌عطر.", null, 3);
        AddCategory("zaferan", "زعفران و رنگ‌دهنده", "zaferan", "star",
            "زعفران سرگل با رنگ و عطر بالا برای پلو و دسر.", "advieh-jat", 1);
        AddCategory("advieh-haye-pokht", "ادویه‌های پخت", "advieh-haye-pokht", "tag",
            "زردچوبه، دارچین، زیره و گلپر؛ پایهٔ عطر خورش‌های ایرانی.", "advieh-jat", 2);
        AddCategory("namak-va-felfel", "نمک، فلفل و سماق", "namak-va-felfel", "layers",
            "نمک دریا، فلفل سیاه و سماق برای طعم نهایی سفره.", "advieh-jat", 3);

        // ── پکیج‌های مواد اولیه پخت ───────────────────────────────────────────────────
        AddCategory("package-pokht", "پکیج‌های مواد اولیه پخت", "package-pokht", "package",
            "همهٔ مواد یک غذا در یک بسته؛ برای وقتی که نمی‌خواهید ده قلم را جدا بخرید.", null, 4);
        AddCategory("package-khoresh", "پکیج خورش", "package-khoresh", "package",
            "پکیج‌های قورمه‌سبزی و قیمه با مقدار دقیق برای چهار نفر.", "package-pokht", 1);
        AddCategory("package-ash", "پکیج آش و سوپ", "package-ash", "box",
            "حبوبات، سبزی، رشته و کشک آش رشته در یک بسته.", "package-pokht", 2);
        AddCategory("package-polo", "پکیج پلو", "package-polo", "gift",
            "برنج، زرشک و زعفران برای زرشک پلوی مجلسی.", "package-pokht", 3);

        Product AddWeighted(WeightedSeed seed)
        {
            var product = Product.Create(seed.Name, seed.Description, seed.PricePerKilogram,
                seed.MinimumGrams, seed.StepGrams, categories[seed.Category].Id);
            if (seed.Tiers is { Length: > 0 } tiers)
                product.ChangeDiscountTiers(tiers.Select(tier => QuantityDiscountTier.Create(tier.MinimumGrams, tier.Percent)));
            Finish(product, seed.Key, seed.AlternativeText, seed.Tags);
            stock.Add(seed.Key, seed.StockGrams);
            return product;
        }

        Product AddPackaged(PackagedSeed seed)
        {
            var tiers = (seed.Tiers ?? []).Select(tier => QuantityDiscountTier.Create(tier.MinimumUnits, tier.Percent)).ToArray();
            var product = Product.CreatePackaged(seed.Name, seed.Description, seed.PricePerPackage, tiers,
                categories[seed.Category].Id);
            Finish(product, seed.Key, seed.AlternativeText, seed.Tags);
            stock.Add(seed.Key, seed.StockUnits);
            return product;
        }

        void Finish(Product product, string key, string alternativeText, string[] tags)
        {
            product.AddImage($"/Uploads/seed/product-{key}.svg", alternativeText, isDefault: true);
            foreach (var tag in tags)
                product.AddTag(tag);
            product.Publish();
            products.Add(key, product);
        }

        foreach (var seed in WeightedSeeds)
            AddWeighted(seed);

        foreach (var seed in PackagedSeeds)
            AddPackaged(seed);

        foreach (var seed in BundleSeeds)
        {
            var items = seed.Items
                .Select(item => BundleItem.Create(products[item.ProductKey].Id, item.Quantity))
                .ToArray();
            var tiers = (seed.Tiers ?? []).Select(tier => QuantityDiscountTier.Create(tier.MinimumUnits, tier.Percent)).ToArray();
            var bundle = Product.CreateBundle(seed.Name, seed.Description, seed.PricePerPackage, items, tiers,
                categories[seed.Category].Id);
            Finish(bundle, seed.Key, seed.AlternativeText, seed.Tags);
            stock.Add(seed.Key, seed.StockUnits);

            // The package is the cross-sell for every ingredient, and the ingredients are the
            // natural completion for the package. This is what the product page shows next.
            foreach (var item in seed.Items)
            {
                products[item.ProductKey].AddRelatedProduct(bundle.Id, RelatedProductKind.CrossSell);
                bundle.AddRelatedProduct(products[item.ProductKey].Id, RelatedProductKind.Complementary);
            }
        }

        db.Products.AddRange(products.Values);
        db.Categories.AddRange(categories.Values);
        await db.SaveChangesAsync(cancellationToken);

        return new CatalogSeedResult(
            products.ToDictionary(pair => pair.Key, pair => pair.Value.Id.Value, StringComparer.Ordinal),
            categories.ToDictionary(pair => pair.Key, pair => pair.Value.Id.Value, StringComparer.Ordinal),
            stock);
    }

    private sealed record WeightedSeed(string Key, string Name, string Category, decimal PricePerKilogram,
        string AlternativeText, string Description, string[] Tags, decimal StockGrams,
        decimal MinimumGrams = 100, decimal StepGrams = 100, TierSeed[]? Tiers = null);

    private sealed record PackagedSeed(string Key, string Name, string Category, decimal PricePerPackage,
        string AlternativeText, string Description, string[] Tags, decimal StockUnits, TierSeed[]? Tiers = null);

    private sealed record BundleSeed(string Key, string Name, string Category, decimal PricePerPackage,
        string AlternativeText, string Description, string[] Tags, decimal StockUnits,
        (string ProductKey, decimal Quantity)[] Items, TierSeed[]? Tiers = null);

    private sealed record TierSeed(decimal MinimumGrams, decimal MinimumUnits, decimal Percent)
    {
        public static TierSeed Grams(decimal minimumGrams, decimal percent) => new(minimumGrams, 0, percent);
        public static TierSeed Units(decimal minimumUnits, decimal percent) => new(0, minimumUnits, percent);
    }

    private static readonly TierSeed[] BulkTiers = [TierSeed.Grams(1000, 3), TierSeed.Grams(5000, 7)];
    private static readonly TierSeed[] RiceTiers = [TierSeed.Grams(5000, 3), TierSeed.Grams(10000, 6)];
    private static readonly TierSeed[] BundleTiers = [TierSeed.Units(2, 5), TierSeed.Units(4, 10)];

    private static readonly WeightedSeed[] WeightedSeeds =
    [
        new("lentil", "عدس درشت ممتاز", "hobubat", 98_000, "عدس درشت ممتاز در کاسه",
            "عدس درشت، یک‌دست و بدون سنگ؛ مناسب عدسی، سوپ و خورش. پاک‌شده و آمادهٔ پخت.", ["عدس", "حبوبات", "پروتئین گیاهی"], 24_000, Tiers: BulkTiers),
        new("chickpea", "نخود زرد درشت", "hobubat", 115_000, "نخود زرد درشت در کاسه",
            "نخود زرد درشت با پخت یکدست؛ مناسب آبگوشت، نخودچی و آش.", ["نخود", "حبوبات", "آبگوشت"], 20_000, Tiers: BulkTiers),
        new("pinto-bean", "لوبیا چیتی", "hobubat", 148_000, "لوبیا چیتی در کاسه",
            "لوبیا چیتی خوش‌پخت و بدون لک؛ انتخابی مطمئن برای خورش و کنسرو خانگی.", ["لوبیا چیتی", "حبوبات", "خورش"], 18_000, Tiers: BulkTiers),
        new("red-bean", "لوبیا قرمز راش", "hobubat", 132_000, "لوبیا قرمز راش در کاسه",
            "لوبیا قرمز راش با دانهٔ یکدست؛ پایهٔ قورمه‌سبزی و سالاد لوبیا.", ["لوبیا قرمز", "حبوبات", "قورمه سبزی"], 18_000, Tiers: BulkTiers),
        new("split-pea", "لپه نخود", "hobubat", 128_000, "لپه نخود در کاسه",
            "لپهٔ نخود بدون پوست و سنگ؛ برای قیمه، آش و کوفته.", ["لپه", "حبوبات", "قیمه"], 16_000, Tiers: BulkTiers),
        new("mung-bean", "ماش سبز", "hobubat", 138_000, "ماش سبز در کاسه",
            "ماش سبز ریز و یکدست؛ مناسب آش ماش و جوانهٔ خانگی.", ["ماش", "حبوبات", "آش"], 14_000, Tiers: BulkTiers),
        new("hashemi-rice", "برنج ایرانی هاشمی", "berenj-va-ghalat", 320_000, "برنج ایرانی هاشمی در کاسه",
            "برنج هاشمی معطر با دانهٔ بلند؛ پخت قدکشیده و بدون شفته.", ["برنج ایرانی", "هاشمی", "پلو"], 60_000,
            MinimumGrams: 500, StepGrams: 500, Tiers: RiceTiers),
        new("pakistani-rice", "برنج پاکستانی دانه‌بلند", "berenj-va-ghalat", 155_000, "برنج پاکستانی دانه‌بلند در کاسه",
            "برنج پاکستانی دانه‌بلند و اقتصادی؛ مناسب پلوی روزانه و کته.", ["برنج پاکستانی", "پلو", "کته"], 80_000,
            MinimumGrams: 500, StepGrams: 500, Tiers: RiceTiers),
        new("bulgur", "بلغور گندم", "berenj-va-ghalat", 62_000, "بلغور گندم در کاسه",
            "بلغور گندم ریز برای کوفته تبریزی، آش و سوپ.", ["بلغور", "گندم", "کوفته"], 12_000),
        new("oat-flakes", "جو پرک", "berenj-va-ghalat", 58_000, "جو پرک در کاسه",
            "جو پرک نرم برای سوپ، فرنی و صبحانهٔ گرم.", ["جو پرک", "غلات", "صبحانه"], 10_000),
        new("sugar", "شکر سفید", "ghand-shekar-chai", 78_000, "شکر سفید در کاسه",
            "شکر سفید بلوری برای پخت، شربت و چای.", ["شکر", "قند و شکر"], 40_000, Tiers: BulkTiers),
        new("sugar-cubes", "قند شکسته", "ghand-shekar-chai", 96_000, "قند شکسته در کاسه",
            "قند شکستهٔ یکدست که در چای زود حل می‌شود.", ["قند", "قند شکسته", "چای"], 30_000, Tiers: BulkTiers),
        new("black-tea", "چای سیاه قلم", "ghand-shekar-chai", 480_000, "چای سیاه قلم در کاسه",
            "چای سیاه قلم خوش‌رنگ با عطر ملایم؛ مناسب دم‌کردن روزانه.", ["چای", "چای سیاه", "قلم"], 6_000,
            MinimumGrams: 100, StepGrams: 50),
        new("ghormeh-herbs", "سبزی خشک قورمه‌سبزی", "sabzi-khoshk-reshte", 420_000, "سبزی خشک قورمه‌سبزی",
            "ترکیب سبزی خشک تازه‌خشک‌شده برای قورمه‌سبزی؛ بدون شن و خاشاک.", ["سبزی خشک", "قورمه سبزی", "خورش"], 8_000),
        new("ash-herbs", "سبزی خشک آش", "sabzi-khoshk-reshte", 380_000, "سبزی خشک آش",
            "سبزی آش خوش‌عطر و خشک‌شده در سایه؛ آمادهٔ آش رشته و آش شله‌قلمکار.", ["سبزی آش", "سبزی خشک", "آش"], 8_000),
        new("ash-noodle", "رشته آشی", "sabzi-khoshk-reshte", 145_000, "رشته آشی",
            "رشته آشی بدون نمک و با مغز پخته؛ در آش کش نمی‌آید.", ["رشته آشی", "آش", "رشته"], 10_000),
        new("mixed-nuts", "آجیل مخلوط شب یلدا", "ajil-va-maghzha", 780_000, "آجیل مخلوط شب یلدا",
            "مخلوط پسته، بادام، گردو و تخمهٔ بوداده؛ تازه و بدون روغن اضافه.", ["آجیل", "خشکبار", "مهمانی"], 12_000, Tiers: BulkTiers),
        new("almond", "بادام درخشان", "ajil-va-maghzha", 720_000, "بادام درخشان",
            "بادام درخشان با مغز پر و پوست روشن؛ مناسب آجیل و شیرینی خانگی.", ["بادام", "مغزها", "خشکبار"], 10_000, Tiers: BulkTiers),
        new("pistachio", "پسته احمدآقایی", "ajil-va-maghzha", 1_450_000, "پسته احمدآقایی",
            "پستهٔ احمدآقایی خندان و خوش‌مغز؛ انتخاب اول مهمانی.", ["پسته", "آجیل", "خشکبار"], 8_000, Tiers: BulkTiers),
        new("walnut", "گردوی تازه", "ajil-va-maghzha", 980_000, "گردوی تازه",
            "گردوی تازه با مغز روشن و بدون تلخی؛ مناسب آجیل و خورش فسنجان.", ["گردو", "مغزها", "فسنجان"], 8_000, Tiers: BulkTiers),
        new("peanut", "بادام‌زمینی شور", "ajil-va-maghzha", 380_000, "بادام‌زمینی شور",
            "بادام‌زمینی بودادهٔ شور با نمک متعادل؛ تنقلات روزانه.", ["بادام زمینی", "آجیل", "تنقلات"], 10_000, Tiers: BulkTiers),
        new("raisin", "کشمش پلویی", "keshmesh-va-mive-khoshk", 390_000, "کشمش پلویی",
            "کشمش پلویی سبز و یکدست؛ شیرینی طبیعی و بدون شکر افزوده.", ["کشمش", "پلو", "خشکبار"], 10_000, Tiers: BulkTiers),
        new("dried-fig", "انجیر خشک", "keshmesh-va-mive-khoshk", 850_000, "انجیر خشک",
            "انجیر خشک درجه‌یک با مغز نرم؛ مناسب پذیرایی و صبحانه.", ["انجیر خشک", "میوه خشک", "خشکبار"], 6_000),
        new("dried-plum", "آلو بخارا", "keshmesh-va-mive-khoshk", 340_000, "آلو بخارا",
            "آلو بخارا با ترشی طبیعی؛ پایهٔ خورش آلو و مربای آلو.", ["آلو بخارا", "میوه خشک", "خورش"], 8_000),
        new("dried-apricot", "برگه زردآلو", "keshmesh-va-mive-khoshk", 620_000, "برگه زردآلو",
            "برگهٔ زردآلو بدون گوگرد و با رنگ طبیعی؛ خوش‌طعم و نرم.", ["برگه زردآلو", "میوه خشک", "خشکبار"], 6_000),
        new("barberry", "زرشک پفکی", "keshmesh-va-mive-khoshk", 480_000, "زرشک پفکی",
            "زرشک پفکی قرمز و دانه‌درشت؛ برای زرشک پلو و مرغ.", ["زرشک", "زرشک پلو", "خشکبار"], 6_000),
        new("mazafati-date", "خرمای مضافتی بم", "khorma-va-toot", 175_000, "خرمای مضافتی بم",
            "خرمای مضافتی بم، نرم و شیره‌دار؛ برای چای و دسر.", ["خرما", "مضافتی", "خشکبار"], 12_000, Tiers: BulkTiers),
        new("dried-mulberry", "توت خشک", "khorma-va-toot", 640_000, "توت خشک",
            "توت خشک سفید با شیرینی طبیعی؛ جایگزین سالم قند.", ["توت خشک", "خشکبار", "چای"], 5_000),
        new("turmeric", "زردچوبه", "advieh-haye-pokht", 190_000, "زردچوبهٔ آسیاب‌شده",
            "زردچوبهٔ آسیاب‌شده با رنگ بالا؛ ادویهٔ پایهٔ همهٔ خورش‌ها.", ["زردچوبه", "ادویه", "خورش"], 4_000),
        new("cinnamon", "دارچین", "advieh-haye-pokht", 430_000, "دارچین چوب و آسیاب‌شده",
            "دارچین خوش‌عطر برای دسر، حلوا و خورش.", ["دارچین", "ادویه", "دسر"], 3_000),
        new("cumin", "زیره سبز", "advieh-haye-pokht", 390_000, "زیره سبز",
            "زیرهٔ سبز تازه‌آسیاب با عطر تند؛ مناسب آش و کته.", ["زیره", "ادویه", "آش"], 3_000),
        new("angelica", "گلپر", "advieh-haye-pokht", 520_000, "گلپر آسیاب‌شده",
            "گلپر خوش‌بو برای آش، ماست و لوبیاپلو.", ["گلپر", "ادویه", "آش"], 2_000),
        new("black-pepper", "فلفل سیاه", "namak-va-felfel", 950_000, "فلفل سیاه آسیاب‌شده",
            "فلفل سیاه تازه‌آسیاب با تندی متعادل؛ طعم نهایی خورش و کباب.", ["فلفل سیاه", "ادویه", "نمک و فلفل"], 2_000),
        new("sumac", "سماق", "namak-va-felfel", 540_000, "سماق",
            "سماق خالص با ترشی طبیعی؛ همراه کباب و سالاد.", ["سماق", "ادویه", "کباب"], 2_000),
        new("sea-salt", "نمک دریا", "namak-va-felfel", 45_000, "نمک دریا",
            "نمک دریا تصفیه‌نشده با دانهٔ متوسط؛ مناسب پخت و سفره.", ["نمک", "نمک دریا"], 20_000, Tiers: BulkTiers)
    ];

    private static readonly PackagedSeed[] PackagedSeeds =
    [
        new("tomato-paste", "رب گوجه‌فرنگی ۸۰۰ گرمی", "roghan-rob-konserv", 185_000, "قوطی رب گوجه‌فرنگی ۸۰۰ گرمی",
            "رب گوجه‌فرنگی غلیظ با گوجهٔ رسیده؛ رنگ و طعم خورش را می‌سازد.", ["رب", "گوجه فرنگی", "خورش"], 48, BundleTiers),
        new("sunflower-oil", "روغن مایع آفتابگردان ۱.۸ لیتری", "roghan-rob-konserv", 335_000, "بطری روغن مایع آفتابگردان",
            "روغن مایع آفتابگردان بدون بو؛ مناسب سرخ‌کردن و پخت روزانه.", ["روغن", "آفتابگردان", "پخت"], 36, BundleTiers),
        new("canned-beans", "کنسرو لوبیا چیتی", "roghan-rob-konserv", 95_000, "کنسرو لوبیا چیتی",
            "کنسرو لوبیا چیتی آماده؛ برای روزهایی که وقت پخت ندارید.", ["کنسرو", "لوبیا", "آماده"], 60, BundleTiers),
        new("kashk", "کشک مایع", "sabzi-khoshk-reshte", 250_000, "ظرف کشک مایع",
            "کشک مایع غلیظ و کم‌نمک؛ همراه آش و کشک بادمجان.", ["کشک", "آش", "لبنیات"], 40, BundleTiers),
        new("saffron", "زعفران سرگل (۱ گرم)", "zaferan", 1_250_000, "ظرف زعفران سرگل یک گرمی",
            "زعفران سرگل با رنگ و عطر بالا؛ یک گرم برای چندین وعده کافی است.", ["زعفران", "سرگل", "ادویه"], 30, BundleTiers)
    ];

    private static readonly BundleSeed[] BundleSeeds =
    [
        new("bundle-ghormeh", "پکیج قورمه‌سبزی", "package-khoresh", 480_000, "پکیج مواد اولیهٔ قورمه‌سبزی",
            "سبزی خشک، لوبیا قرمز، لپه، زردچوبه و رب؛ همهٔ مایهٔ قورمه‌سبزی چهار نفره در یک بسته.",
            ["پکیج", "قورمه سبزی", "خورش"], 40,
            [("ghormeh-herbs", 150), ("red-bean", 250), ("split-pea", 100), ("turmeric", 20), ("tomato-paste", 1)], BundleTiers),
        new("bundle-ash", "پکیج آش رشته", "package-ash", 420_000, "پکیج مواد اولیهٔ آش رشته",
            "نخود، لوبیا چیتی، لپه، رشته آشی، سبزی آش و کشک؛ آش رشتهٔ کامل برای شش نفر.",
            ["پکیج", "آش رشته", "آش"], 40,
            [("chickpea", 150), ("pinto-bean", 150), ("split-pea", 100), ("ash-noodle", 200), ("ash-herbs", 150), ("kashk", 1)], BundleTiers),
        new("bundle-gheymeh", "پکیج قیمه", "package-khoresh", 390_000, "پکیج مواد اولیهٔ قیمه",
            "لپه، رب، زردچوبه و فلفل سیاه؛ قیمهٔ مجلسی بدون خرید قلم‌به‌قلم.",
            ["پکیج", "قیمه", "خورش"], 40,
            [("split-pea", 250), ("tomato-paste", 1), ("turmeric", 20), ("black-pepper", 10)], BundleTiers),
        new("bundle-zereshk-polo", "پکیج زرشک پلو با مرغ", "package-polo", 520_000, "پکیج مواد اولیهٔ زرشک پلو",
            "برنج هاشمی، زرشک پفکی و زعفران سرگل؛ زرشک پلوی مجلسی با طعم یکدست.",
            ["پکیج", "زرشک پلو", "پلو"], 30,
            [("hashemi-rice", 1000), ("barberry", 100), ("saffron", 1)], BundleTiers)
    ];
}

/// <summary>Identifiers created by the seed, keyed by the stable seed key.</summary>
public sealed record CatalogSeedResult(
    IReadOnlyDictionary<string, Guid> ProductIds,
    IReadOnlyDictionary<string, Guid> CategoryIds,
    IReadOnlyDictionary<string, decimal> StockByProduct);
