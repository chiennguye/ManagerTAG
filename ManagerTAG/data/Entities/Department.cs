using System;
using System.Collections.Generic;

namespace ManagerTAG.data.Entities;

public partial class Department
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public long? CreatedBy { get; set; }

    public DateTime? CreatedAt { get; set; }

    public virtual User? CreatedByUser { get; set; }

    public virtual ICollection<Team> Teams { get; set; } = new List<Team>();
}
