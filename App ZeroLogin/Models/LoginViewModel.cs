using System.ComponentModel.DataAnnotations;

namespace App_ZeroLogin.Models
{
    public class LoginViewModel
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string ClientId { get; set; } = string.Empty;

        public string? State { get; set; }
        public string? ApplicationName { get; set; }
    }
}
