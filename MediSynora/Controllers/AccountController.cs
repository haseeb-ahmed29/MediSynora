using MediSynora.Data;
using MediSynora.Models;
using MediSynora.Services;
using MediSynora.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MediSynora.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly MediSynoraDbContext _context;
    private readonly INotificationService _notificationService;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        MediSynoraDbContext context,
        INotificationService notificationService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _context = context;
        _notificationService = notificationService;
    }

    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToRoleDashboard();
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var user = await _userManager.FindByEmailAsync(model.Email);
        if (user == null)
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        var result = await _signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, false);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Invalid email or password.");
            return View(model);
        }

        return RedirectToRoleDashboard();
    }

    public IActionResult Register()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        if (await _userManager.FindByEmailAsync(model.Email) != null)
        {
            ModelState.AddModelError("Email", "This email is already registered.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName,
            Role = model.Role,
            EmailConfirmed = true
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error.Description);
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, model.Role);

        if (model.Role == "Doctor")
        {
            var doctor = new Doctor
            {
                UserId = user.Id,
                FullName = model.FullName,
                Specialty = model.Specialty ?? "General",
                ExperienceYears = model.ExperienceYears ?? 0,
                ConsultationFee = model.ConsultationFee ?? 500,
                Location = model.Location,
                Bio = model.Bio,
                IsAvailable = true
            };
            _context.Doctors.Add(doctor);
        }
        else if (model.Role == "Patient")
        {
            var patient = new Patient
            {
                UserId = user.Id,
                FullName = model.FullName,
                Age = model.Age,
                Gender = model.Gender,
                BloodGroup = model.BloodGroup,
                InsuranceProvider = model.InsuranceProvider
            };
            _context.Patients.Add(patient);
        }

        await _context.SaveChangesAsync();
        await _notificationService.CreateAsync(user.Id, "Welcome to MediSynora", "Your account has been created successfully.", "fa-check-circle", "text-emerald-400");

        await _signInManager.SignInAsync(user, false);
        return RedirectToRoleDashboard();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    private IActionResult RedirectToRoleDashboard()
    {
        if (User.IsInRole("Admin")) return RedirectToAction("Dashboard", "Admin");
        if (User.IsInRole("Doctor")) return RedirectToAction("Dashboard", "Doctor");
        return RedirectToAction("Dashboard", "Patient");
    }
}