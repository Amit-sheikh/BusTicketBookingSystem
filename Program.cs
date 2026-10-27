using BusTicketBookingSystem.Data;
using BusTicketBookingSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ======================================================
// DATABASE CONFIGURATION
// ======================================================

var connectionString = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' not found."
    );

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));


// ======================================================
// IDENTITY CONFIGURATION
// ======================================================

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        // Login settings
        options.SignIn.RequireConfirmedAccount = false;

        // Password settings
        options.Password.RequiredLength = 6;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders();


// ======================================================
// MVC + RAZOR PAGES
// ======================================================

builder.Services.AddControllersWithViews();


// ======================================================
// AI RECOMMENDATION SERVICE
// ======================================================

builder.Services.AddScoped<
    BusTicketBookingSystem.Services.AiBusRecommendationService
>();


// ======================================================
// SSL COMMERZ PAYMENT SERVICE
// ======================================================

builder.Services.AddHttpClient<
    BusTicketBookingSystem.Services.SSLCommerzService
>();


// ======================================================
// EMAIL SERVICE
// ======================================================

// যদি তোমার EmailService class থাকে,
// এই line ব্যবহার করবে।
builder.Services.AddScoped<
    BusTicketBookingSystem.Services.EmailService
>();


builder.Services.AddRazorPages();


// ======================================================
// BUILD APPLICATION
// ======================================================

var app = builder.Build();


// ======================================================
// CREATE ROLES + DEFAULT USERS
// ======================================================

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager =
        services.GetRequiredService<RoleManager<IdentityRole>>();

    var userManager =
        services.GetRequiredService<UserManager<ApplicationUser>>();


    // ==================================================
    // CREATE SYSTEM ROLES
    // ==================================================

    string[] roles =
    {
        "Admin",
        "Customer",
        "Operator"
    };

    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var roleResult =
                await roleManager.CreateAsync(
                    new IdentityRole(role)
                );

            if (!roleResult.Succeeded)
            {
                foreach (var error in roleResult.Errors)
                {
                    Console.WriteLine(
                        $"Role creation error: {error.Description}"
                    );
                }
            }
        }
    }


    // ==================================================
    // DEFAULT ADMIN ACCOUNT
    // ==================================================

    string adminEmail = "admin@busticket.com";
    string adminPassword = "Admin@123";

    var adminUser =
        await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        var newAdmin = new ApplicationUser
        {
            FullName = "System Administrator",
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };

        var result =
            await userManager.CreateAsync(
                newAdmin,
                adminPassword
            );

        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(
                newAdmin,
                "Admin"
            );

            Console.WriteLine(
                "Default Admin account created."
            );
        }
        else
        {
            foreach (var error in result.Errors)
            {
                Console.WriteLine(
                    $"Admin creation error: {error.Description}"
                );
            }
        }
    }
    else
    {
        // Make sure existing admin has Admin role
        if (!await userManager.IsInRoleAsync(
            adminUser,
            "Admin"))
        {
            await userManager.AddToRoleAsync(
                adminUser,
                "Admin"
            );
        }
    }


    // ==================================================
    // DEFAULT OPERATOR ACCOUNT
    // ==================================================

    string operatorEmail = "operator@busgo.com";
    string operatorPassword = "Operator@123";

    var operatorUser =
        await userManager.FindByEmailAsync(operatorEmail);

    if (operatorUser == null)
    {
        var newOperator = new ApplicationUser
        {
            FullName = "Bus Operator",
            UserName = operatorEmail,
            Email = operatorEmail,
            EmailConfirmed = true
        };

        var operatorResult =
            await userManager.CreateAsync(
                newOperator,
                operatorPassword
            );

        if (operatorResult.Succeeded)
        {
            await userManager.AddToRoleAsync(
                newOperator,
                "Operator"
            );

            Console.WriteLine(
                "Default Operator account created."
            );
        }
        else
        {
            foreach (var error in operatorResult.Errors)
            {
                Console.WriteLine(
                    $"Operator creation error: {error.Description}"
                );
            }
        }
    }
    else
    {
        // Make sure existing operator has Operator role
        if (!await userManager.IsInRoleAsync(
            operatorUser,
            "Operator"))
        {
            await userManager.AddToRoleAsync(
                operatorUser,
                "Operator"
            );
        }
    }
}


// ======================================================
// ENSURE EVERY BUS HAS A BASIC SEAT LAYOUT
// ======================================================

using (var scope = app.Services.CreateScope())
{
    var db =
        scope.ServiceProvider
            .GetRequiredService<ApplicationDbContext>();

    var vehicles =
        await db.Vehicles
            .Include(v => v.Seats)
            .ToListAsync();

    var newSeats =
        new List<BusTicketBookingSystem.Models.Seat>();

    foreach (var vehicle in vehicles)
    {
        // If seats already exist, don't create duplicates
        if (vehicle.Seats.Any())
        {
            continue;
        }

        // Invalid seat count
        if (vehicle.TotalSeats <= 0)
        {
            continue;
        }

        // ==============================================
        // CREATE BASIC 2x2 SEAT LAYOUT
        // ==============================================

        for (int i = 0; i < vehicle.TotalSeats; i++)
        {
            char row =
                (char)('A' + (i / 4));

            int number =
                (i % 4) + 1;

            newSeats.Add(
                new BusTicketBookingSystem.Models.Seat
                {
                    VehicleId = vehicle.VehicleId,

                    SeatNumber =
                        $"{row}{number}",

                    SeatType =
                        "Regular",

                    IsBooked =
                        false
                }
            );
        }
    }

    if (newSeats.Count > 0)
    {
        db.Seats.AddRange(newSeats);

        await db.SaveChangesAsync();

        Console.WriteLine(
            $"{newSeats.Count} seats created."
        );
    }
}


// ======================================================
// ERROR HANDLING
// ======================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");

    app.UseHsts();
}


// ======================================================
// HTTPS
// ======================================================

app.UseHttpsRedirection();


// ======================================================
// STATIC FILES
// ======================================================

app.UseStaticFiles();


// ======================================================
// ROUTING
// ======================================================

app.UseRouting();


// ======================================================
// AUTHENTICATION
// ======================================================

app.UseAuthentication();


// ======================================================
// AUTHORIZATION
// ======================================================

app.UseAuthorization();


// ======================================================
// ADMIN AREA ROUTING
// ======================================================

app.MapControllerRoute(
    name: "areas",
    pattern:
        "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}"
);


// ======================================================
// NORMAL CONTROLLER ROUTING
// ======================================================

app.MapControllerRoute(
    name: "default",
    pattern:
        "{controller=Home}/{action=Index}/{id?}"
);


// ======================================================
// RAZOR PAGES
// ======================================================

app.MapRazorPages();


// ======================================================
// RUN APPLICATION
// ======================================================

app.Run();