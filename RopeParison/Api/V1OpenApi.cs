using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using RopeParison.Logic.Http.V1;
using RopeParison.Protocol;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Http;
using RopeParison.Protocol.Http.V1;

namespace RopeParison.Api;

// Generated from the metadata attached to the same handlers that serve requests.
public static class V1OpenApi
{
    public static JsonObject Create(IEnumerable<Endpoint> endpoints)
    {
        var operations = endpoints.Select(e => e.Metadata.GetMetadata<V1Operation>()).OfType<V1Operation>().OrderBy(o => o.Path).ThenBy(o => o.Method).ToArray();
        var types = typeof(ApiProblem).Assembly.GetTypes().Where(t => t.Namespace == typeof(ApiProblem).Namespace && (t.IsEnum || t.IsClass && !t.IsAbstract && !typeof(Exception).IsAssignableFrom(t) && !typeof(System.Text.Json.Serialization.JsonConverter).IsAssignableFrom(t) && t != typeof(VersionToken) && t != typeof(ApiJson) && t != typeof(V1Limits))).OrderBy(t => t.Name).ToArray();
        var schemas = new JsonObject();
        var inbound = new HashSet<Type>(operations.Select(o => o.Request).OfType<Type>()) { typeof(RopeValues), typeof(RopeSelection), typeof(RopeSortRequest), typeof(ModeratorCredentials) };
        foreach (var type in types)
        {
            var options = inbound.Contains(type) ? ApiJson.CreateRequestOptions() : new JsonSerializerOptions(JsonSerializerDefaults.Web) { RespectNullableAnnotations = true, RespectRequiredConstructorParameters = true, NumberHandling = JsonNumberHandling.Strict };
            options.TypeInfoResolver = new DefaultJsonTypeInfoResolver();
            var schema = options.GetJsonSchemaAsNode(type, new JsonSchemaExporterOptions
            {
                TreatNullObliviousAsNonNullable = true,
                TransformSchemaNode = (context, node) =>
                {
                    if (!inbound.Contains(context.TypeInfo.Type) && node is JsonObject shape && shape["properties"] is JsonObject properties)
                        shape["required"] = new JsonArray(properties.Select(p => (JsonNode?)JsonValue.Create(p.Key)).ToArray());
                    if (context.Path.Length == 0 || !types.Contains(context.TypeInfo.Type)) return node;
                    var reference = Ref(context.TypeInfo.Type);
                    var nullable = node is JsonObject obj && obj["type"] is JsonArray array && array.Any(n => n?.ToString() == "null");
                    return nullable ? new JsonObject { ["anyOf"] = new JsonArray(reference, new JsonObject { ["type"] = "null" }) } : reference;
                }
            });
            // Root-local references emitted for repeated primitive shapes must be absolute in components.
            RebaseReferences(schema, type.Name);
            if (schema is JsonObject root && root["properties"] is JsonObject fields)
            {
                if (type == typeof(RopePageRequest) || type == typeof(ModerationQueryRequest))
                {
                    fields["skip"]!["minimum"] = 0;
                    fields["take"]!["minimum"] = 1;
                    fields["take"]!["maximum"] = RopeReadLimits.MaximumPageSize;
                }
                if (type == typeof(RopeSelection))
                    foreach (var field in new[] { "ropeIds", "brandIds", "categories" }) fields[field]!["maxItems"] = field == "categories" ? 5 : V1Limits.MaximumSelectionIds;
                if (type == typeof(RopePageRequest)) fields["sorts"]!["maxItems"] = 8;
                if (type == typeof(RopeSortRequest)) fields["field"]!["enum"] = new JsonArray(V1Fields.InternalPaths.Keys.Select(k => (JsonNode?)JsonValue.Create(k)).ToArray());
                foreach (var field in new[] { "version", "expectedVersion" })
                    if (fields[field] is JsonObject version) version["pattern"] = "^[A-Za-z0-9+/]{10}[AEIMQUYcgkosw048]=$";
                if (type == typeof(RopeValues)) fields["brandId"]!["minimum"] = 1;
            }
            schemas[type.Name] = schema;
        }
        var paths = new JsonObject();
        foreach (var operation in operations)
        {
            var path = "/api/v1" + operation.Path;
            var details = new JsonObject { ["operationId"] = operation.Name };
            var parameters = new JsonArray();
            if (path.Contains("{id}")) parameters.Add(new JsonObject { ["name"] = "id", ["in"] = "path", ["required"] = true, ["schema"] = new JsonObject { ["type"] = "integer", ["minimum"] = 1 } });
            if (operation.Name is "getRope" or "getRopeOptions") parameters.Add(new JsonObject { ["name"] = "includeUnverified", ["in"] = "query", ["schema"] = new JsonObject { ["type"] = "boolean", ["default"] = false } });
            if (parameters.Count > 0) details["parameters"] = parameters;
            if (operation.Request != null) details["requestBody"] = new JsonObject { ["required"] = true, ["content"] = Content(Ref(operation.Request), "application/json") };
            var responses = new JsonObject { [operation.Status.ToString()] = new JsonObject { ["description"] = "Success" } };
            if (operation.Response != null) responses[operation.Status.ToString()]!["content"] = Content(operation.Response.IsArray ? new JsonObject { ["type"] = "array", ["items"] = Ref(operation.Response.GetElementType()!) } : Ref(operation.Response), "application/json");
            foreach (var status in new[] { 400, 403, 404, 409, 413, 415, 422, 429, 500 }) responses[status.ToString()] = new JsonObject { ["description"] = "Safe API problem", ["content"] = Content(Ref(typeof(ApiProblem)), "application/problem+json") };
            responses["429"]!["headers"] = new JsonObject { ["Retry-After"] = new JsonObject { ["description"] = "Seconds before retrying; concurrency rejections suggest one second.", ["schema"] = new JsonObject { ["type"] = "integer", ["minimum"] = 1 } } };
            details["x-rate-limit-policy"] = V1RateLimiting.Policy(operation.Name);
            details["responses"] = responses;
            if (path.Contains("/moderation/")) details["description"] = "Operation-specific moderator password in JSON body. Do not log credentials.";
            if (paths[path] == null) paths[path] = new JsonObject();
            paths[path]![operation.Method.ToLowerInvariant()] = details;
        }
        return new JsonObject
        {
            ["openapi"] = "3.1.0", ["info"] = new JsonObject { ["title"] = "RopeParison HTTP API", ["version"] = "1" },
            ["paths"] = paths, ["components"] = new JsonObject { ["schemas"] = schemas },
            ["x-maximum-request-body-bytes"] = V1Endpoints.MaximumBodyBytes
        };
    }
    private static JsonObject Ref(Type type) => new() { ["$ref"] = "#/components/schemas/" + type.Name };
    private static JsonObject Content(JsonNode schema, string mediaType) => new() { [mediaType] = new JsonObject { ["schema"] = schema } };
    private static void RebaseReferences(JsonNode? node, string name)
    {
        if (node is JsonObject obj)
        {
            if (obj["$ref"] is JsonValue value && value.TryGetValue<string>(out var reference) && !reference.StartsWith("#/components/")) obj["$ref"] = "#/components/schemas/" + name + reference[1..];
            foreach (var child in obj.ToArray()) RebaseReferences(child.Value, name);
        }
        else if (node is JsonArray array) foreach (var child in array) RebaseReferences(child, name);
    }
}
