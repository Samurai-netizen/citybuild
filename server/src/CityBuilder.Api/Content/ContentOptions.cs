namespace CityBuilder.Api.Content;

/// <summary>Configuration section <c>Content</c>: which content file the server loads at startup.</summary>
public sealed class ContentOptions
{
    /// <summary>The configuration section's name.</summary>
    public const string SectionName = "Content";

    /// <summary>
    /// <c>Content:FilePath</c>, required: the content file, absolute or relative to the app's base directory (where the build copies
    /// <c>server/content/*.json</c> into <c>content/</c>). The default in <c>appsettings.json</c> is <c>content/era1-content.json</c> (M1-02).
    /// </summary>
    public string FilePath { get; set; } = string.Empty;

    /// <summary><c>Content:AdditionalFilePaths</c> names other catalogs this server can settle and serve by version.</summary>
    public string[] AdditionalFilePaths { get; set; } = [];

    /// <summary>Loads the additional catalogs relative to the app directory, like the default.</summary>
    public IEnumerable<string> GetAdditionalFullFilePaths() =>
        AdditionalFilePaths.Select(path => Path.GetFullPath(path, AppContext.BaseDirectory));

    /// <summary>The full path of <see cref="FilePath"/>.</summary>
    /// <returns>The path, resolved against the app's base directory when it is relative.</returns>
    public string GetFullFilePath() => Path.GetFullPath(FilePath, AppContext.BaseDirectory);
}
