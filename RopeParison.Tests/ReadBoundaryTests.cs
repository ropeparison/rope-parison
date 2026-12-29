using Microsoft.EntityFrameworkCore;
using RopeParison.Data;
using RopeParison.Data.Services;
using RopeParison.Protocol;
using RopeParison.ReadHelpers;
using Xunit;

namespace RopeParison.Tests;

public sealed class ReadBoundaryTests
{
    [Fact]
    public void Grid_choices_preserve_nested_brand_and_category_paths()
    {
        Assert.Equal("Test brand", GridChoiceRows.Create("Brand.Name", "Test brand").Brand?.Name);
        Assert.Equal("Half and Twin", GridChoiceRows.Create("Category.DisplayName", "Half and Twin").Category?.DisplayName);
    }

    [Fact]
    public void Grid_choices_preserve_numeric_values_and_missing_calculations()
    {
        Assert.Equal(9.5, GridChoiceRows.Create("Diameter", 9.5).Diameter);
        Assert.Equal(4, GridChoiceRows.Create("DropsBeforeBreak80kgOneStrand", 4).DropsBeforeBreak80kgOneStrand);
        Assert.Null(GridChoiceRows.Create("RopeCalculatedParameterSet.SheathThickness", null).RopeCalculatedParameterSet.SheathThickness);
        Assert.Equal(0.75, GridChoiceRows.Create("RopeCalculatedParameterSet.SheathThickness", 0.75).RopeCalculatedParameterSet.SheathThickness);
    }

    [Fact]
    public void Grid_choices_reject_unknown_property_paths()
    {
        Assert.Throws<ArgumentException>(() => GridChoiceRows.Create("Brand.Unknown", "value"));
    }

    [Theory]
    [InlineData(-1, 50)]
    [InlineData(0, 0)]
    [InlineData(0, 201)]
    [InlineData(0, int.MaxValue)]
    public async Task Invalid_paging_is_rejected_before_opening_a_database(int skip, int take)
    {
        var factory = new ForbiddenFactory();
        var data = new RopeDataService(factory, null!);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => data.GetRopesPageAsync(new RopeFilterADto(), new() { Skip = skip, Take = take }));
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public async Task A_new_read_cancels_the_old_token_and_prevents_a_late_result_from_winning()
    {
        using var reads = new LatestRead();
        using var first = reads.Begin();
        var lateResult = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var second = reads.Begin();
        var currentValue = 2;
        lateResult.SetResult(1); // Simulate a provider that finished despite cancellation.
        var oldValue = await lateResult.Task;
        if (first.IsCurrent) currentValue = oldValue;
        Assert.True(first.Token.IsCancellationRequested);
        Assert.True(second.IsCurrent);
        Assert.Equal(2, currentValue);
    }

    [Fact]
    public void Finishing_an_old_read_does_not_clear_the_new_read_or_dispose_its_token()
    {
        using var reads = new LatestRead();
        var first = reads.Begin();
        using var second = reads.Begin();
        first.Dispose();
        Assert.True(second.IsCurrent);
        using var registration = second.Token.Register(() => { });
        Assert.False(second.Token.IsCancellationRequested);
    }

    [Fact]
    public void Navigation_disposal_cancels_the_active_read_and_blocks_new_reads()
    {
        var reads = new LatestRead();
        using var current = reads.Begin();
        reads.Dispose();
        Assert.True(current.Token.IsCancellationRequested);
        Assert.False(current.IsCurrent);
        Assert.Throws<ObjectDisposedException>(() => reads.Begin());
    }

    private sealed class ForbiddenFactory : IDbContextFactory<DataContext>
    {
        public int Calls { get; private set; }
        public DataContext CreateDbContext() { Calls++; throw new InvalidOperationException("Database access was not expected."); }
    }
}
