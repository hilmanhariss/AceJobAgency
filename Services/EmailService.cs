using MailKit.Net.Smtp;
using MimeKit;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace WebApplication1.Services
{
 public class EmailService
 {
 private readonly IConfiguration _configuration;

 public EmailService(IConfiguration configuration)
 {
 _configuration = configuration;
 }

 public async Task SendEmailAsync(string toEmail, string subject, string body)
 {
 var message = new MimeMessage();
 message.From.Add(new MailboxAddress("Ace Job Agency", "noreply@acejobagency.com"));
 message.To.Add(new MailboxAddress("", toEmail));
 message.Subject = subject;

 message.Body = new TextPart("html")
 {
 Text = body
 };

 using (var client = new SmtpClient())
 {
 // For testing, we'll just log the email instead of actually sending it
 // In production, you would configure real SMTP settings
 
 // Simulate sending email
 await Task.CompletedTask;
 
 // In production, use:
 // await client.ConnectAsync("smtp.gmail.com",587, false);
 // await client.AuthenticateAsync("your-email@gmail.com", "your-password");
 // await client.SendAsync(message);
 // await client.DisconnectAsync(true);
 }
 }
 }
}
