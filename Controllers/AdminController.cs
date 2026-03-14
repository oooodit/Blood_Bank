using Blood_Bank.Data;
using Blood_Bank.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Linq;

namespace Blood_Bank.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (HttpContext.Session.GetString("Role") == "Admin")
                return RedirectToAction("Dashboard");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Login(AdminLoginViewModel model)
        {
            if (!ModelState.IsValid) return View(model);

            var admin = _context.Users.FirstOrDefault(u =>
                u.Username == model.Username &&
                u.PasswordHash == model.Password &&
                u.Role == "Admin" &&
                u.IsActive);

            if (admin == null)
            {
                ModelState.AddModelError("", "Invalid admin credentials.");
                return View(model);
            }

            HttpContext.Session.SetInt32("UserId", admin.UserId);
            HttpContext.Session.SetString("Username", admin.Username);
            HttpContext.Session.SetString("Role", admin.Role);

            return RedirectToAction("Dashboard");
        }

        public IActionResult Dashboard()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            ViewData["TotalDonors"] = _context.Donors.Count();
            ViewData["TotalUsers"] = _context.Users.Count();
            ViewData["TotalRequests"] = _context.BloodRequests.Count();
            ViewData["TotalCamps"] = _context.Camps.Count();
            ViewData["PendingRequests"] = _context.BloodRequests.Count(r => r.Status == "Pending");
            ViewData["ApprovedRequests"] = _context.BloodRequests.Count(r => r.Status == "Approved");
            ViewData["RejectedRequests"] = _context.BloodRequests.Count(r => r.Status == "Rejected");
            ViewData["TotalUnits"] = _context.BloodStock.Sum(s => s.UnitsAvailable);
            ViewData["BloodStock"] = _context.BloodStock.OrderBy(s => s.BloodGroup).ToList();

            return View();
        }

        public IActionResult BloodRequests()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var requests = _context.BloodRequests
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ApproveRequest(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var request = _context.BloodRequests.FirstOrDefault(r => r.BloodRequestId == id);
            if (request == null) return RedirectToAction("BloodRequests");

            // ✅ Deduct from BloodStock when approving
            var stock = _context.BloodStock
                .FirstOrDefault(s => s.BloodGroup == request.BloodGroup);

            if (stock != null && stock.UnitsAvailable >= request.UnitsRequired)
            {
                stock.UnitsAvailable -= request.UnitsRequired;
                stock.LastUpdatedDate = DateTime.Now;
                _context.BloodStock.Update(stock);
            }
            else
            {
                TempData["Error"] = $"Not enough {request.BloodGroup} units in stock to approve this request!";
                return RedirectToAction("BloodRequests");
            }

            request.Status = "Approved";
            request.ProcessedByUserId = HttpContext.Session.GetInt32("UserId");
            request.ProcessedDate = DateTime.Now;
            _context.SaveChanges();

            TempData["Success"] = $"Request approved. {request.UnitsRequired} units of {request.BloodGroup} deducted from stock.";
            return RedirectToAction("BloodRequests");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RejectRequest(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var request = _context.BloodRequests.FirstOrDefault(r => r.BloodRequestId == id);
            if (request == null) return RedirectToAction("BloodRequests");

            request.Status = "Rejected";
            request.ProcessedByUserId = HttpContext.Session.GetInt32("UserId");
            request.ProcessedDate = DateTime.Now;
            _context.SaveChanges();

            TempData["Error"] = "Request rejected.";
            return RedirectToAction("BloodRequests");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}
