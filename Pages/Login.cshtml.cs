using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using WebApplication1.Services;
using WebApplication1.ViewModels;
using System;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace WebApplication1.Pages
{
 public class LoginModel : PageModel
 {
 private readonly AuthDbContext _context;
 private readonly PasswordService _passwordService;
 private readonly IConfiguration _configuration;

 [BindProperty]
 public LoginViewModel Input { get; set; }

 public LoginModel(
 AuthDbContext context,
 PasswordService passwordService,
 IConfiguration configuration)
 {
 _context = context;
 _passwordService = passwordService;
 _configuration = configuration;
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

 // Validate reCAPTCHA
 var recaptchaValid = await ValidateRecaptcha(Input.RecaptchaToken);
 if (!recaptchaValid)
 {
 TempData["ErrorMessage"] = "reCAPTCHA validation failed. Please try again.";
 return Page();
 }

 // Get user by email
 var user = _context.Users.FirstOrDefault(u => u.Email == Input.Email);
 
 if (user == null)
 {
 TempData["ErrorMessage"] = "Invalid email or password.";
 return Page();
 }

 // Check if account is locked
 if (user.IsLocked && user.LockoutEnd.HasValue && user.LockoutEnd > DateTime.Now)
 {
 var remainingTime = user.LockoutEnd.Value - DateTime.Now;
 TempData["ErrorMessage"] = $"Account is locked. Try again in {remainingTime.Minutes} minutes.";
 
 // Log failed login attempt
 LogAuditAction(user.UserId, "Failed Login - Account Locked");
 return Page();
 }

 // If lockout period has passed, unlock account
 if (user.IsLocked && user.LockoutEnd.HasValue && user.LockoutEnd <= DateTime.Now)
 {
 user.IsLocked = false;
 user.FailedLoginAttempts =0;
 user.LockoutEnd = null;
 await _context.SaveChangesAsync();
 }

 // Verify password
 if (!_passwordService.VerifyPassword(Input.Password, user.PasswordHash))
 {
 // Increment failed login attempts
 user.FailedLoginAttempts++;

 // Lock account after3 failed attempts
 if (user.FailedLoginAttempts >=3)
 {
 user.IsLocked = true;
 user.LockoutEnd = DateTime.Now.AddMinutes(15);
 await _context.SaveChangesAsync();

 TempData["ErrorMessage"] = "Account locked due to too many failed login attempts. Try again in15 minutes.";
 LogAuditAction(user.UserId, "Account Locked - Too Many Failed Attempts");
 return Page();
 }

 await _context.SaveChangesAsync();
 
 TempData["ErrorMessage"] = $"Invalid email or password. {3 - user.FailedLoginAttempts} attempts remaining.";
 LogAuditAction(user.UserId, "Failed Login - Invalid Password");
 return Page();
 }

 // Login successful - reset failed attempts
 user.FailedLoginAttempts =0;
 user.IsLocked = false;
 user.LockoutEnd = null;

 // Check if2FA is enabled
 if (user.TwoFactorEnabled)
 {
 // Generate6-digit code
 var random = new Random();
 var code = random.Next(100000,999999).ToString();
 
 user.TwoFactorCode = code;
 user.TwoFactorCodeExpiry = DateTime.Now.AddMinutes(5);
 await _context.SaveChangesAsync();

 // Send email (for now just log it - in production send actual email)
 Console.WriteLine($"2FA Code for {user.Email}: {code}");
 
 // Store user ID temporarily
 TempData["TempUserId"] = user.UserId.ToString();
 
 LogAuditAction(user.UserId, "2FA Code Sent");
 
 return RedirectToPage("/TwoFactorVerify");
 }

 // No2FA - proceed with normal login
 var sessionToken = Guid.NewGuid().ToString();
 user.SessionToken = sessionToken;
 await _context.SaveChangesAsync();

 HttpContext.Session.SetString("UserId", user.UserId.ToString());
 HttpContext.Session.SetString("SessionToken", sessionToken);
 HttpContext.Session.SetString("Email", user.Email);

 LogAuditAction(user.UserId, "Successful Login");

 return RedirectToPage("/Index");
 }

 private async Task<bool> ValidateRecaptcha(string token)
 {
 if (string.IsNullOrEmpty(token))
 return false;

 var secretKey = _configuration["RecaptchaSecretKey"];
 using var httpClient = new HttpClient();
 var response = await httpClient.PostAsync(
 $"https://www.google.com/recaptcha/api/siteverify?secret={secretKey}&response={token}",
 null);

 var jsonResponse = await response.Content.ReadAsStringAsync();
 var result = JsonSerializer.Deserialize<RecaptchaResponse>(jsonResponse);

 return result.success && result.score >=0.5;
 }

 private void LogAuditAction(Guid userId, string action)
 {
 var auditLog = new AuditLog
 {
 UserId = userId,
 Action = action,
 Timestamp = DateTime.Now,
 IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
 };
 _context.AuditLogs.Add(auditLog);
 _context.SaveChanges();
 }

 private class RecaptchaResponse
 {
 public bool success { get; set; }
 public float score { get; set; }
 }
 }
}
