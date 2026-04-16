using ManagerTAG.data;
using ManagerTAG.data.Entities;
using ManagerTAG.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ManagerTAG.Controllers;

[Authorize(Roles = "ADMIN")]
public class TeamsController : Controller
{
    private readonly MyDbContext _context;
    private readonly ILogger<TeamsController> _logger;

    public TeamsController(MyDbContext context, ILogger<TeamsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _context.Teams
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TeamListItemViewModel
            {
                Id = t.Id,
                Name = t.Name,
                DepartmentId = t.DepartmentId,
                DepartmentName = t.Department.Name,
                CreatedAt = t.CreatedAt,
                TeamRoleCount = t.TeamRoles.Count,
                MemberCount = t.UserTeams.Count
            })
            .ToListAsync();

        return View(items);
    }

    [HttpGet]
    public async Task<IActionResult> Details(long id)
    {
        var vm = await BuildTeamDetailsViewModelAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Members(long id)
    {
        var vm = await BuildTeamDetailsViewModelAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Permissions(long id)
    {
        var vm = await BuildTeamDetailsViewModelAsync(id);
        if (vm == null) return NotFound();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create(long? departmentId = null)
    {
        var model = new TeamInputViewModel();
        if (departmentId.HasValue && await DepartmentExistsAsync(departmentId.Value))
        {
            model.DepartmentId = departmentId.Value;
        }
        await PopulateDepartmentOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(TeamInputViewModel model)
    {
        if (!await DepartmentExistsAsync(model.DepartmentId))
        {
            ModelState.AddModelError(nameof(TeamInputViewModel.DepartmentId), "Phòng ban không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDepartmentOptionsAsync(model);
            return View(model);
        }

        var normalized = model.Name.Trim();
        var duplicate = await _context.Teams
            .AsNoTracking()
            .AnyAsync(t => t.DepartmentId == model.DepartmentId && t.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(TeamInputViewModel.Name), "Tên đội nhóm đã tồn tại trong phòng ban này.");
            await PopulateDepartmentOptionsAsync(model);
            return View(model);
        }

        if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId))
        {
            return Unauthorized();
        }

        var entity = new Team
        {
            Name = normalized,
            DepartmentId = model.DepartmentId,
            CreatedBy = currentUserId,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            _context.Teams.Add(entity);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã tạo đội nhóm \"{entity.Name}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Create team failed for name {TeamName}", model.Name);
            ModelState.AddModelError(string.Empty, "Không thể lưu đội nhóm. Vui lòng thử lại.");
            await PopulateDepartmentOptionsAsync(model);
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var team = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id);
        if (team == null)
        {
            return NotFound();
        }

        var model = new TeamInputViewModel
        {
            Id = team.Id,
            Name = team.Name,
            DepartmentId = team.DepartmentId
        };
        await PopulateDepartmentOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, TeamInputViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!await DepartmentExistsAsync(model.DepartmentId))
        {
            ModelState.AddModelError(nameof(TeamInputViewModel.DepartmentId), "Phòng ban không tồn tại.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateDepartmentOptionsAsync(model);
            return View(model);
        }

        var team = await _context.Teams.FirstOrDefaultAsync(t => t.Id == id);
        if (team == null)
        {
            return NotFound();
        }

        var normalized = model.Name.Trim();
        var duplicate = await _context.Teams
            .AsNoTracking()
            .AnyAsync(t => t.Id != id && t.DepartmentId == model.DepartmentId && t.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(TeamInputViewModel.Name), "Tên đội nhóm đã được sử dụng trong phòng ban này.");
            await PopulateDepartmentOptionsAsync(model);
            return View(model);
        }

        try
        {
            team.Name = normalized;
            team.DepartmentId = model.DepartmentId;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật đội nhóm \"{team.Name}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Edit team failed for id {TeamId}", id);
            ModelState.AddModelError(string.Empty, "Không thể cập nhật đội nhóm. Vui lòng thử lại.");
            await PopulateDepartmentOptionsAsync(model);
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        var team = await _context.Teams
            .Include(t => t.TeamRoles)
            .Include(t => t.UserTeams)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (team == null)
        {
            return NotFound();
        }

        if (team.UserTeams.Count > 0 || team.TeamRoles.Count > 0)
        {
            TempData["ErrorMessage"] = $"Không thể xóa đội \"{team.Name}\" vì còn thành viên hoặc vai trò trực thuộc.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var teamName = team.Name;
            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã xóa đội nhóm \"{teamName}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delete team failed for id {TeamId}", id);
            TempData["ErrorMessage"] = "Không thể xóa đội nhóm. Vui lòng thử lại.";
            return RedirectToAction(nameof(Index));
        }
    }

    private async Task PopulateDepartmentOptionsAsync(TeamInputViewModel model)
    {
        model.DepartmentOptions = await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new SelectListItem
            {
                Value = d.Id.ToString(),
                Text = d.Name
            })
            .ToListAsync();
    }

    private Task<bool> DepartmentExistsAsync(long departmentId)
    {
        return _context.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Id == departmentId);
    }

    private async Task<TeamDetailsViewModel?> BuildTeamDetailsViewModelAsync(long id)
    {
        var team = await _context.Teams
            .AsNoTracking()
            .Include(t => t.Department)
            .Include(t => t.TeamRoles)
                .ThenInclude(tr => tr.Permissions)
            .Include(t => t.TeamRoles)
                .ThenInclude(tr => tr.UserTeams)
            .Include(t => t.UserTeams)
                .ThenInclude(ut => ut.User)
            .Include(t => t.UserTeams)
                .ThenInclude(ut => ut.TeamRole)
            .FirstOrDefaultAsync(t => t.Id == id);
        if (team == null)
        {
            return null;
        }

        var roles = team.TeamRoles
            .OrderBy(r => r.Name)
            .Select(r => new TeamRoleDetailsItemViewModel
            {
                Id = r.Id,
                Name = r.Name,
                PermissionTags = r.Permissions
                    .OrderBy(p => p.Name)
                    .Select(p => p.Name)
                    .Take(4)
                    .ToList(),
                MemberCount = r.UserTeams.Count
            })
            .ToList();

        var members = team.UserTeams
            .OrderBy(ut => ut.User.FullName ?? ut.User.Username ?? ut.User.Email)
            .Select(ut => new TeamMemberDetailsItemViewModel
            {
                UserId = ut.UserId,
                UserDisplayName = ut.User.FullName ?? ut.User.Username ?? ut.User.Email,
                UserEmail = ut.User.Email,
                TeamRoleName = ut.TeamRole.Name,
                JoinedAt = ut.JoinedAt
            })
            .ToList();

        var permissions = team.TeamRoles
            .SelectMany(tr => tr.Permissions.Select(p => new { p.Name, RoleName = tr.Name }))
            .GroupBy(x => x.Name)
            .OrderBy(g => g.Key)
            .Select(g => new TeamPermissionDetailsItemViewModel
            {
                PermissionName = g.Key,
                RoleNames = g.Select(x => x.RoleName).Distinct().OrderBy(x => x).ToList()
            })
            .ToList();

        var recentActivities = team.UserTeams
            .OrderByDescending(ut => ut.JoinedAt ?? DateTime.MinValue)
            .Take(5)
            .Select(ut => new TeamRecentActivityItemViewModel
            {
                UserDisplayName = ut.User.FullName ?? ut.User.Username ?? ut.User.Email,
                TeamRoleName = ut.TeamRole.Name,
                JoinedAt = ut.JoinedAt
            })
            .ToList();

        return new TeamDetailsViewModel
        {
            TeamId = team.Id,
            TeamName = team.Name,
            DepartmentName = team.Department.Name,
            MemberCount = team.UserTeams.Select(ut => ut.UserId).Distinct().Count(),
            RoleCount = team.TeamRoles.Count,
            PermissionCount = team.TeamRoles.SelectMany(tr => tr.Permissions).Select(p => p.Id).Distinct().Count(),
            Roles = roles,
            Members = members,
            Permissions = permissions,
            RecentActivities = recentActivities
        };
    }
}
