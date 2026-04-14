using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ManagerTAG.Models.Auth;

public class EditAccountViewModel
{
    public long Id { get; set; }

    [Required(ErrorMessage = "Email là bắt buộc.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tên đăng nhập là bắt buộc.")]
    public string Username { get; set; } = string.Empty;

    public string? FullName { get; set; }
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Trạng thái là bắt buộc.")]
    public string Status { get; set; } = "ACTIVE";

    public string? AvatarUrl { get; set; }
    public IFormFile? AvatarFile { get; set; }

    public string? NewPassword { get; set; }
    public string? ConfirmNewPassword { get; set; }

    public List<int> SelectedRoleId { get; set; } = new();
}
