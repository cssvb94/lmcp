namespace LMCP.Client.CLI.Services;

/// <summary>
///     Service for managing test data files used by CLI tools
/// </summary>
public class TestDataManager
{
    private static readonly string[] TestDataSearchPaths = new[]
    {
        Path.Combine(AppContext.BaseDirectory, "test-data"),
        Path.Combine(Directory.GetCurrentDirectory(), "test-data"),
        Path.Combine(Directory.GetCurrentDirectory(), "."), // Root fallback
        Environment.GetEnvironmentVariable("LMCP_TEST_DATA_PATH") ?? "",
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".lmcp", "test-data")
    };

    /// <summary>
    ///     Finds a test file in the search paths
    /// </summary>
    public static string FindTestFile(string category, string filename)
    {
        foreach (var basePath in TestDataSearchPaths.Where(p => !string.IsNullOrEmpty(p)))
        {
            var fullPath = Path.Combine(basePath, category, filename);
            if (File.Exists(fullPath)) return fullPath;

            // Also try direct filename in base path
            fullPath = Path.Combine(basePath, filename);
            if (File.Exists(fullPath)) return fullPath;
        }

        return string.Empty;
    }

    /// <summary>
    ///     Gets all available test files organized by category
    /// </summary>
    public static Dictionary<string, List<TestFileInfo>> GetAllTestFiles()
    {
        var result = new Dictionary<string, List<TestFileInfo>>();

        foreach (var basePath in TestDataSearchPaths.Where(p => !string.IsNullOrEmpty(p) && Directory.Exists(p)))
            try
            {
                var categoryDirs = Directory.GetDirectories(basePath);
                foreach (var categoryDir in categoryDirs)
                {
                    var categoryName = Path.GetFileName(categoryDir);
                    if (!result.ContainsKey(categoryName)) result[categoryName] = new List<TestFileInfo>();

                    var files = Directory.GetFiles(categoryDir);
                    foreach (var file in files)
                    {
                        var fileInfo = new FileInfo(file);
                        result[categoryName].Add(new TestFileInfo
                        {
                            Name = Path.GetFileName(file),
                            Path = file,
                            Size = fileInfo.Length,
                            LastModified = fileInfo.LastWriteTime,
                            Description = GetFileDescription(categoryName, Path.GetFileName(file))
                        });
                    }
                }
            }
            catch (Exception)
            {
                // Skip inaccessible directories
            }

        return result;
    }

    /// <summary>
    ///     Validates that test files exist and are readable
    /// </summary>
    public static Dictionary<string, ValidationResult> ValidateTestFiles()
    {
        var result = new Dictionary<string, ValidationResult>();
        var allFiles = GetAllTestFiles();

        foreach (var category in allFiles)
            foreach (var file in category.Value)
            {
                var validation = new ValidationResult { File = file };

                try
                {
                    // Check if file exists
                    if (!File.Exists(file.Path))
                    {
                        validation.IsValid = false;
                        validation.ErrorMessage = "File does not exist";
                        result[$"{category.Key}/{file.Name}"] = validation;
                        continue;
                    }

                    // Try to read the file
                    using var stream = File.OpenRead(file.Path);
                    var bufferSize = (int)Math.Min(1024, file.Size);
                    if (bufferSize > 0)
                    {
                        var buffer = new byte[bufferSize];
                        stream.ReadExactly(buffer, 0, bufferSize);
                    }

                    // Basic content validation
                    if (file.Size == 0)
                    {
                        validation.IsValid = false;
                        validation.ErrorMessage = "File is empty";
                    }
                    else
                    {
                        validation.IsValid = true;
                    }
                }
                catch (Exception ex)
                {
                    validation.IsValid = false;
                    validation.ErrorMessage = $"Error reading file: {ex.Message}";
                }

                result[$"{category.Key}/{file.Name}"] = validation;
            }

        return result;
    }

    /// <summary>
    ///     Generates missing test files with default content
    /// </summary>
    public static List<string> GenerateMissingTestFiles()
    {
        var generated = new List<string>();
        var templates = GetDefaultTemplates();

        foreach (var basePath in TestDataSearchPaths.Where(p => !string.IsNullOrEmpty(p)))
            try
            {
                foreach (var category in templates)
                {
                    var categoryPath = Path.Combine(basePath, category.Key);
                    Directory.CreateDirectory(categoryPath);

                    foreach (var template in category.Value)
                    {
                        var filePath = Path.Combine(categoryPath, template.Key);
                        if (!File.Exists(filePath))
                        {
                            File.WriteAllText(filePath, template.Value);
                            generated.Add($"{category.Key}/{template.Key}");
                        }
                    }
                }
            }
            catch (Exception)
            {
                // Skip if we can't write to this location
            }

        return generated;
    }

    /// <summary>
    ///     Gets information about a specific test file
    /// </summary>
    public static TestFileInfo? GetTestFileInfo(string category, string filename)
    {
        var path = FindTestFile(category, filename);
        if (string.IsNullOrEmpty(path)) return null;

        var fileInfo = new FileInfo(path);
        return new TestFileInfo
        {
            Name = filename,
            Path = path,
            Size = fileInfo.Length,
            LastModified = fileInfo.LastWriteTime,
            Description = GetFileDescription(category, filename)
        };
    }

    /// <summary>
    ///     Gets search paths for test data
    /// </summary>
    public static string[] GetSearchPaths()
    {
        return TestDataSearchPaths.Where(p => !string.IsNullOrEmpty(p)).ToArray();
    }

    private static string GetFileDescription(string category, string filename)
    {
        return (category, filename) switch
        {
            ("brackets", "test_balanced.cs") => "Balanced bracket examples in C#",
            ("brackets", "test_unbalanced.cs") => "Simple unbalanced bracket examples",
            ("brackets", "test_braces.cs") => "Complex bracket scenarios with generics and LINQ",
            ("brackets", "test_all_brackets.txt") => "Multi-language bracket testing",
            ("text", "test_sample.txt") => "Sample prose for text analysis",
            ("text", "test_code.cs") => "C# code sample for analysis",
            ("text", "test_markup.html") => "HTML markup for analysis",
            ("manipulation", "test_source.txt") => "Base content for manipulation testing",
            ("manipulation", "test_templates.txt") => "Templates for manipulation operations",
            ("embedding", "test_embedding_texts.txt") => "Texts for embedding service testing",
            ("embedding", "test_similarity.json") => "Similarity test cases for embeddings",
            ("memory", "test_memory_content.txt") => "Content for memory system testing",
            ("memory", "test_search_queries.txt") => "Search queries for memory testing",
            ("di", "test_di.cs") => "Dependency injection test code",
            _ => "Test file"
        };
    }

    private static Dictionary<string, Dictionary<string, string>> GetDefaultTemplates()
    {
        return new Dictionary<string, Dictionary<string, string>>
        {
            ["brackets"] = new()
            {
                ["test_balanced.cs"] = @"// Balanced bracket examples
public class Test {
    public void Method() {
        if (true) { }  // Balanced
    }
}",
                ["test_unbalanced.cs"] = "{ } {",
                ["test_braces.cs"] = @"public class Test {
    // Missing closing brace
}",
                ["test_all_brackets.txt"] = @"// Multi-language bracket testing
function test() { }  // JavaScript
class Test { }  // C#
{ ""key"": ""value"" }  // JSON"
            },
            ["text"] = new()
            {
                ["test_sample.txt"] = "This is sample text for analysis.",
                ["test_code.cs"] = @"using System;
class Test { }",
                ["test_markup.html"] = "<html><body><p>Test</p></body></html>"
            },
            ["manipulation"] = new()
            {
                ["test_source.txt"] = "Source content for manipulation testing.",
                ["test_templates.txt"] = "# Template\nContent: {placeholder}"
            },
            ["embedding"] = new()
            {
                ["test_embedding_texts.txt"] = "Short text.\nLonger text for embedding testing.",
                ["test_similarity.json"] = @"{
  ""testCases"": [
    { ""text1"": ""test"", ""text2"": ""test"", ""expectedSimilarity"": ""perfect"" }
  ]
}"
            },
            ["memory"] = new()
            {
                ["test_memory_content.txt"] = "Content for memory system testing.",
                ["test_search_queries.txt"] = "# Search queries\ntest query"
            }
        };
    }
}

/// <summary>
///     Information about a test file
/// </summary>
public class TestFileInfo
{
    public string Name { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime LastModified { get; set; }
    public string Description { get; set; } = string.Empty;
}

/// <summary>
///     Validation result for a test file
/// </summary>
public class ValidationResult
{
    public TestFileInfo File { get; set; } = new();
    public bool IsValid { get; set; }
    public string? ErrorMessage { get; set; }
}