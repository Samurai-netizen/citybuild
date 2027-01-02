using System.Globalization;
using CityBuilder.Application.Content;
using CityBuilder.Simulation.Content;

namespace CityBuilder.Infrastructure.Content;

/// <summary>Serves the immutable catalog set loaded at startup, indexed by saved version.</summary>
public sealed class ContentProvider : IContentProvider
{
    /// <summary>The catalogs indexed by their exact version.</summary>
    private readonly Dictionary<string, GameContent> _byVersion;

    /// <summary>Registers the creation default and any additional versions the server can settle.</summary>
    /// <param name="content">The creation default.</param>
    /// <param name="additional">Other validated catalogs, each with a distinct version.</param>
    public ContentProvider(GameContent content, IEnumerable<GameContent>? additional = null)
    {
        Content = content ?? throw new ArgumentNullException(nameof(content));
        GameContent[] catalogs = [content, .. additional ?? []];
        _byVersion = catalogs.ToDictionary(catalog => catalog.ContentVersion, StringComparer.Ordinal);
        Catalogs = Array.AsReadOnly(catalogs);
    }

    /// <inheritdoc />
    public GameContent Content { get; }

    /// <inheritdoc />
    public IReadOnlyList<GameContent> Catalogs { get; }

    /// <inheritdoc />
    public GameContent ForCity(string version)
    {
        if (_byVersion.TryGetValue(version, out GameContent? catalog))
        {
            return catalog;
        }

        // A traditional single-catalog deployment already rolls forward older numeric revisions of that legacy catalog.
        if (Catalogs.Count == 1 && Content.Founding is null && IsEarlierRevision(version, Content.ContentVersion))
        {
            return Content;
        }

        throw new InvalidOperationException($"The city content version '{version}' is not configured on this server.");
    }

    /// <summary>Checks an older numeric suffix in the same catalog family, such as era1-14 before era1-15.</summary>
    private static bool IsEarlierRevision(string stored, string current)
    {
        int suffix = current.LastIndexOf('-') + 1;
        return suffix > 0 && stored.AsSpan().StartsWith(current.AsSpan(0, suffix), StringComparison.Ordinal)
            && int.TryParse(stored.AsSpan(suffix), NumberStyles.None, CultureInfo.InvariantCulture, out int storedRevision)
            && int.TryParse(current.AsSpan(suffix), NumberStyles.None, CultureInfo.InvariantCulture, out int currentRevision)
            && storedRevision < currentRevision;
    }
}
