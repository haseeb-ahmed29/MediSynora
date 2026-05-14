using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MediSynora.Data;
using MediSynora.Models;
using MediSynora.Repositories;
using MediSynora.Services;
using MediSynora.Hubs;

var builder = WebApplication.CreateBuilder(args);

// 1. DbSeeder ko register karo (transient ya scoped dono chalega)
builder.Services.AddTransient<DbSeeder>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Connection string 'DefaultConnection' is missing. Check appsettings.json.");
}

// 2. DbContext
builder.Services.AddDbContext<MediSynoraDbContext>(options =>
    options.UseSqlServer(connectionString));

// 3. Identity - ApplicationUser aur IdentityRole ke saath
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 6;
    options.Password.RequireUppercase = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireDigit = false;
    options.Password.RequireNonAlphanumeric = false;
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<MediSynoraDbContext>()
.AddDefaultTokenProviders();

// 4. Repositories
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();
builder.Services.AddScoped<IAppointmentRepository, AppointmentRepository>();

// 5. Services
builder.Services.AddScoped<INotificationService, NotificationService>();

// 6. MVC
builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();

var app = builder.Build();

// 7. Seed Data - Exception handling ke saath
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MediSynoraDbContext>();
    var seeder = scope.ServiceProvider.GetRequiredService<DbSeeder>();
    try
    {
        await db.Database.MigrateAsync();
        await db.ApplyPortalSchemaAsync();
        await seeder.SeedAsync();
        Console.WriteLine("Database seeding completed.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Seeding failed: {ex.Message}");
        if (app.Environment.IsDevelopment())
        {
            throw;
        }
    }
}

// 8. Middleware pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseDeveloperExceptionPage(); // Development mein detailed errors
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication(); // Pehle Authentication
app.UseAuthorization();  // Phir Authorization

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapHub<PortalHub>("/hubs/portal");

app.Run();
