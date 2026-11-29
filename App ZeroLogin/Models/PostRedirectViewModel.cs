namespace App_ZeroLogin.Models
{
    public class PostRedirectViewModel
    {
        public string CallbackUrl { get; set; } = string.Empty;
        public string Token { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
    }
}
