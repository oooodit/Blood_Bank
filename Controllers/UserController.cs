using Blood_Bank.Data;
using Blood_Bank.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace Blood_Bank.Controllers
{
    public class UserController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UserController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(string username, string password)
        {
            var user = _context.Users.FirstOrDefault(u =>
                u.Username == username &&
                u.PasswordHash == password &&
                u.IsActive);

            if (user == null)
            {
                ViewBag.Error = "Invalid username or password.";
                return View();
            }

            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("Role", user.Role);

            if (user.Role == "Admin")
                return RedirectToAction("Dashboard", "Admin");

            if (user.Role == "Donor")
            {
                var donorProfileExists = _context.Donors.Any(d => d.UserId == user.UserId);

                if (donorProfileExists)
                    return RedirectToAction("DonorDashboard", "Donor"); // ✅ FIXED

                return RedirectToAction("AddDonor", "Donor");
            }

            if (user.Role == "Seeker")
                return RedirectToAction("Index", "Seekers");

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            model.Username = model.Username?.Trim();
            model.Email = model.Email?.Trim();

            if (string.IsNullOrWhiteSpace(model.Role) ||
                (model.Role != "Donor" && model.Role != "Seeker"))
            {
                ModelState.AddModelError("Role", "Please select Donor or Seeker.");
                return View(model);
            }

            var existingUsername = _context.Users.FirstOrDefault(u => u.Username == model.Username);
            if (existingUsername != null)
            {
                ViewBag.Error = "Username already exists.";
                return View(model);
            }

            var existingEmail = _context.Users.FirstOrDefault(u => u.Email == model.Email);
            if (existingEmail != null)
            {
                ViewBag.Error = "Email already registered.";
                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                PasswordHash = model.Password,
                Role = model.Role,
                IsActive = true,
                CreatedDate = DateTime.Now
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            HttpContext.Session.SetInt32("UserId", user.UserId);
            HttpContext.Session.SetString("Username", user.Username);
            HttpContext.Session.SetString("Role", user.Role);

            if (user.Role == "Donor")
                return RedirectToAction("AddDonor", "Donor");

            if (user.Role == "Seeker")
                return RedirectToAction("Index", "Seekers");

            return RedirectToAction("Index", "Home");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}
