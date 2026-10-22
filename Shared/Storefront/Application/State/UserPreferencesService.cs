using System.Globalization;
namespace OnlineShop.Storefront.Application.State;

// Only the non-sensitive theme preference is persisted by the browser theme adapter.
public sealed class UserPreferencesService
{
    public CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("fa-IR");
    public bool IsRtl => Culture.TextInfo.IsRightToLeft;
    public string FormatNumber(decimal value, string format = "N0")
    {
        var result = value.ToString(format, Culture);
        return IsRtl ? result.Replace('0', '۰').Replace('1', '۱').Replace('2', '۲').Replace('3', '۳').Replace('4', '۴').Replace('5', '۵').Replace('6', '۶').Replace('7', '۷').Replace('8', '۸').Replace('9', '۹') : result;
    }
    public string Theme { get; private set; } = "system";
    public event Action? Changed;
    public void SetTheme(string theme)
    {
        if (theme is not ("light" or "dark" or "system")) throw new ArgumentException("Unsupported theme.", nameof(theme));
        if (Theme == theme) return;
        Theme = theme;
        Changed?.Invoke();
    }
    public void SetCulture(string name)
    {
        if (name is not ("en-US" or "fa-IR")) throw new ArgumentException("Unsupported culture.", nameof(name));
        Culture = CultureInfo.GetCultureInfo(name);
        Changed?.Invoke();
    }
}
