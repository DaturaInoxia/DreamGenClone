using DreamGenClone.Tests.Architecture;

namespace DreamGenClone.Tests.RolePlay;

/// <summary>
/// The sessions list's batch delete (operator request 2026-12-19). There is no bUnit harness for the page, so the
/// wiring is pinned in source like the other page contract tests: every row is selectable, a select-all checkbox and
/// a batch bar appear over the list, the confirm runs the SAME per-session delete path the single-row delete uses
/// (once per selected session, never a second decision path), and the selection is cleared when the batch completes.
/// </summary>
public sealed class RolePlaySessionsListBatchDeleteTests
{
    private static string PageSource()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Pages", "RolePlaySessionsList.razor");
        return File.ReadAllText(path);
    }

    private static string RowSource()
    {
        var path = Path.Combine(
            TestRepositoryRoot.Find(), "DreamGenClone.Web", "Components", "Shared", "RolePlaySessionRow.razor");
        return File.ReadAllText(path);
    }

    [Fact]
    public void Row_IsSelectableThroughTheSharedCheckboxParameters()
    {
        var source = RowSource();

        Assert.Contains("public bool Selectable { get; set; }", source, StringComparison.Ordinal);
        Assert.Contains("public bool IsSelected { get; set; }", source, StringComparison.Ordinal);
        Assert.Contains("public EventCallback<bool> OnSelectedChanged { get; set; }", source, StringComparison.Ordinal);
        // The checkbox is opt-in: a caller without the selection model keeps the plain row.
        Assert.Contains("@if (Selectable)", source, StringComparison.Ordinal);
        Assert.Contains("type=\"checkbox\"", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Page_EveryRowCarriesTheSelectionAndTheToolbarOwnsTheSelectAll()
    {
        var source = PageSource();

        Assert.Contains("Selectable=\"true\"", source, StringComparison.Ordinal);
        Assert.Contains("IsSelected=\"@_selectedIds.Contains(session.Id)\"", source, StringComparison.Ordinal);
        Assert.Contains("OnSelectedChanged=\"@(_ => ToggleSelection(session))\"", source, StringComparison.Ordinal);
        Assert.Contains("id=\"sessions-select-all\"", source, StringComparison.Ordinal);
        Assert.Contains("@onchange=\"@(() => ToggleSelectAll(!AllSelected))\"", source, StringComparison.Ordinal);
        Assert.Contains("private bool AllSelected =>", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Page_TheBatchDeleteAsksOnceAndRunsTheSingleDeletePathPerSession()
    {
        var source = PageSource();

        // The confirm step, and the one decision path: RolePlayEngine.DeleteSessionAsync per selected session.
        Assert.Contains("private bool _pendingBatchDelete;", source, StringComparison.Ordinal);
        Assert.Contains("private void AskBatchDelete()", source, StringComparison.Ordinal);
        Assert.Contains("ConfirmBatchDeleteAsync", source, StringComparison.Ordinal);
        Assert.Contains("foreach (var sessionId in _selectedIds.OrderBy(id => id, StringComparer.Ordinal).ToList())",
            source, StringComparison.Ordinal);
        Assert.Contains("await RolePlayEngine.DeleteSessionAsync(sessionId);", source, StringComparison.Ordinal);
        // No second delete API and no raw store access on the page.
        Assert.DoesNotContain("ISessionService.Delete", source, StringComparison.Ordinal);
    }

    [Fact]
    public void Page_TheSelectionIsClearedWhenTheBatchCompletesAndIsBlockedWhileBusy()
    {
        var source = PageSource();

        Assert.Contains("_selectedIds.Clear();", source, StringComparison.Ordinal);
        // The batch delete cannot run twice at once, and the single-row actions are blocked while it runs.
        Assert.Contains("if (_batchBusy || _busySessionId is not null || !_pendingBatchDelete", source, StringComparison.Ordinal);
        Assert.Contains("IsBusy=\"@(_busySessionId == session.Id || _batchBusy)\"", source, StringComparison.Ordinal);
    }
}
