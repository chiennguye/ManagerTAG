using System.ComponentModel.DataAnnotations;

namespace ManagerTAG.Models.Organization;

public class DepartmentInputViewModel
{
    public long Id { get; set; }

    [Required(ErrorMessage = "Tên phòng ban là bắt buộc.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Tên phòng ban từ 1 đến 100 ký tự.")]
    [Display(Name = "Tên phòng ban")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự.")]
    [Display(Name = "Mô tả")]
    public string? Description { get; set; }
}
