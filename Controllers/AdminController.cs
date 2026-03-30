using Blood_Bank.Data;
using Blood_Bank.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.IO;
using iText.Kernel.Pdf;
using iText.Layout;
using iText.Layout.Element;
using iText.Layout.Properties;
using iText.Kernel.Colors;
using iText.Kernel.Font;
using iText.IO.Font.Constants;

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

        // ── CAMP REGISTRATIONS ────────────────────────────────────
        public async Task<IActionResult> CampRegistrations()
        {
            var registrations = await _context.CampRegistrations
                .Include(cr => cr.Camp)
                .Include(cr => cr.User)
                .OrderByDescending(cr => cr.RegisteredOn)
                .ToListAsync();

            return View(registrations);
        }

        // ── REPORTS ───────────────────────────────────────────────
        public IActionResult Reports()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            return View();
        }

        // ── PDF HELPERS ───────────────────────────────────────────
        private static void AddTitle(Document doc, string text)
        {
            var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
            doc.Add(new Paragraph(text)
                .SetFont(font).SetFontSize(18)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetMarginBottom(4));
        }

        private static void AddSubtitle(Document doc, string text)
        {
            doc.Add(new Paragraph(text)
                .SetFontSize(10)
                .SetTextAlignment(TextAlignment.CENTER)
                .SetFontColor(ColorConstants.GRAY)
                .SetMarginBottom(16));
        }

        private static Cell HeaderCell(string text)
        {
            var font = PdfFontFactory.CreateFont(StandardFonts.HELVETICA_BOLD);
            return new Cell()
                .Add(new Paragraph(text).SetFont(font).SetFontColor(ColorConstants.WHITE))
                .SetBackgroundColor(new DeviceRgb(220, 20, 60))
                .SetPadding(6);
        }

        private static Cell DataCell(string? text)
        {
            return new Cell()
                .Add(new Paragraph(text ?? "-"))
                .SetPadding(5);
        }

        // ── DOWNLOAD: Blood Stock ─────────────────────────────────
        public async Task<IActionResult> DownloadBloodStockPdf()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var stocks = await _context.BloodStock
                .OrderBy(s => s.BloodGroup)
                .ToListAsync();

            using var ms = new MemoryStream();
            var writer = new PdfWriter(ms);
            var pdf = new PdfDocument(writer);
            var doc = new Document(pdf);

            AddTitle(doc, "Blood Bank Management System");
            AddSubtitle(doc, $"Blood Stock Report  |  Generated: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var table = new Table(UnitValue.CreatePercentArray(new[] { 25f, 25f, 25f, 25f }))
                .UseAllAvailableWidth();

            table.AddHeaderCell(HeaderCell("Blood Group"));
            table.AddHeaderCell(HeaderCell("Units Available"));
            table.AddHeaderCell(HeaderCell("Min. Threshold"));
            table.AddHeaderCell(HeaderCell("Status"));

            foreach (var s in stocks)
            {
                string status = s.UnitsAvailable <= s.MinimumThreshold ? "Low Stock" : "Adequate";
                table.AddCell(DataCell(s.BloodGroup));
                table.AddCell(DataCell(s.UnitsAvailable.ToString()));
                table.AddCell(DataCell(s.MinimumThreshold.ToString()));
                table.AddCell(DataCell(status));
            }

            doc.Add(table);
            doc.Close();

            return File(ms.ToArray(), "application/pdf",
                $"BloodStock_Report_{DateTime.Now:ddMMyyyy}.pdf");
        }

        // ── DOWNLOAD: Blood Requests ──────────────────────────────
        public async Task<IActionResult> DownloadBloodRequestsPdf()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var requests = await _context.BloodRequests
                .OrderByDescending(r => r.RequestDate)
                .ToListAsync();

            using var ms = new MemoryStream();
            var writer = new PdfWriter(ms);
            var pdf = new PdfDocument(writer);
            var doc = new Document(pdf, iText.Kernel.Geom.PageSize.A4.Rotate());

            AddTitle(doc, "Blood Bank Management System");
            AddSubtitle(doc, $"Blood Requests Report  |  Generated: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var table = new Table(UnitValue.CreatePercentArray(new[] { 18f, 12f, 10f, 12f, 10f, 16f, 22f }))
                .UseAllAvailableWidth();

            table.AddHeaderCell(HeaderCell("Patient Name"));
            table.AddHeaderCell(HeaderCell("Blood Group"));
            table.AddHeaderCell(HeaderCell("Units"));
            table.AddHeaderCell(HeaderCell("Type"));
            table.AddHeaderCell(HeaderCell("Status"));
            table.AddHeaderCell(HeaderCell("Request Date"));
            table.AddHeaderCell(HeaderCell("Hospital"));

            foreach (var r in requests)
            {
                table.AddCell(DataCell(r.PatientName));
                table.AddCell(DataCell(r.BloodGroup));
                table.AddCell(DataCell(r.UnitsRequired.ToString()));
                table.AddCell(DataCell(r.RequestType));
                table.AddCell(DataCell(r.Status));
                table.AddCell(DataCell(r.RequestDate.ToString("dd/MM/yyyy")));
                table.AddCell(DataCell(r.HospitalName));
            }

            doc.Add(table);
            doc.Close();

            return File(ms.ToArray(), "application/pdf",
                $"BloodRequests_Report_{DateTime.Now:ddMMyyyy}.pdf");
        }

        // ── DOWNLOAD: Donors ──────────────────────────────────────
        public async Task<IActionResult> DownloadDonorsPdf()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var donors = await _context.Donors
                .OrderBy(d => d.Name)
                .ToListAsync();

            using var ms = new MemoryStream();
            var writer = new PdfWriter(ms);
            var pdf = new PdfDocument(writer);
            var doc = new Document(pdf, iText.Kernel.Geom.PageSize.A4.Rotate());

            AddTitle(doc, "Blood Bank Management System");
            AddSubtitle(doc, $"Donors Report  |  Generated: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var table = new Table(UnitValue.CreatePercentArray(new[] { 22f, 8f, 10f, 12f, 16f, 16f, 8f, 8f }))
                .UseAllAvailableWidth();

            table.AddHeaderCell(HeaderCell("Name"));
            table.AddHeaderCell(HeaderCell("Age"));
            table.AddHeaderCell(HeaderCell("Gender"));
            table.AddHeaderCell(HeaderCell("Blood Group"));
            table.AddHeaderCell(HeaderCell("Contact"));
            table.AddHeaderCell(HeaderCell("City"));
            table.AddHeaderCell(HeaderCell("Last Donation"));
            table.AddHeaderCell(HeaderCell("Active"));

            foreach (var d in donors)
            {
                table.AddCell(DataCell(d.Name));
                table.AddCell(DataCell(d.Age.ToString()));
                table.AddCell(DataCell(d.Gender));
                table.AddCell(DataCell(d.BloodGroup));
                table.AddCell(DataCell(d.ContactNo));
                table.AddCell(DataCell(d.City));
                table.AddCell(DataCell(d.LastDonationDate.HasValue
                    ? d.LastDonationDate.Value.ToString("dd/MM/yyyy") : "Never"));
                table.AddCell(DataCell(d.IsActive ? "Yes" : "No"));
            }

            doc.Add(table);
            doc.Close();

            return File(ms.ToArray(), "application/pdf",
                $"Donors_Report_{DateTime.Now:ddMMyyyy}.pdf");
        }

        // ── DOWNLOAD: Camp Registrations ──────────────────────────
        public async Task<IActionResult> DownloadCampRegistrationsPdf()
        {
            if (HttpContext.Session.GetString("Role") != "Admin")
                return RedirectToAction("Login");

            var regs = await _context.CampRegistrations
                .Include(cr => cr.Camp)
                .Include(cr => cr.User)
                .OrderByDescending(cr => cr.RegisteredOn)
                .ToListAsync();

            // Get donor contact numbers mapped by UserId
            var donorContacts = await _context.Donors
                .ToDictionaryAsync(d => d.UserId, d => new { d.Name, d.ContactNo, d.BloodGroup });

            using var ms = new MemoryStream();
            var writer = new PdfWriter(ms);
            var pdf = new PdfDocument(writer);
            var doc = new Document(pdf, iText.Kernel.Geom.PageSize.A4.Rotate());

            AddTitle(doc, "Blood Bank Management System");
            AddSubtitle(doc, $"Camp Registrations Report  |  Generated: {DateTime.Now:dd/MM/yyyy HH:mm}");

            var table = new Table(UnitValue.CreatePercentArray(new[] { 22f, 18f, 16f, 14f, 12f, 18f }))
                .UseAllAvailableWidth();

            table.AddHeaderCell(HeaderCell("Camp Name"));
            table.AddHeaderCell(HeaderCell("Location"));
            table.AddHeaderCell(HeaderCell("Donor Name"));
            table.AddHeaderCell(HeaderCell("Blood Group"));
            table.AddHeaderCell(HeaderCell("Contact No."));
            table.AddHeaderCell(HeaderCell("Registered On"));

            foreach (var r in regs)
            {
                var userId = r.User?.UserId ?? 0;
                donorContacts.TryGetValue(userId, out var donor);

                table.AddCell(DataCell(r.Camp?.Name));
                table.AddCell(DataCell(r.Camp?.Location));
                table.AddCell(DataCell(donor?.Name ?? r.User?.Username));
                table.AddCell(DataCell(donor?.BloodGroup ?? "-"));
                table.AddCell(DataCell(donor?.ContactNo ?? "-"));
                table.AddCell(DataCell(r.RegisteredOn.ToString("dd/MM/yyyy HH:mm")));
            }

            doc.Add(table);
            doc.Close();

            return File(ms.ToArray(), "application/pdf",
                $"CampRegistrations_Report_{DateTime.Now:ddMMyyyy}.pdf");
        }

        // ── LOGOUT ────────────────────────────────────────────────
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login");
        }
    }
}