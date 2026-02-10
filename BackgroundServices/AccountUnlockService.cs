using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WebApplication1.Model;
using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace WebApplication1.BackgroundServices
{
 public class AccountUnlockService : BackgroundService
 {
 private readonly IServiceProvider _serviceProvider;

 public AccountUnlockService(IServiceProvider serviceProvider)
 {
 _serviceProvider = serviceProvider;
 }

 protected override async Task ExecuteAsync(CancellationToken stoppingToken)
 {
 while (!stoppingToken.IsCancellationRequested)
 {
 await UnlockExpiredAccounts();
 await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
 }
 }

 private async Task UnlockExpiredAccounts()
 {
 using (var scope = _serviceProvider.CreateScope())
 {
 var context = scope.ServiceProvider.GetRequiredService<AuthDbContext>();

 var lockedUsers = context.Users
 .Where(u => u.IsLocked && u.LockoutEnd.HasValue && u.LockoutEnd <= DateTime.Now)
 .ToList();

 foreach (var user in lockedUsers)
 {
 user.IsLocked = false;
 user.FailedLoginAttempts =0;
 user.LockoutEnd = null;

 var auditLog = new AuditLog
 {
 UserId = user.UserId,
 Action = "Account Auto-Unlocked",
 Timestamp = DateTime.Now
 };
 context.AuditLogs.Add(auditLog);
 }

 if (lockedUsers.Any())
 {
 await context.SaveChangesAsync();
 }
 }
 }
 }
}
