using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

namespace AgriConnect.Common
{
    public static class JwtHelper
    {
        public static bool ValidateAdminToken(
            string authHeaderScheme,
            string authHeaderParameter,
            string secret,
            string issuer,
            string audience,
            out string errorMessage)
        {
            errorMessage = string.Empty;

            if (authHeaderScheme != "Bearer" || string.IsNullOrWhiteSpace(authHeaderParameter))
            {
                errorMessage = "Authorization token is missing or invalid.";
                return false;
            }

            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(secret);

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                SecurityToken validatedToken;
                var principal = tokenHandler.ValidateToken(authHeaderParameter, validationParameters, out validatedToken);

                if (!principal.IsInRole("Admin"))
                {
                    errorMessage = "Access denied. Admin role required.";
                    return false;
                }

                return true;
            }
            catch
            {
                errorMessage = "Token has expired or is invalid.";
                return false;
            }
        }
    }
}