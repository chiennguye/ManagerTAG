using ManagerTAG.data;
using ManagerTAG.data.Entities;
using ManagerTAG.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ManagerTAG.Controllers;

[Authorize(Roles = "ADMIN")]
public class TeamRolesController : Controller
{
    private readonly MyDbContext _context;
    private readonly ILogger<TeamRolesController> _logger;

    public TeamRolesController(MyDbContext context, ILogger<TeamRolesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _context.TeamRoles
            .AsNoTracking()
            .OrderBy(tr => tr.Team.Name)
            .ThenBy(tr => tr.Name)
            .Select(tr => new TeamRoleListItemViewModel
            {
                Id = tr.Id,
                Name = tr.Name,
                TeamId = tr.TeamId,
                TeamName = tr.Team.Name,
                PermissionCount = tr.Permissions.Count,
                MemberCount = tr.UserTeams.Count,
                CreatedAt = tr.CreatedAt
            })
            .ToListAsync();

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Create(long? teamId = null, string? returnUrl = null)
    {
        var model = new TeamRoleInputViewModel();
        if (teamId.HasValue && await TeamExistsAsync(teamId.Value))
        {
            model.TeamId = teamId.Value;
        }
        await PopulateTeamOptionsAsync(model);
        ViewData["ReturnUrl"] = returnUrl;
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TeamRoleInputViewModel model, string? returnUrl = null)
    {
        if (!await TeamExistsAsync(model.TeamId))
        {
            ModelState.AddModelError(nameof(TeamRoleInputViewModel.TeamId), "Đội nhóm không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateTeamOptionsAsync(model);
            return View(model);
        }

        var normalized = model.Name.Trim();
        var duplicate = await _context.TeamRoles
            .AsNoTracking()
            .AnyAsync(tr => tr.TeamId == model.TeamId && tr.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(TeamRoleInputViewModel.Name), "Vai trò này đã tồn tại trong đội nhóm đã chọn.");
            await PopulateTeamOptionsAsync(model);
            return View(model);
        }

        var entity = new TeamRole
        {
            Name = normalized,
            TeamId = model.TeamId,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            _context.TeamRoles.Add(entity);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã tạo vai trò đội nhóm \"{entity.Name}\".";
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Create team role failed for name {RoleName}", model.Name);
            ModelState.AddModelError(string.Empty, "Không thể lưu vai trò đội nhóm. Vui lòng thử lại.");
            await PopulateTeamOptionsAsync(model);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var role = await _context.TeamRoles
            .AsNoTracking()
            .FirstOrDefaultAsync(tr => tr.Id == id);
        if (role == null)
        {
            return NotFound();
        }

        var model = new TeamRoleInputViewModel
        {
            Id = role.Id,
            Name = role.Name,
            TeamId = role.TeamId
        };
        await PopulateTeamOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, TeamRoleInputViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!await TeamExistsAsync(model.TeamId))
        {
            ModelState.AddModelError(nameof(TeamRoleInputViewModel.TeamId), "Đội nhóm không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateTeamOptionsAsync(model);
            return View(model);
        }

        var role = await _context.TeamRoles.FirstOrDefaultAsync(tr => tr.Id == id);
        if (role == null)
        {
            return NotFound();
        }

        var normalized = model.Name.Trim();
        var duplicate = await _context.TeamRoles
            .AsNoTracking()
            .AnyAsync(tr => tr.Id != id && tr.TeamId == model.TeamId && tr.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(TeamRoleInputViewModel.Name), "Vai trò này đã được sử dụng trong đội nhóm đã chọn.");
            await PopulateTeamOptionsAsync(model);
            return View(model);
        }

        try
        {
            role.Name = normalized;
            role.TeamId = model.TeamId;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật vai trò đội nhóm \"{role.Name}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Edit team role failed for id {RoleId}", id);
            ModelState.AddModelError(string.Empty, "Không thể cập nhật vai trò đội nhóm. Vui lòng thử lại.");
            await PopulateTeamOptionsAsync(model);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        var role = await _context.TeamRoles
            .Include(tr => tr.UserTeams)
            .Include(tr => tr.Permissions)
            .FirstOrDefaultAsync(tr => tr.Id == id);
        if (role == null)
        {
            return NotFound();
        }

        if (role.UserTeams.Count > 0 || role.Permissions.Count > 0)
        {
            TempData["ErrorMessage"] = $"Không thể xóa vai trò \"{role.Name}\" vì còn thành viên hoặc quyền hạn liên kết.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var roleName = role.Name;
            _context.TeamRoles.Remove(role);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã xóa vai trò đội nhóm \"{roleName}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delete team role failed for id {RoleId}", id);
            TempData["ErrorMessage"] = "Không thể xóa vai trò đội nhóm. Vui lòng thử lại.";
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task PopulateTeamOptionsAsync(TeamRoleInputViewModel model)
    {
        model.TeamOptions = await _context.Teams
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.Name} ({t.Department.Name})"
            })
            .ToListAsync();
    }

    private Task<bool> TeamExistsAsync(long teamId)
    {
        return _context.Teams
            .AsNoTracking()
            .AnyAsync(t => t.Id == teamId);
    }
}
