using System;
using System.Collections.Generic;

namespace ManagerTAG.data.Entities;

public partial class User
{
    public long Id { get; set; }

    public string Email { get; set; } = null!;

    public string? Password { get; set; }

    public string? Username { get; set; }

    public string? FullName { get; set; }

    public string? AvatarUrl { get; set; }

    public string? PhoneNumber { get; set; }

    public string? Status { get; set; }

    public DateTime? LastLogin { get; set; }

    public DateTime? CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();

    public virtual ICollection<Role> Roles { get; set; } = new List<Role>();

    public virtual ICollection<Department> CreatedDepartments { get; set; } = new List<Department>();

    public virtual ICollection<Team> CreatedTeams { get; set; } = new List<Team>();

    public virtual ICollection<UserTeam> UserTeams { get; set; } = new List<UserTeam>();
}
