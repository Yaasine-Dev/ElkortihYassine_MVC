using ElkortihYassine_MVC.Entities;
using ElkortihYassine_MVC.Models;
using ElkortihYassine_MVC.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ElkortihYassine_MVC.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IWebHostEnvironment environment) : Controller
{
    private const long MaxPhotoSize = 2 * 1024 * 1024;

    [AllowAnonymous]
    public IActionResult Register() => View(new RegisterViewModel());

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email,
            Email = model.Email,
            FullName = model.FullName.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            var roleResult = await userManager.AddToRoleAsync(user, model.Role);
            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);
                AddIdentityErrors(roleResult);
                return View(model);
            }

            await signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToRoleHome(model.Role);
        }

        AddIdentityErrors(result);
        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToRoleHome();
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is not null && user.IsActive)
        {
            var result = await signInManager.PasswordSignInAsync(
                user, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                if (Url.IsLocalUrl(model.ReturnUrl))
                {
                    return LocalRedirect(model.ReturnUrl!);
                }

                return await RedirectToRoleHomeAsync(user);
            }
        }

        ModelState.AddModelError(string.Empty, "Adresse e-mail ou mot de passe incorrect.");
        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Bio = user.Bio,
            PhotoUrl = user.PhotoUrl
        });
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxPhotoSize + 65536)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxPhotoSize + 65536)]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        string? newPhotoPath = null;
        if (model.Photo is not null && !await IsValidPhotoAsync(model.Photo))
        {
            ModelState.AddModelError(nameof(model.Photo), "Choisissez une image JPEG, PNG ou WEBP de 2 Mo maximum.");
        }

        if (!ModelState.IsValid)
        {
            model.PhotoUrl = user.PhotoUrl;
            return View(model);
        }

        if (model.Photo is not null)
        {
            newPhotoPath = await SavePhotoAsync(model.Photo);
        }

        var oldPhotoPath = user.PhotoUrl;
        user.FullName = model.FullName.Trim();
        user.Bio = model.Bio?.Trim();
        if (newPhotoPath is not null)
        {
            user.PhotoUrl = newPhotoPath;
        }

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            if (newPhotoPath is not null)
            {
                DeletePhoto(newPhotoPath);
            }

            AddIdentityErrors(result);
            model.PhotoUrl = oldPhotoPath;
            return View(model);
        }

        if (newPhotoPath is not null && oldPhotoPath is not null)
        {
            DeletePhoto(oldPhotoPath);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["StatusMessage"] = "Votre profil a été mis à jour.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var result = await userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return View(model);
        }

        await signInManager.RefreshSignInAsync(user);
        TempData["StatusMessage"] = "Votre mot de passe a été modifié.";
        return RedirectToAction(nameof(Profile));
    }

    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    [Authorize(Roles = UserRoles.Admin)]
    public IActionResult AdminDashboard() => RedirectToAction("Admin", "Dashboard");

    [Authorize(Roles = UserRoles.Instructor)]
    public IActionResult InstructorDashboard() => RedirectToAction("Instructor", "Dashboard");

    [Authorize(Roles = UserRoles.Student)]
    public IActionResult StudentDashboard() => RedirectToAction("Student", "Dashboard");

    private IActionResult RedirectToRoleHome(string role) => role switch
    {
        UserRoles.Admin => RedirectToAction("Admin", "Dashboard"),
        UserRoles.Instructor => RedirectToAction("Instructor", "Dashboard"),
        _ => RedirectToAction("Student", "Dashboard")
    };

    private async Task<IActionResult> RedirectToRoleHomeAsync(ApplicationUser user)
    {
        if (await userManager.IsInRoleAsync(user, UserRoles.Admin))
        {
            return RedirectToAction("Admin", "Dashboard");
        }

        return await userManager.IsInRoleAsync(user, UserRoles.Instructor)
            ? RedirectToAction("Instructor", "Dashboard")
            : RedirectToAction("Student", "Dashboard");
    }

    private IActionResult RedirectToRoleHome()
    {
        if (User.IsInRole(UserRoles.Admin))
        {
            return RedirectToAction("Admin", "Dashboard");
        }

        return User.IsInRole(UserRoles.Instructor)
            ? RedirectToAction("Instructor", "Dashboard")
            : RedirectToAction("Student", "Dashboard");
    }

    private async Task<bool> IsValidPhotoAsync(IFormFile photo)
    {
        if (photo.Length is <= 0 or > MaxPhotoSize)
        {
            return false;
        }

        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var expectedContentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };

        if (expectedContentType is null || !string.Equals(photo.ContentType, expectedContentType, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var header = new byte[12];
        await using var stream = photo.OpenReadStream();
        var bytesRead = 0;
        while (bytesRead < header.Length)
        {
            var bytesReadNow = await stream.ReadAsync(header.AsMemory(bytesRead));
            if (bytesReadNow == 0)
            {
                break;
            }

            bytesRead += bytesReadNow;
        }
        return extension switch
        {
            ".jpg" or ".jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 && header.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }),
            ".webp" => bytesRead >= 12 && header.AsSpan(0, 4).SequenceEqual("RIFF"u8) && header.AsSpan(8, 4).SequenceEqual("WEBP"u8),
            _ => false
        };
    }

    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        var extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(environment.WebRootPath, "uploads", "profiles");
        Directory.CreateDirectory(directory);

        var filePath = Path.Combine(directory, fileName);
        await using var stream = new FileStream(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await photo.CopyToAsync(stream);
        return $"/uploads/profiles/{fileName}";
    }

    private void DeletePhoto(string photoUrl)
    {
        const string prefix = "/uploads/profiles/";
        if (!photoUrl.StartsWith(prefix, StringComparison.Ordinal))
        {
            return;
        }

        var fileName = photoUrl[prefix.Length..];
        if (string.IsNullOrWhiteSpace(fileName) || Path.GetFileName(fileName) != fileName)
        {
            return;
        }

        var filePath = Path.Combine(environment.WebRootPath, "uploads", "profiles", fileName);
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }
    }

    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }
}
