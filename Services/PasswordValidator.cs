using System.Text.RegularExpressions;

namespace WebApplication1.Services
{
 public class PasswordValidator
 {
 public (bool isValid, string feedback, string strength) ValidatePassword(string password)
 {
 if (string.IsNullOrEmpty(password))
 return (false, "Password is required", "Weak");

 bool hasMinLength = password.Length >= 12;
 bool hasUpper = Regex.IsMatch(password, @"[A-Z]");
 bool hasLower = Regex.IsMatch(password, @"[a-z]");
 bool hasDigit = Regex.IsMatch(password, @"\d");
 bool hasSpecial = Regex.IsMatch(password, @"[^a-zA-Z0-9]");

 int score = 0;
 if (hasMinLength) score++;
 if (hasUpper) score++;
 if (hasLower) score++;
 if (hasDigit) score++;
 if (hasSpecial) score++;

 string strength = score switch
 {
 5 => "Strong",
 3 or 4 => "Medium",
 _ => "Weak"
 };

 bool isValid = hasMinLength && hasUpper && hasLower && hasDigit && hasSpecial;

 string feedback = "";
 if (!hasMinLength) feedback += "At least 12 characters. ";
 if (!hasUpper) feedback += "One uppercase letter. ";
 if (!hasLower) feedback += "One lowercase letter. ";
 if (!hasDigit) feedback += "One number. ";
 if (!hasSpecial) feedback += "One special character. ";

 return (isValid, feedback.Trim(), strength);
 }
 }
}
