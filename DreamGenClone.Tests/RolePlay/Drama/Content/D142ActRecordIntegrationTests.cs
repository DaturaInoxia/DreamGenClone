using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Seeding;
using DreamGenClone.Tests.Architecture;
using DreamGenClone.Tests.RolePlay.Drama.FirstRun;
using DreamGenClone.Tests.RolePlay.Drama.Persistence;
using DreamGenClone.Web.Application.RolePlay.Drama;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.Scenarios;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.Content;

/// <summary>
/// D-142 (spec v2 §9/§10): THE ACT RECORD, END TO END, ON THE REAL PACK. The unit tests pin the reader and the clauses;
/// this one proves the ENGINE writes the record when an act actually lands, that the boundary stamps it with the scene, that
/// the next act's beat closes it as <c>escalated</c> and opens its own, and that the second beat's contract carries the
/// continuity clause instead of the one-act rule. That is the whole change as a writer would meet it.
/// </summary>
public sealed class D142ActRecordIntegrationTests
{
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";

    private static DramaStepRequest Pinned(string sessionId, string storyletId)
        => new(sessionId, new SortedDictionary<string, string>(StringComparer.Ordinal), storyletId);

    private static async Task<OpenAct> OpenActOfAsync(FirstRunHarness harness, string sessionId)
    {
        var head = await HeadAsync(harness, sessionId);
        var open = ActContinuity.Open(head.Facts, BeckyAgent, DeanAgent);
        Assert.NotNull(open);
        return open!;
    }

    private static async Task<DramaState> HeadAsync(FirstRunHarness harness, string sessionId)
    {
        var record = await harness.Db.Sessions.GetSessionAsync(sessionId);
        Assert.NotNull(record);
        var head = await harness.Replayer.ReplayToAsync(sessionId, record!.HeadStepIndex);
        return head.State;
    }
}

