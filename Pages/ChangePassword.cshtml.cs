using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using WebApplication1.Services;
using WebApplication1.ViewModels;
using System;
using System.Linq;

namespace WebApplication1.Pages
{
    public class ChangePasswordModel : PageModel
    {
        private readonly AuthDbContext _context;
        private readonly PasswordService _passwordService;
        private readonly PasswordValidator _passwordValidator;

        [BindProperty]
        public ChangePasswordViewModel Input { get; set; }

        public int DaysUntilExpiry { get; set; }

        public ChangePasswordModel(
            AuthDbContext context,
            PasswordService passwordService,
            PasswordValidator passwordValidator)
        {
            _context = context;
            _passwordService = passwordService;
            _passwordValidator = passwordValidator;
        }

        public IActionResult OnGet()
        {
            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString))
            {
                return RedirectToPage("/Login");
            }

            var userId = Guid.Parse(userIdString);
            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

            if (user != null)
            {
                var daysSinceLastChange = (DateTime.Now - user.LastPasswordChangeDate).TotalDays;
                DaysUntilExpiry = 90 - (int)daysSinceLastChange;
            }

            return Page();
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var userIdString = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(userIdString))
            {
                return RedirectToPage("/Login");
            }

            var userId = Guid.Parse(userIdString);
            var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

            if (user == null)
            {
                return RedirectToPage("/Login");
            }

            if (!_passwordService.VerifyPassword(Input.CurrentPassword, user.PasswordHash))
            {
                TempData["ErrorMessage"] = "Current password is incorrect.";
                return Page();
            }

            var (isValid, feedback, strength) = _passwordValidator.ValidatePassword(Input.NewPassword);
            if (!isValid)
            {
                TempData["ErrorMessage"] = $"Password requirements: {feedback}";
                return Page();
            }

            var lastPasswordChange = _context.PasswordHistories
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.ChangedDate)
                .FirstOrDefault();

            if (lastPasswordChange != null)
            {
                var timeSinceLastChange = DateTime.Now - lastPasswordChange.ChangedDate;
                if (timeSinceLastChange.TotalMinutes < 1)
                {
                    var secondsRemaining = 60 - (int)timeSinceLastChange.TotalSeconds;
                    TempData["ErrorMessage"] = $"You can only change your password once every minute. Try again in {secondsRemaining} seconds.";
                    return Page();
                }
            }

            var passwordHistory = _context.PasswordHistories
                .Where(ph => ph.UserId == userId)
                .OrderByDescending(ph => ph.ChangedDate)
                .Take(2)
                .ToList();

            foreach (var oldPassword in passwordHistory)
            {
                if (_passwordService.VerifyPassword(Input.NewPassword, oldPassword.PasswordHash))
                {
                    TempData["ErrorMessage"] = "You cannot reuse your last 2 passwords. Please choose a different password.";
                    return Page();
                }
            }

            var passwordHistoryEntry = new PasswordHistory
            {
                UserId = userId,
                PasswordHash = user.PasswordHash,
                ChangedDate = DateTime.Now
            };
            _context.PasswordHistories.Add(passwordHistoryEntry);

            user.PasswordHash = _passwordService.HashPassword(Input.NewPassword);
            user.LastPasswordChangeDate = DateTime.Now;
            _context.SaveChanges();

            var auditLog = new AuditLog
            {
                UserId = userId,
                Action = "Password Changed",
                Timestamp = DateTime.Now,
                IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            };
            _context.AuditLogs.Add(auditLog);
            _context.SaveChanges();

            TempData["SuccessMessage"] = "Password changed successfully!";
            return RedirectToPage("/Index");
        }
    }
}
