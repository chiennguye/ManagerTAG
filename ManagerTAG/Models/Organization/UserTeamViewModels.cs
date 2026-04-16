using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ManagerTAG.Models.Organization;

public class UserTeamAssignmentListItemViewModel
{
    public long UserId { get; set; }

    public string UserDisplayName { get; set; } = string.Empty;

    public string UserEmail { get; set; } = string.Empty;

    public long TeamId { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public long TeamRoleId { get; set; }

    public string TeamRoleName { get; set; } = string.Empty;

    public DateTime? JoinedAt { get; set; }
}

public class UserTeamAssignInputViewModel
{
    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn người dùng.")]
    [Display(Name = "Người dùng")]
    public long UserId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn đội nhóm.")]
    [Display(Name = "Đội nhóm")]
    public long TeamId { get; set; }

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn vai trò đội.")]
    [Display(Name = "Vai trò đội")]
    public long TeamRoleId { get; set; }

    [Display(Name = "Ngày tham gia")]
    public DateTime? JoinedAt { get; set; }
}

public class UserTeamsIndexViewModel
{
    public IReadOnlyList<UserTeamAssignmentListItemViewModel> Assignments { get; init; } = Array.Empty<UserTeamAssignmentListItemViewModel>();

    public UserTeamAssignInputViewModel Form { get; init; } = new();

    public List<SelectListItem> UserOptions { get; init; } = new();

    public List<SelectListItem> TeamOptions { get; init; } = new();

    public List<SelectListItem> TeamRoleOptions { get; init; } = new();
}
