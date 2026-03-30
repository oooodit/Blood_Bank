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

            ViewData["BloodStockDict"] = _context.BloodStock
                .ToDictionary(s => s.BloodGroup, s => s.UnitsAvailable);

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

            var stock = _context.BloodStock.FirstOrDefault(s => s.BloodGroup == request.BloodGroup);

            if (stock == null || stock.UnitsAvailable == 0)
            {
                TempData["Error"] = $"Cannot approve: No {request.BloodGroup} blood units available in stock!";
                return RedirectToAction("BloodRequests");
            }

            if (stock.UnitsAvailable < request.UnitsRequired)
            {
                TempData["Error"] = $"Cannot approve: Only {stock.UnitsAvailable} unit(s) of {request.BloodGroup} available, but {request.UnitsRequired} unit(s) required!";
                return RedirectToAction("BloodRequests");
            }

            stock.UnitsAvailable -= request.UnitsRequired;
            stock.LastUpdatedDate = DateTime.Now;
            _context.BloodStock.Update(stock);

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

        // ── EDIT BLOOD STOCK ──────────────────────────────────────
        [HttpGet]
        public IActionResult EditBloodStock(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var stock = _context.BloodStock.FirstOrDefault(s => s.BloodStockId == id);
            if (stock == null) return RedirectToAction("Dashboard");
            return View(stock);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditBloodStock(BloodStock model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            if (!ModelState.IsValid) return View(model);

            var stock = _context.BloodStock.FirstOrDefault(s => s.BloodStockId == model.BloodStockId);
            if (stock == null) return RedirectToAction("Dashboard");

            if (model.UnitsAvailable < 0)
            {
                ModelState.AddModelError("UnitsAvailable", "Units cannot be negative.");
                return View(model);
            }

            stock.UnitsAvailable = model.UnitsAvailable;
            stock.MinimumThreshold = model.MinimumThreshold;
            stock.LastUpdatedDate = DateTime.Now;
            _context.SaveChanges();

            TempData["Success"] = $"{stock.BloodGroup} blood stock updated successfully!";
            return RedirectToAction("Dashboard");
        }

        // ── MANAGE DONORS ─────────────────────────────────────────
        public IActionResult ManageDonors()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var donors = _context.Donors.OrderBy(d => d.Name).ToList();
            return View(donors);
        }

        [HttpGet]
        public IActionResult EditDonor(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var donor = _context.Donors.FirstOrDefault(d => d.DonorEntityId == id);
            if (donor == null)
            {
                TempData["Error"] = "Donor not found.";
                return RedirectToAction("ManageDonors");
            }
            return View(donor);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditDonor(DonorEntity model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            if (!ModelState.IsValid) return View(model);

            var donor = _context.Donors.FirstOrDefault(d => d.DonorEntityId == model.DonorEntityId);
            if (donor == null)
            {
                TempData["Error"] = "Donor not found.";
                return RedirectToAction("ManageDonors");
            }

            donor.Name = model.Name;
            donor.Age = model.Age;
            donor.Gender = model.Gender;
            donor.BloodGroup = model.BloodGroup;
            donor.ContactNo = model.ContactNo;
            donor.City = model.City;
            donor.LastDonationDate = model.LastDonationDate;
            donor.IsActive = model.IsActive;

            _context.SaveChanges();

            TempData["Success"] = $"Donor '{donor.Name}' updated successfully!";
            return RedirectToAction("ManageDonors");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleDonorStatus(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var donor = _context.Donors.FirstOrDefault(d => d.DonorEntityId == id);
            if (donor == null) return RedirectToAction("ManageDonors");

            donor.IsActive = !donor.IsActive;
            _context.SaveChanges();

            TempData["Success"] = $"Donor '{donor.Name}' has been {(donor.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction("ManageDonors");
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}