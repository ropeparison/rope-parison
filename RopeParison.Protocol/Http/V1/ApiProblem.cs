namespace RopeParison.Protocol.Http.V1;

// RFC 9457-compatible problem body with stable application code and field errors.
public sealed record ApiProblem(string Type, string Title, int Status, string Code,
    string Detail, string TraceId, IReadOnlyDictionary<string, string[]>? Errors = null);

public sealed class ApiContractException : ArgumentException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }
    public ApiContractException(string field, string message) : base("Invalid API request.") =>
        Errors = new Dictionary<string, string[]> { [field] = new[] { message } };
}

public static class VersionToken
{
    public static string Encode(byte[] version)
    {
        if (version == null || version.Length != 8) throw new ArgumentException("A SQL rowversion must contain eight bytes.");
        return Convert.ToBase64String(version);
    }

    public static byte[] Decode(string token)
    {
        byte[] bytes;
        try { bytes = Convert.FromBase64String(token); }
        catch (Exception ex) when (ex is FormatException or ArgumentNullException)
        { throw new ApiContractException("expectedVersion", "Use the version returned with the rope."); }
        if (bytes.Length != 8 || Convert.ToBase64String(bytes) != token)
            throw new ApiContractException("expectedVersion", "Use the version returned with the rope.");
        return bytes;
    }
}
