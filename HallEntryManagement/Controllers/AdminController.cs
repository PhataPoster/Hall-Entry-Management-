using HallEntryManagement.Data;
using HallEntryManagement.Models;
using Microsoft.AspNetCore.Hosting;  // <-- for IWebHostEnvironment
using Microsoft.AspNetCore.Http;     // <-- for IFormFile, Session
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
namespace HallEntryManagement.Controllers
{
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        public AdminController(ApplicationDbContext context)
        {
            _context = context;
            _env = env;
        }

        // ===== Dashboard =====
        public IActionResult Dashboard()
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");
            // Later: compute stats from DB
            return View();
        }
        private bool IsLoggedIn()
        {
            return !string.IsNullOrEmpty(HttpContext.Session.GetString("UserEmail"));
        }
        // ===== STUDENTS =====

        // List
        public async Task<IActionResult> Students()
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");
            var students = await _context.Students
                .OrderBy(s => s.StudentId)
                .ToListAsync();

            return View(students);
        }

        // Add/Edit form (GET)
        [HttpGet]
        public async Task<IActionResult> StudentForm(int? id)
        {
            if (id == null)
            {
                return View(new Student());
            }

            var student = await _context.Students.FindAsync(id.Value);
            if (student == null)
                return NotFound();

            return View(student);
        }

        // Add/Edit form (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StudentForm(Student model, IFormFile? photoFile)
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            // Handle photo upload
            if (photoFile != null && photoFile.Length > 0)
            {
                var photoPath = await SavePhotoAsync(photoFile, "students");
                if (photoPath != null)
                    model.PhotoPath = photoPath;
            }

            if (model.Id == 0)
            {
                _context.Students.Add(model);
            }
            else
            {
                _context.Students.Update(model);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Students));
        }

        // Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStudent(int id)
        {
            var student = await _context.Students.FindAsync(id);
            if (student != null)
            {
                _context.Students.Remove(student);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Students));
        }

        // ===== STAFF =====

        // List
        public async Task<IActionResult> Staff()
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");
            var staffList = await _context.Staff
                .OrderBy(s => s.StaffId)
                .ToListAsync();

            return View(staffList);
        }

        // Add/Edit form (GET)
        [HttpGet]
        public async Task<IActionResult> StaffForm(int? id)
        {
            if (id == null)
            {
                return View(new Staff());
            }

            var staff = await _context.Staff.FindAsync(id.Value);
            if (staff == null)
                return NotFound();

            return View(staff);
        }

        // Add/Edit form (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StaffForm(Staff model, IFormFile? photoFile)
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            if (photoFile != null && photoFile.Length > 0)
            {
                var photoPath = await SavePhotoAsync(photoFile, "staff");
                if (photoPath != null)
                    model.PhotoPath = photoPath;
            }

            if (model.Id == 0)
            {
                _context.Staff.Add(model);
            }
            else
            {
                _context.Staff.Update(model);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Staff));
        }
        // Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteStaff(int id)
        {
            var staff = await _context.Staff.FindAsync(id);
            if (staff != null)
            {
                _context.Staff.Remove(staff);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Staff));
        }

        // ===== PROVOSTS =====

        // List
        public async Task<IActionResult> Provosts()
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");
            var provosts = await _context.Provosts
                .OrderBy(p => p.Name)
                .ToListAsync();

            return View(provosts);
        }

        // Add/Edit form (GET)
        [HttpGet]
        public async Task<IActionResult> ProvostForm(int? id)
        {
            if (id == null)
            {
                return View(new Provost());
            }

            var provost = await _context.Provosts.FindAsync(id.Value);
            if (provost == null)
                return NotFound();

            return View(provost);
        }

        // Add/Edit form (POST)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProvostForm(Provost model, IFormFile? photoFile)
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
                return View(model);

            // Enforce firstname.lastname@just.edu.bd
            var pattern = @"^[a-zA-Z]+\.[a-zA-Z]+@just\.edu\.bd$";
            if (!System.Text.RegularExpressions.Regex.IsMatch(model.Email, pattern))
            {
                ModelState.AddModelError("Email", "Email must be in the format firstname.lastname@just.edu.bd and domain must be just.edu.bd.");
                return View(model);
            }

            // Handle photo upload
            if (photoFile != null && photoFile.Length > 0)
            {
                var photoPath = await SavePhotoAsync(photoFile, "provosts");
                if (photoPath != null)
                    model.PhotoPath = photoPath;
            }

            // Save Provost
            if (model.Id == 0)
                _context.Provosts.Add(model);
            else
                _context.Provosts.Update(model);

            await _context.SaveChangesAsync();

            // Ensure there is an AppUser for this provost email
            var existingUser = await _context.AppUsers
                .FirstOrDefaultAsync(u => u.Email == model.Email);

            if (existingUser == null)
            {
                var defaultPassword = "123456"; // or generate one
                var newUser = new AppUser
                {
                    Email = model.Email,
                    Password = defaultPassword,
                    Role = model.Role
                };
                _context.AppUsers.Add(newUser);
                await _context.SaveChangesAsync();

                TempData["Info"] = $"Login account created for {model.Email} with default password: {defaultPassword}";
            }
            else
            {
                existingUser.Role = model.Role;
                _context.AppUsers.Update(existingUser);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Provosts));
        }
        // Delete
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProvost(int id)
        {
            var provost = await _context.Provosts.FindAsync(id);
            if (provost != null)
            {
                _context.Provosts.Remove(provost);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Provosts));
        }

        // ===== LOGS =====

        public async Task<IActionResult> Logs()
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");
            var logs = await _context.HallEntryLogs
                .OrderByDescending(l => l.EntryTime)
                .Take(200) // limit for performance
                .ToListAsync();

            return View(logs);
        }

        // ===== REPORTS =====

        public async Task<IActionResult> Reports(DateTime? date)
        {
            var targetDate = (date ?? DateTime.Today).Date;
            var nextDate = targetDate.AddDays(1);

            var todaysEntries = await _context.HallEntryLogs
                .Where(l => l.EntryTime >= targetDate && l.EntryTime < nextDate)
                .OrderBy(l => l.EntryTime)
                .ToListAsync();

            int totalEntries = todaysEntries.Count;
            int staffEntries = todaysEntries.Count(l => l.UserType == "Staff");
            int failedAttempts = todaysEntries.Count(l => l.Result == "Failed");
            int uniqueStudents = todaysEntries
                .Where(l => l.UserType == "Student")
                .Select(l => l.UserId)
                .Distinct()
                .Count();

            var vm = new ReportsViewModel
            {
                SelectedDate = targetDate,
                DailyEntries = todaysEntries,
                DailyTotalEntries = totalEntries,
                DailyStaffEntries = staffEntries,
                DailyFailedAttempts = failedAttempts,
                DailyUniqueStudents = uniqueStudents
            };

            return View(vm);
        }

        // ===== GATE STATUS =====

        public async Task<IActionResult> GateStatus()
        {
            if (!IsLoggedIn())
                return RedirectToAction("Login", "Account");
            var recentActions = await _context.GateControlLogs
                .OrderByDescending(g => g.Time)
                .Take(10)
                .ToListAsync();

            return View(recentActions);
        }
        private async Task<string?> SavePhotoAsync(IFormFile? file, string subFolder)
        {
            if (file == null || file.Length == 0)
                return null;

            // Only allow images (simple check)
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
                return null; // or throw/ModelState error

            // Ensure upload folder exists
            var uploadRoot = Path.Combine(_env.WebRootPath, "uploads", subFolder);
            if (!Directory.Exists(uploadRoot))
                Directory.CreateDirectory(uploadRoot);

            // Generate unique filename
            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(uploadRoot, fileName);

            using (var stream = new FileStream(fullPath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Return relative path for use in <img src="...">
            var relativePath = $"/uploads/{subFolder}/{fileName}";
            return relativePath;
        }

    }
}