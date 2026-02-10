using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebApplication1.Model;
using WebApplication1.Services;
using System;
using System.Linq;

namespace WebApplication1.Pages
{
    public class IndexModel : PageModel
    {
        private readonly AuthDbContext _context;
        private readonly EncryptionService _encryptionService;

        public User CurrentUser { get; set; }
        public string MaskedNRIC { get; set; }

        public IndexModel(AuthDbContext context, EncryptionService encryptionService)
        {
            _context = context;
            _encryptionService = encryptionService;
        }

        public IActionResult OnGet()
        {
            // Check if user is logged in
            var userIdString = HttpContext.Session.GetString("UserId");
            var sessionToken = HttpContext.Session.GetString("SessionToken");

            if (string.IsNullOrEmpty(userIdString) || string.IsNullOrEmpty(sessionToken))
            {
                return RedirectToPage("/Login");
            }

            // Get user from database
            var userId = Guid.Parse(userIdString);
            CurrentUser = _context.Users.FirstOrDefault(u => u.UserId == userId);

            if (CurrentUser == null)
            {
                HttpContext.Session.Clear();
                return RedirectToPage("/Login");
            }

            // Verify session token (detect multiple logins)
            if (CurrentUser.SessionToken != sessionToken)
            {
                HttpContext.Session.Clear();
                TempData["ErrorMessage"] = "Your session has been terminated. Login detected from another device.";
                return RedirectToPage("/Login");
            }

            // Decrypt and mask NRIC
            try
            {
                var decryptedNRIC = _encryptionService.Decrypt(CurrentUser.NRICEncrypted);
                // Mask NRIC: S****1234A (show first and last char, mask middle with last4 digits visible)
                if (decryptedNRIC.Length == 9)
                {
                    MaskedNRIC = $"{decryptedNRIC[0]}****{decryptedNRIC.Substring(5)}";
                }
                else
                {
                    MaskedNRIC = "***-***-****";
                }
            }
            catch
            {
                MaskedNRIC = "***-***-****";
            }

            return Page();
        }
    }
}
