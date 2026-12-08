namespace Rag.Blazor.Models;

public class UserInfo
{
    public string GoogleId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string PictureUrl { get; set; } = string.Empty;
    public string IdToken { get; set; } = string.Empty;
    public AuthProvider Provider { get; set; } = AuthProvider.Google;
}
