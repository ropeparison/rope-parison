using System.Text.Json;
using System.Text.Json.Serialization;

namespace RopeParison.Protocol.Http.V1;

[JsonConverter(typeof(ApiCategoryConverter))]
public enum ApiCategory { Single, Half, Twin, HalfTwin, Triple }

public sealed class ApiCategoryConverter : JsonStringEnumConverter<ApiCategory>
{
    public ApiCategoryConverter() : base(JsonNamingPolicy.CamelCase, allowIntegerValues: false) { }
}

public static class ApiJson
{
    public static T ReadRequest<T>(string json) where T : class =>
        JsonSerializer.Deserialize<T>(json, CreateRequestOptions()) ?? throw new ApiContractException("body", "Provide a JSON request object.");

    // For inbound requests; future clients must tolerate additive response fields.
    public static JsonSerializerOptions CreateRequestOptions() => new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        NumberHandling = JsonNumberHandling.Strict,
        PropertyNameCaseInsensitive = false,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };
}
