using System.Text.Json;
using System.Text.Json.Serialization;

namespace DreamGenClone.Domain.RolePlay.Drama.Director;

/// <summary>The durable key for one committed encounter opening.</summary>
[JsonConverter(typeof(EncounterIdJsonConverter))]
public sealed record EncounterId
{
    private EncounterId(string value) => Value = value;

    public string Value { get; }

    /// <summary>The committed step index at which this encounter opened (from canonical <c>enc:&lt;openedAtStep&gt;:&lt;sceneNumber&gt;</c>).</summary>
    public int OpenedAtStep => int.Parse(Value.Split(':')[1], System.Globalization.CultureInfo.InvariantCulture);

    public bool IsOpenedAtStep(int stepIndex)
        => Value.StartsWith(
            $"enc:{stepIndex.ToString(System.Globalization.CultureInfo.InvariantCulture)}:",
            StringComparison.Ordinal);

    public static EncounterId ForOpening(int openedAtStep, int sceneNumber)
    {
        if (openedAtStep < 0)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter opening step '{openedAtStep}' must be non-negative.");
        }

        if (sceneNumber < 1)
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter scene number '{sceneNumber}' must be positive.");
        }

        return new EncounterId(
            $"enc:{openedAtStep.ToString(System.Globalization.CultureInfo.InvariantCulture)}:"
            + sceneNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public static EncounterId Parse(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        var parts = value.Split(':');
        if (parts.Length != 3
            || !string.Equals(parts[0], "enc", StringComparison.Ordinal)
            || !int.TryParse(parts[1], System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var openedAtStep)
            || !int.TryParse(parts[2], System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var sceneNumber))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter id '{value}' must use the canonical 'enc:<openedAtStep>:<sceneNumber>' format.");
        }

        var parsed = ForOpening(openedAtStep, sceneNumber);
        if (!string.Equals(parsed.Value, value, StringComparison.Ordinal))
        {
            throw new DramaConfigurationException(
                "DRAMA-CFG-003",
                $"Encounter id '{value}' is not in canonical form '{parsed.Value}'.");
        }

        return parsed;
    }
}

public sealed class EncounterIdJsonConverter : JsonConverter<EncounterId>
{
    public override EncounterId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        var propertyName = options.PropertyNamingPolicy is null
            ? nameof(EncounterId.Value)
            : options.PropertyNamingPolicy.ConvertName(nameof(EncounterId.Value));
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw new JsonException("Encounter id must be an object containing its canonical string value.");
        }

        var properties = root.EnumerateObject();
        if (!properties.MoveNext()
            || !properties.Current.NameEquals(propertyName)
            || properties.Current.Value.ValueKind != JsonValueKind.String)
        {
            throw new JsonException($"Encounter id must contain a string '{propertyName}'.");
        }

        var value = properties.Current.Value.GetString()!;
        if (properties.MoveNext())
        {
            throw new JsonException($"Encounter id must contain only one '{propertyName}' property.");
        }

        return EncounterId.Parse(value);
    }

    public override void Write(Utf8JsonWriter writer, EncounterId value, JsonSerializerOptions options)
    {
        var propertyName = options.PropertyNamingPolicy is null
            ? nameof(EncounterId.Value)
            : options.PropertyNamingPolicy.ConvertName(nameof(EncounterId.Value));
        writer.WriteStartObject();
        writer.WriteString(propertyName, value.Value);
        writer.WriteEndObject();
    }
}

/// <summary>
/// D-223 (2026-12-07): THE NIGHT'S ENCOUNTER IDENTITY — one value every consumer reads instead of re-deriving "which
/// scene is this" from a pair's scene number plus an open flag.
/// <para>
/// <see cref="Number"/> is the pair's scene number exactly as <c>SceneBoundary.PairState</c> reports it: the open scene's
/// number while open, the pair's open count while closed (a closed pair still carries the last encounter's number), and
/// <c>0</c> before the night's first scene. <see cref="IsOpen"/> is the open state at the beat.
/// </para>
/// <para>
/// <see cref="Epoch"/> is the night's ENCOUNTER ORDINAL: the count of committed <c>scene-open</c> facts at or before the
/// beat, i.e. the number of encounters the night has started. It is stable across a <c>scene-close</c> (a close ends the
/// scene, not the night's encounter run) and changes on the next <c>scene-open</c>. This is the value the one-reaction
/// round reads: before D-223 the round compared the committed plan's <c>brief.sceneNumber</c> (the BOUND pair's number)
/// with <c>SceneSelectionContext.SceneNumber</c> (0 while closed), so the first walk-back step after a close was always
/// "another scene" and the round emptied itself — the reported 4b3599b7 loop.
/// </para>
/// <para>
/// The brief keeps its own per-pair <see cref="SceneBrief.SceneNumber"/> for the prompt (a husband beat's brief is the
/// husband-wife pair's, not the night's wife-other encounter); the round never reads the brief's number again.
/// </para>
/// </summary>
public sealed record EncounterIdentity(int Number, bool IsOpen, int Epoch)
{
    /// <summary>Before the night's first scene opened (the prologue, the arrival, a fixture with no encounters).</summary>
    public static readonly EncounterIdentity None = new(0, false, 0);

    /// <summary>
    /// The identity of a beat that OPENS the next scene. The plan records the encounter the beat is played in, so a beat
    /// whose brief says it opens one carries the new epoch — the next beat then sees the opener as the first member of
    /// the new round instead of breaking against it. The new scene's NUMBER is the global open ordinal (`Epoch + 1`), the
    /// same number <c>SceneBoundary</c> stamps on the `scene-open`; a pair's own count can lag it when another pair opened
    /// in between, so the epoch is the identity and the number is the label.
    /// </summary>
    public EncounterIdentity Opening() => this with { Number = Epoch + 1, IsOpen = true, Epoch = Epoch + 1 };
}
