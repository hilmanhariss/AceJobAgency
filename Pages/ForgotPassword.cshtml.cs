using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using WebApplication1.Services;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;

namespace WebApplication1.Pages
{
 public class ForgotPasswordModel : PageModel
 {
 private readonly AuthDbContext _context;
 private readonly EmailService _emailService;

 [BindProperty]
 [Required(ErrorMessage = "Email is required")]
 [EmailAddress(ErrorMessage = "Invalid email format")]
 public string Email { get; set; }

 public ForgotPasswordModel(AuthDbContext context, EmailService emailService)
 {
 _context = context;
 _emailService = emailService;
 }

 public void OnGet()
 {
 }

 public async Task<IActionResult> OnPostAsync()
 {
 if (!ModelState.IsValid)
 {
 return Page();
 }

 var user = _context.Users.FirstOrDefault(u => u.Email == Email);

 if (user == null)
 {
 // Don't reveal if email exists or not (security)
 TempData["SuccessMessage"] = "If that email exists, a password reset link has been sent.";
 return Page();
 }

 // Generate reset token
 var resetToken = Guid.NewGuid().ToString();
 user.PasswordResetToken = resetToken;
 user.PasswordResetTokenExpiry = DateTime.Now.AddHours(1);
 await _context.SaveChangesAsync();

 // Create reset link
 var resetLink = $"{Request.Scheme}://{Request.Host}/ResetPassword?token={resetToken}";

 // Send email (for testing, display the link)
 Console.WriteLine($"Password Reset Link for {user.Email}: {resetLink}");

 // Log action
 var auditLog = new AuditLog
 {
 UserId = user.UserId,
 Action = "Password Reset Requested",
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 await _context.SaveChangesAsync();

 TempData["SuccessMessage"] = "Password reset link has been sent to your email. (Check console for testing)";
 return Page();
 }
 }
}
