using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
var b = WebApplication.CreateBuilder(args);
b.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
b.Services.AddAntiforgery(o => { o.HeaderName = "RequestVerificationToken"; o.Cookie.SameSite = SameSiteMode.Strict; o.Cookie.HttpOnly = true; });
b.Services.AddDbContext<Db>(o => o.UseSqlServer(b.Configuration.GetConnectionString("Default")));
b.Services.AddHttpClient();
b.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
b.Services.AddScoped<Notifier>(); b.Services.AddScoped<Ai>(); b.Services.AddScoped<Pay>(); b.Services.AddScoped<Img>();
b.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o => {
 o.LoginPath = "/Account/Login"; o.AccessDeniedPath = "/Account/Login"; o.Cookie.HttpOnly = true; o.Cookie.SameSite = SameSiteMode.Lax;
 o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; o.ExpireTimeSpan = TimeSpan.FromHours(8); o.SlidingExpiration = true; });
b.Services.AddRateLimiter(o => { o.RejectionStatusCode = 429;
 o.AddPolicy("auth", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "x", _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
 o.AddPolicy("ai", c => RateLimitPartition.GetFixedWindowLimiter(c.Connection.RemoteIpAddress?.ToString() ?? "x", _ => new FixedWindowRateLimiterOptions { PermitLimit = 6, Window = TimeSpan.FromMinutes(1) })); });
b.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 25_000_000);
var app = b.Build();
using (var s = app.Services.CreateScope()) { var db = s.ServiceProvider.GetRequiredService<Db>(); db.Database.EnsureCreated(); Seed.Run(db, s.ServiceProvider.GetRequiredService<IPasswordHasher<User>>()); }
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Home/Error"); app.UseHsts(); }
app.UseStatusCodePagesWithReExecute("/Home/Error", "?code={0}");
app.UseHttpsRedirection();
app.Use(async (c, n) => { var h = c.Response.Headers;
 h["X-Content-Type-Options"] = "nosniff"; h["X-Frame-Options"] = "DENY"; h["Referrer-Policy"] = "strict-origin-when-cross-origin"; h["Permissions-Policy"] = "camera=(), microphone=()";
 h["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data: https:; style-src 'self' 'unsafe-inline'; script-src 'self' https://checkout.razorpay.com; frame-src https://www.google.com https://api.razorpay.com https://checkout.razorpay.com; connect-src 'self' https://api.razorpay.com https://lumberjack.razorpay.com; form-action 'self'; base-uri 'self'";
 await n(); });
app.UseRequestLocalization(new RequestLocalizationOptions().SetDefaultCulture("en-IN").AddSupportedCultures("en-IN").AddSupportedUICultures("en-IN"));
app.UseStaticFiles(); app.UseRouting(); app.UseRateLimiter(); app.UseAuthentication(); app.UseAuthorization();
app.MapDefaultControllerRoute(); app.Run();
