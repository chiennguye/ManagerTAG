namespace ManagerTAG.Models.Organization;

public class DepartmentsIndexViewModel
{
    public IReadOnlyList<DepartmentListItemViewModel> Departments { get; init; } = Array.Empty<DepartmentListItemViewModel>();

    public int TotalDepartments { get; init; }

    public int NewDepartmentsThisMonth { get; init; }

    /// <summary>Distinct users assigned to at least one team (org-wide).</summary>
    public int MembersInTeams { get; init; }

    public int CapacitySlots { get; init; } = 160;

    public double FillRatePercent { get; init; }
}

public class DepartmentListItemViewModel
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime? CreatedAt { get; set; }

    public int TeamCount { get; set; }

    /// <summary>Distinct users in teams under this department.</summary>
    public int MemberCount { get; set; }

    public string HeadName { get; set; } = "Chưa gán trưởng phòng";

    public string? HeadAvatarUrl { get; set; }

    public string Description { get; set; } = string.Empty;

    /// <summary>0–3 for icon and accent color rotation.</summary>
    public int CardVariant { get; set; }
}

public class TeamListItemViewModel
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public long DepartmentId { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public DateTime? CreatedAt { get; set; }

    public int TeamRoleCount { get; set; }

    public int MemberCount { get; set; }
}

public class PermissionListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;
}
