using System.ComponentModel.DataAnnotations;

namespace App_ZeroLogin.Models
{
    public class RegisterApplicationViewModel
    {
        [Required, Display(Name = "Application Name")]
        public string ApplicationName { get; set; } = string.Empty;

        [Required, Url, Display(Name = "Callback URL (/signIn)")]
        public string CallbackUrl { get; set; } = "http://localhost:7002/signIn";
    }
}
