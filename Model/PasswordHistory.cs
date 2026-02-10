using System;
using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Model
{
 public class PasswordHistory
 {
 [Key]
 public int HistoryId { get; set; }
 
 [Required]
 public Guid UserId { get; set; }
 
 [Required]
 public string PasswordHash { get; set; }
 
 [Required]
 public DateTime ChangedDate { get; set; } = DateTime.Now;
 
 public User User { get; set; }
 }
}
