using System;
using System.Collections.Generic;

namespace ManagerTAG.data.Entities;

public partial class TeamRole
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public long TeamId { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual Team Team { get; set; } = null!;

    public virtual ICollection<UserTeam> UserTeams { get; set; } = new List<UserTeam>();

    public virtual ICollection<Permission> Permissions { get; set; } = new List<Permission>();
}
