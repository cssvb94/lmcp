namespace LMCP.Core.Models.Memory;

/// <summary>
///     Configuration for tag hierarchy operations
/// </summary>
public class TagHierarchy
{
    public string FullPath { get; set; } = string.Empty;

    public List<string> Parts { get; set; } = new();

    public string Level { get; set; } = string.Empty;

    public string Parent { get; set; } = string.Empty;

    public List<string> Children { get; set; } = new();

    public int Depth => Parts.Count;

    /// <summary>
    ///     Parses a hierarchical tag string like "work.project.bugs"
    /// </summary>
    public static TagHierarchy Parse(string tagPath)
    {
        var parts = tagPath.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return new TagHierarchy
        {
            FullPath = tagPath,
            Parts = parts.ToList(),
            Level = parts.LastOrDefault() ?? string.Empty,
            Parent = parts.Length > 1 ? string.Join(".", parts[..^1]) : string.Empty,
            Children = new List<string>()
        };
    }

    /// <summary>
    ///     Checks if this tag matches another tag considering hierarchy
    /// </summary>
    public bool Matches(string otherTag, bool exactMatch = false)
    {
        if (exactMatch)
            return FullPath.Equals(otherTag, StringComparison.OrdinalIgnoreCase);

        // Hierarchical match - "work" matches "work.project.bugs"
        return otherTag.StartsWith(FullPath + ".", StringComparison.OrdinalIgnoreCase) ||
               FullPath.StartsWith(otherTag + ".", StringComparison.OrdinalIgnoreCase) ||
               FullPath.Equals(otherTag, StringComparison.OrdinalIgnoreCase);
    }
}