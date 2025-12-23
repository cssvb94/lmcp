using System.ComponentModel;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

[McpServerToolType]
public class CodeStructureTool
{
    [McpServerTool]
    [Description("Lists all class names defined in a C# file.")]
    public IEnumerable<string> list_classes(
        [Description("Absolute path to the C# file")]
        string path,
        ILogger<CodeStructureTool>? logger = null)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found: {path}");

        logger?.LogInformation("🔍 Listing classes in {Path}", path);

        var code = File.ReadAllText(path);
        var tree = CSharpSyntaxTree.ParseText(code);
        var root = tree.GetRoot();

        var classes = root.DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .Select(c => c.Identifier.Text)
            .ToList();

        return classes;
    }

    [McpServerTool]
    [Description("Extracts the full code of a specific class from a C# file.")]
    public string extract_class(
        [Description("Absolute path to the C# file")]
        string path,
        [Description("Name of the class to extract")]
        string className,
        ILogger<CodeStructureTool>? logger = null)
    {
        if (!File.Exists(path)) throw new FileNotFoundException($"File not found: {path}");

        logger?.LogInformation("🔍 Extracting class {ClassName} from {Path}", className, path);

        var code = File.ReadAllText(path);
        var tree = CSharpSyntaxTree.ParseText(code);
        var root = tree.GetRoot();

        var classNode = root.DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .FirstOrDefault(c => c.Identifier.Text == className);

        if (classNode == null) throw new ArgumentException($"Class '{className}' not found in file.");

        return classNode.ToFullString();
    }

    [McpServerTool]
    [Description("Extracts all classes from a C# file to separate files in the same directory")]
    public ExtractionResult extract_classes_to_files(
        [Description("Absolute path to the source C# file")]
        string sourcePath,
        [Description("Whether to remove extracted classes from source file")]
        bool removeFromSource = true,
        [Description("Whether to delete source file if it becomes empty")]
        bool deleteEmptySource = true,
        ILogger<CodeStructureTool>? logger = null)
    {
        var result = new ExtractionResult();
        var extractedClasses = new List<string>();

        try
        {
            logger?.LogInformation("Starting bulk class extraction from {SourcePath}", sourcePath);

            // 1. List all classes first
            var allClasses = list_classes(sourcePath).ToList();
            result.SourceFileClasses = allClasses.Count;
            logger?.LogInformation("Found {Count} classes in source file", allClasses.Count);

            // 2. Determine which classes to extract (all except the one matching filename)
            var sourceFileName = Path.GetFileNameWithoutExtension(sourcePath);
            var classesToExtract = allClasses.Where(c => c != sourceFileName).ToList();
            result.ClassesExtracted = classesToExtract.Count;
            logger?.LogInformation("Will extract {Count} classes, keeping {MainClass}",
                                 classesToExtract.Count, sourceFileName);

            // 3. Extract each class atomically
            foreach (var className in classesToExtract)
            {
                try
                {
                    var extractionResult = extract_class_to_file(sourcePath, className,
                        Path.GetDirectoryName(sourcePath) ?? ".", false, logger);

                    if (extractionResult.Contains("Successfully extracted"))
                    {
                        extractedClasses.Add(className);
                        result.FilesCreated++;
                        logger?.LogInformation("Successfully extracted class {ClassName}", className);
                    }
                    else
                    {
                        logger?.LogWarning("Failed to extract class {ClassName}: {Result}", className, extractionResult);
                    }
                }
                catch (Exception ex)
                {
                    logger?.LogError(ex, "Failed to extract class {ClassName}", className);
                    // Continue with other classes
                }
            }

            // 4. Clean up source file if requested
            if (removeFromSource && extractedClasses.Any())
            {
                try
                {
                    RemoveClassesFromSource(sourcePath, extractedClasses);
                    logger?.LogInformation("Removed {Count} classes from source file", extractedClasses.Count);
                }
                catch (Exception ex)
                {
                    logger?.LogError(ex, "Failed to clean up source file: {Message}", ex.Message);
                }
            }

            // 5. Handle empty source file
            if (deleteEmptySource && ShouldDeleteSourceFile(sourcePath, sourceFileName))
            {
                File.Delete(sourcePath);
                result.SourceFileDeleted = true;
                logger?.LogInformation("Deleted empty source file");
            }

            result.Message = $"Successfully extracted {result.ClassesExtracted} classes to {result.FilesCreated} files";
            logger?.LogInformation(result.Message);

            return result;
        }
        catch (Exception ex)
        {
            logger?.LogError(ex, "Bulk extraction failed: {Message}", ex.Message);
            result.Message = $"Bulk extraction failed: {ex.Message}";
            return result;
        }
    }

    [McpServerTool]
    [Description(
        "Extracts a class from a source file to a new file, preserving usings and namespace. Optionally removes it from the original file.")]
    public string extract_class_to_file(
        [Description("Absolute path to the source C# file")]
        string sourcePath,
        [Description("Name of the class to extract")]
        string className,
        [Description("Directory to save the new file to")]
        string destinationDir,
        [Description("Whether to remove the class from the original file (Refactor mode)")]
        bool removeFromOriginal = false,
        ILogger<CodeStructureTool>? logger = null)
    {
        try
        {
            logger?.LogInformation("Starting extraction of {ClassName} from {SourcePath}", className, sourcePath);

            if (!File.Exists(sourcePath))
            {
                var error = $"Source file not found: {sourcePath}";
                logger?.LogError(error);
                throw new FileNotFoundException(error);
            }

            if (!Directory.Exists(destinationDir))
            {
                logger?.LogInformation("Creating destination directory: {DestinationDir}", destinationDir);
                Directory.CreateDirectory(destinationDir);
            }

            var newFilePath = Path.Combine(destinationDir, $"{className}.cs");
            logger?.LogInformation("Target file path: {NewFilePath}", newFilePath);

            if (File.Exists(newFilePath))
            {
                var error = $"Destination file already exists: {newFilePath}";
                logger?.LogError(error);
                throw new IOException(error);
            }

            logger?.LogInformation("Reading source file: {SourcePath}", sourcePath);
            var code = File.ReadAllText(sourcePath);
            logger?.LogInformation("Source file length: {Length} characters", code.Length);

            logger?.LogInformation("Parsing C# syntax tree");
            var tree = CSharpSyntaxTree.ParseText(code);
            var root = tree.GetRoot();

            logger?.LogInformation("Searching for class: {ClassName}", className);
            var classNode = root.DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .FirstOrDefault(c => c.Identifier.Text == className);

            if (classNode == null)
            {
                var availableClasses = root.DescendantNodes()
                    .OfType<ClassDeclarationSyntax>()
                    .Select(c => c.Identifier.Text)
                    .ToList();

                var error = $"Class '{className}' not found in source file. Available classes: {string.Join(", ", availableClasses)}";
                logger?.LogError(error);
                throw new ArgumentException(error);
            }

            logger?.LogInformation("Found class {ClassName}, collecting usings", className);

            // Collect Usings
            var usings = root.DescendantNodes()
                .OfType<UsingDirectiveSyntax>()
                .Select(u => u.ToFullString())
                .Distinct()
                .ToList();

            logger?.LogInformation("Found {UsingCount} using directives", usings.Count);

            // Find Namespace
            var namespaceDecl = classNode.Ancestors()
                .OfType<BaseNamespaceDeclarationSyntax>()
                .FirstOrDefault();

            var namespaceName = namespaceDecl?.Name.ToString() ?? "";
            logger?.LogInformation("Namespace: '{NamespaceName}'", namespaceName);

            // Build new file content
            var sb = new StringBuilder();

            foreach (var u in usings)
            {
                sb.Append(u);
            }

            if (usings.Count > 0) sb.AppendLine();

            if (!string.IsNullOrEmpty(namespaceName))
            {
                sb.AppendLine($"namespace {namespaceName};");
                sb.AppendLine();
            }

            var classCode = classNode.ToFullString();
            logger?.LogInformation("Class code length: {Length} characters", classCode.Length);
            sb.Append(classCode);

            var finalContent = sb.ToString();
            logger?.LogInformation("Final file content length: {Length} characters", finalContent.Length);

            logger?.LogInformation("Writing to file: {NewFilePath}", newFilePath);
            File.WriteAllText(newFilePath, finalContent);

            logger?.LogInformation("✅ Created new file {NewFilePath}", newFilePath);

            if (removeFromOriginal)
            {
                logger?.LogInformation("Removing class from original file");
                var newRoot = root.RemoveNode(classNode, SyntaxRemoveOptions.KeepNoTrivia);
                if (newRoot != null)
                {
                    File.WriteAllText(sourcePath, newRoot.ToFullString());
                    logger?.LogInformation("✂️ Removed class from original file.");
                }
                else
                {
                    logger?.LogWarning("Failed to remove class from original file - syntax tree issue");
                }
            }

            return $"Successfully extracted {className} to {newFilePath}";
        }
        catch (Exception ex)
        {
            var errorMessage = $"Error extracting class {className} from {sourcePath}: {ex.Message}";
            logger?.LogError(ex, errorMessage);
            throw new Exception(errorMessage, ex);
        }
    }

    private void RemoveClassesFromSource(string sourcePath, List<string> classesToRemove)
    {
        var code = File.ReadAllText(sourcePath);

        foreach (var className in classesToRemove)
        {
            var tree = CSharpSyntaxTree.ParseText(code);
            var root = tree.GetRoot();

            var classNode = root.DescendantNodes()
                .OfType<ClassDeclarationSyntax>()
                .FirstOrDefault(c => c.Identifier.Text == className);

            if (classNode != null)
            {
                var newRoot = root.RemoveNode(classNode, SyntaxRemoveOptions.KeepNoTrivia);
                if (newRoot != null)
                {
                    code = newRoot.ToFullString();
                }
            }
        }

        File.WriteAllText(sourcePath, code);
    }

    private bool ShouldDeleteSourceFile(string sourcePath, string expectedClassName)
    {
        if (!File.Exists(sourcePath)) return false;

        var classes = list_classes(sourcePath).ToList();
        return classes.Count == 0 || (classes.Count == 1 && classes[0] != expectedClassName);
    }
}

public class ExtractionResult
{
    public int SourceFileClasses { get; set; }
    public int ClassesExtracted { get; set; }
    public int FilesCreated { get; set; }
    public bool SourceFileDeleted { get; set; }
    public string Message { get; set; } = string.Empty;
}