using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Model
{
 public class User
 {
 [Key]
 public Guid UserId { get; set; } = Guid.NewGuid();
 
 [Required, MaxLength(100)]
 public string FirstName { get; set; }
 
 [Required, MaxLength(100)]
 public string LastName { get; set; }
 
 [Required]
 public string Gender { get; set; }
 
 [Required]
 public string NRICEncrypted { get; set; }
 
 [Required, MaxLength(255)]
 public string Email { get; set; }
 
 [Required]
 public string PasswordHash { get; set; }
 
 [Required]
 public DateTime DateOfBirth { get; set; }
 
 public string? ResumeFileName { get; set; }
 public string? ResumeFilePath { get; set; }
 public string? WhoAmI { get; set; }
 
 public DateTime CreatedDate { get; set; } = DateTime.Now;
 public bool IsLocked { get; set; } = false;
 public DateTime? LockoutEnd { get; set; }
 public int FailedLoginAttempts { get; set; } =0;
 public string? SessionToken { get; set; }

 // Two-factor authentication fields
 public bool TwoFactorEnabled { get; set; } = false;
 public string? TwoFactorCode { get; set; }
 public DateTime? TwoFactorCodeExpiry { get; set; }

 // Track last password change
 public DateTime LastPasswordChangeDate { get; set; } = DateTime.Now;

 // Password reset token fields
 public string? PasswordResetToken { get; set; }
 public DateTime? PasswordResetTokenExpiry { get; set; }
 }
}
