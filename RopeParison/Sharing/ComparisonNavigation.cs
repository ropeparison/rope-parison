namespace RopeParison.Sharing;

// One instance per comparison shell. A fresh page always starts from the URL.
public sealed class ComparisonNavigation
{
    private readonly Dictionary<string, ComparisonView> saved = new();
    public static string Path(string uri) => new Uri(uri).AbsolutePath.TrimEnd('/').ToLowerInvariant() switch
    {
        "" => "/ropes",
        var path => path
    };

    public void Reset() => saved.Clear();

    public void Remember(string uri, ComparisonView current) => saved[Path(uri)] = current;

    public string Link(string uri, ComparisonView current, string target)
    {
        var destination = saved.GetValueOrDefault(target)?.WithSelection(current.Filter)
            ?? new ComparisonView { Filter = current.Filter };
        return ComparisonUrl.Write(new Uri(new Uri(uri), target).AbsoluteUri, destination);
    }
}
