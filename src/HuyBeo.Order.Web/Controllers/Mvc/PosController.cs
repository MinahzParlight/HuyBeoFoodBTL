using System.Collections.Concurrent;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HuyBeo.Order.Web.Controllers.Mvc;

/// <summary>
/// MVC Controller cho giao diện POS Thu ngân (SUC-02) và đăng nhập Cookie Auth + RBAC (NFR-06, NFR-07).
/// </summary>
public class PosController : Controller
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    private sealed record StaffAccount(int StaffId, string Username, string Password, string FullName, string Role, int BranchId);

    // Tài khoản demo cục bộ cho kiểm thử SUC-02 (sẽ tích hợp bảng NHAN_VIEN + Bcrypt khi ghép toàn hệ thống)
    private static readonly Dictionary<string, StaffAccount> DemoStaffAccounts = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cashier1"] = new(1, "cashier1", "123456", "Thu ngân 01", "Cashier", 1),
        ["manager1"] = new(2, "manager1", "123456", "Quản lý CN1", "Manager", 1)
    };

    private static readonly ConcurrentDictionary<string, (int FailedCount, DateTime? LockedUntilUtc)> LoginAttempts =
        new(StringComparer.OrdinalIgnoreCase);

    [HttpGet("/pos")]
    [HttpGet("/Pos/Index")]
    [Authorize(Roles = "Cashier,Manager")]
    public IActionResult Index()
    {
        var branchClaim = User.FindFirstValue("BranchId");
        ViewData["BranchId"] = int.TryParse(branchClaim, out var b) && b > 0 ? b : 1;
        ViewData["StaffName"] = User.Identity?.Name ?? "Thu ngân";
        ViewData["StaffRole"] = User.FindFirstValue(ClaimTypes.Role) ?? "Cashier";
        return View();
    }

    [HttpGet("/pos/login")]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/pos");
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost("/pos/login")]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        var key = (username ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrEmpty(password))
        {
            ViewData["ErrorMessage"] = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.";
            return View();
        }

        // Kiểm tra khóa tài khoản sau 5 lần nhập sai (NFR-06)
        if (LoginAttempts.TryGetValue(key, out var state)
            && state.LockedUntilUtc.HasValue
            && state.LockedUntilUtc.Value > DateTime.UtcNow)
        {
            ViewData["ErrorMessage"] = "Tài khoản tạm khóa 5 phút do nhập sai mật khẩu quá 5 lần.";
            return View();
        }

        if (!DemoStaffAccounts.TryGetValue(key, out var staff) || staff.Password != password)
        {
            var nextCount = (LoginAttempts.TryGetValue(key, out var prev) ? prev.FailedCount : 0) + 1;
            DateTime? lockedUntil = nextCount >= MaxFailedAttempts ? DateTime.UtcNow.Add(LockoutDuration) : null;
            LoginAttempts[key] = (nextCount, lockedUntil);

            ViewData["ErrorMessage"] = lockedUntil.HasValue
                ? "Bạn đã nhập sai quá 5 lần. Tài khoản tạm khóa trong 5 phút."
                : $"Sai tên đăng nhập hoặc mật khẩu (lần {nextCount}/{MaxFailedAttempts}).";
            return View();
        }

        LoginAttempts.TryRemove(key, out _);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, staff.StaffId.ToString()),
            new(ClaimTypes.Name, staff.FullName),
            new(ClaimTypes.Role, staff.Role),
            new("BranchId", staff.BranchId.ToString())
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/pos");
    }

    [HttpPost("/pos/logout")]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Redirect("/pos/login");
    }

    [HttpGet("/pos/access-denied")]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Content("403 Forbidden — Bạn không có quyền truy cập chức năng POS này.", "text/plain; charset=utf-8");
    }
}
