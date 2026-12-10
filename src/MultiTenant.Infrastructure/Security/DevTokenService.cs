using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MultiTenant.Application.Authorization;
using MultiTenant.Application.Dtos;
using MultiTenant.Domain.Interfaces;
using MultiTenant.Infrastructure.Data;

namespace MultiTenant.Infrastructure.Security;

/// <summary>
/// Development-only token issuer for fictional demo users. Never use in Production.
/// </summary>
public sealed class DevTokenService
{
    private readonly AppDbContext _db;
    private readonly ITenantMembershipValidator _membershipValidator;
    private readonly IConfiguration _configuration;

    public DevTokenService(
        AppDbContext db,
        ITenantMembershipValidator membershipValidator,
        IConfiguration configuration)
    {
        _db = db;
        _membershipValidator = membershipValidator;
        _configuration = configuration;
    }

    public async Task<DevTokenResponse?> IssueAsync(DevTokenRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.UserName == request.UserName && u.IsActive, cancellationToken);

        if (user is null)
        {
            return null;
        }

        var memberships = await _membershipValidator.GetActiveMembershipsAsync(user.Id, cancellationToken);
        var activeAuthorized = memberships
            .Where(m => m.TenantIsActive && m.MembershipIsActive)
            .ToList();

        Guid? selectedTenantId = request.TenantId;
        string? roleClaim = null;

        if (selectedTenantId.HasValue)
        {
            var match = activeAuthorized.FirstOrDefault(m => m.TenantId == selectedTenantId.Value);
            if (match is null)
            {
                return null;
            }

            roleClaim = match.Role.ToString();
        }
        else if (activeAuthorized.Count == 1)
        {
            selectedTenantId = activeAuthorized[0].TenantId;
            roleClaim = activeAuthorized[0].Role.ToString();
        }

        var isPlatformAdmin = user.Id == SeedIds.PlatformAdminId;
        var expires = DateTime.UtcNow.AddHours(8);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(AuthClaims.UserName, user.UserName)
        };

        if (selectedTenantId.HasValue)
        {
            claims.Add(new Claim(AuthClaims.TenantId, selectedTenantId.Value.ToString()));
        }

        if (!string.IsNullOrWhiteSpace(roleClaim))
        {
            claims.Add(new Claim(AuthClaims.TenantRole, roleClaim));
        }

        if (isPlatformAdmin)
        {
            claims.Add(new Claim(AuthClaims.IsPlatformAdmin, "true"));
        }

        var signingKey = _configuration["Jwt:SigningKey"]
            ?? throw new InvalidOperationException("Jwt:SigningKey is not configured. Use user secrets or environment variables.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var issuer = _configuration["Jwt:Issuer"] ?? "MultiTenantSecurityDemo";
        var audience = _configuration["Jwt:Audience"] ?? "MultiTenantSecurityDemo.Api";

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expires,
            signingCredentials: credentials);

        var membershipDtos = memberships
            .Select(m => new TenantMembershipDto(m.TenantId, m.TenantName, m.Role, m.TenantIsActive, m.MembershipIsActive))
            .ToList();

        return new DevTokenResponse(
            new JwtSecurityTokenHandler().WriteToken(token),
            expires,
            user.Id,
            selectedTenantId,
            membershipDtos);
    }
}
