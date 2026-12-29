using Microsoft.AspNetCore.Components;
using RopeParison.Logic.Services;
using RopeParison.Protocol;
using RopeParison.ReadHelpers;
using Syncfusion.Blazor.Notifications;

namespace RopeParison.Forms;

public partial class RopeOperationPage
{
    [Parameter] public RopeOperation Operation { get; set; }
    [Parameter] public int RopeId { get; set; }
    [Inject] private IRopeService RopeService { get; set; } = default!;
    [Inject] private IBrandService BrandService { get; set; } = default!;
    [Inject] private ICategoryService CategoryService { get; set; } = default!;

    private readonly CancellationTokenSource writes = new();
    private readonly LatestRead reads = new();
    private readonly string selectorId = "rope-selector-" + Guid.NewGuid().ToString("N");
    private bool disposed, isLoading = true, busy;
    private string? recordError;
    private int selectedId;
    private string password = "";
    private RopeDto rope = new(), proposal = new();
    private List<RopeOptionDto> options = new();
    private List<BrandDto> brands = new();
    private List<CategoryDto> categories = new();
    private SfToast? toast;

    protected override async Task OnParametersSetAsync()
    {
        password = "";
        selectedId = RopeId;
        ResetModels();
        await Reload(metadata: true);
    }

    // Resetting the selector after a failed read or completed write raises this event again.
    // Reloading an empty selection would erase the message explaining why it was reset.
    private Task SelectionChanged() => selectedId <= 0 && rope.RopeId <= 0 ? Task.CompletedTask : Reload(refreshOptions: false);

    private async Task Reload(bool metadata = false, bool refreshOptions = true, bool clearCompleted = false)
    {
        using var read = reads.Begin();
        isLoading = true;
        recordError = null;
        var id = selectedId;
        var operation = Operation;
        var mode = operation == RopeOperation.Moderate ? RopeLookupMode.WithSuggestions : operation == RopeOperation.Verify ? RopeLookupMode.Unverified : RopeLookupMode.All;
        try
        {
            var newBrands = metadata ? await BrandService.GetAllBrandsAsync(read.Token) : brands;
            var newOptions = refreshOptions && operation != RopeOperation.Add ? await RopeService.GetRopeOptionsAsync(mode, read.Token) : options;
            if (!read.IsCurrent) return;
            // Publish the selector and metadata first, so a failed record still leaves a usable page.
            brands = newBrands;
            if (metadata) categories = CategoryService.GetAllCategorys();
            options = newOptions;
            var selected = id > 0
                ? operation is RopeOperation.SuggestEdit or RopeOperation.Moderate
                    ? await RopeService.GetRopeById_IncEditSuggestionsAsync(id, read.Token)
                    : await RopeService.GetRopeByIdAsync(id, read.Token)
                : new RopeDto();
            if (!read.IsCurrent) return;
            rope = selected;
            proposal = operation == RopeOperation.SuggestEdit ? RopeFormDisplay.CreateProposal(selected) : new();
            if (clearCompleted && !rope.RopeEditSuggestions.Any()) { selectedId = 0; ResetModels(); }
        }
        catch (OperationCanceledException) when (read.Token.IsCancellationRequested) { }
        catch (InvalidOperationException ex)
        {
            if (!read.IsCurrent) return;
            recordError = ex.Message;
            selectedId = 0;
            ResetModels();
        }
        finally { if (read.IsCurrent) isLoading = false; }
    }

    private Task Add(RopeDto model) => RunWrite(async () =>
    {
        await RopeService.AddRopeAsync(model, writes.Token);
        ResetModels();
    }, "Rope added.");

    private Task Suggest(RopeDto model) => RunWrite(async () =>
    {
        if (!await RopeService.SubmitRopeEditSuggestionAsync(rope, model, writes.Token))
            throw new InvalidOperationException("Nothing has changed. Edit at least one value before submitting.");
        selectedId = 0;
        ResetModels();
    }, "Edit submitted.");

    private Task Verify() => RunWrite(async () =>
    {
        await RopeService.VerifyRopeAsync(rope.RopeId, rope.RowVersion, password, writes.Token);
        selectedId = 0;
        ResetModels();
        if (!disposed) await Reload();
    }, "Rope verified.");

    private Task Delete() => RunWrite(async () =>
    {
        await RopeService.RemoveRopeAsync(rope.RopeId, rope.RowVersion, password, writes.Token);
        selectedId = 0;
        ResetModels();
        if (!disposed) await Reload();
    }, "Rope deleted.");

    private Task Approve(int suggestionId) => RunWrite(async () =>
    {
        await RopeService.ApproveRopeEditSuggestionAsync(suggestionId, rope.RopeId, rope.RowVersion, password, writes.Token);
        if (!disposed) await Reload(clearCompleted: true);
    }, "Rope edit approved.");

    private Task Reject(int suggestionId) => RunWrite(async () =>
    {
        await RopeService.DeleteRopeEditSuggestionAsync(suggestionId, password, writes.Token);
        if (!disposed) await Reload(clearCompleted: true);
    }, "Rope edit suggestion deleted.");

    private async Task RunWrite(Func<Task> write, string success)
    {
        if (busy || disposed) return;
        busy = true;
        try
        {
            await write();
            await Notify("Success", success, "e-toast-success");
        }
        catch (OperationCanceledException) when (writes.IsCancellationRequested) { }
        catch (UnauthorizedAccessException) { await Notify("Password", "Password incorrect.", "e-toast-danger"); }
        catch (FluentValidation.ValidationException ex) { await Notify("Changes not saved", string.Join(" ", ex.Errors.Select(e => e.ErrorMessage)), "e-toast-warning"); }
        catch (InvalidOperationException ex) { await Notify("Changes not saved", ex.Message, "e-toast-warning"); }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Rope write failed");
            await Notify("Changes not saved", "The operation failed. Refresh the page and try again.", "e-toast-danger");
        }
        finally { busy = false; }
    }

    // Pass the complete message to the component API; no render-timing delay.
    private Task Notify(string title, string content, string css) => disposed || toast == null ? Task.CompletedTask :
        toast.ShowAsync(new ToastModel { Title = title, Content = content, CssClass = css });

    private void ResetModels() { rope = new(); proposal = new(); }
    public void Dispose() { if (disposed) return; disposed = true; writes.Cancel(); reads.Dispose(); writes.Dispose(); }
}
