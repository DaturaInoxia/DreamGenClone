using DreamGenClone.Domain.RolePlay.Drama.State;

namespace DreamGenClone.Domain.RolePlay.Drama.Journal;

/// <summary>
/// D-565: the engine half of the camera special flow. A camera is a standing device; the footage it catches is not a
/// storylet effect and is not chosen by the manager.
/// <para>
/// At commit, after the step's own facts are present, this pass looks at every armed camera whose place is the beat's
/// recorded place and at the step's <c>intimacy-step</c>/<c>finish</c> facts. For each pair that performed one of those
/// acts in front of the camera, it writes the standing <c>recorded</c> fact once per source camera and pair. Planting a
/// camera creates no recording; no recording is created for a step that did not happen at the device's place; and no
/// cover, noise, line-of-sight or human watcher changes the camera's own capture.
/// </para>
/// <para>
/// The pass is pure and replayable: it reads facts, the beat's recorded place and the caller's id sequence, and writes
/// facts only. It never starts a scene thread, never writes a watcher response, and never decides that anybody has
/// viewed the footage — that is the separate <c>frame.camera.found*</c> beat.
/// </para>
/// </summary>
public static class CameraRecordingPass
{
    /// <summary>The step facts that prove an intimate act happened.</summary>
    private static readonly string[] CaptureFactTypes =
    [
        SceneBoundary.IntimacyStepFactType,
        SceneBoundary.FinishFactType,
    ];

    /// <summary>
    /// The footage facts produced for one committed step. Empty when no armed camera is at the beat's place or no
    /// intimate act of a distinct pair happened there.
    /// </summary>
    public static IReadOnlyList<Fact> Capture(
        IReadOnlyList<Fact> existingFacts,
        IReadOnlyList<Fact> stepFacts,
        string sceneLocationId,
        int stepIndex,
        int clockMinute,
        Func<string> nextFactId)
    {
        ArgumentNullException.ThrowIfNull(existingFacts);
        ArgumentNullException.ThrowIfNull(stepFacts);
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneLocationId);
        ArgumentNullException.ThrowIfNull(nextFactId);

        var devices = new List<Fact>();
        foreach (var fact in existingFacts.Concat(stepFacts))
        {
            if (string.Equals(fact.FactTypeId, CameraRecordingFacts.DeviceFactType, StringComparison.Ordinal))
            {
                devices.Add(fact);
            }
        }

        if (devices.Count == 0)
        {
            return [];
        }

        var capturedPairs = new List<Fact>();
        var alreadyRecorded = new HashSet<string>(StringComparer.Ordinal);
        foreach (var fact in existingFacts.Concat(stepFacts))
        {
            if (!string.Equals(fact.FactTypeId, CameraRecordingFacts.RecordingFactType, StringComparison.Ordinal)
                || !fact.Args.TryGetValue(CameraRecordingFacts.SourceArg, out var rawSource)
                || rawSource is not string source)
            {
                continue;
            }

            if (PairKey(fact) is { } key)
            {
                alreadyRecorded.Add(source + "|" + key);
            }
        }

        foreach (var device in devices)
        {
            var holder = RequireString(device, CameraRecordingFacts.HolderArg);
            var location = RequireString(device, CameraRecordingFacts.LocationArg);

            if (!string.Equals(location, sceneLocationId, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var source in stepFacts)
            {
                if (!CaptureFactTypes.Contains(source.FactTypeId, StringComparer.Ordinal))
                {
                    continue;
                }

                if (PairKey(source) is not { } pair)
                {
                    continue;
                }

                if (!alreadyRecorded.Add(device.FactId + "|" + pair))
                {
                    continue;
                }

                var first = (string)source.Args[CameraRecordingFacts.PairFirstArg];
                var second = (string)source.Args[CameraRecordingFacts.PairSecondArg];
                capturedPairs.Add(new Fact(
                    nextFactId(),
                    CameraRecordingFacts.RecordingFactType,
                    new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        [CameraRecordingFacts.PairFirstArg] = first,
                        [CameraRecordingFacts.PairSecondArg] = second,
                        [CameraRecordingFacts.HowArg] = CameraRecordingFacts.CameraHow,
                        [CameraRecordingFacts.HolderArg] = holder,
                        [CameraRecordingFacts.LocationArg] = location,
                        [CameraRecordingFacts.SourceArg] = device.FactId,
                    },
                    CameraRecordingFacts.Provenance,
                    CameraRecordingFacts.BackstoryChannel,
                    true,
                    clockMinute,
                    stepIndex,
                    false,
                    null,
                    null));
            }
        }

        return capturedPairs;
    }

    /// <summary>The unordered pair key of an intimacy/finish or a recording fact, or null when it names no pair.</summary>
    private static string? PairKey(Fact fact)
    {
        if (!fact.Args.TryGetValue(CameraRecordingFacts.PairFirstArg, out var firstValue)
            || firstValue is not string first
            || !fact.Args.TryGetValue(CameraRecordingFacts.PairSecondArg, out var secondValue)
            || secondValue is not string second)
        {
            return null;
        }

        return string.CompareOrdinal(first, second) <= 0 ? first + "|" + second : second + "|" + first;
    }

    private static string RequireString(Fact fact, string arg)
    {
        if (fact.Args.TryGetValue(arg, out var value) && value is string text && !string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        throw new DramaConfigurationException(
            "DRAMA-CFG-003",
            $"camera device fact '{fact.FactId}' has no readable '{arg}' argument (D-565 camera capture cannot be "
            + "resolved from a malformed device).");
    }
}
