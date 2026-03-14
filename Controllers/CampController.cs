using Blood_Bank.Data;
using Blood_Bank.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Blood_Bank.Controllers
{
    public class CampController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CampController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            var camps = _context.Camps
                .Include(c => c.Registrations)
                .OrderBy(c => c.StartDate)
                .ToList();

            return View(camps);
        }

        [HttpGet]
        public IActionResult AddCamp()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            return View(new CampFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AddCamp(CampFormViewModel model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            if (!ModelState.IsValid)
                return View(model);

            var camp = new Camp
            {
                Name = model.Name.Trim(),
                Location = model.Location.Trim(),
                StartDate = model.StartDate.Value,
                EndDate = model.EndDate.Value,
                Organizer = model.Organizer.Trim()
            };

            _context.Camps.Add(camp);
            _context.SaveChanges();

            TempData["Success"] = "Camp created successfully.";
            return RedirectToAction("Manage");
        }

        [HttpGet]
        public IActionResult Manage()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            var camps = _context.Camps
                .Include(c => c.Registrations)
                .OrderByDescending(c => c.StartDate)
                .ToList();

            return View(camps);
        }

        [HttpGet]
        public IActionResult EditCamp(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            var camp = _context.Camps.FirstOrDefault(c => c.CampId == id);
            if (camp == null)
                return RedirectToAction("Manage");

            var model = new CampFormViewModel
            {
                CampId = camp.CampId,
                Name = camp.Name,
                Location = camp.Location,
                StartDate = camp.StartDate,
                EndDate = camp.EndDate,
                Organizer = camp.Organizer
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditCamp(CampFormViewModel model)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            if (!ModelState.IsValid)
                return View(model);

            var camp = _context.Camps.FirstOrDefault(c => c.CampId == model.CampId);
            if (camp == null)
                return RedirectToAction("Manage");

            camp.Name = model.Name.Trim();
            camp.Location = model.Location.Trim();
            camp.StartDate = model.StartDate.Value;
            camp.EndDate = model.EndDate.Value;
            camp.Organizer = model.Organizer.Trim();

            _context.SaveChanges();

            TempData["Success"] = "Camp updated successfully.";
            return RedirectToAction("Manage");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteCamp(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            var camp = _context.Camps
                .Include(c => c.Registrations)
                .FirstOrDefault(c => c.CampId == id);

            if (camp == null)
                return RedirectToAction("Manage");

            if (camp.Registrations != null && camp.Registrations.Any())
            {
                _context.CampRegistrations.RemoveRange(camp.Registrations);
            }

            _context.Camps.Remove(camp);
            _context.SaveChanges();

            TempData["Success"] = "Camp deleted successfully.";
            return RedirectToAction("Manage");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult RegisterInterest(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Donor")
                return RedirectToAction("Index", "Home");

            var donor = _context.Donors.FirstOrDefault(d => d.UserId == userId.Value);
            if (donor == null)
                return RedirectToAction("AddDonor", "Donor");

            var camp = _context.Camps.FirstOrDefault(c => c.CampId == id);
            if (camp == null)
                return RedirectToAction("Index");

            var alreadyRegistered = _context.CampRegistrations
                .Any(r => r.CampId == id && r.UserId == userId.Value);

            if (alreadyRegistered)
            {
                TempData["Error"] = "You have already shown interest in this camp.";
                return RedirectToAction("Index");
            }

            var registration = new CampRegistration
            {
                CampId = id,
                UserId = userId.Value,
                RegisteredOn = DateTime.Now
            };

            _context.CampRegistrations.Add(registration);
            _context.SaveChanges();

            TempData["Success"] = "Your interest has been registered successfully.";
            return RedirectToAction("MyRegistrations");
        }

        [HttpGet]
        public IActionResult MyRegistrations()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Donor")
                return RedirectToAction("Index", "Home");

            var registrations = _context.CampRegistrations
                .Include(r => r.Camp)
                .Where(r => r.UserId == userId.Value)
                .OrderByDescending(r => r.RegisteredOn)
                .ToList();

            return View(registrations);
        }

        [HttpGet]
        public IActionResult CampRegistrations(int id)
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login", "Admin");

            var camp = _context.Camps.FirstOrDefault(c => c.CampId == id);
            if (camp == null)
                return RedirectToAction("Manage");

            ViewBag.CampName = camp.Name;

            var registrants = _context.CampRegistrations
                .Where(r => r.CampId == id)
                .Join(
                    _context.Donors,
                    reg => reg.UserId,
                    donor => donor.UserId,
                    (reg, donor) => new CampRegistrantViewModel
                    {
                        CampRegistrationId = reg.CampRegistrationId,
                        UserId = reg.UserId,
                        DonorName = donor.Name,
                        BloodGroup = donor.BloodGroup,
                        ContactNo = donor.ContactNo,
                        City = donor.City,
                        RegisteredOn = reg.RegisteredOn
                    })
                .OrderByDescending(x => x.RegisteredOn)
                .ToList();

            return View(registrants);
        }
    }
}
