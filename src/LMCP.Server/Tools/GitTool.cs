using System.ComponentModel;
using System.Diagnostics;
using ModelContextProtocol.Server;

namespace LMCP.Server.Tools;

/// <summary>
///     MCP tools for Git version control operations
/// </summary>
[McpServerToolType]
public class GitTool
{
    [McpServerTool]
    [Description("Get the current git repository status")]
    public GitStatusResult get_status(
        [Description("Path to the git repository (defaults to current directory)")]
        string? repoPath = null,
        ILogger<GitTool>? logger = null)
    {
        logger?.LogInformation("📊 Getting git status for: {RepoPath}", repoPath ?? "current directory");

        var result = new GitStatusResult
        {
            RepoPath = repoPath ?? Directory.GetCurrentDirectory()
        };

        try
        {
            if (!IsGitRepository(result.RepoPath))
            {
                result.Success = false;
                result.Error = "Not a git repository";
                logger?.LogError("Not a git repository: {RepoPath}", result.RepoPath);
                return result;
            }

            var (success, output, error) = RunGitCommand("status --porcelain", result.RepoPath, logger);

            result.Success = success;
            if (success)
            {
                result.ParseStatusOutput(output);
                logger?.LogInformation("✅ Status retrieved: {StagedCount} staged, {UnstagedCount} unstaged, {UntrackedCount} untracked",
                    result.StagedFiles.Count, result.UnstagedFiles.Count, result.UntrackedFiles.Count);
            }
            else
            {
                result.Error = error;
                logger?.LogError("❌ Status failed: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Status failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Add files to the git staging area")]
    public GitAddResult add_files(
        [Description("Path to the git repository")]
        string repoPath,
        [Description("Files or patterns to add (use '.' for all)")]
        string[] files,
        ILogger<GitTool>? logger = null)
    {
        logger?.LogInformation("➕ Adding files to git: {Files}", string.Join(", ", files));

        var result = new GitAddResult
        {
            RepoPath = repoPath,
            Files = files
        };

        try
        {
            if (!IsGitRepository(repoPath))
            {
                result.Success = false;
                result.Error = "Not a git repository";
                logger?.LogError("Not a git repository: {RepoPath}", repoPath);
                return result;
            }

            var fileArgs = files.Length == 1 && files[0] == "." ? "." : string.Join(" ", files.Select(f => $"\"{f}\""));
            var (success, output, error) = RunGitCommand($"add {fileArgs}", repoPath, logger);

            result.Success = success;
            result.Output = output;
            if (!success)
            {
                result.Error = error;
                logger?.LogError("❌ Add failed: {Error}", error);
            }
            else
            {
                logger?.LogInformation("✅ Files added successfully");
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Add failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Commit staged changes to the repository")]
    public GitCommitResult commit_changes(
        [Description("Path to the git repository")]
        string repoPath,
        [Description("Commit message")]
        string message,
        [Description("Whether to commit all modified files (equivalent to git commit -a)")]
        bool commitAll = false,
        ILogger<GitTool>? logger = null)
    {
        logger?.LogInformation("💾 Committing changes: {Message}", message);

        var result = new GitCommitResult
        {
            RepoPath = repoPath,
            Message = message,
            CommitAll = commitAll
        };

        try
        {
            if (!IsGitRepository(repoPath))
            {
                result.Success = false;
                result.Error = "Not a git repository";
                logger?.LogError("Not a git repository: {RepoPath}", repoPath);
                return result;
            }

            var args = commitAll ? $"commit -a -m \"{message}\"" : $"commit -m \"{message}\"";
            var (success, output, error) = RunGitCommand(args, repoPath, logger);

            result.Success = success;
            result.Output = output;
            if (!success)
            {
                result.Error = error;
                logger?.LogError("❌ Commit failed: {Error}", error);
            }
            else
            {
                // Extract commit hash from output
                var lines = output.Split('\n');
                foreach (var line in lines)
                {
                    if (line.Contains('[') && line.Contains(']'))
                    {
                        var start = line.IndexOf('[') + 1;
                        var end = line.IndexOf(']', start);
                        if (end > start)
                        {
                            result.CommitHash = line.Substring(start, end - start);
                            break;
                        }
                    }
                }
                logger?.LogInformation("✅ Changes committed: {CommitHash}", result.CommitHash);
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Commit failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Push commits to the remote repository")]
    public GitPushResult push_changes(
        [Description("Path to the git repository")]
        string repoPath,
        [Description("Remote name (default: origin)")]
        string remote = "origin",
        [Description("Branch name (default: current branch)")]
        string? branch = null,
        ILogger<GitTool>? logger = null)
    {
        logger?.LogInformation("⬆️ Pushing to remote: {Remote}/{Branch}", remote, branch ?? "current");

        var result = new GitPushResult
        {
            RepoPath = repoPath,
            Remote = remote,
            Branch = branch
        };

        try
        {
            if (!IsGitRepository(repoPath))
            {
                result.Success = false;
                result.Error = "Not a git repository";
                logger?.LogError("Not a git repository: {RepoPath}", repoPath);
                return result;
            }

            var args = $"push {remote}";
            if (!string.IsNullOrEmpty(branch))
                args += $" {branch}";

            var (success, output, error) = RunGitCommand(args, repoPath, logger);

            result.Success = success;
            result.Output = output;
            if (!success)
            {
                result.Error = error;
                logger?.LogError("❌ Push failed: {Error}", error);
            }
            else
            {
                logger?.LogInformation("✅ Push completed successfully");
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Push failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Pull changes from the remote repository")]
    public GitPullResult pull_changes(
        [Description("Path to the git repository")]
        string repoPath,
        [Description("Remote name (default: origin)")]
        string remote = "origin",
        [Description("Branch name (default: current branch)")]
        string? branch = null,
        ILogger<GitTool>? logger = null)
    {
        logger?.LogInformation("⬇️ Pulling from remote: {Remote}/{Branch}", remote, branch ?? "current");

        var result = new GitPullResult
        {
            RepoPath = repoPath,
            Remote = remote,
            Branch = branch
        };

        try
        {
            if (!IsGitRepository(repoPath))
            {
                result.Success = false;
                result.Error = "Not a git repository";
                logger?.LogError("Not a git repository: {RepoPath}", repoPath);
                return result;
            }

            var args = $"pull {remote}";
            if (!string.IsNullOrEmpty(branch))
                args += $" {branch}";

            var (success, output, error) = RunGitCommand(args, repoPath, logger);

            result.Success = success;
            result.Output = output;
            if (!success)
            {
                result.Error = error;
                logger?.LogError("❌ Pull failed: {Error}", error);
            }
            else
            {
                logger?.LogInformation("✅ Pull completed successfully");
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Pull failed");
        }

        return result;
    }

    [McpServerTool]
    [Description("Get commit history from the repository")]
    public GitLogResult get_log(
        [Description("Path to the git repository")]
        string repoPath,
        [Description("Maximum number of commits to retrieve")]
        int maxCount = 10,
        [Description("Author filter")]
        string? author = null,
        [Description("Branch or commit range")]
        string? range = null,
        ILogger<GitTool>? logger = null)
    {
        logger?.LogInformation("📝 Getting git log: {MaxCount} commits", maxCount);

        var result = new GitLogResult
        {
            RepoPath = repoPath,
            MaxCount = maxCount,
            Author = author,
            Range = range
        };

        try
        {
            if (!IsGitRepository(repoPath))
            {
                result.Success = false;
                result.Error = "Not a git repository";
                logger?.LogError("Not a git repository: {RepoPath}", repoPath);
                return result;
            }

            var args = $"log --oneline -{maxCount}";
            if (!string.IsNullOrEmpty(author))
                args += $" --author=\"{author}\"";
            if (!string.IsNullOrEmpty(range))
                args += $" {range}";

            var (success, output, error) = RunGitCommand(args, repoPath, logger);

            result.Success = success;
            if (success)
            {
                result.ParseLogOutput(output);
                logger?.LogInformation("✅ Log retrieved: {CommitCount} commits", result.Commits.Count);
            }
            else
            {
                result.Error = error;
                logger?.LogError("❌ Log failed: {Error}", error);
            }
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.Error = ex.Message;
            logger?.LogError(ex, "❌ Log failed");
        }

        return result;
    }

    private static bool IsGitRepository(string path)
    {
        return Directory.Exists(Path.Combine(path, ".git"));
    }

    private static (bool success, string output, string error) RunGitCommand(string arguments, string workingDirectory, ILogger? logger = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            Arguments = arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory
        };

        using var process = Process.Start(startInfo);
        if (process == null)
        {
            return (false, "", "Failed to start git process");
        }

        var output = process.StandardOutput.ReadToEnd();
        var error = process.StandardError.ReadToEnd();
        process.WaitForExit();

        var success = process.ExitCode == 0;

        logger?.LogDebug("git {Arguments} exited with code {ExitCode}", arguments, process.ExitCode);

        return (success, output, error);
    }
}

public class GitStatusResult
{
    public bool Success { get; set; }
    public string RepoPath { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
    public List<string> StagedFiles { get; set; } = new();
    public List<string> UnstagedFiles { get; set; } = new();
    public List<string> UntrackedFiles { get; set; } = new();

    public void ParseStatusOutput(string output)
    {
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            if (line.Length < 3) continue;

            var status = line.Substring(0, 2);
            var file = line.Substring(3);

            if (status[0] != ' ' && status[0] != '?')
                StagedFiles.Add(file);
            else if (status[1] != ' ')
                UnstagedFiles.Add(file);
            else if (status[0] == '?' && status[1] == '?')
                UntrackedFiles.Add(file);
        }
    }
}

public class GitAddResult
{
    public bool Success { get; set; }
    public string RepoPath { get; set; } = string.Empty;
    public string[] Files { get; set; } = Array.Empty<string>();
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public class GitCommitResult
{
    public bool Success { get; set; }
    public string RepoPath { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool CommitAll { get; set; }
    public string? CommitHash { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public class GitPushResult
{
    public bool Success { get; set; }
    public string RepoPath { get; set; } = string.Empty;
    public string Remote { get; set; } = string.Empty;
    public string? Branch { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public class GitPullResult
{
    public bool Success { get; set; }
    public string RepoPath { get; set; } = string.Empty;
    public string Remote { get; set; } = string.Empty;
    public string? Branch { get; set; }
    public string Output { get; set; } = string.Empty;
    public string Error { get; set; } = string.Empty;
}

public class GitLogResult
{
    public bool Success { get; set; }
    public string RepoPath { get; set; } = string.Empty;
    public int MaxCount { get; set; }
    public string? Author { get; set; }
    public string? Range { get; set; }
    public string Error { get; set; } = string.Empty;
    public List<GitCommitInfo> Commits { get; set; } = new();

    public void ParseLogOutput(string output)
    {
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            var parts = line.Split(' ', 2);
            if (parts.Length == 2)
            {
                Commits.Add(new GitCommitInfo
                {
                    Hash = parts[0],
                    Message = parts[1]
                });
            }
        }
    }
}

public class GitCommitInfo
{
    public string Hash { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}