namespace FoodInspectionTracker.MVC.Controllers;

using FoodInspectionTracker.MVC.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

public class AccountController : Controller {
    private readonly SignInManager<IdentityUser> _signInManager;

    public AccountController(SignInManager<IdentityUser> signInManager) {
        _signInManager = signInManager;
    }   

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null) {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid) 
            return View(model);
        
        
        var result = await _signInManager.PasswordSignInAsync(
            model.Email, 
            model.Password, 
            true,
            lockoutOnFailure: false);

        if (result.Succeeded) {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            
            return RedirectToAction("Index", "Inspections");
        }
            
        ModelState.AddModelError(string.Empty, "Invalid login.");
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout() {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Inspections");
    }
}