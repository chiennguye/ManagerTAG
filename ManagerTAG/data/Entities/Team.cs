using System;
using System.Collections.Generic;

namespace ManagerTAG.data.Entities;

public partial class Team
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public long DepartmentId { get; set; }

    public long CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Department Department { get; set; } = null!;

    public virtual User CreatedByUser { get; set; } = null!;

    public virtual ICollection<TeamRole> TeamRoles { get; set; } = new List<TeamRole>();

    public virtual ICollection<UserTeam> UserTeams { get; set; } = new List<UserTeam>();
}
