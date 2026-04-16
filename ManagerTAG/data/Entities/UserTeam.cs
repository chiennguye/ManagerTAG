using System;

namespace ManagerTAG.data.Entities;

public partial class UserTeam
{
    public long UserId { get; set; }

    public long TeamId { get; set; }

    public long TeamRoleId { get; set; }

    public DateTime? JoinedAt { get; set; }

    public virtual User User { get; set; } = null!;

    public virtual Team Team { get; set; } = null!;

    public virtual TeamRole TeamRole { get; set; } = null!;
}
