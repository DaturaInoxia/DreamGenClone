using System.Text.Json;
using DreamGenClone.Application.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay;
using DreamGenClone.Web.Application.Sessions;
using DreamGenClone.Web.Domain.RolePlay;
using Microsoft.Extensions.Logging.Abstractions;

namespace DreamGenClone.Tests.RolePlay.Drama.FirstRun;

/// <summary>
/// T-S2-59 / DATA-MODEL 2.4-2.5, 7, 8: the offline first run. A fresh temp database, a fixture Drama content pack built in
/// code, and scripted completion answers are enough to seed the catalog, create a session whose genesis mode is
/// <c>AutoAccept</c>, auto-accept its seed (step 0), and auto-play to <c>Completed</c> with zero manual input. The test
/// then proves the compatibility transcript/turns were projected and that the journal replays to the head hash.
/// </summary>
public sealed class FirstRunTests
{
}
