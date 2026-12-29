using System.Text.Json.Nodes;

namespace CityBuilder.IntegrationTests.Content;

/// <summary>Where the tests find content files.</summary>
internal static class ContentFiles
{
    /// <summary>The frozen era1-12 map for contract scenarios that use its original coordinates.</summary>
    public static string LegacyMapContentPath { get; } = Path.Combine(AppContext.BaseDirectory, "Fixtures", "content-before-tile-discovery.json");

    /// <summary>The copy of <c>server/content/mvp-content.json</c> that the Api build puts into this test project's output too.</summary>
    public static string RealMvpContentPath { get; } = Path.Combine(AppContext.BaseDirectory, "content", "mvp-content.json");

    /// <summary>
    /// The copy of <c>server/content/era1-content.json</c> (content version <c>era1-4</c>, M1-05) in this project's output: the server's
    /// default content since M1-02.
    /// </summary>
    public static string RealEra1ContentPath { get; } = Path.Combine(AppContext.BaseDirectory, "content", "era1-content.json");

    /// <summary>The real content as a JSON tree that a test may change, for example to break one value.</summary>
    public static JsonNode ReadRealMvpContent() =>
        JsonNode.Parse(File.ReadAllText(RealMvpContentPath)) ?? throw new InvalidOperationException("The real content file holds null.");
}

/// <summary>A new temporary directory for the content files of one test; deleted with everything in it on dispose.</summary>
internal sealed class ContentFileDirectory : IDisposable
{
    /// <summary>How many files the directory has written; it numbers the next file.</summary>
    private int _fileCount;

    /// <summary>Creates a new, empty directory in the system's temporary folder.</summary>
    public ContentFileDirectory()
    {
        Directory = Path.Combine(Path.GetTempPath(), "citybuilder-content-tests", Guid.NewGuid().ToString("N"));
        System.IO.Directory.CreateDirectory(Directory);
    }

    /// <summary>The directory's full path.</summary>
    public string Directory { get; }

    /// <summary>Writes a new file with the text and returns its path.</summary>
    public string Write(string text)
    {
        _fileCount++;
        string path = Path.Combine(Directory, $"content-{_fileCount}.json");
        File.WriteAllText(path, text);
        return path;
    }

    /// <summary>Deletes the directory and every file in it.</summary>
    public void Dispose() => System.IO.Directory.Delete(Directory, recursive: true);
}
