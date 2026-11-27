using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineShop.Services.Content.Domain;
using OnlineShop.Services.Content.Persistence;

namespace OnlineShop.Services.Content.Seeding;

/// <summary>
/// Replaces the editorial content with the real storefront material: recipe stories that end on a
/// cooking package, plus buying guides placed on the home and product pages.
/// </summary>
public static class ContentStorefrontSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IReadOnlyDictionary<string, Guid> productIds,
        CancellationToken cancellationToken = default)
    {
        var db = services.GetRequiredService<ContentDbContext>();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await PurgeAsync(db, cancellationToken);
        await InsertPagesAsync(db, productIds, cancellationToken);
        await InsertStoriesAsync(db, productIds, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task PurgeAsync(ContentDbContext db, CancellationToken cancellationToken)
    {
        foreach (var statement in new[]
                 {
                     "DELETE FROM [StoryProduct];",
                     "DELETE FROM [StorySlide];",
                     "DELETE FROM [Stories];",
                     "DELETE FROM [Pages];"
                 })
        {
            await db.Database.ExecuteSqlRawAsync(statement, cancellationToken);
        }
    }

    private static async Task InsertPagesAsync(ContentDbContext db, IReadOnlyDictionary<string, Guid> productIds,
        CancellationToken cancellationToken)
    {
        var pages = new List<ContentPage>
        {
            Page("چطور حبوبات را درست خیس کنیم؟", "khoondan-hobubat", PagePlacement.Home, 1,
                "خیساندن درست، پخت حبوبات را یکدست می‌کند و نفخ آن را کم می‌کند.",
                """
                <h2>خیساندن، نصف کار پخت است</h2>
                <p>حبوبات را پیش از پخت در آب ولرم و بدون نمک بخیسانید. نمک باعث سخت شدن پوست دانه می‌شود.</p>
                <ul>
                  <li><strong>عدس و لپه:</strong> ۲ تا ۳ ساعت کافی است.</li>
                  <li><strong>نخود و لوبیا:</strong> ۸ تا ۱۲ ساعت، ترجیحاً یک شب کامل.</li>
                  <li><strong>ماش:</strong> ۴ ساعت؛ ماش زودتر می‌پزد.</li>
                </ul>
                <p>آب خیساندن را دور بریزید و حبوبات را با آب تازه بپزید؛ این کار نفخ را کم می‌کند.</p>
                """),
            Page("راهنمای خرید زعفران اصل", "rahnama-zaferan", PagePlacement.Home, 2,
                "سه نشانهٔ ساده برای تشخیص زعفران سرگل اصل از زعفران رنگی‌شده.",
                """
                <h2>زعفران اصل را از کجا بشناسیم؟</h2>
                <p>زعفران سرگل، رشته‌های قرمز تیره و یکدست دارد و بوی عسل و علف تازه می‌دهد.</p>
                <ul>
                  <li>در آب گرم به‌آرامی رنگ می‌دهد؛ رنگ زعفران تقلبی بلافاصله و یکنواخت پخش می‌شود.</li>
                  <li>بین انگشتان نباید پودر شود یا رنگ دست را بگیرد.</li>
                  <li>یک گرم زعفران برای چندین وعده کافی است؛ قیمت غیرواقعی ارزان، نشانهٔ تقلب است.</li>
                </ul>
                <p>زعفران را در ظرف دربسته، دور از نور و در جای خشک نگه دارید.</p>
                """),
            Page("نگهداری خشکبار در خانه", "negahdari-khoshkbar", PagePlacement.Home, 3,
                "با چند قاعدهٔ ساده، آجیل و میوهٔ خشک تا ماه‌ها تازه می‌ماند.",
                """
                <h2>خشکبار تازه را چطور نگه داریم؟</h2>
                <ul>
                  <li>آجیل و مغزها را در ظرف شیشه‌ای دربسته و در یخچال نگه دارید.</li>
                  <li>مغزها را برای نگهداری طولانی در فریزر بگذارید؛ طعم آن‌ها حفظ می‌شود.</li>
                  <li>خرما و کشمش را جدا از ادویه‌جات نگه دارید تا بو نگیرند.</li>
                  <li>هر بسته را پس از باز کردن، در ظرف دربسته منتقل کنید.</li>
                </ul>
                """),
            Page("راهنمای پخت برنج هاشمی", "rahnamaye-pokht-berenj-hashemi", PagePlacement.Product, 1,
                "دم‌کشیدن برنج هاشمی بدون شفته و با دانه‌های بلند.",
                """
                <h2>پخت برنج هاشمی</h2>
                <ol>
                  <li>برنج را دو ساعت با نمک خیس کنید.</li>
                  <li>در آب جوش با نمک بپزید تا دانه‌ها نرم شوند اما مغزشان سفت بماند.</li>
                  <li>آبکش کنید و با روغن و کمی زعفران دم بگذارید.</li>
                </ol>
                <p>حرارت کم و پارچهٔ تمیز، کلید دم کشیدن یکدست است.</p>
                """,
                productIds["hashemi-rice"]),
            Page("چطور زعفران را دم کنیم؟", "dam-kardan-zaferan", PagePlacement.Product, 2,
                "روش درست دم‌کردن زعفران برای بیشترین رنگ و عطر.",
                """
                <h2>دم‌کردن زعفران</h2>
                <p>زعفران را بسایید و با آب گرم (نه جوش) مخلوط کنید. ۲۰ دقیقه در ظرف دربسته بگذارید.</p>
                <p>برای پلو، کمی زعفران دم‌کرده را روی برنج بدهید و بقیه را برای تزیین نگه دارید.</p>
                """,
                productIds["saffron"]),
            Page("نگهداری آجیل تازه", "negahdari-ajil", PagePlacement.Product, 3,
                "آجیل را از هوا، نور و رطوبت دور نگه دارید.",
                """
                <h2>آجیل تازه بماند</h2>
                <p>آجیل را در ظرف دربسته و در یخچال نگه دارید. برای مصرف بیش از یک ماه، فریزر بهترین گزینه است.</p>
                <p>اگر بوی ماندگی حس کردید، آجیل را مصرف نکنید؛ مغزهای کهنه طعم کل بسته را خراب می‌کنند.</p>
                """,
                productIds["mixed-nuts"])
        };

        db.Pages.AddRange(pages);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static ContentPage Page(string title, string slug, PagePlacement placement, int sortOrder,
        string summary, string body, Guid? productId = null)
    {
        var page = ContentPage.Create(title, slug, ContentKind.Page, body.Trim(), summary,
            $"/Uploads/seed/category-{(placement == PagePlacement.Home ? "khavar-o-bar" : "advieh-jat")}.svg",
            $"{title} | حبوبات و خواربار تازه", summary, placement, productId, featured: placement == PagePlacement.Home,
            sortOrder: sortOrder);
        page.Publish();
        return page;
    }

    private static async Task InsertStoriesAsync(ContentDbContext db, IReadOnlyDictionary<string, Guid> productIds,
        CancellationToken cancellationToken)
    {
        var stories = new List<Story>
        {
            Story1(productIds),
            Story2(productIds),
            Story3(productIds),
            Story4(productIds)
        };

        db.Stories.AddRange(stories);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Story Story1(IReadOnlyDictionary<string, Guid> productIds)
    {
        const string slug = "ghormeh-sabzi";
        var story = Story.Create("قورمه‌سبزی جاافتاده در ۵ قدم", slug,
            "از خیساندن حبوبات تا روغن افتادن خورش؛ همهٔ مواد لازم را یک‌جا بخرید.",
            $"/Uploads/seed/story-{slug}-cover.svg", musicUrl: null, sortOrder: 1);
        story.ReplaceSlides(
        [
            Slide(slug, 1, "سبزی را بشویید", "سبزی خشک قورمه‌سبزی را ۱۰ دقیقه در آب ولرم خیس کنید."),
            Slide(slug, 2, "حبوبات را آماده کنید", "لوبیا قرمز و لپه را از شب قبل خیس کنید تا نفخ آن گرفته شود."),
            Slide(slug, 3, "پیاز و گوشت", "پیاز را طلایی کنید و گوشت را با زردچوبه تفت دهید."),
            Slide(slug, 4, "رب و لیمو", "رب را جدا تفت دهید و با لیمو عمانی به قابلمه برگردانید."),
            Slide(slug, 5, "دم کشیدن", "دو ساعت با حرارت کم بپزید تا روغن روی خورش بیفتد.")
        ]);
        story.ReplaceProducts(
        [
            productIds["bundle-ghormeh"], productIds["ghormeh-herbs"], productIds["red-bean"],
            productIds["split-pea"], productIds["turmeric"], productIds["tomato-paste"]
        ]);
        story.Publish();
        return story;
    }

    private static Story Story2(IReadOnlyDictionary<string, Guid> productIds)
    {
        const string slug = "ash-reshte";
        var story = Story.Create("آش رشته غلیظ و جاافتاده", slug,
            "آشی که لعاب بیندازد و رشته‌اش کش نیاید؛ با پکیج آش رشته و کشک مایع.",
            $"/Uploads/seed/story-{slug}-cover.svg", musicUrl: null, sortOrder: 2);
        story.ReplaceSlides(
        [
            Slide(slug, 1, "حبوبات آش", "نخود، لوبیا و لپه را جدا بپزید تا لعاب آش یکدست شود."),
            Slide(slug, 2, "سبزی آش", "سبزی خشک آش را در آب جوش بریزید و کف آن را بگیرید."),
            Slide(slug, 3, "رشته آشی", "رشته را در آب جدا بجوشانید تا آش شور و چسبنده نشود."),
            Slide(slug, 4, "کشک و پیاز داغ", "کشک را با پیاز داغ و نعناع داغ روی آش بریزید.")
        ]);
        story.ReplaceProducts(
        [
            productIds["bundle-ash"], productIds["chickpea"], productIds["pinto-bean"],
            productIds["ash-noodle"], productIds["ash-herbs"], productIds["kashk"]
        ]);
        story.Publish();
        return story;
    }

    private static Story Story3(IReadOnlyDictionary<string, Guid> productIds)
    {
        const string slug = "gheymeh-majlesi";
        var story = Story.Create("قیمه مجلسی با لپه طلایی", slug,
            "لپهٔ سرخ‌شده و رب تفت‌خورده، تفاوت قیمهٔ مجلسی است.",
            $"/Uploads/seed/story-{slug}-cover.svg", musicUrl: null, sortOrder: 3);
        story.ReplaceSlides(
        [
            Slide(slug, 1, "لپه طلایی", "لپه را در روغن کم‌حرارت تفت دهید تا بوی خامی بگیرد."),
            Slide(slug, 2, "گوشت و پیاز", "گوشت خورشی را با پیاز و زردچوبه تفت دهید."),
            Slide(slug, 3, "رب و ادویه", "رب و فلفل سیاه را اضافه کنید و چند دقیقه تفت دهید."),
            Slide(slug, 4, "سیب‌زمینی سرخ‌شده", "سیب‌زمینی خلالی را جدا سرخ کنید و روی قیمه بگذارید.")
        ]);
        story.ReplaceProducts(
        [
            productIds["bundle-gheymeh"], productIds["split-pea"], productIds["tomato-paste"],
            productIds["turmeric"], productIds["black-pepper"]
        ]);
        story.Publish();
        return story;
    }

    private static Story Story4(IReadOnlyDictionary<string, Guid> productIds)
    {
        const string slug = "zereshk-polo";
        var story = Story.Create("زرشک پلو با مرغ زعفرانی", slug,
            "برنج هاشمی، زرشک پفکی و زعفران سرگل؛ پلوی مجلسی بدون خرید قلم‌به‌قلم.",
            $"/Uploads/seed/story-{slug}-cover.svg", musicUrl: null, sortOrder: 4);
        story.ReplaceSlides(
        [
            Slide(slug, 1, "برنج را خیس کنید", "برنج هاشمی را دو ساعت خیس کنید تا دانه‌ها بلند بمانند."),
            Slide(slug, 2, "زعفران دم‌کرده", "زعفران سرگل را در آب گرم دم کنید و روی برنج بدهید."),
            Slide(slug, 3, "زرشک پفکی", "زرشک را با کره و کمی شکر چند ثانیه تفت دهید."),
            Slide(slug, 4, "دم کشیدن", "با حرارت کم و پارچهٔ تمیز برنج را دم کنید.")
        ]);
        story.ReplaceProducts(
        [
            productIds["bundle-zereshk-polo"], productIds["hashemi-rice"], productIds["barberry"],
            productIds["saffron"]
        ]);
        story.Publish();
        return story;
    }

    private static StorySlideDraft Slide(string slug, int index, string caption, string detail) =>
        new(StorySlideKind.Image, $"/Uploads/seed/story-{slug}-{index}.svg", $"{caption} — {detail}", 6);
}
