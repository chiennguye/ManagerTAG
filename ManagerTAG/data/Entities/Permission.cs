using System.Collections.Generic;

namespace ManagerTAG.data.Entities;

public partial class Permission
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Role> Roles { get; set; } = new List<Role>();

    public virtual ICollection<TeamRole> TeamRoles { get; set; } = new List<TeamRole>();
}
