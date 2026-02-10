using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using WebApplication1.Services;
using WebApplication1.ViewModels;
using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Net;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using System.Web;

namespace WebApplication1.Pages
{
    public class RegisterModel : PageModel
    {
        private readonly AuthDbContext _context;
        private readonly PasswordService _passwordService;
        private readonly EncryptionService _encryptionService;
        private readonly PasswordValidator _passwordValidator;
        private readonly IWebHostEnvironment _environment;
        private readonly IConfiguration _configuration;

        [BindProperty]
        public RegisterViewModel Input { get; set; } = new RegisterViewModel();

        public RegisterModel(
            AuthDbContext context,
            PasswordService passwordService,
            EncryptionService encryptionService,
            PasswordValidator passwordValidator,
            IWebHostEnvironment environment,
            IConfiguration configuration)
        {
            _context = context;
            _passwordService = passwordService;
            _encryptionService = encryptionService;
            _passwordValidator = passwordValidator;
            _environment = environment;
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

            // Validate password complexity
            var (isValid, feedback, strength) = _passwordValidator.ValidatePassword(Input.Password);
            if (!isValid)
            {
                TempData["ErrorMessage"] = $"Password requirements: {feedback}";
                return Page();
            }

            // Check for duplicate email
            if (_context.Users.Any(u => u.Email == Input.Email))
            {
                TempData["ErrorMessage"] = "Email already registered.";
                return Page();
            }

            // Validate age (18+)
            var age = DateTime.Today.Year - Input.DateOfBirth.Year;
            if (Input.DateOfBirth.Date > DateTime.Today.AddYears(-age)) age--;
            if (age < 18)
            {
                TempData["ErrorMessage"] = "You must be at least 18 years old to register.";
                return Page();
            }

            // Validate file upload
            string? resumeFileName = null;
            string? resumeFilePath = null;

            if (Input.Resume != null)
            {
                var allowedExtensions = new[] { ".docx", ".pdf" };
                var extension = Path.GetExtension(Input.Resume.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    TempData["ErrorMessage"] = "Only .docx and .pdf files are allowed.";
                    return Page();
                }

                if (Input.Resume.Length > 5 * 1024 * 1024)
                {
                    TempData["ErrorMessage"] = "File size must not exceed 5MB.";
                    return Page();
                }

                // Save file
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "resumes");
                Directory.CreateDirectory(uploadsFolder);

                resumeFileName = Input.Resume.FileName;
                var uniqueFileName = Guid.NewGuid().ToString() + extension;
                resumeFilePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(resumeFilePath, FileMode.Create))
                {
                    await Input.Resume.CopyToAsync(fileStream);
                }
            }

            // Create user
            var user = new User
            {
                UserId = Guid.NewGuid(),
                FirstName = Input.FirstName,
                LastName = Input.LastName,
                Gender = Input.Gender,
                NRICEncrypted = _encryptionService.Encrypt(Input.NRIC),
                Email = Input.Email,
                PasswordHash = _passwordService.HashPassword(Input.Password),
                DateOfBirth = Input.DateOfBirth,
                ResumeFileName = resumeFileName,
                ResumeFilePath = resumeFilePath != null ? $"/uploads/resumes/{Path.GetFileName(resumeFilePath)}" : null,
                WhoAmI = WebUtility.HtmlEncode(Input.WhoAmI),
                CreatedDate = DateTime.Now,
                LastPasswordChangeDate = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Log registration
            var auditLog = new AuditLog
            {
                UserId = user.UserId,
                Action = "Registration",
                Timestamp = DateTime.Now,
                IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString()
            };
            _context.AuditLogs.Add(auditLog);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Registration successful! You can now login.";
            return RedirectToPage("/Login");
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

            return result != null && result.success && result.score >= 0.5;
        }

        private class RecaptchaResponse
        {
            public bool success { get; set; }
            public float score { get; set; }
        }
    }
}
