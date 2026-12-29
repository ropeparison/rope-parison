using FluentValidation;
using Microsoft.AspNetCore.Components.Forms;
using RopeParison.Forms;
using RopeParison.Logic.Protocol.Validators;
using RopeParison.Protocol;
using Xunit;

namespace RopeParison.Tests;

public class RopeFormValidationTests
{
    [Fact]
    public async Task Duplicate_name_is_reported_on_change_and_blocks_submit_until_corrected()
    {
        var data = new RecordingRopeDataService { NameIsUnique = false };
        var rope = TestFixture.Rope();
        using var form = new RopeFormValidation(rope, new RopeDtoValidator(TestFixture.Service(data), true), error => Assert.Fail(error.Message));
        var name = form.Context.Field(nameof(rope.Name));
        form.Context.NotifyFieldChanged(name);
        Assert.Equal("Name must be unique.", Assert.Single(form.Context.GetValidationMessages(name)));
        Assert.False(await form.ValidateAsync());
        data.NameIsUnique = true;
        form.Context.NotifyFieldChanged(name);
        Assert.Empty(form.Context.GetValidationMessages());
        Assert.True(await form.ValidateAsync());
    }

    [Fact]
    public async Task Category_change_replaces_inapplicable_errors_and_preserves_other_message_stores()
    {
        var rope = TestFixture.Rope();
        rope.ImpactForce80kgOneStrand = null;
        using var form = new RopeFormValidation(rope, new RopeDtoValidator(TestFixture.Service(new()), true), error => Assert.Fail(error.Message));
        var other = new ValidationMessageStore(form.Context);
        other.Add(form.Context.Field(nameof(rope.Diameter)), "Parsing error");
        Assert.False(await form.ValidateAsync());
        Assert.NotEmpty(form.Context.GetValidationMessages(form.Context.Field(nameof(rope.ImpactForce80kgOneStrand))));
        rope.Category = Category.Twin.ToDto();
        form.Context.NotifyFieldChanged(form.Context.Field(nameof(rope.Category)));
        Assert.Empty(form.Context.GetValidationMessages(form.Context.Field(nameof(rope.ImpactForce80kgOneStrand))));
        Assert.NotEmpty(form.Context.GetValidationMessages(form.Context.Field(nameof(rope.ImpactForce80kgTwoStrand))));
        Assert.Contains("Parsing error", form.Context.GetValidationMessages());
    }

    [Fact]
    public async Task Superseded_or_disposed_checks_cannot_submit_or_overwrite_current_feedback()
    {
        var pending = new TaskCompletionSource<bool>();
        var validator = new InlineValidator<RopeDto>();
        validator.RuleFor(r => r.Name).MustAsync((name, _) => name == "new" ? Task.FromResult(true) : pending.Task);
        var rope = TestFixture.Rope();
        using var form = new RopeFormValidation(rope, validator, error => Assert.Fail(error.Message));
        var old = form.ValidateAsync();
        rope.Name = "new";
        Assert.True(await form.ValidateAsync());
        pending.SetResult(false);
        Assert.False(await old);
        Assert.Empty(form.Context.GetValidationMessages());

        pending = new();
        rope.Name = "other";
        var disposed = form.ValidateAsync();
        form.Dispose();
        pending.SetResult(true);
        Assert.False(await disposed);
    }

    [Fact]
    public async Task Failed_lookup_blocks_submit_and_does_not_expose_exception_details()
    {
        var validator = new InlineValidator<RopeDto>();
        validator.RuleFor(r => r.Name).MustAsync((_, _) => Task.FromException<bool>(new InvalidOperationException("private")));
        Exception? failure = null;
        using var form = new RopeFormValidation(TestFixture.Rope(), validator, error => failure = error);
        Assert.False(await form.ValidateAsync());
        Assert.IsType<InvalidOperationException>(failure);
        Assert.DoesNotContain("private", Assert.Single(form.Context.GetValidationMessages()));
    }
}
