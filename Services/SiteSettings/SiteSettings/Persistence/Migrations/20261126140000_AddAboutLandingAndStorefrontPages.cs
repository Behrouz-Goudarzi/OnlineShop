using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OnlineShop.Services.SiteSettings.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAboutLandingAndStorefrontPages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AboutBody",
                table: "Settings",
                type: "nvarchar(max)",
                maxLength: 20000,
                nullable: true,
                defaultValue: "<p>فروشگاه ما از یک ایدهٔ ساده شروع شد: خرید حبوبات، خشکبار و ادویه نباید حدس و گمان داشته باشد. هر کیلو باید همان چیزی باشد که می‌بینید، با قیمتی که از قبل می‌دانید.</p>\n<h2>از منبع تا بسته‌بندی</h2>\n<p>حبوبات و خشکبار را از کشاورزان و عمده‌فروش‌های شناخته‌شده تهیه می‌کنیم، پیش از بسته‌بندی نمونه‌ها را از نظر بو، رنگ، اندازهٔ دانه و میزان ناخالصی بررسی می‌کنیم و بسته‌ها را در بسته‌بندی محافظ و قابل بستن می‌فرستیم.</p>\n<h2>چرا گرمی می‌فروشیم؟</h2>\n<p>چون هر آشپزخانه اندازهٔ خودش را دارد. می‌توانید ۲۵۰ گرم زعفران‌دار یا ۵ کیلو عدس سفارش دهید؛ قیمت بر پایهٔ هر کیلو محاسبه می‌شود و جمع سبد پیش از پرداخت کامل مشخص است.</p>");

            migrationBuilder.AddColumn<string>(
                name: "AboutHeroImageUrl",
                table: "Settings",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AboutHighlights",
                table: "Settings",
                type: "nvarchar(4000)",
                maxLength: 4000,
                nullable: true,
                defaultValue: "🌾|انتخاب از منبع|حبوبات و خشکبار از کشاورز و عمده‌فروش معتبر، با بررسی نمونه پیش از بسته‌بندی.\n⚖️|فروش گرمی و کیلویی|هر مقدار که لازم دارید؛ قیمت بر پایهٔ هر کیلو و وزن دقیق.\n🚚|ارسال محافظت‌شده|بسته‌بندی مقاوم و ارسال به سراسر ایران.\n🔎|قیمت شفاف|قیمت هر کیلو، وزن و جمع سبد پیش از پرداخت مشخص است.");

            migrationBuilder.AddColumn<string>(
                name: "AboutSubtitle",
                table: "Settings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true,
                defaultValue: "حبوبات، خشکبار و ادویه‌های تازه را با وزن دقیق و قیمت شفاف به آشپزخانهٔ شما می‌رسانیم.");

            migrationBuilder.AddColumn<string>(
                name: "AboutTitle",
                table: "Settings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true,
                defaultValue: "دربارهٔ ما");

            migrationBuilder.UpdateData(
                table: "Settings",
                keyColumn: "Id",
                keyValue: new Guid("00000000-0000-0000-0000-000000000001"),
                columns: new[] { "AboutBody", "AboutHighlights", "AboutSubtitle", "AboutTitle" },
                values: new object[]
                {
                    "<p>فروشگاه ما از یک ایدهٔ ساده شروع شد: خرید حبوبات، خشکبار و ادویه نباید حدس و گمان داشته باشد. هر کیلو باید همان چیزی باشد که می‌بینید، با قیمتی که از قبل می‌دانید.</p>\n<h2>از منبع تا بسته‌بندی</h2>\n<p>حبوبات و خشکبار را از کشاورزان و عمده‌فروش‌های شناخته‌شده تهیه می‌کنیم، پیش از بسته‌بندی نمونه‌ها را از نظر بو، رنگ، اندازهٔ دانه و میزان ناخالصی بررسی می‌کنیم و بسته‌ها را در بسته‌بندی محافظ و قابل بستن می‌فرستیم.</p>\n<h2>چرا گرمی می‌فروشیم؟</h2>\n<p>چون هر آشپزخانه اندازهٔ خودش را دارد. می‌توانید ۲۵۰ گرم زعفران‌دار یا ۵ کیلو عدس سفارش دهید؛ قیمت بر پایهٔ هر کیلو محاسبه می‌شود و جمع سبد پیش از پرداخت کامل مشخص است.</p>",
                    "🌾|انتخاب از منبع|حبوبات و خشکبار از کشاورز و عمده‌فروش معتبر، با بررسی نمونه پیش از بسته‌بندی.\n⚖️|فروش گرمی و کیلویی|هر مقدار که لازم دارید؛ قیمت بر پایهٔ هر کیلو و وزن دقیق.\n🚚|ارسال محافظت‌شده|بسته‌بندی مقاوم و ارسال به سراسر ایران.\n🔎|قیمت شفاف|قیمت هر کیلو، وزن و جمع سبد پیش از پرداخت مشخص است.",
                    "حبوبات، خشکبار و ادویه‌های تازه را با وزن دقیق و قیمت شفاف به آشپزخانهٔ شما می‌رسانیم.",
                    "دربارهٔ ما"
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AboutBody", table: "Settings");
            migrationBuilder.DropColumn(name: "AboutHeroImageUrl", table: "Settings");
            migrationBuilder.DropColumn(name: "AboutHighlights", table: "Settings");
            migrationBuilder.DropColumn(name: "AboutSubtitle", table: "Settings");
            migrationBuilder.DropColumn(name: "AboutTitle", table: "Settings");
        }
    }
}
