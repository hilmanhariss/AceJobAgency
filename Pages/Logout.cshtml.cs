using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using System;
using System.Linq;

namespace WebApplication1.Pages
{
 public class LogoutModel : PageModel
 {
 private readonly AuthDbContext _context;

 public LogoutModel(AuthDbContext context)
 {
 _context = context;
 }

 public IActionResult OnGet()
 {
 // Get user ID from session
 var userIdString = HttpContext.Session.GetString("UserId");

 if (!string.IsNullOrEmpty(userIdString))
 {
 var userId = Guid.Parse(userIdString);
 var user = _context.Users.FirstOrDefault(u => u.UserId == userId);

 if (user != null)
 {
 // Clear session token in database
 user.SessionToken = null;
 _context.SaveChanges();

 // Log logout action
 var auditLog = new AuditLog
 {
 UserId = userId,
 Action = "Logout",
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 _context.SaveChanges();
 }
 }

 // Clear session
 HttpContext.Session.Clear();

 // Prevent back button access
 Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
 Response.Headers["Pragma"] = "no-cache";
 Response.Headers["Expires"] = "0";

 TempData["SuccessMessage"] = "You have been logged out successfully.";
 return RedirectToPage("/Login");
 }
 }
}
