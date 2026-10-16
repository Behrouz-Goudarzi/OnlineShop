using System.ComponentModel.DataAnnotations;
using OnlineShop.Storefront.Components.Admin;
using OnlineShop.Storefront.Components.UI;

namespace BackOffice.Data;

public sealed record ProductRow(string Id, string Name, string Category, decimal Price, int Stock, bool Active);
public sealed record OrderRow(string Id, string Customer, DateOnly Date, decimal Total, int Items, string Status);
public sealed record CustomerRow(string Id, string Name, string Segment, int Orders, decimal Spent, string Joined);
public sealed class ProductEditor {
    public string? Id { get; set; }
    [Required(ErrorMessage = "نام محصول را وارد کنید"), MaxLength(100)] public string Name { get; set; } = "";
    [Required(ErrorMessage = "دسته را انتخاب کنید")] public string Category { get; set; } = "میوه و سبزی";
    [Range(0, 100000000, ErrorMessage = "قیمت باید بین صفر و صد میلیون باشد")] public decimal Price { get; set; }
    [Range(0, 1000000, ErrorMessage = "موجودی باید بین صفر و یک میلیون باشد")] public int Stock { get; set; }
    public bool Active { get; set; } = true;
}
public sealed class ShopSettings {
    [Required(ErrorMessage = "نام فروشگاه را وارد کنید"), MaxLength(60)] public string Name { get; set; } = "نوا استور";
    [Required(ErrorMessage = "عنوان پنل را وارد کنید"), MaxLength(80)] public string Caption { get; set; } = "مرکز کنترل فروشگاه";
    [Range(0, 1000)] public int LowStockThreshold { get; set; } = 12;
    public bool ShowStockAlerts { get; set; } = true;
}
/// <summary>Host-only demonstration data. Nothing is persisted, authenticated or sent to a server.</summary>
public sealed class BackOfficeDemoStore
{
    public event Action? Changed;
    public ShopSettings Settings { get; private set; } = new();
    public DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.Today);
    public IReadOnlyList<ProductRow> Products => products;
    public IReadOnlyList<OrderRow> Orders => orders;
    private readonly List<ProductRow> products = [
        new("PRD-001","آووکادو تازه","میوه و سبزی",185000,48,true),new("PRD-002","شیر ارگانیک","لبنیات",72000,8,true),
        new("PRD-003","نان خمیرترش","نان و غلات",95000,26,true),new("PRD-004","گوجه گیلاسی","میوه و سبزی",88000,64,true),
        new("PRD-005","قهوه عربیکا","نوشیدنی",420000,7,true),new("PRD-006","عسل طبیعی","مواد غذایی",360000,32,true),
        new("PRD-007","پنیر تازه","لبنیات",125000,0,false),new("PRD-008","آب پرتقال","نوشیدنی",98000,35,true),
        new("PRD-009","جو دوسر","نان و غلات",110000,58,true),new("PRD-010","روغن زیتون","مواد غذایی",285000,11,true),
        new("PRD-011","سیب سبز","میوه و سبزی",75000,92,true),new("PRD-012","چای سبز","نوشیدنی",145000,24,true)];
    private readonly List<OrderRow> orders;
    private int productSequence = 12;
    public static readonly SfOption[] Categories = [new("میوه و سبزی","میوه و سبزی"),new("لبنیات","لبنیات"),new("نان و غلات","نان و غلات"),new("نوشیدنی","نوشیدنی"),new("مواد غذایی","مواد غذایی")];
    public static readonly SfOption[] Statuses = [new("در انتظار","در انتظار"),new("در حال پردازش","در حال پردازش"),new("ارسال شده","ارسال شده"),new("تحویل شده","تحویل شده"),new("لغو شده","لغو شده")];
    public IReadOnlyList<CustomerRow> Customers { get; } = Enumerable.Range(1,16).Select(i => new CustomerRow($"CUS-{i:000}",$"مشتری نمونه {i:00}",i % 3 == 0 ? "وفادار" : "عادی",i * 3,(i * 3 + 1) * 185000m,"۱۴۰۵ / ۰۷")).ToArray();
    public IReadOnlyList<AdminActivity> Activities { get; } = [
        new("سفارش نمونه ثبت شد","سفارش #۱۰۴۸ در صف بررسی قرار گرفت.","۲ دقیقه پیش","receipt","cyan"),
        new("موجودی نیاز به بررسی دارد","قهوه عربیکا به آستانهٔ هشدار رسیده است.","۱۲ دقیقه پیش","package","pink"),
        new("پردازش نمایشی تکمیل شد","گزارش روزانه آمادهٔ مشاهده است.","۲۵ دقیقه پیش","chart","violet"),
        new("محصول تازه اضافه شد","یک محصول نمونه به ویترین اضافه شد.","۴۲ دقیقه پیش","plus","lime")];
    public BackOfficeDemoStore() {
        orders = Enumerable.Range(0,48).Select(i => new OrderRow($"ORD-{1048-i}",$"مشتری نمونه {i%16+1:00}",Today.AddDays(-i%28),(3+i%7)*185000m,2+i%6,Statuses[i%Statuses.Length].Value)).ToList();
    }
    public int LowStockCount => products.Count(p => p.Stock <= Settings.LowStockThreshold);
    public void SaveProduct(ProductEditor model) {
        Validator.ValidateObject(model,new ValidationContext(model),true);
        if (!Categories.Any(c => c.Value == model.Category)) throw new ValidationException("دسته معتبر نیست.");
        var index = model.Id is null ? -1 : products.FindIndex(p => p.Id == model.Id);
        if (model.Id is not null && index < 0) throw new InvalidOperationException("محصول پیدا نشد.");
        var id = model.Id ?? $"PRD-{++productSequence:000}";
        var product = new ProductRow(id,model.Name.Trim(),model.Category,model.Price,model.Stock,model.Active);
        if (index < 0) products.Insert(0,product); else products[index] = product;
        Changed?.Invoke();
    }
    public void AdjustStock(string id,int delta) {
        var index = products.FindIndex(p => p.Id == id);
        if (index < 0) throw new InvalidOperationException("محصول پیدا نشد.");
        var next = (long)products[index].Stock + delta;
        if (next is < 0 or > 1000000) throw new ValidationException("موجودی نهایی باید بین صفر و یک میلیون باشد.");
        products[index] = products[index] with { Stock = (int)next };
        Changed?.Invoke();
    }
    public void SetOrderStatus(string id,string status) {
        if (!Statuses.Any(s => s.Value == status)) throw new ValidationException("وضعیت معتبر نیست.");
        var index = orders.FindIndex(o => o.Id == id);
        if (index < 0) throw new InvalidOperationException("سفارش پیدا نشد.");
        orders[index] = orders[index] with { Status = status }; Changed?.Invoke();
    }
    public void SaveSettings(ShopSettings settings) {
        Validator.ValidateObject(settings,new ValidationContext(settings),true);
        Settings = new() { Name=settings.Name.Trim(),Caption=settings.Caption.Trim(),LowStockThreshold=settings.LowStockThreshold,ShowStockAlerts=settings.ShowStockAlerts };
        Changed?.Invoke();
    }
    public static string Money(decimal amount) => amount.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("fa-IR"));
    public static string Tone(string status) => status switch { "تحویل شده" => "success", "لغو شده" => "danger", "ارسال شده" => "info", _ => "warning" };
    public static ProductEditor Edit(ProductRow p) => new() { Id=p.Id,Name=p.Name,Category=p.Category,Price=p.Price,Stock=p.Stock,Active=p.Active };
    public IReadOnlyList<SfChartSeries> RevenueSeries(int days) => [new("فروش نمونه",Enumerable.Range(0,days).Select(i => {
        var day = Today.AddDays(i-days+1); return new SfChartPoint(day.ToString("MM/dd"),(double)orders.Where(o=>o.Date == day && o.Status != "لغو شده").Sum(o=>o.Total)/1000000,i);
    }).ToArray(),"var(--neon-cyan)")];
    public IReadOnlyList<SfChartSeries> CategorySeries => [new("موجودی",Categories.Select(c=>new SfChartPoint(c.Label,products.Where(p=>p.Category == c.Value).Sum(p=>p.Stock))).ToArray())];
}

