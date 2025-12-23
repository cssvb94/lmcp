namespace LMCP.Server.Services.Roslynator;

public interface ISecurityValidator
{
    ValidationResult ValidateTargetPath(string? targetPath);
    ValidationResult ValidateSymbolName(string? symbolName);
    ValidationResult ValidateAnalyzers(string[]? analyzers);
    ValidationResult ValidateAdditionalOptions(Dictionary<string, string>? additionalOptions);
    string SanitizePathForLogging(string? path);
}