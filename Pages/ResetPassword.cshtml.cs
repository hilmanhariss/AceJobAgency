using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using WebApplication1.Services;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace WebApplication1.Pages
{
 public class ResetPasswordModel : PageModel
 {
 private readonly AuthDbContext _context;
 private readonly PasswordService _passwordService;
 private readonly PasswordValidator _passwordValidator;

 [BindProperty(SupportsGet = true)]
 public string Token { get; set; }

 [BindProperty]
 [Required(ErrorMessage = "Password is required")]
 [DataType(DataType.Password)]
 public string NewPassword { get; set; }

 [BindProperty]
 [Required(ErrorMessage = "Confirm password is required")]
 [DataType(DataType.Password)]
 [Compare("NewPassword", ErrorMessage = "Passwords do not match")]
 public string ConfirmPassword { get; set; }

 public bool IsValidToken { get; set; }

 public ResetPasswordModel(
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
 if (string.IsNullOrEmpty(Token))
 {
 IsValidToken = false;
 return Page();
 }

 var user = _context.Users.FirstOrDefault(u => u.PasswordResetToken == Token);

 if (user == null || !user.PasswordResetTokenExpiry.HasValue || user.PasswordResetTokenExpiry < DateTime.Now)
 {
 IsValidToken = false;
 return Page();
 }

 IsValidToken = true;
 return Page();
 }

 public IActionResult OnPost()
 {
 var user = _context.Users.FirstOrDefault(u => u.PasswordResetToken == Token);

 if (user == null || !user.PasswordResetTokenExpiry.HasValue || user.PasswordResetTokenExpiry < DateTime.Now)
 {
 TempData["ErrorMessage"] = "Invalid or expired reset token.";
 IsValidToken = false;
 return Page();
 }

 if (!ModelState.IsValid)
 {
 IsValidToken = true;
 return Page();
 }

 // Validate password complexity
 var validationResult = _passwordValidator.ValidatePassword(NewPassword);
 var isValid = validationResult.Item1;
 var feedback = validationResult.Item2;
 var strength = validationResult.Item3;
 if (!isValid)
 {
 TempData["ErrorMessage"] = $"Password requirements: {feedback}";
 IsValidToken = true;
 return Page();
 }

 // Check password history
 var passwordHistory = _context.PasswordHistories
 .Where(ph => ph.UserId == user.UserId)
 .OrderByDescending(ph => ph.ChangedDate)
 .Take(2)
 .ToList();

 foreach (var oldPassword in passwordHistory)
 {
 if (_passwordService.VerifyPassword(NewPassword, oldPassword.PasswordHash))
 {
 TempData["ErrorMessage"] = "You cannot reuse your last2 passwords.";
 IsValidToken = true;
 return Page();
 }
 }

 // Save old password to history
 var passwordHistoryEntry = new PasswordHistory
 {
 UserId = user.UserId,
 PasswordHash = user.PasswordHash,
 ChangedDate = DateTime.Now
 };
 _context.PasswordHistories.Add(passwordHistoryEntry);

 // Update password
 user.PasswordHash = _passwordService.HashPassword(NewPassword);
 user.LastPasswordChangeDate = DateTime.Now;
 user.PasswordResetToken = null;
 user.PasswordResetTokenExpiry = null;
 _context.SaveChanges();

 // Log password reset
 var auditLog = new AuditLog
 {
 UserId = user.UserId,
 Action = "Password Reset Completed",
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 _context.SaveChanges();

 TempData["SuccessMessage"] = "Password reset successful! You can now login with your new password.";
 return RedirectToPage("/Login");
 }
 }
}
