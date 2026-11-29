using App_ZeroLogin.Data;
using App_ZeroLogin.Models;
using App_ZeroLogin.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDataProtection()
    .SetApplicationName("App_ZeroLogin");

//builder.Services.AddDbContext<AppDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
//    );

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("AppDbContext"));

builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<JwtTokenService>();


var app = builder.Build();

// Ensure DB & seed default test user (admin / Password@123)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    db.Database.EnsureCreated();

    if (!db.Users.Any())
    {
        var user = new User { Username = "Dharamraj", IsActive = true };
        user.PasswordHash = hasher.HashPassword(user, "Password@123");
        db.Users.Add(user);
        db.SaveChanges();
    }
}


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Applications}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
