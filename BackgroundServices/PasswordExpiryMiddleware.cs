using Microsoft.AspNetCore.Http;
using WebApplication1.Model;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace WebApplication1.BackgroundServices
{
 public class PasswordExpiryMiddleware
 {
 private readonly RequestDelegate _next;

 public PasswordExpiryMiddleware(RequestDelegate next)
 {
 _next = next;
 }

 public async Task InvokeAsync(HttpContext context, AuthDbContext dbContext)
 {
 var userIdString = context.Session.GetString("UserId");

 // Only check if user is logged in and not already on change password page
 if (!string.IsNullOrEmpty(userIdString) && 
 !context.Request.Path.StartsWithSegments("/ChangePassword") &&
 !context.Request.Path.StartsWithSegments("/Logout"))
 {
 var userId = Guid.Parse(userIdString);
 var user = dbContext.Users.FirstOrDefault(u => u.UserId == userId);

 if (user != null)
 {
 // Check if password is older than90 days
 var daysSinceLastChange = (DateTime.Now - user.LastPasswordChangeDate).TotalDays;

 if (daysSinceLastChange >=90)
 {
 // Force password change
 context.Session.SetString("PasswordExpired", "true");
 context.Response.Redirect("/ChangePassword");
 return;
 }
 }
 }

 await _next(context);
 }
 }
}
