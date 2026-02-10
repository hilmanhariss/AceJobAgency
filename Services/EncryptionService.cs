using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace WebApplication1.Services
{
 public class EncryptionService
 {
 private readonly string _encryptionKey;

 public EncryptionService(IConfiguration configuration)
 {
 _encryptionKey = configuration["EncryptionKey"];
 if (string.IsNullOrEmpty(_encryptionKey) || _encryptionKey.Length <32)
 {
 throw new Exception("Encryption key must be at least32 characters");
 }
 }

 public string Encrypt(string plainText)
 {
 byte[] key = Encoding.UTF8.GetBytes(_encryptionKey.Substring(0,32));
 
 using (Aes aes = Aes.Create())
 {
 aes.Key = key;
 aes.GenerateIV();
 
 ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
 
 using (MemoryStream ms = new MemoryStream())
 {
 ms.Write(aes.IV,0, aes.IV.Length);
 
 using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
 using (StreamWriter sw = new StreamWriter(cs))
 {
 sw.Write(plainText);
 }
 
 return Convert.ToBase64String(ms.ToArray());
 }
 }
 }

 public string Decrypt(string cipherText)
 {
 byte[] buffer = Convert.FromBase64String(cipherText);
 byte[] key = Encoding.UTF8.GetBytes(_encryptionKey.Substring(0,32));
 
 using (Aes aes = Aes.Create())
 {
 aes.Key = key;
 
 byte[] iv = new byte[16];
 Array.Copy(buffer,0, iv,0, iv.Length);
 aes.IV = iv;
 
 ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
 
 using (MemoryStream ms = new MemoryStream(buffer, iv.Length, buffer.Length - iv.Length))
 using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
 using (StreamReader sr = new StreamReader(cs))
 {
 return sr.ReadToEnd();
 }
 }
 }
 }
}
