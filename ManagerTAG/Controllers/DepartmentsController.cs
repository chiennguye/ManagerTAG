using System.Security.Claims;
using ManagerTAG.data;
using ManagerTAG.data.Entities;
using ManagerTAG.Models.Organization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ManagerTAG.Controllers;

[Authorize(Roles = "ADMIN")]
public class DepartmentsController : Controller
{
    private readonly MyDbContext _context;
    private readonly ILogger<DepartmentsController> _logger;

    public DepartmentsController(MyDbContext context, ILogger<DepartmentsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var rows = await _context.Departments
            .AsNoTracking()
            .OrderBy(d => d.Name)
            .Select(d => new
            {
                d.Id,
                d.Name,
                d.Description,
                d.CreatedAt,
                TeamCount = d.Teams.Count,
                HeadName = d.CreatedByUser != null
                    ? (d.CreatedByUser.FullName ?? d.CreatedByUser.Username ?? d.CreatedByUser.Email)
                    : null,
                HeadAvatar = d.CreatedByUser != null ? d.CreatedByUser.AvatarUrl : null
            })
            .ToListAsync();

        var deptIds = rows.Select(r => r.Id).ToList();
        var teamDeptPairs = await _context.Teams
            .AsNoTracking()
            .Where(t => deptIds.Contains(t.DepartmentId))
            .Select(t => new { t.Id, t.DepartmentId })
            .ToListAsync();

        var teamToDept = teamDeptPairs.ToDictionary(t => t.Id, t => t.DepartmentId);
        var allTeamIds = teamDeptPairs.Select(t => t.Id).ToList();

        var memberSets = deptIds.ToDictionary(id => id, _ => new HashSet<long>());
        if (allTeamIds.Count > 0)
        {
            var userTeams = await _context.UserTeams
                .AsNoTracking()
                .Where(ut => allTeamIds.Contains(ut.TeamId))
                .Select(ut => new { ut.UserId, ut.TeamId })
                .ToListAsync();

            foreach (var ut in userTeams)
            {
                if (teamToDept.TryGetValue(ut.TeamId, out var deptId) && memberSets.TryGetValue(deptId, out var set))
                {
                    set.Add(ut.UserId);
                }
            }
        }

        var list = new List<DepartmentListItemViewModel>();
        var variant = 0;
        foreach (var r in rows)
        {
            memberSets.TryGetValue(r.Id, out var set);
            list.Add(new DepartmentListItemViewModel
            {
                Id = r.Id,
                Name = r.Name,
                CreatedAt = r.CreatedAt,
                TeamCount = r.TeamCount,
                MemberCount = set?.Count ?? 0,
                HeadName = string.IsNullOrWhiteSpace(r.HeadName) ? "Chưa gán trưởng phòng" : r.HeadName,
                HeadAvatarUrl = r.HeadAvatar,
                Description = string.IsNullOrWhiteSpace(r.Description) ? string.Empty : r.Description.Trim(),
                CardVariant = variant % 4
            });
            variant++;
        }

        var utcNow = DateTime.UtcNow;
        var startOfMonth = new DateTime(utcNow.Year, utcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var newThisMonth = rows.Count(r => r.CreatedAt >= startOfMonth);

        var membersInTeams = await _context.UserTeams
            .AsNoTracking()
            .Select(ut => ut.UserId)
            .Distinct()
            .CountAsync();

        const int capacity = 160;
        var fill = capacity > 0
            ? Math.Min(100, Math.Round(membersInTeams / (double)capacity * 100, 1, MidpointRounding.AwayFromZero))
            : 0;

        var vm = new DepartmentsIndexViewModel
        {
            Departments = list,
            TotalDepartments = rows.Count,
            NewDepartmentsThisMonth = newThisMonth,
            MembersInTeams = membersInTeams,
            CapacitySlots = capacity,
            FillRatePercent = fill
        };

        return View(vm);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new DepartmentInputViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentInputViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var normalized = model.Name.Trim();
        var duplicate = await _context.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.Name), "Tên phòng ban đã tồn tại.");
            return View(model);
        }

        long? createdBy = null;
        if (long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            createdBy = uid;
        }

        var entity = new Department
        {
            Name = normalized,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow
        };

        try
        {
            _context.Departments.Add(entity);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã tạo phòng ban \"{entity.Name}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Create department failed for name {Name}", model.Name);
            ModelState.AddModelError(string.Empty, "Không thể lưu phòng ban. Vui lòng thử lại.");
            return View(model);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Edit(long id)
    {
        var dept = await _context.Departments
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == id);
        if (dept == null)
        {
            return NotFound();
        }

        var model = new DepartmentInputViewModel
        {
            Id = dept.Id,
            Name = dept.Name,
            Description = dept.Description
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, DepartmentInputViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var dept = await _context.Departments.FirstOrDefaultAsync(d => d.Id == id);
        if (dept == null)
        {
            return NotFound();
        }

        var normalized = model.Name.Trim();
        var duplicate = await _context.Departments
            .AsNoTracking()
            .AnyAsync(d => d.Id != id && d.Name.ToLower() == normalized.ToLower());
        if (duplicate)
        {
            ModelState.AddModelError(nameof(model.Name), "Tên phòng ban đã được sử dụng.");
            return View(model);
        }

        try
        {
            dept.Name = normalized;
            dept.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã cập nhật phòng ban \"{dept.Name}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Edit department failed for id {DepartmentId}", id);
            ModelState.AddModelError(string.Empty, "Không thể cập nhật phòng ban. Vui lòng thử lại.");
            return View(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(long id)
    {
        var dept = await _context.Departments
            .Include(d => d.Teams)
            .FirstOrDefaultAsync(d => d.Id == id);
        if (dept == null)
        {
            return NotFound();
        }

        if (dept.Teams.Count > 0)
        {
            TempData["ErrorMessage"] = $"Không thể xóa phòng ban \"{dept.Name}\" vì còn {dept.Teams.Count} đội nhóm trực thuộc.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var name = dept.Name;
            _context.Departments.Remove(dept);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã xóa phòng ban \"{name}\".";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delete department failed for id {DepartmentId}", id);
            TempData["ErrorMessage"] = "Không thể xóa phòng ban. Vui lòng thử lại.";
            return RedirectToAction(nameof(Index));
        }
    }
}
