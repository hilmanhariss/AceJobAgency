using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApplication1.Pages
{
    public class ErrorModel : PageModel
    {
        public int StatusCode { get; set; }
        public string ErrorMessage { get; set; }
        public string ErrorDescription { get; set; }

        public void OnGet(int? statusCode = null)
        {
            StatusCode = statusCode ?? 500;

            switch (StatusCode)
            {
                case 404:
                    ErrorMessage = "Page Not Found";
                    ErrorDescription = "The page you're looking for doesn't exist.";
                    break;
                case 403:
                    ErrorMessage = "Access Forbidden";
                    ErrorDescription = "You don't have permission to access this page.";
                    break;
                case 500:
                    ErrorMessage = "Internal Server Error";
                    ErrorDescription = "Something went wrong on our end. Please try again later.";
                    break;
                default:
                    ErrorMessage = "Error Occurred";
                    ErrorDescription = "An unexpected error has occurred.";
                    break;
            }
        }
    }
}
