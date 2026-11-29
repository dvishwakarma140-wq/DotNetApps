using Microsoft.IdentityModel.Tokens;
using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace SchoolManagement.Services
{
    public class JwtValidationService
    {
        private readonly IConfiguration _config;
        // Tracks used JTIs to prevent token replay attacks
        private static readonly ConcurrentDictionary<string, DateTime> _usedTokens = new();

        public JwtValidationService(IConfiguration config)
        {
            _config = config;
        }

        public ClaimsPrincipal? ValidateToken(string token, out string error)
        {
            error = string.Empty;
            var clientId = _config["ZeroLogin:ClientId"]!;
            var clientSecret = _config["ZeroLogin:ClientSecret"]!;
            var issuer = _config["ZeroLogin:Authority"]!;

            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(clientSecret);

            try
            {
                var validationParams = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = clientId,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };

                var principal = tokenHandler.ValidateToken(token, validationParams, out SecurityToken validatedToken);

                // Verify explicit client_id claim
                var tokenClientId = principal.FindFirst("client_id")?.Value;
                if (tokenClientId != clientId)
                {
                    error = "ClientID claim mismatch.";
                    return null;
                }

                // Replay protection via JTI
                var jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
                if (string.IsNullOrEmpty(jti) || !_usedTokens.TryAdd(jti, validatedToken.ValidTo))
                {
                    error = "Token has already been used (replay detected).";
                    return null;
                }

                // Clean up expired JTIs
                foreach (var item in _usedTokens.Where(x => x.Value < DateTime.UtcNow))
                    _usedTokens.TryRemove(item.Key, out _);

                return principal;
            }
            catch (SecurityTokenExpiredException)
            {
                error = "Authentication token has expired.";
                return null;
            }
            catch (Exception ex)
            {
                error = $"Invalid token: {ex.Message}";
                return null;
            }
        }
    }
}
