namespace ManagerTAG.Models.Auth;

public class AccountListItemViewModel
{
    public long Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? FullName { get; set; }
    public string? Status { get; set; }
    public DateTime? CreatedAt { get; set; }
    public string RoleSummary { get; set; } = string.Empty;
}
