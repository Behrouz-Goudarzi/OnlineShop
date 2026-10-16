namespace OnlineShop.Storefront.Application.State;

public sealed class AuthSession
{
    public string? AccessToken { get; private set; }
    public string? RefreshToken { get; private set; }
    public bool IsAuthenticated => !string.IsNullOrWhiteSpace(AccessToken);
    public event Action? Changed;
    public void Set(string accessToken, string refreshToken) { AccessToken = accessToken; RefreshToken = refreshToken; Changed?.Invoke(); }
    public void Clear() { AccessToken = null; RefreshToken = null; Changed?.Invoke(); }
}
