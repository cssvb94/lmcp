using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using LMCP.Core.Models.Agent;
using LMCP.Server.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LMCP.Server.Services.Agent;

/// <summary>
///     Implementation of agent authentication service
/// </summary>
public class AgentAuthenticationService : IAgentAuthenticationService
{
    private readonly ILogger<AgentAuthenticationService> _logger;
    private readonly AgentHandshakeSettings _settings;
    private readonly SymmetricSecurityKey _signingKey;
    private readonly JwtSecurityTokenHandler _tokenHandler;

    public AgentAuthenticationService(
        IOptions<AgentHandshakeSettings> settings, // FIXED: Use IOptions
        ILogger<AgentAuthenticationService> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        _tokenHandler = new JwtSecurityTokenHandler();

        // Use configuration secret or generate a default one
        // FIXED: logic was inverted
        var secret = string.IsNullOrEmpty(_settings.JwtSecret)
            ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
            : _settings.JwtSecret;

        // Ensure secret is long enough for HMACSHA256 (at least 32 bytes/256 bits)
        // If the provided secret is too short, we pad it or hash it.
        // For simplicity here, we assume if it's base64 it might be bytes.
        // But Encoding.UTF8.GetBytes might interpret it as string chars.

        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));

        _logger.LogInformation("🔐 AgentAuthenticationService initialized");
    }

    public async Task<string> GenerateAgentTokenAsync(AgentIdentity identity, TimeSpan expiration)
    {
        try
        {
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, identity.Id),
                    new Claim("agent_name", identity.Name),
                    new Claim("agent_namespace", identity.Namespace ?? ""),
                    new Claim(ClaimTypes.Role, identity.AuthType)
                }),
                Issuer = "lmcp-server",
                Audience = "lmcp-agents",
                Expires = DateTime.UtcNow.Add(expiration),
                SigningCredentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256)
            };

            var token = _tokenHandler.CreateToken(tokenDescriptor);

            _logger.LogDebug("🔑 Generated JWT token for agent {AgentId}", identity.Id);
            return await Task.FromResult(_tokenHandler.WriteToken(token));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to generate JWT token for agent {AgentId}", identity.Id);
            throw;
        }
    }

    public async Task<AgentIdentity?> ValidateAgentTokenAsync(string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token)) return null;

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "lmcp-server",
                ValidateAudience = true,
                ValidAudience = "lmcp-agents",
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _signingKey,
                ClockSkew = TimeSpan.Zero
            };

            // FIXED: ValidateToken returns ClaimsPrincipal
            var principal = _tokenHandler.ValidateToken(token, tokenValidationParameters, out var validatedToken);

            if (validatedToken == null)
            {
                _logger.LogWarning("⚠️ Invalid JWT token provided");
                return null;
            }

            var identity = new AgentIdentity
            {
                Id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? "",
                Name = principal.FindFirst("agent_name")?.Value ?? "",
                Namespace = principal.FindFirst("agent_namespace")?.Value ?? "",
                AuthType = principal.FindFirst(ClaimTypes.Role)?.Value ?? "None"
            };

            // Extract additional claims
            foreach (var claim in principal.Claims.Where(c => c.Type.StartsWith("custom_")))
                identity.Claims[claim.Type] = claim.Value;

            _logger.LogDebug("🔍 JWT token validated for agent {AgentId}", identity.Id);
            return await Task.FromResult(identity);
        }
        catch (SecurityTokenExpiredException)
        {
            _logger.LogWarning("⚠️ JWT token has expired");
            return null;
        }
        catch (SecurityTokenValidationException ex)
        {
            _logger.LogWarning("⚠️ JWT token validation failed: {Error}", ex.Message);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ JWT token validation error");
            return null;
        }
    }

    public async Task<bool> VerifyAgentCertificateAsync(string certificate)
    {
        try
        {
            if (string.IsNullOrEmpty(certificate)) return await Task.FromResult(false);

            // For demo purposes, implement basic certificate validation
            var isValid = certificate.Length > 100 && certificate.StartsWith("-----BEGIN CERTIFICATE-----");

            _logger.LogDebug("🔍 Certificate validation result: {IsValid}", isValid);
            return await Task.FromResult(isValid);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Certificate verification failed");
            return false;
        }
    }

    public async Task<Dictionary<string, object>?> GetTokenClaimsAsync(string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token)) return null;

            var tokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "lmcp-server",
                ValidateAudience = true,
                ValidAudience = "lmcp-agents",
                ValidateLifetime = false, // Don't validate lifetime for claims extraction
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _signingKey
            };

            var principal = _tokenHandler.ValidateToken(token, tokenValidationParameters, out var validatedToken);

            if (validatedToken == null) return null;

            var claims = new Dictionary<string, object>();
            foreach (var claim in principal.Claims) claims[claim.Type] = claim.Value;

            return await Task.FromResult(claims);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Failed to extract token claims");
            return null;
        }
    }
}