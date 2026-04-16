using ManagerTAG.data;
using ManagerTAG.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManagerTAG.Controllers;

[Authorize(Roles = "ADMIN")]
public class PermissionsController : Controller
{
    private readonly MyDbContext _context;

    public PermissionsController(MyDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _context.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new PermissionListItemViewModel
            {
                Id = p.Id,
                Name = p.Name
            })
            .ToListAsync();

        return View(items);
    }
}
