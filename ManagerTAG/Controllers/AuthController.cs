using ManagerTAG.data.Entities;
using ManagerTAG.Models.Auth;
using ManagerTAG.data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;

namespace ManagerTAG.Controllers
{
    public class AuthController : Controller
    {
        private const string RefreshTokenCookieName = "mtag_refresh_token";
        private static readonly TimeSpan RefreshTokenTtl = TimeSpan.FromDays(30);

        private readonly MyDbContext _context;
        private readonly ILogger<AuthController> _logger;
        private readonly IWebHostEnvironment _env;

        public AuthController(MyDbContext context, ILogger<AuthController> logger, IWebHostEnvironment env)
        {
            _context = context;
            _logger = logger;
            _env = env;
        }
        
        // Populate role options for create form
        private void PopulateRoleSelectList()
        {
            ViewBag.RoleOptions = _context.Roles
                .AsNoTracking()
                .OrderBy(r => r.Name)
                .Select(r => new SelectListItem { Value = r.Id.ToString(), Text = r.Name })
                .ToList();
        }

        // Populate status options for create and edit forms
        private static readonly HashSet<string> AllowedUserStatuses = new(StringComparer.OrdinalIgnoreCase)
        {
            "ACTIVE", "LOCKED", "PENDING", "DELETED"
        };

        private void PopulateStatusSelectList()
        {
            ViewBag.StatusOptions = new List<SelectListItem>
            {
                new() { Value = "ACTIVE", Text = "Đang hoạt động" },
                new() { Value = "LOCKED", Text = "Đã khóa" },
                new() { Value = "PENDING", Text = "Chờ kích hoạt" },
                new() { Value = "DELETED", Text = "Đã xóa (trạng thái)" }
            };
        }
        // upload avatar
        private async Task<(bool Ok, string? ErrorMessage, string? AvatarUrl)> ResolveAvatarForSaveAsync(
            IFormFile? avatarFile,
            string? avatarUrlFromForm)
        {
            var resolved = string.IsNullOrWhiteSpace(avatarUrlFromForm) ? null : avatarUrlFromForm.Trim();
            if (avatarFile is not { Length: > 0 })
            {
                return (true, null, resolved);
            }

            if (string.IsNullOrEmpty(_env.WebRootPath))
            {
                return (false, "Không thể lưu ảnh: thư mục web chưa được cấu hình.", null);
            }

            const long maxAvatarBytes = 2 * 1024 * 1024;
            if (avatarFile.Length > maxAvatarBytes)
            {
                return (false, "Ảnh đại diện tối đa 2MB.", null);
            }

            var ext = Path.GetExtension(avatarFile.FileName).ToLowerInvariant();
            var allowedExt = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".webp"
            };
            if (string.IsNullOrEmpty(ext) || !allowedExt.Contains(ext))
            {
                return (false, "Chỉ chấp nhận JPG, PNG hoặc WEBP.", null);
            }

            var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "avatars");
            Directory.CreateDirectory(uploadsDir);
            var storedName = $"{Guid.NewGuid():N}{ext}";
            var physicalPath = Path.Combine(uploadsDir, storedName);
            await using (var stream = System.IO.File.Create(physicalPath))
            {
                await avatarFile.CopyToAsync(stream);
            }

            return (true, null, $"/uploads/avatars/{storedName}");
        }

        // GET: AuthController account list
        [Authorize]
        public async Task<IActionResult> Index()
        {
            var users = await _context.Users
                .AsNoTracking()
                .Include(u => u.Roles)
                .Where(u => u.DeletedAt == null)
                .OrderByDescending(u => u.CreatedAt)
                .ToListAsync();

            var model = users.Select(u => new AccountListItemViewModel
            {
                Id = u.Id,
                Username = u.Username ?? string.Empty,
                Email = u.Email,
                AvatarUrl = u.AvatarUrl,
                FullName = u.FullName,
                Status = u.Status,
                CreatedAt = u.CreatedAt,
                RoleSummary = string.Join(", ", u.Roles.OrderBy(r => r.Name).Select(r => r.Name))
            }).ToList();

            if (long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserIdForList))
            {
                ViewData["CurrentUserId"] = currentUserIdForList;
            }

            return View(model);
        }

        // lock account
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Lock(long id)
        {
            if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId))
            {
                return Unauthorized();
            }

            if (id == currentUserId)
            {
                TempData["ErrorMessage"] = "Bạn không thể khóa chính tài khoản của mình.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);

            if (user == null)
            {
                return NotFound();
            }

            if (string.Equals(user.Status, "LOCKED", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Tài khoản này đã bị khóa.";
                return RedirectToAction(nameof(Index));
            }

            user.Status = "LOCKED";
            user.UpdatedAt = DateTime.UtcNow;

            var activeTokens = await _context.RefreshTokens
                .Where(rt => rt.UserId == id && rt.Revoked != true)
                .ToListAsync();
            foreach (var rt in activeTokens)
            {
                rt.Revoked = true;
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã khóa tài khoản {user.Username ?? user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // unlock account
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Unlock(long id)
        {
            if (!long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId))
            {
                return Unauthorized();
            }

            if (id == currentUserId)
            {
                TempData["ErrorMessage"] = "Không thể mở khóa tài khoản của mình.";
                return RedirectToAction(nameof(Index));
            }

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);

            if (user == null)
            {
                return NotFound();
            }

            if (!string.Equals(user.Status, "LOCKED", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] = "Tài khoản này không ở trạng thái đã khóa.";
                return RedirectToAction(nameof(Index));
            }

            user.Status = "ACTIVE";
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Đã mở khóa tài khoản {user.Username ?? user.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: Auth/Details/id (Account details page)
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Details(long id)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);

            if (user == null)
            {
                return NotFound();
            }

            var model = new AccountDetailsViewModel
            {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username,
                FullName = user.FullName,
                AvatarUrl = user.AvatarUrl,
                PhoneNumber = user.PhoneNumber,
                Status = user.Status,
                LastLogin = user.LastLogin,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                Roles = user.Roles.OrderBy(r => r.Name).Select(r => r.Name).ToList()
            };

            return View(model);
        }

        // GET: AuthController/Login (Login page)
        [AllowAnonymous]
        public async Task<IActionResult> Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                var signedIn = await TrySignInFromRefreshTokenAsync();
                if (signedIn)
                {
                    if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }

                    return RedirectToAction(nameof(Index));
                }
            }

            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(nameof(Index));
            }

            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        // POST: AuthController/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Username == model.Username && u.DeletedAt == null);

            if (user == null || string.IsNullOrWhiteSpace(user.Password) ||
                !BCrypt.Net.BCrypt.Verify(model.Password, user.Password))
            {
                ModelState.AddModelError(string.Empty, "Tài khoản hoặc mật khẩu không hợp lệ.");
                return View(model);
            }

            if (!string.Equals(user.Status, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(string.Empty, "Vui lòng liên hệ quản trị viên để được cấp lại tài khoản.");
                return View(model);
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username ?? user.Email),
                new(ClaimTypes.Email, user.Email)
            };

            foreach (var role in user.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role.Name));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = model.RememberMe,
                ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(14) : DateTimeOffset.UtcNow.AddHours(8)
            };

            user.LastLogin = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;
            await RevokeRefreshTokenByCookieAsync();
            await SaveRefreshTokenAsync(user.Id);
            await _context.SaveChangesAsync();

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
            TempData["SuccessMessage"] = "Đăng nhập thành công.";

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        // POST: AuthController/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await RevokeRefreshTokenByCookieAsync();
            await _context.SaveChangesAsync();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            Response.Cookies.Delete(RefreshTokenCookieName);
            TempData["SuccessMessage"] = "Đăng xuất thành công.";
            return RedirectToAction(nameof(Login));
        }

        // GET: AuthController/RefreshSession
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> RefreshSession(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                return RedirectToAction(nameof(Index));
            }

            var signedIn = await TrySignInFromRefreshTokenAsync();
            if (!signedIn)
            {
                return RedirectToAction(nameof(Login), new { returnUrl });
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        // GET: AuthController/Create
        [Authorize(Roles = "ADMIN")]
        public ActionResult Create()
        {
            PopulateRoleSelectList();
            return View(new CreateAccountViewModel());
        }

        // POST: AuthController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ADMIN")]
        public async Task<ActionResult> Create(CreateAccountViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Kiểm tra lại dữ liệu và thử lại.";
                PopulateRoleSelectList();
                return View(model);                                                         
            }

            try
            {
                var normalizedUsername = model.Username.Trim().ToLower();
                var normalizedEmail = model.Email.Trim().ToLower();
                var duplicatedUser = await _context.Users.AsNoTracking()
                    .AnyAsync(u =>
                        u.DeletedAt == null &&
                        ((u.Username != null && u.Username.ToLower() == normalizedUsername) || u.Email.ToLower() == normalizedEmail));
                if (duplicatedUser)
                {
                    TempData["ErrorMessage"] = "Tài khoản đã tồn tại.";
                    ModelState.AddModelError(string.Empty, "Tài khoản đã tồn tại.");
                    PopulateRoleSelectList();
                    return View(model);
                }

                var (avatarOk, avatarErr, resolvedAvatarUrl) = await ResolveAvatarForSaveAsync(model.AvatarFile, model.AvatarUrl);
                if (!avatarOk)
                {
                    ModelState.AddModelError(nameof(CreateAccountViewModel.AvatarFile), avatarErr!);
                    PopulateRoleSelectList();
                    return View(model);
                }

                var newUser = new User
                {
                    Email = model.Email.Trim(),
                    Username = model.Username.Trim(),
                    FullName = model.FullName,
                    AvatarUrl = resolvedAvatarUrl,
                    PhoneNumber = model.PhoneNumber,
                    Password = BCrypt.Net.BCrypt.HashPassword(model.Password),

                    Status = "Active",
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow

                };

                if (model.SelectedRoleId is { Count: > 0 })
                {
                    var roleIds = model.SelectedRoleId.Distinct().ToList();
                    var roles = await _context.Roles
                        .Where(r => roleIds.Contains(r.Id))
                        .ToListAsync();
                    foreach (var role in roles)
                        newUser.Roles.Add(role);
                }

                _context.Users.Add(newUser);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Tạo account thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tạo tài khoản thất bại cho username {Username} và email {Email}", model.Username, model.Email);
                TempData["ErrorMessage"] = "Tạo tài khoản thất bại. Vui lòng thử lại.";
                ModelState.AddModelError(string.Empty, "Tạo tài khoản thất bại. Vui lòng thử lại.");
                PopulateRoleSelectList();
                return View(model);
            }
        }

        // GET: Auth/Edit/5
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Edit(long id)
        {
            var user = await _context.Users
                .AsNoTracking()
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);

            if (user == null)
            {
                return NotFound();
            }

            PopulateRoleSelectList();
            PopulateStatusSelectList();

            var model = new EditAccountViewModel
            {
                Id = user.Id,
                Email = user.Email,
                Username = user.Username ?? string.Empty,
                FullName = user.FullName,
                PhoneNumber = user.PhoneNumber,
                Status = string.IsNullOrWhiteSpace(user.Status) ? "ACTIVE" : user.Status,
                AvatarUrl = user.AvatarUrl,
                SelectedRoleId = user.Roles.Select(r => r.Id).ToList()
            };

            return View(model);
        }

        // POST: Auth/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Edit(long id, EditAccountViewModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var isEditingSelf = long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserIdForEdit)
                && currentUserIdForEdit == model.Id;

            if (!AllowedUserStatuses.Contains(model.Status))
            {
                ModelState.AddModelError(nameof(EditAccountViewModel.Status), "Trạng thái không hợp lệ.");
            }

            if (isEditingSelf && !string.IsNullOrWhiteSpace(model.NewPassword))
            {
                if (model.NewPassword.Length < 8)
                {
                    ModelState.AddModelError(nameof(EditAccountViewModel.NewPassword), "Mật khẩu mới tối thiểu 8 ký tự.");
                }

                if (model.NewPassword != model.ConfirmNewPassword)
                {
                    ModelState.AddModelError(nameof(EditAccountViewModel.ConfirmNewPassword), "Xác nhận mật khẩu không khớp.");
                }
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Kiểm tra lại dữ liệu và thử lại.";
                PopulateRoleSelectList();
                PopulateStatusSelectList();
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Roles)
                .FirstOrDefaultAsync(u => u.Id == id && u.DeletedAt == null);

            if (user == null)
            {
                return NotFound();
            }

            var normalizedUsername = model.Username.Trim().ToLower();
            var normalizedEmail = model.Email.Trim().ToLower();
            var duplicatedUser = await _context.Users.AsNoTracking()
                .AnyAsync(u =>
                    u.Id != model.Id &&
                    u.DeletedAt == null &&
                    ((u.Username != null && u.Username.ToLower() == normalizedUsername) || u.Email.ToLower() == normalizedEmail));

            if (duplicatedUser)
            {
                TempData["ErrorMessage"] = "Tên đăng nhập hoặc email đã được sử dụng.";
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc email đã được sử dụng.");
                PopulateRoleSelectList();
                PopulateStatusSelectList();
                return View(model);
            }

            var (avatarOk, avatarErr, resolvedAvatarUrl) = await ResolveAvatarForSaveAsync(model.AvatarFile, model.AvatarUrl);
            if (!avatarOk)
            {
                ModelState.AddModelError(nameof(EditAccountViewModel.AvatarFile), avatarErr!);
                PopulateRoleSelectList();
                PopulateStatusSelectList();
                return View(model);
            }

            try
            {
                user.Email = model.Email.Trim();
                user.Username = model.Username.Trim();
                user.FullName = model.FullName;
                user.PhoneNumber = model.PhoneNumber;
                user.Status = model.Status;
                user.AvatarUrl = resolvedAvatarUrl;
                user.UpdatedAt = DateTime.UtcNow;

                if (isEditingSelf && !string.IsNullOrWhiteSpace(model.NewPassword))
                {
                    user.Password = BCrypt.Net.BCrypt.HashPassword(model.NewPassword);
                }

                user.Roles.Clear();
                if (model.SelectedRoleId is { Count: > 0 })
                {
                    var roleIds = model.SelectedRoleId.Distinct().ToList();
                    var roles = await _context.Roles
                        .Where(r => roleIds.Contains(r.Id))
                        .ToListAsync();
                    foreach (var role in roles)
                    {
                        user.Roles.Add(role);
                    }
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Cập nhật tài khoản thành công.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Cập nhật người dùng thất bại, id {UserId}", model.Id);
                TempData["ErrorMessage"] = "Cập nhật thất bại. Vui lòng thử lại.";
                ModelState.AddModelError(string.Empty, "Cập nhật thất bại. Vui lòng thử lại.");
                PopulateRoleSelectList();
                PopulateStatusSelectList();
                return View(model);
            }
        }

        // GET: AuthController/Delete/5
        public ActionResult Delete(int id)
        {
            return View();
        }

        // POST: AuthController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(int id, IFormCollection collection)
        {
            try
            {
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                return View();
            }
        }

        private static string GenerateSecureRefreshToken()
        {
            var bytes = RandomNumberGenerator.GetBytes(64);
            return Convert.ToBase64String(bytes);
        }

        private void SetRefreshTokenCookie(string token, DateTime expiryDateUtc)
        {
            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = new DateTimeOffset(expiryDateUtc),
                IsEssential = true
            };

            Response.Cookies.Append(RefreshTokenCookieName, token, cookieOptions);
        }

        private Task SaveRefreshTokenAsync(long userId)
        {
            var refreshTokenValue = GenerateSecureRefreshToken();
            var expiresAt = DateTime.UtcNow.Add(RefreshTokenTtl);
            var refreshToken = new RefreshToken
            {
                UserId = userId,
                Token = refreshTokenValue,
                ExpiryDate = expiresAt,
                Revoked = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.RefreshTokens.Add(refreshToken);
            SetRefreshTokenCookie(refreshTokenValue, expiresAt);
            return Task.CompletedTask;
        }

        private async Task<bool> TrySignInFromRefreshTokenAsync()
        {
            if (!Request.Cookies.TryGetValue(RefreshTokenCookieName, out var refreshTokenValue) ||
                string.IsNullOrWhiteSpace(refreshTokenValue))
            {
                return false;
            }

            var refreshToken = await _context.RefreshTokens
                .Include(rt => rt.User)
                .ThenInclude(u => u.Roles)
                .FirstOrDefaultAsync(rt =>
                    rt.Token == refreshTokenValue &&
                    rt.Revoked != true &&
                    rt.ExpiryDate > DateTime.UtcNow &&
                    rt.User.DeletedAt == null &&
                    rt.User.Status != null &&
                    rt.User.Status.ToUpper() == "ACTIVE");

            if (refreshToken == null)
            {
                Response.Cookies.Delete(RefreshTokenCookieName);
                return false;
            }

            refreshToken.Revoked = true;
            var newTokenValue = GenerateSecureRefreshToken();
            var newExpiryDate = DateTime.UtcNow.Add(RefreshTokenTtl);
            _context.RefreshTokens.Add(new RefreshToken
            {
                UserId = refreshToken.UserId,
                Token = newTokenValue,
                ExpiryDate = newExpiryDate,
                Revoked = false,
                CreatedAt = DateTime.UtcNow
            });

            var user = refreshToken.User;
            user.LastLogin = DateTime.UtcNow;
            user.UpdatedAt = DateTime.UtcNow;

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username ?? user.Email),
                new(ClaimTypes.Email, user.Email)
            };

            foreach (var role in user.Roles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role.Name));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(14)
            };

            await _context.SaveChangesAsync();
            SetRefreshTokenCookie(newTokenValue, newExpiryDate);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProperties);
            return true;
        }

        private async Task RevokeRefreshTokenByCookieAsync()
        {
            if (!Request.Cookies.TryGetValue(RefreshTokenCookieName, out var refreshTokenValue) ||
                string.IsNullOrWhiteSpace(refreshTokenValue))
            {
                return;
            }

            var refreshToken = await _context.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.Token == refreshTokenValue && rt.Revoked != true);

            if (refreshToken != null)
            {
                refreshToken.Revoked = true;
            }
        }
    }
}  