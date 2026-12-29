using System.Text.Json;
using System.Text.Json.Nodes;
using RopeParison.Logic.Http.V1;
using RopeParison.Protocol;
using RopeParison.Protocol.Http.V1;
using Xunit;

namespace RopeParison.Tests;

public sealed class V1ContractTests
{
    private static JsonSerializerOptions Json => ApiJson.CreateRequestOptions();
    private static RopeValues Values => new() { Name = "Test rope", BrandId = 1, Category = ApiCategory.Single,
        DiameterMm = 10, MassPerMetreGrams = 60, SheathPercentage = 36, ImpactForce80kgOneStrandKn = 8,
        StaticElongation80kgOneStrandPercentage = 8, DynamicElongation80kgOneStrandPercentage = 30, DropsBeforeBreak80kgOneStrand = 6 };
    private static JsonObject CreateJson() => JsonNode.Parse(JsonSerializer.Serialize(new CreateRopeSubmissionRequest { Values = Values }, Json))!.AsObject();

    [Theory]
    [InlineData(ApiCategory.Single, "single")]
    [InlineData(ApiCategory.Half, "half")]
    [InlineData(ApiCategory.Twin, "twin")]
    [InlineData(ApiCategory.HalfTwin, "halfTwin")]
    [InlineData(ApiCategory.Triple, "triple")]
    public void Category_wire_codes_are_explicit_strings_and_map_independently_of_internal_ordinals(ApiCategory category, string code)
    {
        Assert.Equal($"\"{code}\"", JsonSerializer.Serialize(category, Json));
        Assert.Equal(category, JsonSerializer.Deserialize<ApiCategory>($"\"{code}\"", Json));
        Assert.Equal(category, V1Fields.FromInternal(V1Fields.ToInternal(category)));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ApiCategory>("0", Json));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<ApiCategory>("\"unknown\"", Json));
    }

    [Theory]
    [InlineData("ropeId")]
    [InlineData("rowVersion")]
    [InlineData("verified")]
    [InlineData("password")]
    [InlineData("ropeEditSuggestions")]
    [InlineData("calculated")]
    [InlineData("ropeCalculatedParameterSet")]
    public void Public_write_bodies_reject_server_owned_and_moderator_fields_at_both_levels(string field)
    {
        var body = CreateJson();
        body[field] = true;
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateRopeSubmissionRequest>(body.ToJsonString(), Json));
        body = CreateJson();
        body["values"]![field] = true;
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateRopeSubmissionRequest>(body.ToJsonString(), Json));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("brandId")]
    [InlineData("category")]
    [InlineData("diameterMm")]
    [InlineData("massPerMetreGrams")]
    public void Missing_required_values_are_json_contract_errors(string field)
    {
        var body = CreateJson();
        body["values"]!.AsObject().Remove(field);
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateRopeSubmissionRequest>(body.ToJsonString(), Json));
    }

    [Fact]
    public void Null_required_objects_and_quoted_numbers_are_rejected()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateRopeSubmissionRequest>("{\"values\":null}", Json));
        var body = CreateJson(); body["values"]!["diameterMm"] = "10";
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<CreateRopeSubmissionRequest>(body.ToJsonString(), Json));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-base64")]
    [InlineData("AA==")]
    [InlineData("AAAAAAAAAAA")]
    [InlineData("AAAAAAAAAAA=\n")]
    public void Expected_version_requires_the_exact_eight_byte_token(string token) =>
        Assert.Throws<ApiContractException>(() => VersionToken.Decode(token));

    [Fact]
    public void Read_json_has_a_small_public_surface_without_suggestions_or_internal_record_ids()
    {
        var rope = TestFixture.Rope();
        rope.RopeEditSuggestions.Add(new() { RopeEditSuggestionId = 9, Name = "Pending private data" });
        rope.RopeCalculatedParameterSet.RopeCalculatedParameterSetId = 17;
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(V1RopeMapper.Read(rope), Json));
        Assert.Equal(new[] { "id", "version", "brand", "verified", "values", "calculated" }, json.RootElement.EnumerateObject().Select(p => p.Name));
        Assert.Equal("single", json.RootElement.GetProperty("values").GetProperty("category").GetString());
        Assert.Equal(10, json.RootElement.GetProperty("values").GetProperty("diameterMm").GetDouble());
        Assert.DoesNotContain("Pending private data", json.RootElement.GetRawText());
        Assert.DoesNotContain("ropeCalculatedParameterSetId", json.RootElement.GetRawText());
        Assert.Equal(rope.RowVersion, VersionToken.Decode(json.RootElement.GetProperty("version").GetString()!));
    }

    [Fact]
    public async Task Create_maps_only_editable_inputs_and_leaves_derived_values_for_backend_calculation()
    {
        var data = new RecordingRopeDataService();
        var input = V1RopeMapper.Create(new() { Values = Values }, Assert.IsType<BrandDto>(TestFixture.Rope().Brand));
        Assert.Equal(0, input.RopeId);
        Assert.False(input.Verified);
        Assert.Empty(input.RowVersion);
        Assert.Empty(input.RopeEditSuggestions);
        Assert.Null(input.RopeCalculatedParameterSet.Area);
        await TestFixture.Service(data).AddRopeAsync(input);
        Assert.Equal(25 * Math.PI, data.Added!.RopeCalculatedParameterSet.Area!.Value, 10);
        Assert.Equal(1, data.Added.RopeCalculatedParameterSet.SheathThickness!.Value, 10);
    }

    [Fact]
    public void Proposal_preserves_expected_version_without_mutating_current_or_resolved_brand()
    {
        var current = TestFixture.Rope();
        var original = JsonSerializer.Serialize(current);
        Assert.NotNull(current.Brand);
        var proposal = V1RopeMapper.Proposal(new() { ExpectedVersion = VersionToken.Encode(current.RowVersion), Values = Values with { DiameterMm = 12 } }, current, current.Brand);
        Assert.Equal(current.RopeId, proposal.RopeId);
        Assert.Equal(current.RowVersion, proposal.RowVersion);
        Assert.Equal(12, proposal.Diameter);
        Assert.NotNull(proposal.Brand);
        proposal.Brand.Name = "Changed locally";
        proposal.RowVersion[0] = 2;
        Assert.Equal(original, JsonSerializer.Serialize(current));
    }

    [Fact]
    public void Stale_expected_version_fails_even_for_an_unchanged_proposal()
    {
        var current = TestFixture.Rope();
        var stale = new byte[8]; stale[0] = 1;
        Assert.NotNull(current.Brand);
        Assert.Throws<RopeConflictException>(() => V1RopeMapper.Proposal(new() { ExpectedVersion = VersionToken.Encode(stale), Values = Values }, current, current.Brand));
    }

    [Fact]
    public void Brand_resolution_must_match_the_requested_identifier() =>
        Assert.Throws<ApiContractException>(() => V1RopeMapper.Create(new() { Values = Values }, new() { BrandId = 2, Name = "Other" }));

    [Fact]
    public async Task Complete_values_let_omitted_optional_measurements_clear_and_still_use_backend_validation()
    {
        var body = CreateJson(); body["values"]!.AsObject().Remove("sheathPercentage");
        var request = JsonSerializer.Deserialize<CreateRopeSubmissionRequest>(body.ToJsonString(), Json)!;
        Assert.Null(V1RopeMapper.Create(request, Assert.IsType<BrandDto>(TestFixture.Rope().Brand)).SheathPercentage);
        var bad = V1RopeMapper.Create(new() { Values = Values with { DiameterMm = -1 } }, Assert.IsType<BrandDto>(TestFixture.Rope().Brand));
        var data = new RecordingRopeDataService();
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(() => TestFixture.Service(data).AddRopeAsync(bad));
        Assert.Null(data.Added);
    }

    [Fact]
    public void Moderation_groups_changes_and_keeps_legacy_rows_separate_with_typed_values()
    {
        var rope = TestFixture.Rope(); var group = Guid.NewGuid();
        rope.RopeEditSuggestions.AddRange(new[]
        {
            new RopeEditSuggestionDto { RopeEditSuggestionId = 8, SubmissionId = group, RopeProperty = RopeProperty.SheathPercentage, SheathPercentage = null },
            new RopeEditSuggestionDto { RopeEditSuggestionId = 5, SubmissionId = group, RopeProperty = RopeProperty.Category, Category = Category.Twin.ToDto() },
            new RopeEditSuggestionDto { RopeEditSuggestionId = 2, RopeProperty = RopeProperty.Brand, BrandId = 9 }
        });
        var response = V1RopeMapper.Moderate(rope);
        Assert.Equal(new[] { 2, 5 }, response.Submissions.Select(s => s.Id));
        Assert.Null(response.Submissions[0].GroupId);
        Assert.Equal(group, response.Submissions[1].GroupId);
        Assert.Equal(9, response.Submissions[0].Changes.Single().Proposed.GetInt32());
        Assert.Equal("twin", response.Submissions[1].Changes.Single(c => c.Field == "category").Proposed.GetString());
        Assert.Equal(JsonValueKind.Null, response.Submissions[1].Changes.Single(c => c.Field == "sheathPercentage").Proposed.ValueKind);
        Assert.Equal(2, response.Submissions[1].Changes.Count);
    }

    [Fact]
    public void Query_defaults_preserve_publication_and_null_empty_selection_semantics()
    {
        var query = JsonSerializer.Deserialize<RopePageRequest>("{}", Json)!;
        var filter = V1ReadMapper.Selection(query.Selection);
        Assert.False(filter.IncludeUnverified);
        Assert.Null(filter.RopeIds); Assert.Null(filter.Categorys);
        Assert.Empty(filter.BrandIds);
        Assert.Equal(50, V1ReadMapper.Page(query).Take);
        var empty = V1ReadMapper.Selection(new() { RopeIds = Array.Empty<int>(), Categories = Array.Empty<ApiCategory>() });
        Assert.Empty(empty.RopeIds!); Assert.Empty(empty.Categorys!);
        Assert.Equal("Category.DisplayName", V1ReadMapper.Page(new() { Sorts = new[] { new RopeSortRequest { Field = "category" } } }).Sorts.Single().Field);
    }

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(0, 0)]
    [InlineData(0, 201)]
    [InlineData(0, int.MaxValue)]
    public void Invalid_page_bounds_fail_before_persistence(int skip, int take) =>
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Page(new() { Skip = skip, Take = take }));

    [Fact]
    public void Unsupported_sort_paths_complexity_invalid_ids_and_nonfinite_or_inverted_ranges_are_rejected()
    {
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Page(new() { Sorts = new[] { new RopeSortRequest { Field = "RopeEditSuggestions.Password" } } }));
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Page(new() { Sorts = Enumerable.Repeat(new RopeSortRequest { Field = "name" }, 9).ToArray() }));
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Selection(new() { RopeIds = new[] { -1 } }));
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Selection(new() { BrandIds = Enumerable.Range(1, 501).ToArray() }));
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Selection(new() { DiameterMinMm = double.NaN }));
        Assert.Throws<ApiContractException>(() => V1ReadMapper.Selection(new() { DiameterMinMm = 10, DiameterMaxMm = 8 }));
    }

    [Fact]
    public void Metadata_exposes_units_category_requirements_and_limits_without_display_state()
    {
        var metadata = V1Metadata.Create();
        Assert.Equal(200, metadata.MaximumPageSize); Assert.Equal(5000, metadata.MaximumSeriesRows);
        Assert.Equal(24, metadata.Fields.Count);
        Assert.Equal(11, metadata.Categories.Single(c => c.Code == ApiCategory.Triple).ApplicableFields.Count);
        Assert.Equal(new[] { ApiCategory.Single, ApiCategory.Half, ApiCategory.HalfTwin, ApiCategory.Triple }, metadata.Fields.Single(f => f.Field == "staticElongation80kgOneStrandPercentage").RequiredFor);
        Assert.True(metadata.Fields.Single(f => f.Field == "diameterMm").Required);
        Assert.Equal("mm", metadata.Fields.Single(f => f.Field == "diameterMm").Unit);
        Assert.True(metadata.Fields.Single(f => f.Field == "areaMm2").ReadOnly);
        Assert.Null(metadata.Fields.Single(f => f.Field == "sheathSlippage").Unit);
        Assert.Null(metadata.Fields.Single(f => f.Field == "dropsBeforeBreak80kgTwoStrand").Unit);
        Assert.DoesNotContain("visible", JsonSerializer.Serialize(metadata, Json));
    }

    [Fact]
    public void Problem_mapping_preserves_conflicts_and_redacts_unexpected_details()
    {
        Assert.Equal(409, V1ErrorMapper.Map(new RopeConflictException(), "trace").Status);
        Assert.Equal("pending_edit_limit", V1ErrorMapper.Map(new PendingEditLimitException(), "trace").Code);
        Assert.Equal("duplicate_name", V1ErrorMapper.Map(new DuplicateRopeNameException(), "trace").Code);
        Assert.Equal(404, V1ErrorMapper.Map(new RopeNotFoundException(9), "trace").Status);
        Assert.Equal(422, V1ErrorMapper.Map(new RopeReadLimitException(), "trace").Status);
        var denied = V1ErrorMapper.Map(new UnauthorizedAccessException("SecretCredential"), "trace");
        Assert.Equal(403, denied.Status); Assert.DoesNotContain("SecretCredential", denied.Detail);
        var error = V1ErrorMapper.Map(new InvalidOperationException("SQL credentials and stack"), "trace");
        Assert.Equal(500, error.Status); Assert.DoesNotContain("SQL", error.Detail);
        Assert.Equal("trace", error.TraceId);
    }

    [Fact]
    public void Field_errors_use_wire_names_and_moderator_log_strings_redact_passwords()
    {
        var error = V1ErrorMapper.Map(new FluentValidation.ValidationException(new[] { new FluentValidation.Results.ValidationFailure("MassPerUnitLength", "Must be positive.") }), "trace");
        Assert.Contains("values.massPerMetreGrams", error.Errors!.Keys);
        var request = new ApproveSubmissionRequest { ExpectedVersion = VersionToken.Encode(new byte[8]), Credentials = new() { Password = "SecretCredential" } };
        Assert.DoesNotContain("SecretCredential", request.ToString());
        Assert.DoesNotContain("SecretCredential", request.Credentials.ToString());
    }
    [Fact]
    public void Moderation_payload_budget_rejects_oversized_results_without_partial_changes()
    {
        var rope = TestFixture.Rope();
        rope.RopeEditSuggestions = Enumerable.Range(1, V1Limits.MaximumSubmissionChanges + 1)
            .Select(i => new RopeEditSuggestionDto { RopeEditSuggestionId = i, RopeProperty = RopeProperty.Name, Name = "Proposal" }).ToList();
        Assert.Throws<RopeReadLimitException>(() => V1RopeMapper.Moderate(rope));
        var other = TestFixture.Rope();
        other.RopeEditSuggestions = rope.RopeEditSuggestions.Take(3000).ToList();
        rope.RopeEditSuggestions = rope.RopeEditSuggestions.Take(3000).ToList();
        Assert.Throws<RopeReadLimitException>(() => V1RopeMapper.ModerationPage(new(new() { rope, other }, 2), 0, 50));
        Assert.Equal(3000, rope.RopeEditSuggestions.Count);
    }

    [Fact]
    public void Root_null_and_malformed_bodies_have_safe_client_errors()
    {
        Assert.Throws<ApiContractException>(() => ApiJson.ReadRequest<CreateRopeSubmissionRequest>("null"));
        var malformed = Assert.Throws<JsonException>(() => ApiJson.ReadRequest<CreateRopeSubmissionRequest>("{\"password\":\"SecretCredential\""));
        var problem = V1ErrorMapper.Map(malformed, "trace");
        Assert.Equal(400, problem.Status);
        Assert.DoesNotContain("SecretCredential", problem.Detail);
    }

}
