using FluentValidation;
using Microsoft.AspNetCore.Components.Forms;
using RopeParison.Protocol;
using RopeParison.ReadHelpers;

namespace RopeParison.Forms;

internal sealed class RopeFormValidation : IDisposable
{
    private readonly IValidator<RopeDto> validator;
    private readonly ValidationMessageStore messages;
    private readonly LatestRead nameChecks = new();
    private readonly LatestRead submissions = new();
    private readonly Action<Exception> report;
    private readonly RopeDto rope;
    private bool submitted;

    public EditContext Context { get; }

    public RopeFormValidation(RopeDto rope, IValidator<RopeDto> validator, Action<Exception> report)
    {
        this.rope = rope;
        this.validator = validator;
        this.report = report;
        Context = new EditContext(rope);
        messages = new ValidationMessageStore(Context);
        Context.OnFieldChanged += FieldChanged;
    }

    private void FieldChanged(object? sender, FieldChangedEventArgs args)
    {
        var field = args.FieldIdentifier;
        if (!ReferenceEquals(field.Model, rope)) return;
        // Only the name rule uses I/O. Other edits must not cancel its pending feedback.
        if (submitted)
        {
            _ = ValidateAsync();
            return;
        }
        if (field.FieldName == nameof(RopeDto.Category))
        {
            foreach (var property in CategoryRules.GetApplicableMeasurements(Category.Triple))
                messages.Clear(Context.Field(property.ToString()));
        }
        _ = CheckAsync(field);
    }

    public Task<bool> ValidateAsync()
    {
        submitted = true;
        nameChecks.Dispose();
        return CheckAsync(null);
    }

    private async Task<bool> CheckAsync(FieldIdentifier? field)
    {
        using var check = (field?.FieldName == nameof(RopeDto.Name) ? nameChecks : submissions).Begin();
        try
        {
            var result = field is { } changed
                ? await validator.ValidateAsync(rope, options => options.IncludeProperties(changed.FieldName), check.Token)
                : await validator.ValidateAsync(rope, check.Token);
            if (!check.IsCurrent) return false;

            if (field.HasValue) messages.Clear(field.Value);
            else messages.Clear();
            foreach (var error in result.Errors)
                messages.Add(Context.Field(error.PropertyName), error.ErrorMessage);
        }
        catch (OperationCanceledException) when (!check.IsCurrent) { return false; }
        catch (Exception error)
        {
            if (!check.IsCurrent) return false;
            report(error);
            var target = field ?? Context.Field(string.Empty);
            messages.Clear(target);
            messages.Add(target, "Could not validate the rope. Please try again.");
        }
        Context.NotifyValidationStateChanged();
        return !Context.GetValidationMessages().Any();
    }

    public void Dispose()
    {
        Context.OnFieldChanged -= FieldChanged;
        nameChecks.Dispose();
        submissions.Dispose();
    }
}
