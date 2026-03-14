using Blood_Bank.Data;
using Blood_Bank.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;

namespace Blood_Bank.Controllers
{
    public class SeekersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SeekersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Seeker" && role != "Admin")
                return RedirectToAction("Index", "Home");

            return View(new SeekerRequestViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitRequest(SeekerRequestViewModel model)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Seeker" && role != "Admin")
                return RedirectToAction("Index", "Home");

            // hospital / personal specific validation
            if (model.RequestType == "Hospital")
            {
                if (string.IsNullOrWhiteSpace(model.HospitalName))
                {
                    ModelState.AddModelError("HospitalName",
                        "Hospital name is required for hospital requests.");
                }
            }
            else
            {
                // Personal request → ensure no HospitalName error blocks submit
                ModelState.Remove("HospitalName");
            }

            if (!ModelState.IsValid)
                return View("Index", model);

            var request = new BloodRequest
            {
                CreatedByUserId = userId.Value,
                PatientName = model.PatientName.Trim(),
                RequestType = model.RequestType,
                HospitalName = model.RequestType == "Hospital"
                    ? (model.HospitalName ?? string.Empty).Trim()
                    : string.Empty,   // save empty string for Personal
                BloodGroup = model.BloodGroup,
                UnitsRequired = model.UnitsRequired,
                RequestDate = DateTime.Now,
                Status = "Pending"
            };

            _context.BloodRequests.Add(request);
            _context.SaveChanges();

            return RedirectToAction("RequestSubmitted", new { id = request.BloodRequestId });
        }

        [HttpGet]
        public IActionResult RequestSubmitted(int id)
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            var request = _context.BloodRequests
                .AsNoTracking()
                .FirstOrDefault(r => r.BloodRequestId == id);

            if (request == null)
                return RedirectToAction("Index");

            if (role != "Admin" && request.CreatedByUserId != userId.Value)
                return RedirectToAction("Index", "Home");

            return View(request);
        }

        [HttpGet]
        public IActionResult MyRequests()
        {
            var userId = HttpContext.Session.GetInt32("UserId");
            var role = HttpContext.Session.GetString("Role");

            if (userId == null)
                return RedirectToAction("Login", "User");

            if (role != "Seeker")
                return RedirectToAction("Index", "Home");

            var requests = _context.BloodRequests
                .AsNoTracking()
                .Where(r => r.CreatedByUserId == userId.Value)
                .OrderByDescending(r => r.RequestDate)
                .ToList();

            return View(requests);
        }
    }
}
