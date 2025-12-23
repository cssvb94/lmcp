using LMCP.Core.Models;

namespace LMCP.Core.Utilities;

/// <summary>
///     Utility methods for validating MCP tool parameters
/// </summary>
public static class ToolValidation
{
    /// <summary>
    ///     Validates that a required string parameter is not null or empty
    /// </summary>
    public static T ValidateRequired<T>(string value, string parameterName, T result) where T : ToolResult
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result.Success = false;
            result.ErrorMessage = $"{parameterName} is required. Please provide a valid {parameterName.ToLower()}.";
        }
        return result;
    }

    /// <summary>
    ///     Validates that a path (file or directory) exists
    /// </summary>
    public static T ValidatePathExists<T>(string path, string resourceType, T result) where T : ToolResult
    {
        if (!Directory.Exists(path) && !File.Exists(path))
        {
            result.Success = false;
            result.ErrorMessage = $"{resourceType} does not exist: '{path}'. Please verify the path and ensure {resourceType.ToLower()} is accessible.";
        }
        return result;
    }

    /// <summary>
    ///     Validates that a directory exists
    /// </summary>
    public static T ValidateDirectoryExists<T>(string path, string resourceType, T result) where T : ToolResult
    {
        if (!Directory.Exists(path))
        {
            result.Success = false;
            result.ErrorMessage = $"{resourceType} directory does not exist: '{path}'. Please verify the path and ensure the directory is accessible.";
        }
        return result;
    }

    /// <summary>
    ///     Validates that a file exists
    /// </summary>
    public static T ValidateFileExists<T>(string path, string resourceType, T result) where T : ToolResult
    {
        if (!File.Exists(path))
        {
            result.Success = false;
            result.ErrorMessage = $"{resourceType} file does not exist: '{path}'. Please verify the path and ensure the file is accessible.";
        }
        return result;
    }

    /// <summary>
    ///     Validates that a value is within a numeric range
    /// </summary>
    public static T ValidateRange<T>(int value, int min, int max, string parameterName, T result) where T : ToolResult
    {
        if (value < min || value > max)
        {
            result.Success = false;
            result.ErrorMessage = $"{parameterName} must be between {min} and {max}. Provided value: {value}.";
        }
        return result;
    }

    /// <summary>
    ///     Validates that a value is within a numeric range (double)
    /// </summary>
    public static T ValidateRange<T>(double value, double min, double max, string parameterName, T result) where T : ToolResult
    {
        if (value < min || value > max)
        {
            result.Success = false;
            result.ErrorMessage = $"{parameterName} must be between {min} and {max}. Provided value: {value}.";
        }
        return result;
    }
}