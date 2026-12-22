using System;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskManagement.Application.Contracts.Identity;

namespace TaskManagement.Infrastructure.Identity;

public class JwtTokenService(IConfiguration config) : ITokenService
{
    public string GenerateToken(AuthenticatedUser user)
    {
        var secretKey = config["Jwt:SecretKey"]
            ?? throw new InvalidOperationException("JWT SecretKey is missing.");
            
        var expiryMinutes = int.Parse(config["Jwt:ExpiryMinutes"] ?? "60");

        // Same key, same encoding as the validation side in InfrastructureServiceRegister
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            }),
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}
