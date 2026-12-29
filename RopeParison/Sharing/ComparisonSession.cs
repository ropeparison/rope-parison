namespace RopeParison.Sharing;
public sealed class ComparisonSession
{
    public ComparisonView View { get; set; } = new();
    public Action? Loaded { get; set; }
    public Action? Changed { get; set; }
    public Action<string>? Notice { get; set; }
    public void Publish() => Changed?.Invoke();
}
