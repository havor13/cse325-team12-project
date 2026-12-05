using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using ReminderApp.Components;
using ReminderApp.Data;
using ReminderApp.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options => options.DetailedErrors = builder.Environment.IsDevelopment());
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddDbContextFactory<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// Codespaces and cloud hosts sit behind a proxy. Without this, Google would be sent
// http://localhost:5080/signin-google as the redirect address and reject it.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

// Google credentials come from configuration, never from the repo. Either name style works:
//   Authentication__Google__ClientId / Authentication__Google__ClientSecret
//   GOOGLE_CLIENT_ID / GOOGLE_CLIENT_SECRET
var googleId = builder.Configuration["Authentication:Google:ClientId"] ?? builder.Configuration["GOOGLE_CLIENT_ID"];
var googleSecret = builder.Configuration["Authentication:Google:ClientSecret"] ?? builder.Configuration["GOOGLE_CLIENT_SECRET"];
var googleEnabled = !string.IsNullOrWhiteSpace(googleId) && !string.IsNullOrWhiteSpace(googleSecret);
var alwaysPrompt = builder.Configuration.GetValue<bool>("Authentication:Google:AlwaysPrompt");

var auth = builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options => options.LoginPath = "/login");

if (googleEnabled)
{
    auth.AddGoogle(options =>
    {
        options.ClientId = googleId!;
        options.ClientSecret = googleSecret!;
        options.SignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;

        // Feature 8: a new quote at every sign-in.
        options.Events.OnCreatingTicket = ctx =>
        {
            ctx.Identity?.AddClaim(new Claim("quote", QuoteService.GetRandom()));
            return Task.CompletedTask;
        };

        // Handy for demos: always show Google's account picker and consent screen.
        if (alwaysPrompt)
        {
            options.Events.OnRedirectToAuthorizationEndpoint = ctx =>
            {
                ctx.Response.Redirect(ctx.RedirectUri + "&prompt=select_account%20consent");
                return Task.CompletedTask;
            };
        }
    });
}
builder.Services.AddAuthorization();

builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ToastService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
    using var db = factory.CreateDbContext();
    db.Database.EnsureCreated();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapGet("/login", async (HttpContext ctx, string? user, string? returnUrl) =>
{
    var target = !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//")
        ? returnUrl : "/dashboard";

    if (googleEnabled)
    {
        return Results.Challenge(
            new AuthenticationProperties { RedirectUri = target },
            new[] { GoogleDefaults.AuthenticationScheme });
    }

    // Fallback for teammates without credentials: DEVELOPMENT ONLY test user.
    if (!app.Environment.IsDevelopment()) return Results.NotFound();

    var name = string.IsNullOrWhiteSpace(user) ? "dev-user" : user.Trim().ToLowerInvariant();
    var claims = new[]
    {
        new Claim(ClaimTypes.NameIdentifier, $"dev:{name}"),
        new Claim(ClaimTypes.Name, name),
        new Claim("quote", QuoteService.GetRandom()),
    };
    var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);
    return Results.Redirect(target);
});

app.MapGet("/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();