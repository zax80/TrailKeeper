using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrailKeeper.Data;
using TrailKeeper.Services.Core;
using TrailKeeper.Services.Core.Contracts;
using TrailKeeper.Services.Core.Gpx;
using TrailKeeper.Services.Core.Identity;
using TrailKeeper.Services.Core.Weather;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

//builder.Services.AddDbContext<TrailKeeperDbContext>(options =>
//    options.UseSqlServer(connectionString));

builder.Services.AddDbContext<TrailKeeperDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));

builder.Services
    .AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
    })
    .AddRoles<IdentityRole>()
    .AddUserManager<TrailKeeperUserManager>()
    .AddEntityFrameworkStores<TrailKeeperDbContext>();

builder.Services.AddScoped<ITrailService, TrailService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IRegionService, RegionService>();
builder.Services.AddScoped<IDifficultyService, DifficultyService>();
builder.Services.AddSingleton<IGpxParser, GpxParser>();
builder.Services.AddScoped<ITrackService, TrackService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IFavoriteService, FavoriteService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IConditionReportService, ConditionReportService>();
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<IWeatherService, WeatherService>(client =>
{
    IConfigurationSection weather = builder.Configuration.GetSection("Weather");

    client.BaseAddress = new Uri(weather["BaseUrl"] ?? "https://api.met.no/");
    client.Timeout = TimeSpan.FromSeconds(5);

    // MET Norway blocks requests that don't identify the application and a way to contact its owner.
    string userAgent = weather["UserAgent"]
        ?? throw new InvalidOperationException("Weather:UserAgent must be configured.");
    client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
});
builder.Services.AddScoped<IHikeService, HikeService>();

// Role changes and blocked accounts take effect within a minute instead of the default 30.
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddRazorPages();

var app = builder.Build();

app.UseExceptionHandler("/Home/Error");

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Home/StatusCode", "?code={0}");

app.UseRequestLocalization("en-US");

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();

app.Run();