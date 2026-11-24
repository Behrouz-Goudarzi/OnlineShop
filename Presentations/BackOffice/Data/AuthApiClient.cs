using System.Net.Http.Json;
using OnlineShop.Storefront.Application.State;
using OnlineShop.Storefront.Infrastructure.Api;
namespace BackOffice.Data;
public sealed class AuthApiClient(HttpClient http, AuthSession session, SessionRenewalService? renewal = null)
{
    public async Task<bool> LoginAsync(string email,string password,CancellationToken ct=default){using var response=await http.PostAsJsonAsync("api/auth/login/backoffice",new{email,password},ct);if(!response.IsSuccessStatusCode)return false;var token=await response.Content.ReadFromJsonAsync<Token>(cancellationToken:ct);if(token is null)return false;session.Set(token.AccessToken,token.RefreshToken,token.ExpiresAt);return true;}
    public async Task<string?> RequestOtpAsync(string email,CancellationToken ct=default){using var response=await http.PostAsJsonAsync("api/auth/otp/request",new{email},ct);if(!response.IsSuccessStatusCode)return null;var result=await response.Content.ReadFromJsonAsync<OtpResponse>(cancellationToken:ct);return result?.DevelopmentCode;}
    public async Task<bool> LoginWithOtpAsync(string email,string code,CancellationToken ct=default){using var response=await http.PostAsJsonAsync("api/auth/otp/verify/backoffice",new{email,code},ct);if(!response.IsSuccessStatusCode)return false;var token=await response.Content.ReadFromJsonAsync<Token>(cancellationToken:ct);if(token is null)return false;session.Set(token.AccessToken,token.RefreshToken,token.ExpiresAt);return true;}
    public async Task<bool> UpdateProfileAsync(string displayName,CancellationToken ct=default){using var response=await http.PutAsJsonAsync("api/auth/me",new{displayName},ct);return response.IsSuccessStatusCode;}
    public async Task<bool> ChangePasswordAsync(string currentPassword,string newPassword,CancellationToken ct=default){using var response=await http.PostAsJsonAsync("api/auth/change-password",new{currentPassword,newPassword},ct);return response.IsSuccessStatusCode;}
    public async Task LogoutAsync(CancellationToken ct=default){if(renewal is null){session.Clear();return;}await renewal.SignOutAsync(ct);}
    public void Logout()=>session.Clear();
    private sealed record Token(string AccessToken,string RefreshToken,DateTimeOffset ExpiresAt);
    private sealed record OtpResponse(string Message,string? DevelopmentCode);
}
