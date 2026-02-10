using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using System;
using System.Linq;

namespace WebApplication1.Pages
{
 public class TwoFactorSettingsModel : PageModel
 {
 private readonly AuthDbContext _context;

 public bool Is2FAEnabled { get; set; }

 public TwoFactorSettingsModel(AuthDbContext context)
 {
 _context = context;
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

 if (user == null)
 {
 return RedirectToPage("/Login");
 }

 Is2FAEnabled = user.TwoFactorEnabled;
 return Page();
 }

 public IActionResult OnPostEnable()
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
 user.TwoFactorEnabled = true;
 _context.SaveChanges();

 var auditLog = new AuditLog
 {
 UserId = userId,
 Action = "2FA Enabled",
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 _context.SaveChanges();

 TempData["SuccessMessage"] = "Two-Factor Authentication has been enabled!";
 }

 return RedirectToPage();
 }

 public IActionResult OnPostDisable()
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
 user.TwoFactorEnabled = false;
 _context.SaveChanges();

 var auditLog = new AuditLog
 {
 UserId = userId,
 Action = "2FA Disabled",
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 _context.SaveChanges();

 TempData["SuccessMessage"] = "Two-Factor Authentication has been disabled.";
 }

 return RedirectToPage();
 }
 }
}
