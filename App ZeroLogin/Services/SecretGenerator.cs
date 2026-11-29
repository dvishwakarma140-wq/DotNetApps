using System.Security.Cryptography;

namespace App_ZeroLogin.Services
{
    public class SecretGenerator
    {
        private const string AllowedChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";

        public static string GenerateClientId()
        {
            return $"app_{Guid.NewGuid():N}";
        }

        public static string Generate32CharSecret()
        {
            Span<char> secret = stackalloc char[32];
            for (int i = 0; i < 32; i++)
            {
                secret[i] = AllowedChars[RandomNumberGenerator.GetInt32(AllowedChars.Length)];
            }
            return new string(secret);
        }
    }
}
