using HuyBeo.Order.Business;
using HuyBeo.Order.DataAccess;
using HuyBeo.Order.Web.Hubs;
using HuyBeo.Order.Web.Middlewares;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

// 1. Đăng ký các tầng (DataAccess & Business)
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddBusinessLayer();

// 2. Xác thực & Phân quyền (Cookie Auth + RBAC cho POS - SUC-02)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "HuyBeo.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.LoginPath = "/pos/login";
        options.AccessDeniedPath = "/pos/access-denied";
        options.Events.OnRedirectToLogin = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/hubs"))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            if (ctx.Request.Path.StartsWithSegments("/api") || ctx.Request.Path.StartsWithSegments("/hubs"))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

// 3. MVC + SignalR
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

// 4. Global Exception Middleware đặt ở đầu pipeline để bắt mọi lỗi phía sau
app.UseMiddleware<ExceptionMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// 5. Middleware bảo mật tập trung (Auth, RBAC, QR Token)
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<QrTokenValidationMiddleware>();

// 6. Định tuyến MVC + API + SignalR Hub
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Customer}/{action=Menu}/{id?}");

app.MapHub<OrderHub>("/hubs/order");

app.Run();
