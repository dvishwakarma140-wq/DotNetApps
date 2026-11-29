using System.ComponentModel.DataAnnotations;

namespace App_ZeroLogin.Models
{
    public class RegisteredApplication
    {
        public int Id { get; set; }

        [Required, MaxLength(200)]
        public string ApplicationName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string ClientId { get; set; } = string.Empty;

        [Required]
        public string EncryptedSecret { get; set; } = string.Empty;

        [Required, MaxLength(500)]
        public string CallbackUrl { get; set; } = string.Empty;

        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;
    }
}
