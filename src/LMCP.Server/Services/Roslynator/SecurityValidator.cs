using System.Text.RegularExpressions;
using LMCP.Server.Configuration;

namespace LMCP.Server.Services.Roslynator;

/// <summary>
///     Service for validating and sanitizing file paths and inputs for security
/// </summary>
public class SecurityValidator : ISecurityValidator
{
    private readonly HashSet<string> _allowedExtensions;
    private readonly HashSet<string> _bannedPaths;
    private readonly ILogger<SecurityValidator> _logger;
    private readonly Regex _pathTraversalRegex;
    private readonly RoslynatorSettings _settings;

    public SecurityValidator(ILogger<SecurityValidator> logger, RoslynatorSettings settings)
    {
        _logger = logger;
        _settings = settings;

        _allowedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".cs", ".csproj", ".sln", ".vb", ".fs", ".vbproj", ".fsproj"
        };

        _bannedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "windows", "system32", "program files", "program files (x86)",
            "etc", "bin", "sbin", "usr/bin", "usr/sbin", "var/log",
            "temp", "tmp", "appdata", "programData"
        };

        // Pattern to detect path traversal attacks
        _pathTraversalRegex = new Regex(
            @"(\.\.[\\/])|([\\/]\.\.[\\/])|([\\/]\.\.$)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
    }

    /// <summary>
    ///     Validates if a target path is safe for analysis
    /// </summary>
    public ValidationResult ValidateTargetPath(string? targetPath)
    {
        if (string.IsNullOrWhiteSpace(targetPath))
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Target path cannot be null or empty"
            };

        try
        {
            var fullPath = Path.GetFullPath(targetPath);

            _logger.LogDebug("🔍 Validating target path: {TargetPath} -> {FullPath}", targetPath, fullPath);

            // Check for path traversal attempts
            if (_pathTraversalRegex.IsMatch(targetPath))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Path traversal characters detected"
                };

            // Check if file/directory exists
            if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Target path does not exist: {fullPath}"
                };

            // Check if path is within allowed directories
            if (!IsPathAllowed(fullPath))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Target path is not in allowed directories: {fullPath}"
                };

            // Check for banned path segments
            var normalizedPath = fullPath.ToLowerInvariant();
            foreach (var bannedPath in _bannedPaths)
                if (normalizedPath.Contains(bannedPath))
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = $"Target path contains banned segment: {bannedPath}"
                    };

            // Check file extension if it's a file
            if (File.Exists(fullPath) && !HasAllowedExtension(fullPath))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"File type not allowed: {Path.GetExtension(fullPath)}"
                };

            // Check file size if it's a file
            if (File.Exists(fullPath) && !IsValidFileSize(fullPath))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"File size exceeds maximum allowed size: {_settings.MaxFileSize} bytes"
                };

            return new ValidationResult
            {
                IsValid = true,
                NormalizedPath = fullPath
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Error validating target path: {TargetPath}", targetPath);
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = $"Error validating path: {ex.Message}"
            };
        }
    }

    /// <summary>
    ///     Validates if a symbol name is safe
    /// </summary>
    public ValidationResult ValidateSymbolName(string? symbolName)
    {
        if (string.IsNullOrWhiteSpace(symbolName))
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Symbol name cannot be null or empty"
            };

        // Check for malicious patterns in symbol names
        if (symbolName.Contains("..") || symbolName.Contains("/") || symbolName.Contains("\\"))
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Symbol name contains invalid characters"
            };

        // Limit symbol name length
        if (symbolName.Length > 500)
            return new ValidationResult
            {
                IsValid = false,
                ErrorMessage = "Symbol name is too long (max 500 characters)"
            };

        return new ValidationResult
        {
            IsValid = true,
            NormalizedPath = symbolName.Trim()
        };
    }

    /// <summary>
    ///     Validates analyzer names list
    /// </summary>
    public ValidationResult ValidateAnalyzers(string[]? analyzers)
    {
        if (analyzers == null || analyzers.Length == 0)
            return new ValidationResult
            {
                IsValid = true,
                NormalizedPath = string.Empty
            };

        foreach (var analyzer in analyzers)
        {
            if (string.IsNullOrWhiteSpace(analyzer))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Analyzer names cannot be null or empty"
                };

            // Check for injection patterns
            if (analyzer.Contains("..") || analyzer.Contains("/") || analyzer.Contains("\\") ||
                analyzer.Contains(";") || analyzer.Contains("&") || analyzer.Contains("|"))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Invalid characters in analyzer name: {analyzer}"
                };

            // Limit analyzer name length
            if (analyzer.Length > 200)
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Analyzer name too long: {analyzer}"
                };
        }

        return new ValidationResult
        {
            IsValid = true,
            NormalizedPath = string.Join(",", analyzers)
        };
    }

    /// <summary>
    ///     Validates additional options dictionary
    /// </summary>
    public ValidationResult ValidateAdditionalOptions(Dictionary<string, string>? additionalOptions)
    {
        if (additionalOptions == null || additionalOptions.Count == 0)
            return new ValidationResult
            {
                IsValid = true,
                NormalizedPath = string.Empty
            };

        foreach (var option in additionalOptions)
        {
            // Check key validity
            if (string.IsNullOrWhiteSpace(option.Key))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Option keys cannot be null or empty"
                };

            // Check for injection patterns in key
            if (option.Key.Contains("..") || option.Key.Contains("/") || option.Key.Contains("\\") ||
                option.Key.Contains(";") || option.Key.Contains("&") || option.Key.Contains("|"))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Invalid characters in option key: {option.Key}"
                };

            // Check value validity
            if (option.Value == null)
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Option value cannot be null for key: {option.Key}"
                };

            // Check for injection patterns in value
            if (option.Value.Contains("..") || option.Value.Contains(";") || option.Value.Contains("&") ||
                option.Value.Contains("|"))
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Invalid characters in option value for key: {option.Key}"
                };

            // Limit length
            if (option.Key.Length > 100 || option.Value.Length > 1000)
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Option key/value too long: {option.Key}"
                };
        }

        return new ValidationResult
        {
            IsValid = true,
            NormalizedPath = string.Join(";", additionalOptions.Select(kv => $"{kv.Key}={kv.Value}"))
        };
    }

    /// <summary>
    ///     Sanitizes a file path for logging
    /// </summary>
    public string SanitizePathForLogging(string? path)
    {
        if (string.IsNullOrEmpty(path))
            return "[empty]";

        try
        {
            var fullPath = Path.GetFullPath(path);

            // Remove sensitive parts of the path
            var sanitized = fullPath;
            foreach (var banned in _bannedPaths)
                if (sanitized.Contains(banned, StringComparison.OrdinalIgnoreCase))
                    sanitized = sanitized.Replace(banned, "[REDACTED]", StringComparison.OrdinalIgnoreCase);

            // Keep only the last 3 segments for brevity
            var segments = sanitized.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (segments.Length > 3)
                return ".../" + string.Join(Path.DirectorySeparatorChar.ToString(), segments[^3..]);

            return sanitized;
        }
        catch
        {
            return "[invalid-path]";
        }
    }

    private bool IsPathAllowed(string fullPath)
    {
        try
        {
            var absolutePath = Path.GetFullPath(fullPath);
            var currentDirectory = Path.GetFullPath(Directory.GetCurrentDirectory());

            // Always allow files under current working directory
            if (absolutePath.StartsWith(currentDirectory, StringComparison.OrdinalIgnoreCase)) return true;

            // Check against explicitly allowed paths
            foreach (var allowedPath in _settings.AllowedPaths)
            {
                var resolvedAllowedPath = Path.GetFullPath(Path.Combine(currentDirectory, allowedPath));
                if (absolutePath.StartsWith(resolvedAllowedPath, StringComparison.OrdinalIgnoreCase)) return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private bool HasAllowedExtension(string filePath)
    {
        var extension = Path.GetExtension(filePath);
        return _allowedExtensions.Contains(extension);
    }

    private bool IsValidFileSize(string filePath)
    {
        try
        {
            var fileInfo = new FileInfo(filePath);
            return fileInfo.Length <= _settings.MaxFileSize;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
///     Result of a validation operation
/// </summary>
public class ValidationResult
{
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string NormalizedPath { get; set; } = string.Empty;
}