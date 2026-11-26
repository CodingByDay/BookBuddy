using System.Security.Claims;
using BookBuddy.Data;
using BookBuddy.Dtos;
using BookBuddy.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace BookBuddy.Controllers;

/// AccountController - registracija, prijava, odjava i promena lozinke
public class AccountController : Controller
{
    private readonly AppDbContext db;
    private readonly IPasswordHasher<User> hasher;

    public AccountController(AppDbContext db, IPasswordHasher<User> hasher)
    {
        this.db = db;
        this.hasher = hasher;
    }

    /// Register - prikazuje formu za registraciju
    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterDto());
    }

    /// Register - kreira novi nalog nakon provere lozinke i jedinstvenosti email-a
    [HttpPost]
    public IActionResult Register(RegisterDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        string email = dto.Email.Trim().ToLower();
        if (!IsStrongPassword(dto.Password))
        {
            ModelState.AddModelError("Password", "Lozinka mora imati bar 8 karaktera i jednu cifru.");
            return View(dto);
        }
        if (db.Users.Any(u => u.Email == email))
        {
            ModelState.AddModelError("Email", "Email je već registrovan.");
            return View(dto);
        }

        User user = new User();
        user.Username = dto.Username;
        user.Email = email;
        user.PasswordHash = hasher.HashPassword(user, dto.Password);
        db.Users.Add(user);
        db.SaveChanges();

        TempData["Success"] = "Nalog je kreiran. Sada se prijavite.";
        return RedirectToAction("Login");
    }

    /// Login - prikazuje formu za prijavu
    [HttpGet]
    public IActionResult Login()
    {
        return View(new LoginDto());
    }

    /// Login - proverava email i lozinku i izdaje kolacic sa podacima o korisniku (Id, ime, uloga)
    [HttpPost]
    public IActionResult Login(LoginDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        string email = dto.Email.Trim().ToLower();
        User user = db.Users.FirstOrDefault(u => u.Email == email);
        if (user == null || hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Pogrešan email ili lozinka.");
            return View(dto);
        }

        List<Claim> claims = new List<Claim>();
        claims.Add(new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()));
        claims.Add(new Claim(ClaimTypes.Name, user.Username));
        claims.Add(new Claim(ClaimTypes.Role, user.Role));
        ClaimsIdentity identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.SignInAsync(new ClaimsPrincipal(identity)).Wait();

        return RedirectToAction("Index", "Home");
    }

    /// Logout - brise kolacic sesije
    [HttpPost]
    public IActionResult Logout()
    {
        HttpContext.SignOutAsync().Wait();
        return RedirectToAction("Index", "Home");
    }

    /// ChangePassword - prikazuje formu za promenu lozinke
    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordDto());
    }

    /// ChangePassword - menja lozinku nakon provere stare lozinke
    [Authorize]
    [HttpPost]
    public IActionResult ChangePassword(ChangePasswordDto dto)
    {
        if (!ModelState.IsValid)
        {
            return View(dto);
        }

        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        User user = db.Users.Find(userId);
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, dto.OldPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("OldPassword", "Trenutna lozinka nije ispravna.");
            return View(dto);
        }
        if (!IsStrongPassword(dto.NewPassword))
        {
            ModelState.AddModelError("NewPassword", "Lozinka mora imati bar 8 karaktera i jednu cifru.");
            return View(dto);
        }

        user.PasswordHash = hasher.HashPassword(user, dto.NewPassword);
        db.SaveChanges();
        TempData["Success"] = "Lozinka je promenjena.";
        return RedirectToAction("ChangePassword");
    }

    /// AccessDenied - korisnik bez prava pristupa (npr. na admin stranu) vraca se na pocetnu sa porukom
    public IActionResult AccessDenied()
    {
        TempData["Error"] = "Nemate pravo pristupa toj stranici.";
        return RedirectToAction("Index", "Home");
    }

    /// IsStrongPassword - lozinka ima bar 8 karaktera i bar jednu cifru
    private bool IsStrongPassword(string password)
    {
        if (password.Length < 8)
        {
            return false;
        }
        foreach (char c in password)
        {
            if (char.IsDigit(c))
            {
                return true;
            }
        }
        return false;
    }
}
