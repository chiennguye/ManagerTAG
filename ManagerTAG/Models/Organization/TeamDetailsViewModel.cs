namespace ManagerTAG.Models.Organization;

public class TeamDetailsViewModel
{
    public long TeamId { get; set; }

    public string TeamName { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public int MemberCount { get; set; }

    public int RoleCount { get; set; }

    public int PermissionCount { get; set; }

    public IReadOnlyList<TeamRoleDetailsItemViewModel> Roles { get; set; } = Array.Empty<TeamRoleDetailsItemViewModel>();

    public IReadOnlyList<TeamMemberDetailsItemViewModel> Members { get; set; } = Array.Empty<TeamMemberDetailsItemViewModel>();

    public IReadOnlyList<TeamPermissionDetailsItemViewModel> Permissions { get; set; } = Array.Empty<TeamPermissionDetailsItemViewModel>();

    public IReadOnlyList<TeamRecentActivityItemViewModel> RecentActivities { get; set; } = Array.Empty<TeamRecentActivityItemViewModel>();
}

public class TeamRoleDetailsItemViewModel
{
    public long Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public IReadOnlyList<string> PermissionTags { get; set; } = Array.Empty<string>();

    public int MemberCount { get; set; }
}

public class TeamRecentActivityItemViewModel
{
    public string UserDisplayName { get; set; } = string.Empty;

    public string TeamRoleName { get; set; } = string.Empty;

    public DateTime? JoinedAt { get; set; }
}

public class TeamMemberDetailsItemViewModel
{
    public long UserId { get; set; }

    public string UserDisplayName { get; set; } = string.Empty;

    public string UserEmail { get; set; } = string.Empty;

    public string TeamRoleName { get; set; } = string.Empty;

    public DateTime? JoinedAt { get; set; }
}

public class TeamPermissionDetailsItemViewModel
{
    public string PermissionName { get; set; } = string.Empty;

    public IReadOnlyList<string> RoleNames { get; set; } = Array.Empty<string>();
}
