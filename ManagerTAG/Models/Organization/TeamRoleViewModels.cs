using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ManagerTAG.Models.Organization;

public class TeamRoleListItemViewModel
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public long TeamId { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public int PermissionCount { get; set; }

    public int MemberCount { get; set; }

    public DateTime? CreatedAt { get; set; }
}

public class TeamRoleInputViewModel
{
    public long Id { get; set; }

    [Required(ErrorMessage = "Tên vai trò là bắt buộc.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Tên vai trò từ 1 đến 50 ký tự.")]
    [Display(Name = "Tên vai trò")]
    public string Name { get; set; } = string.Empty;

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn đội nhóm.")]
    [Display(Name = "Đội nhóm")]
    public long TeamId { get; set; }

    public List<SelectListItem> TeamOptions { get; set; } = new();
}
