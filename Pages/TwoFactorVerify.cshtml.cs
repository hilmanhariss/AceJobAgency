using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace WebApplication1.Pages
{
 public class TwoFactorVerifyModel : PageModel
 {
 private readonly AuthDbContext _context;

 [BindProperty]
 [Required(ErrorMessage = "Verification code is required")]
 [StringLength(6, MinimumLength =6, ErrorMessage = "Code must be6 digits")]
 public string VerificationCode { get; set; }

 public string MaskedEmail { get; set; }
 public string DisplayCode { get; set; }

 public TwoFactorVerifyModel(AuthDbContext context)
 {
 _context = context;
 }

 public IActionResult OnGet()
 {
 var tempUserId = TempData["TempUserId"]?.ToString();
 if (string.IsNullOrEmpty(tempUserId))
 {
 return RedirectToPage("/Login");
 }

 var userId = Guid.Parse(tempUserId);
 var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

 if (user == null)
 {
 return RedirectToPage("/Login");
 }

 // Mask email for display
 var email = user.Email;
 var atIndex = email.IndexOf('@');
 if (atIndex >2)
 {
 MaskedEmail = email.Substring(0,2) + "***" + email.Substring(atIndex);
 }
 else
 {
 MaskedEmail = email;
 }

 // For testing - display the code (remove in production)
 DisplayCode = user.TwoFactorCode;

 TempData.Keep("TempUserId");
 return Page();
 }

 public IActionResult OnPost()
 {
 var tempUserId = TempData["TempUserId"]?.ToString();
 if (string.IsNullOrEmpty(tempUserId))
 {
 return RedirectToPage("/Login");
 }

 if (!ModelState.IsValid)
 {
 TempData.Keep("TempUserId");
 return Page();
 }

 var userId = Guid.Parse(tempUserId);
 var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

 if (user == null)
 {
 return RedirectToPage("/Login");
 }

 // Check if code expired
 if (user.TwoFactorCodeExpiry.HasValue && user.TwoFactorCodeExpiry < DateTime.Now)
 {
 TempData["ErrorMessage"] = "Verification code has expired. Please login again.";
 return RedirectToPage("/Login");
 }

 // Verify code
 if (user.TwoFactorCode != VerificationCode)
 {
 TempData["ErrorMessage"] = "Invalid verification code. Please try again.";
 TempData.Keep("TempUserId");
 
 var email = user.Email;
 var atIndex = email.IndexOf('@');
 if (atIndex >2)
 {
 MaskedEmail = email.Substring(0,2) + "***" + email.Substring(atIndex);
 }
 else
 {
 MaskedEmail = email;
 }
 DisplayCode = user.TwoFactorCode;
 
 return Page();
 }

 // Code is correct - clear it and create session
 user.TwoFactorCode = null;
 user.TwoFactorCodeExpiry = null;

 var sessionToken = Guid.NewGuid().ToString();
 user.SessionToken = sessionToken;
 _context.SaveChanges();

 HttpContext.Session.SetString("UserId", user.UserId.ToString());
 HttpContext.Session.SetString("SessionToken", sessionToken);
 HttpContext.Session.SetString("Email", user.Email);

 // Log successful2FA verification
 var auditLog = new AuditLog
 {
 UserId = user.UserId,
 Action = "2FA Verification Successful",
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 _context.SaveChanges();

 return RedirectToPage("/Index");
 }
 }
}
