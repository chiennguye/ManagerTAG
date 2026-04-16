using ManagerTAG.data;
using ManagerTAG.data.Entities;
using ManagerTAG.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace ManagerTAG.Controllers;

[Authorize(Roles = "ADMIN")]
public class UserTeamsController : Controller
{
    private readonly MyDbContext _context;
    private readonly ILogger<UserTeamsController> _logger;

    public UserTeamsController(MyDbContext context, ILogger<UserTeamsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await BuildIndexViewModelAsync(new UserTeamAssignInputViewModel());
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Assign(UserTeamAssignInputViewModel form)
    {
        var userExists = await _context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == form.UserId && u.DeletedAt == null);
        if (!userExists)
        {
            ModelState.AddModelError("Form.UserId", "Người dùng không tồn tại hoặc đã bị xóa.");
        }

        var team = await _context.Teams
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == form.TeamId);
        if (team == null)
        {
            ModelState.AddModelError("Form.TeamId", "Đội nhóm không tồn tại.");
        }

        var role = await _context.TeamRoles
            .AsNoTracking()
            .FirstOrDefaultAsync(tr => tr.Id == form.TeamRoleId);
        if (role == null)
        {
            ModelState.AddModelError("Form.TeamRoleId", "Vai trò đội không tồn tại.");
        }
        else if (role.TeamId != form.TeamId)
        {
            ModelState.AddModelError("Form.TeamRoleId", "Vai trò đã chọn không thuộc đội nhóm đã chọn.");
        }

        var duplicate = await _context.UserTeams
            .AsNoTracking()
            .AnyAsync(ut => ut.UserId == form.UserId && ut.TeamId == form.TeamId);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "Người dùng đã được gán vào đội nhóm này.");
        }

        if (!ModelState.IsValid)
        {
            var invalidVm = await BuildIndexViewModelAsync(form);
            return View(nameof(Index), invalidVm);
        }

        var entity = new UserTeam
        {
            UserId = form.UserId,
            TeamId = form.TeamId,
            TeamRoleId = form.TeamRoleId,
            JoinedAt = form.JoinedAt ?? DateTime.UtcNow
        };

        try
        {
            _context.UserTeams.Add(entity);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã thêm người dùng vào đội nhóm.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Assign user {UserId} to team {TeamId} failed", form.UserId, form.TeamId);
            ModelState.AddModelError(string.Empty, "Không thể gán người dùng vào đội nhóm. Vui lòng thử lại.");
            var vm = await BuildIndexViewModelAsync(form);
            return View(nameof(Index), vm);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(long userId, long teamId)
    {
        var userTeam = await _context.UserTeams
            .FirstOrDefaultAsync(ut => ut.UserId == userId && ut.TeamId == teamId);
        if (userTeam == null)
        {
            return NotFound();
        }

        try
        {
            _context.UserTeams.Remove(userTeam);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Đã gỡ người dùng khỏi đội nhóm.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Remove user {UserId} from team {TeamId} failed", userId, teamId);
            TempData["ErrorMessage"] = "Không thể gỡ người dùng khỏi đội nhóm. Vui lòng thử lại.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task<UserTeamsIndexViewModel> BuildIndexViewModelAsync(UserTeamAssignInputViewModel form)
    {
        var assignments = await _context.UserTeams
            .AsNoTracking()
            .Include(ut => ut.User)
            .Include(ut => ut.Team)
                .ThenInclude(t => t.Department)
            .Include(ut => ut.TeamRole)
            .OrderBy(ut => ut.Team.Department.Name)
            .ThenBy(ut => ut.Team.Name)
            .ThenBy(ut => ut.TeamRole.Name)
            .Select(ut => new UserTeamAssignmentListItemViewModel
            {
                UserId = ut.UserId,
                UserDisplayName = ut.User.FullName ?? ut.User.Username ?? ut.User.Email,
                UserEmail = ut.User.Email,
                TeamId = ut.TeamId,
                TeamName = ut.Team.Name,
                DepartmentName = ut.Team.Department.Name,
                TeamRoleId = ut.TeamRoleId,
                TeamRoleName = ut.TeamRole.Name,
                JoinedAt = ut.JoinedAt
            })
            .ToListAsync();

        var userOptions = await _context.Users
            .AsNoTracking()
            .Where(u => u.DeletedAt == null)
            .OrderBy(u => u.FullName ?? u.Username ?? u.Email)
            .Select(u => new SelectListItem
            {
                Value = u.Id.ToString(),
                Text = $"{(u.FullName ?? u.Username ?? u.Email)} ({u.Email})"
            })
            .ToListAsync();

        var teamOptions = await _context.Teams
            .AsNoTracking()
            .OrderBy(t => t.Department.Name)
            .ThenBy(t => t.Name)
            .Select(t => new SelectListItem
            {
                Value = t.Id.ToString(),
                Text = $"{t.Name} ({t.Department.Name})"
            })
            .ToListAsync();

        var teamRoleOptions = await _context.TeamRoles
            .AsNoTracking()
            .OrderBy(tr => tr.Team.Name)
            .ThenBy(tr => tr.Name)
            .Select(tr => new SelectListItem
            {
                Value = tr.Id.ToString(),
                Text = $"{tr.Name} - {tr.Team.Name}"
            })
            .ToListAsync();

        return new UserTeamsIndexViewModel
        {
            Assignments = assignments,
            Form = form,
            UserOptions = userOptions,
            TeamOptions = teamOptions,
            TeamRoleOptions = teamRoleOptions
        };
    }
}
