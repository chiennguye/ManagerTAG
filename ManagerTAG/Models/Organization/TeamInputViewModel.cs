using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ManagerTAG.Models.Organization;

public class TeamInputViewModel
{
    public long Id { get; set; }

    [Required(ErrorMessage = "Tên đội nhóm là bắt buộc.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Tên đội nhóm từ 1 đến 100 ký tự.")]
    [Display(Name = "Tên đội nhóm")]
    public string Name { get; set; } = string.Empty;

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn phòng ban.")]
    [Display(Name = "Phòng ban")]
    public long DepartmentId { get; set; }

    public List<SelectListItem> DepartmentOptions { get; set; } = new();
}
