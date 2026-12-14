using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TransporteEscolar.Web.Security;

public sealed class JwtTokenService
{
    public const string Issuer = "TransporteEscolar.PBA";
    public const string Audience = "TransporteEscolar.Mobile";

    private const string DefaultDevSigningKey =
        "TransporteEscolar-PBA-DevSigningKey-2026-NoUsarEnProduccion-9f8a7b6c";

    private readonly SymmetricSecurityKey _securityKey;

    public JwtTokenService(string signingKey, bool esDesarrollo = true)
    {
        if (!esDesarrollo && (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32))
        {
            throw new InvalidOperationException(
                "JWT_SIGNING_KEY es obligatoria fuera de Development y debe tener al menos 32 caracteres.");
        }

        var key = string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32
            ? DefaultDevSigningKey
            : signingKey;

        _securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
    }

    public string GenerarToken(
        string userId,
        string nombre,
        string email,
        string rol,
        string? partido,
        string? cuitCuil)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId ?? string.Empty),
            new("name", nombre ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, email ?? string.Empty),
            new("role", rol ?? string.Empty),
            new("partido", partido ?? string.Empty),
            new("cuit_cuil", cuitCuil ?? string.Empty)
        };

        var credentials = new SigningCredentials(_securityKey, SecurityAlgorithms.HmacSha256);
        var now = DateTime.UtcNow;

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: claims,
            notBefore: now,
            expires: now.AddHours(12),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public TokenValidationParameters CrearParametrosValidacion()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _securityKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2),
            NameClaimType = "name",
            RoleClaimType = "role"
        };
    }
}
