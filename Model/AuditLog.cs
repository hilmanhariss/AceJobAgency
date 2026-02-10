using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Model
{
 public class AuditLog
 {
 [Key]
 public int LogId { get; set; }
 
 [Required]
 public Guid UserId { get; set; }
 
 [Required, MaxLength(100)]
 public string Action { get; set; }
 
 [Required]
 public DateTime Timestamp { get; set; } = DateTime.Now;
 
 public string? IPAddress { get; set; }
 
 public User User { get; set; }
 }
}
