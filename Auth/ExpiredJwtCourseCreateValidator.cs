using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace LMS_StudyHub.Auth;

public static class ExpiredJwtCourseCreateValidator
{
    public static ClaimsPrincipal? TryValidateWithoutLifetime(string jwt, IConfiguration configuration)
    {
        if (string.IsNullOrWhiteSpace(jwt))
            return null;

        var secretKey = configuration["JWT:SecretKey"] ?? configuration["Jwt:SecretKey"];
        var issuer = configuration["JWT:Issuer"] ?? configuration["Jwt:Issuer"];
        var audience = configuration["JWT:Audience"] ?? configuration["Jwt:Audience"];
        if (string.IsNullOrEmpty(secretKey) || string.IsNullOrEmpty(issuer) || string.IsNullOrEmpty(audience))
            return null;

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = issuer,
            ValidateAudience = true,
            ValidAudience = audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
            ValidateLifetime = false,
            ClockSkew = TimeSpan.Zero,
            RequireSignedTokens = true,
            AuthenticationType = JwtBearerDefaults.AuthenticationScheme,
        };

        try
        {
            var handler = new JwtSecurityTokenHandler { MapInboundClaims = true };
            var principal = handler.ValidateToken(jwt, parameters, out var validated);
            if (validated is JwtSecurityToken jwtToken &&
                !string.Equals(jwtToken.Header.Alg, "HS256", StringComparison.OrdinalIgnoreCase))
                return null;

            return principal;
        }
        catch
        {
            return null;
        }
    }
}
