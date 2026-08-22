using Ecommerce;
using Ecommerce.Models;
using Ecommerce.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Register DbContext
builder.Services.AddDbContext<EcommerceDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("EcommerceDbContext")));

// Persist data-protection keys to disk so app-pool recycles (common on
// shared/free hosting) don't invalidate every login session and
// antiforgery token in the app.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys")));

// Session support
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    // SameAsRequest (the default) rather than Always: this app is not
    // guaranteed to be served over HTTPS on every host it's deployed to
    // (e.g. MonsterASP free tier without a cert configured yet) - forcing
    // Always would silently drop the session cookie entirely over plain
    // HTTP, breaking login and CSRF rather than improving security.
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite = SameSiteMode.Lax;
});

// Current-user/role lookups, shared by every controller (replaces the
// several drifting per-controller IsAdmin()/IsAdminAsync() copies)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Register EmailSender service
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("SmtpOptions"));
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();



var app = builder.Build();

// Seed database with a default Admin account (local-dev fallback only -
// override Admin:Email / Admin:Password via configuration/env vars in
// any real deployment)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<EcommerceDbContext>();
    var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
    DbInitializer.Seed(context, app.Configuration, logger);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

// Admin-uploaded product images live in App_Data, not wwwroot - wwwroot
// gets wiped/overwritten by every FTP deploy (it mirrors the build output),
// but App_Data is a sibling directory the deploy never touches. Serve it
// under the same /images/products URL so stored ImagePath values don't change.
var productImagesPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "images", "products");
Directory.CreateDirectory(productImagesPath);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(productImagesPath),
    RequestPath = "/images/products"
});

app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
