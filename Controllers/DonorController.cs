using Blood_Bank.Data;
using Blood_Bank.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Blood_Bank.Controllers
{
    public class DonorController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DonorController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Donor" && role != "Admin")
                return RedirectToAction("Index", "Home");

            var existingDonor = _context.Donors.FirstOrDefault(d => d.UserId == userId.Value);

            if (existingDonor == null)
                return RedirectToAction("AddDonor");

            if (role == "Admin")
                return RedirectToAction("DonorList");

            return RedirectToAction("DonorDashboard");
        }

        [HttpGet]
        public IActionResult AddDonor()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Donor" && role != "Admin")
                return RedirectToAction("Index", "Home");

            var existingDonor = _context.Donors.FirstOrDefault(d => d.UserId == userId.Value);

            if (existingDonor != null)
            {
                if (role == "Admin")
                    return RedirectToAction("DonorList");

                return RedirectToAction("DonorDashboard");
            }

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddDonor(DonorModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Donor" && role != "Admin")
                return RedirectToAction("Index", "Home");

            if (model.HasDonatedBefore == false)
                model.LastDonationDate = null;

            if (!ModelState.IsValid)
                return View(model);

            var existingDonor = _context.Donors.FirstOrDefault(d => d.UserId == userId.Value);
            if (existingDonor != null)
            {
                ModelState.AddModelError("", "Donor profile already exists.");
                return View(model);
            }

            var donor = new DonorEntity
            {
                UserId = userId.Value,
                Name = model.Name,
                Age = model.Age,
                Gender = model.Gender,
                BloodGroup = model.BloodGroup,
                ContactNo = model.MobileNumber,
                City = model.City,
                LastDonationDate = model.LastDonationDate,
                IsActive = true
            };

            _context.Donors.Add(donor);
            _context.SaveChanges();

            if (role == "Admin")
                return RedirectToAction("DonorList");

            return RedirectToAction("DonorDashboard");
        }

        public IActionResult DonorDashboard()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Donor")
                return RedirectToAction("Index", "Home");

            var donor = _context.Donors
                .AsNoTracking()
                .FirstOrDefault(d => d.UserId == userId.Value);

            if (donor == null)
                return RedirectToAction("AddDonor");

            if (donor.LastDonationDate.HasValue)
            {
                ViewBag.LastDonationDate = donor.LastDonationDate.Value.ToString("dd MMM yyyy");
                ViewBag.NextEligibleDate = donor.LastDonationDate.Value.AddDays(56).ToString("dd MMM yyyy");
            }
            else
            {
                ViewBag.LastDonationDate = "No previous donation recorded";
                ViewBag.NextEligibleDate = "Eligible after first donation is recorded";
            }

            // donation count for this donor
            ViewBag.TotalDonations = _context.Donations
                .Count(d => d.DonorId == donor.DonorEntityId);

            return View(donor);
        }

        // ── NEW: Show Record Donation form ──────────────────────────────
        [HttpGet]
        public IActionResult RecordDonation()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null) return RedirectToAction("Login", "User");
            if (role != "Donor") return RedirectToAction("Index", "Home");

            var donor = _context.Donors.FirstOrDefault(d => d.UserId == userId.Value);
            if (donor == null) return RedirectToAction("AddDonor");

            // eligibility check — must be 56 days since last donation
            if (donor.LastDonationDate.HasValue &&
                donor.LastDonationDate.Value.AddDays(56) > DateTime.Today)
            {
                TempData["Error"] = "You are not eligible yet. Next eligible date: "
                    + donor.LastDonationDate.Value.AddDays(56).ToString("dd MMM yyyy");
                return RedirectToAction("DonorDashboard");
            }

            ViewBag.BloodGroup = donor.BloodGroup;
            ViewBag.DonorName = donor.Name;
            return View();
        }

        // ── NEW: Save donation ──────────────────────────────────────────
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RecordDonation(DateTime donationDate, int unitsDonated)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null) return RedirectToAction("Login", "User");

            var donor = _context.Donors.FirstOrDefault(d => d.UserId == userId.Value);
            if (donor == null) return RedirectToAction("AddDonor");

            // 1. Save to Donations table
            var donation = new Donation
            {
                DonorId = donor.DonorEntityId,
                BloodGroup = donor.BloodGroup,
                UnitsDonated = unitsDonated,
                DonationDate = donationDate,
                ExpiryDate = donationDate.AddDays(42),  // blood expires in 42 days
                Status = "Collected"
            };
            _context.Donations.Add(donation);

            // 2. Update LastDonationDate on donor profile
            donor.LastDonationDate = donationDate;
            _context.Donors.Update(donor);

            // 3. Increase BloodStock units
            var stock = _context.BloodStock
                .FirstOrDefault(s => s.BloodGroup == donor.BloodGroup);
            if (stock != null)
            {
                stock.UnitsAvailable += unitsDonated;
                _context.BloodStock.Update(stock);
            }

            _context.SaveChanges();

            TempData["Success"] = "Donation recorded successfully! Thank you 🩸";
            return RedirectToAction("DonorDashboard");
        }

        public IActionResult DonorList()
        {
            var role = HttpContext.Session.GetString("Role");

            if (role != "Admin")
                return RedirectToAction("Index", "Home");

            var donors = _context.Donors
                .AsNoTracking()
                .OrderByDescending(d => d.DonorEntityId)
                .Select(d => new DonorModel
                {
                    DonorId = d.DonorEntityId,
                    Name = d.Name,
                    BloodGroup = d.BloodGroup,
                    Age = d.Age,
                    Gender = d.Gender,
                    MobileNumber = d.ContactNo,
                    City = d.City,
                    LastDonationDate = d.LastDonationDate
                })
                .ToList();

            return View(donors);
        }
    }
}
