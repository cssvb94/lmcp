namespace LMCP.Server.Configuration;

/// <summary>
///     Settings for search behavior
/// </summary>
public class SearchSettings
{
    /// <summary>
    ///     Default number of results to return
    /// </summary>
    public int DefaultLimit { get; set; } = 10;

    /// <summary>
    ///     Default similarity threshold for semantic search
    /// </summary>
    public double SimilarityThreshold { get; set; } = 0.7;

    /// <summary>
    ///     Maximum number of results allowed
    /// </summary>
    public int MaxResults { get; set; } = 100;
}