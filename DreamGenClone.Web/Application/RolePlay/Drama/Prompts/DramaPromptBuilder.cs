using System.Globalization;
using System.Text;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.Director;
using DreamGenClone.Domain.RolePlay.Drama.Journal;
using DreamGenClone.Domain.RolePlay.Drama.Rendering;
using DreamGenClone.Domain.RolePlay.Drama.State;
using ChannelFormat = DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads.ChannelFormat;
using System.Text.Json;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// ARCHITECTURE-V2 section 12.3: the one render prompt section order. The enum order is the section order; the
/// builder emits exactly these sections, in this order, every time.
/// </summary>
public enum DramaPromptSection
{
    System,
    Self,
    Location,
    History,
    Beliefs,
    Contract,
    Style,
    Format,
}

/// <summary>
/// One composed prompt section: its identity, its heading, its body, and the character budget it was checked against
/// (<c>EngineSettings.sectionBudgets</c>, DATA-MODEL 3.2). The budget counts the body characters; the fixed heading is
/// prompt scaffolding and is not part of the character budget.
/// </summary>
public sealed record PromptSection(DramaPromptSection Section, string Heading, string Body, int Budget);

/// <summary>
/// The prompt one render position receives. <see cref="Text"/> is the complete ordered prompt (headings plus bodies);
/// <see cref="SystemText"/> is the system section's body for callers that send it as a separate system message.
/// </summary>
public sealed record PositionPrompt(
    string AgentId,
    string SystemText,
    IReadOnlyList<PromptSection> Sections,
    string Text);

/// <summary>
/// The inputs of one render prompt build (ARCHITECTURE-V2 section 7 stage 5 / section 12.3). <see cref="Voice"/> is the
/// character's voice directive from its <c>CharacterDefinition</c> (DATA-MODEL 3.2); the view carries the state-derived
/// self frame, not the authored voice.
/// </summary>
public sealed record RenderPromptRequest(
    ActorView View,
    BeatContract Contract,
    EngineSettings Settings,
    WritingStyle Style,
    IntensityRung Rung,
    string Voice);

/// <summary>
/// B-170 T-S2-35 / ARCHITECTURE-V2 section 12.3: composes the render prompt for one position from its
/// <see cref="ActorView"/> and its <see cref="BeatContract"/> in the fixed section order — System, Self, Location,
/// Perceived history, Relevant beliefs, Contract, Style, Output format. Every section is checked against its
/// <c>EngineSettings.sectionBudgets</c> character budget; a section over budget fails fast with <c>DRAMA-BUD-001</c>
/// naming the section (A-18). Nothing is ever truncated: a prompt is either within every budget or it is not built.
/// The output-format section carries the architect-owned renderer template and the A-35 channel-format instruction,
/// both driven by <c>EngineSettings.channelFormat</c>. The contract section is the deterministic text produced by
/// <see cref="ContractBuilder.Render"/>. Pure and deterministic.
/// </summary>
public static class DramaPromptBuilder
{
    /// <summary>
    /// ARCHITECTURE-V2 A-35: the architect-owned renderer template. The channel shape itself is configuration
    /// (<c>EngineSettings.channelFormat</c>) and is emitted by the output-format section; this template fixes the role,
    /// voice, and behavioural rules of the renderer.
    /// </summary>
    public const string RendererTemplate = """
        You render exactly one character's present moment in a live ensemble drama.
        You never narrate the future, never summarize the scene, and never decide a load-bearing outcome: the engine has already decided it, and the CONTRACT section states the decision this render expresses.

        Character: {0}
        Role: {1}
        Voice: {2}

        Rules:
        - Stay inside this character's perception and knowledge. Never use another agent's private or unnoticed covert material.
        - Name only the characters the LOCATION AND PRESENT AGENTS section lists as present. Anyone else is elsewhere: do not name them, do not have them act, and do not mention them even in dialogue. The engine treats a named absent character as a perception breach and rejects the render.
        - Obey the CONTRACT section exactly; it is the engine's decision, not a suggestion.
        - Deliver every must-include clause as an event the reader can see. If a clause names words a character must say, the character says them, in the render, before it ends. Hinting at the action is not delivering it.
        - Meet the contract's word target. Its minimum is a floor, not a preference: a render under it is rejected and thrown away, however good the prose is. Write the scene to that length before it ends.
        - Respect every hard boundary it lists, without exception.
        - Follow the STYLE section for prose voice and heat.
        - Write plain prose. Never use markdown emphasis (asterisks, underscores) or any other markup; the renderer shows text literally.
        - Return only the channel segments the OUTPUT FORMAT section defines.
        """;

    private const string SystemHeading = "SYSTEM";
    private const string SelfHeading = "SELF";
    private const string LocationHeading = "LOCATION AND PRESENT AGENTS";
    private const string HistoryHeading = "PERCEIVED HISTORY";
    private const string BeliefsHeading = "RELEVANT BELIEFS";
    private const string ContractHeading = "CONTRACT";
    private const string StyleHeading = "STYLE";
    private const string FormatHeading = "OUTPUT FORMAT";

    public static PositionPrompt Build(RenderPromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.View);
        ArgumentNullException.ThrowIfNull(request.View.Self);
        ArgumentNullException.ThrowIfNull(request.Contract);
        ArgumentNullException.ThrowIfNull(request.Settings);
        ArgumentNullException.ThrowIfNull(request.Settings.SectionBudgets);
        ArgumentNullException.ThrowIfNull(request.Settings.ChannelFormat);
        ArgumentNullException.ThrowIfNull(request.Style);
        ArgumentNullException.ThrowIfNull(request.Rung);
        ArgumentNullException.ThrowIfNull(request.Rung.Directives);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Voice);

        if (!string.Equals(request.View.AgentId, request.Contract.AgentId, StringComparison.Ordinal))
        {
            throw ConfigError(
                $"the view is for agent '{request.View.AgentId}' but the contract is for agent '{request.Contract.AgentId}'.");
        }

        var budgets = request.Settings.SectionBudgets;
        var sections = new List<PromptSection>(8);
        Add(sections, DramaPromptSection.System, SystemHeading, SystemBody(request), budgets);
        Add(sections, DramaPromptSection.Self, SelfHeading, SelfBody(request.View.Self), budgets);
        Add(sections, DramaPromptSection.Location, LocationHeading, LocationBody(request.View), budgets);
        Add(sections, DramaPromptSection.History, HistoryHeading, HistoryBody(request.View), budgets);
        Add(sections, DramaPromptSection.Beliefs, BeliefsHeading, BeliefsBody(request.View), budgets);
        Add(sections, DramaPromptSection.Contract, ContractHeading, ContractBody(request.Contract, request.Rung), budgets);
        Add(sections, DramaPromptSection.Style, StyleHeading, StyleBody(request.Style, request.Rung), budgets);
        Add(sections, DramaPromptSection.Format, FormatHeading, FormatBody(request.Settings.ChannelFormat, request.Contract), budgets);

        var systemText = sections[0].Body;
        return new PositionPrompt(request.View.AgentId, systemText, sections, Join(sections));
    }

    /// <summary>
    /// B-170 ARCHITECTURE-V2 section 12.3: the verifier's "no knowledge outside the view" reference. It is exactly the
    /// sections a position's prompt carries about what its character perceives (self frame, location, perceived history,
    /// relevant beliefs) — never the contract, the style, the format, or another position's material.
    /// </summary>
    public static string ViewSummary(PositionPrompt prompt)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(prompt.Sections);

        var body = new StringBuilder();
        foreach (var section in prompt.Sections)
        {
            if (section.Section is DramaPromptSection.Self
                or DramaPromptSection.Location
                or DramaPromptSection.History
                or DramaPromptSection.Beliefs)
            {
                if (body.Length > 0)
                {
                    body.Append("\n\n");
                }

                body.Append("## ").Append(section.Heading);
                if (section.Body.Length > 0)
                {
                    body.Append('\n').Append(section.Body);
                }
            }
        }

        return body.ToString();
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 7 stage 8 / DATA-MODEL 9.2: the reader close's prompt. The close is one omniscient
    /// paragraph synthesized from every position's channels; it is never fed back to a character (I-05) and it never
    /// decides a load-bearing outcome (the plan already did).
    /// </summary>
    public sealed record ClosePromptRequest(
        int StepIndex,
        string TempoId,
        string StopCondition,
        WritingStyle Style,
        IntensityRung Rung,
        IReadOnlyList<RenderRecord> Renders);

    /// <summary>The close prompt: a system message and the ordered user message (STYLE, INTENSITY, STOP, MOMENT).</summary>
    public sealed record ClosePrompt(string SystemText, string Text);

    /// <summary>The architect-owned close renderer template (one reader-facing paragraph per moment).</summary>
    public const string CloseTemplate = """
        You write the reader's closing paragraph for one moment of a live ensemble drama.
        You are omniscient: you know every position's public, covert, and private text.
        Return exactly one paragraph of narrative prose that synthesizes the moment the positions just played.
        Do not decide or narrate a new load-bearing outcome, do not write in any character's first person, do not
        address the reader, do not summarize earlier moments, and do not run past the STOP condition.
        """;

    public static ClosePrompt BuildClose(ClosePromptRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Style);
        ArgumentNullException.ThrowIfNull(request.Rung);
        ArgumentNullException.ThrowIfNull(request.Renders);

        var body = new StringBuilder();
        body.Append("## STYLE").Append('\n')
            .Append("Perspective: ").Append(request.Style.Perspective)
            .Append(" | Tense: ").Append(request.Style.Tense).AppendLine();
        AppendList(body, "Directives", request.Style.Directives);
        AppendList(body, "Avoid", request.Style.Avoid);

        body.Append("\n## INTENSITY").Append('\n')
            .Append("Rung ").Append(request.Rung.Rung).Append(" (").Append(request.Rung.Label).Append("): ")
            .Append("scene=").Append(request.Rung.Directives.Scene)
            .Append("; tone=").Append(request.Rung.Directives.Tone)
            .Append("; focus=").Append(request.Rung.Directives.Focus)
            .Append("; heat=").Append(request.Rung.Directives.Heat)
            .AppendLine();

        body.Append("\n## STOP").Append('\n')
            .Append("Step ").Append(request.StepIndex)
            .Append(" at tempo ").Append(request.TempoId).AppendLine();
        body.Append("Stop condition: ").Append(request.StopCondition).AppendLine();

        body.Append("\n## MOMENT").AppendLine();
        foreach (var render in request.Renders)
        {
            body.Append("POSITION ").Append(render.AgentId).AppendLine();
            body.Append("PUBLIC: ").Append(render.Public).AppendLine();
            foreach (var segment in render.Covert)
            {
                body.Append("COVERT [").Append(segment.ActionId).Append("]: ").Append(segment.Text).AppendLine();
            }

            if (render.Private.Length > 0)
            {
                body.Append("PRIVATE: ").Append(render.Private).AppendLine();
            }
        }

        body.Append("\nWrite the closing paragraph now.");
        return new ClosePrompt(CloseTemplate.TrimEnd(), body.ToString().TrimEnd());
    }

    /// <summary>The lower-case configuration key of a section (the <c>EngineSettings.sectionBudgets</c> member name).</summary>
    public static string Name(DramaPromptSection section)
    {
        return section switch
        {
            DramaPromptSection.System => "system",
            DramaPromptSection.Self => "self",
            DramaPromptSection.Location => "location",
            DramaPromptSection.History => "history",
            DramaPromptSection.Beliefs => "beliefs",
            DramaPromptSection.Contract => "contract",
            DramaPromptSection.Style => "style",
            DramaPromptSection.Format => "format",
            _ => throw ConfigError($"unknown prompt section '{section}'."),
        };
    }

    /// <summary>The configured character budget of a section.</summary>
    public static int Budget(DramaPromptSection section, SectionBudgets budgets)
    {
        ArgumentNullException.ThrowIfNull(budgets);

        return section switch
        {
            DramaPromptSection.System => budgets.System,
            DramaPromptSection.Self => budgets.Self,
            DramaPromptSection.Location => budgets.Location,
            DramaPromptSection.History => budgets.History,
            DramaPromptSection.Beliefs => budgets.Beliefs,
            DramaPromptSection.Contract => budgets.Contract,
            DramaPromptSection.Style => budgets.Style,
            DramaPromptSection.Format => budgets.Format,
            _ => throw ConfigError($"unknown prompt section '{section}'."),
        };
    }

    /// <summary>
    /// ARCHITECTURE-V2 section 12.3: checks one section body against its budget and appends it. Every section is
    /// mandatory and no section is truncated; the first section over budget aborts the build with <c>DRAMA-BUD-001</c>.
    /// </summary>
    private static void Add(
        List<PromptSection> sections,
        DramaPromptSection section,
        string heading,
        string body,
        SectionBudgets budgets)
    {
        var name = Name(section);
        var budget = Budget(section, budgets);
        if (body.Length > budget)
        {
            throw new DramaConfigurationException(
                "DRAMA-BUD-001",
                $"prompt section '{name}' is {body.Length} characters, over its budget of {budget} characters"
                + $" (EngineSettings.sectionBudgets.{name}); shorten the content or raise the configured budget.");
        }

        sections.Add(new PromptSection(section, heading, body, budget));
    }

    private static string Join(IReadOnlyList<PromptSection> sections)
    {
        var text = new StringBuilder();
        for (var i = 0; i < sections.Count; i++)
        {
            if (i > 0)
            {
                text.Append("\n\n");
            }

            text.Append("## ").Append(sections[i].Heading);
            if (sections[i].Body.Length > 0)
            {
                text.Append('\n').Append(sections[i].Body);
            }
        }

        return text.ToString();
    }

    private static string SystemBody(RenderPromptRequest request)
    {
        return string.Format(
            CultureInfo.InvariantCulture,
            RendererTemplate,
            request.View.Self.DisplayName,
            request.View.Self.Role,
            request.Voice).TrimEnd();
    }

    private static string SelfBody(ActorFrame frame)
    {
        var body = new StringBuilder();
        if (frame.Dims.Count > 0)
        {
            body.Append("State: ").AppendLine(JoinPairs(frame.Dims));
        }

        if (frame.Enums.Count > 0)
        {
            body.Append("Enums: ").AppendLine(JoinPairs(frame.Enums));
        }

        AppendList(body, "Desires", frame.Desires);
        AppendList(body, "Fantasies", frame.Fantasies);
        AppendList(body, "Attractions", frame.Attractions);
        AppendList(body, "Trait tags", frame.TraitTags);

        var hard = new List<string>();
        var soft = new List<string>();
        foreach (var limit in frame.Limits)
        {
            if (limit.Hard)
            {
                hard.Add(limit.Tag);
            }
            else
            {
                soft.Add(limit.Tag);
            }
        }

        AppendList(body, "Hard limits", hard);
        AppendList(body, "Soft limits", soft);

        if (frame.Intentions.Count > 0)
        {
            body.Append("Intentions: ");
            for (var i = 0; i < frame.Intentions.Count; i++)
            {
                if (i > 0)
                {
                    body.Append(" | ");
                }

                var intention = frame.Intentions[i];
                body.Append(intention.StoryletId)
                    .Append(" (")
                    .Append(intention.AgendaTag)
                    .Append(", strength ")
                    .Append(Decimal(intention.Strength))
                    .Append(')');
            }

            body.AppendLine();
        }

        return body.ToString().TrimEnd();
    }

    private static string LocationBody(ActorView view)
    {
        var body = new StringBuilder();
        if (view.LocationId is null)
        {
            body.Append("This character is not at a location.");
        }
        else
        {
            body.Append("Location: ").Append(view.LocationId).AppendLine();
            if (view.Present.Count == 0)
            {
                body.Append("Present: no one else.");
            }
            else
            {
                body.Append("Present: ");
                for (var i = 0; i < view.Present.Count; i++)
                {
                    if (i > 0)
                    {
                        body.Append(", ");
                    }

                    body.Append(view.Present[i].DisplayName)
                        .Append(" (")
                        .Append(view.Present[i].Role)
                        .Append(')');
                }
            }
        }

        return body.ToString().TrimEnd();
    }

    private static string HistoryBody(ActorView view)
    {
        if (view.PerceivedHistory.Count == 0)
        {
            return string.Empty;
        }

        var body = new StringBuilder();
        foreach (var segment in view.PerceivedHistory)
        {
            switch (segment)
            {
                case ViewFactSegment fact:
                    body.AppendLine(FormatFact(fact.Fact));
                    break;

                case ViewClockMarker marker:
                    body.Append("-- clock ").Append(marker.ClockMinute)
                        .Append(" (step ").Append(marker.StepIndex).Append(") --").AppendLine();
                    break;

                default:
                    throw ConfigError($"unknown view segment '{segment.GetType().Name}'.");
            }
        }

        return body.ToString().TrimEnd();
    }

    /// <summary>
    /// One history line. It carries no text the view does not hold: a fact is rendered as its id and its sorted args,
    /// with the channel named when it is not public. Decimal values use the invariant culture, so two runs are
    /// identical.
    /// </summary>
    public static string FormatFact(Fact fact)
    {
        ArgumentNullException.ThrowIfNull(fact);

        var line = new StringBuilder();
        line.Append("[step ").Append(fact.StepIndex)
            .Append(" @ ").Append(fact.ClockMinute).Append("] ")
            .Append(fact.FactTypeId);

        if (fact.Args.Count > 0)
        {
            line.Append(" (");
            var first = true;
            foreach (var pair in fact.Args)
            {
                if (!first)
                {
                    line.Append(", ");
                }

                line.Append(pair.Key).Append('=').Append(FormatArg(pair.Value));
                first = false;
            }

            line.Append(')');
        }

        line.Append(ChannelSuffix(fact.Channel));
        return line.ToString();
    }

    private static string ChannelSuffix(string channel)
    {
        return channel switch
        {
            FactChannels.Public => string.Empty,
            FactChannels.Covert => " [covert]",
            FactChannels.Private => " [private]",
            FactChannels.Backstory => " [backstory]",
            _ => throw ConfigError($"fact channel '{channel}' is not a renderable channel (ARCHITECTURE-V2 section 12.1)."),
        };
    }

    /// <summary>
    /// A fact argument as text. A fact read back through the journal has its args deserialised as <see cref="JsonElement"/>
    /// rather than as CLR strings and decimals, so accepting only <c>string</c> and <c>decimal</c> threw as soon as a
    /// replayed fact reached a prompt - "fact arg value 'Dean' must be a string or decimal" - even though the value was a
    /// string. All three shapes are the same two types.
    /// </summary>
    /// <summary>
    /// The scene as it stands this step, appended to a later rendering position's prompt so it continues the same moment
    /// instead of inventing a parallel one. The positions of one beat share a place and a time: the first renders the
    /// initiator's action, and everyone after it answers what was actually written.
    /// </summary>
    public static string SceneSoFarSection(string text) =>
        "\n\nSCENE SO FAR (this same moment, already written by the characters who acted before you)\n" + text
        + "\n\nContinue this exact scene: the same room, the same minute, the same conversation. Do not start a new scene, "
        + "do not move anyone, and do not repeat what has already happened.";

    private static string FormatArg(object value)
    {
        return value switch
        {
            string text => text,
            decimal number => Decimal(number),
            JsonElement element when element.ValueKind == JsonValueKind.String => element.GetString()!,
            JsonElement element when element.ValueKind == JsonValueKind.Number => Decimal(element.GetDecimal()),
            _ => throw ConfigError($"fact arg value '{value}' must be a string or decimal (DATA-MODEL 6.3); got a {value.GetType().FullName}."),
        };
    }

    private static string BeliefsBody(ActorView view)
    {
        if (view.Beliefs.Count == 0)
        {
            return string.Empty;
        }

        var body = new StringBuilder();
        foreach (var belief in view.Beliefs)
        {
            body.Append(belief.PropositionKey)
                .Append(" = ").Append(belief.BelievedValue ? "true" : "false")
                .Append(" (confidence ").Append(Decimal(belief.Confidence))
                .Append(", level ").Append(belief.Level);

            if (belief.AboutAgentId is not null)
            {
                body.Append(", about ").Append(belief.AboutAgentId);
            }

            if (belief.Pretence.Length > 0)
            {
                body.Append(", pretence: ").Append(belief.Pretence);
            }

            if (belief.SourceFactId is not null)
            {
                body.Append(", source ").Append(belief.SourceFactId);
            }

            body.AppendLine(")");
        }

        return body.ToString().TrimEnd();
    }

    private static string ContractBody(BeatContract contract, IntensityRung rung)
    {
        // The heat ceiling is a rung number plus a label; the STYLE section already carries that rung's directives in
        // full, so this line anchors the requirement rather than repeating it as a bare integer.
        var body = new StringBuilder();
        body.Append("Heat ceiling: rung ").Append(rung.Rung).Append(" (").Append(rung.Label)
            .Append("); stay at or below it — the STYLE section says what it permits.")
            .AppendLine();
        body.Append(ContractBuilder.Render(contract).TrimEnd());
        return body.ToString().TrimEnd();
    }

    private static string StyleBody(WritingStyle style, IntensityRung rung)
    {
        var body = new StringBuilder();
        body.Append("Perspective: ").Append(style.Perspective)
            .Append(" | Tense: ").Append(style.Tense)
            .AppendLine();

        AppendList(body, "Directives", style.Directives);
        AppendList(body, "Avoid", style.Avoid);

        var directives = rung.Directives;
        body.Append("Rung ").Append(rung.Rung).Append(" (").Append(rung.Label).Append("): ")
            .Append("scene=").Append(directives.Scene)
            .Append("; prose=").Append(directives.Prose)
            .Append("; voice=").Append(directives.Voice)
            .Append("; tone=").Append(directives.Tone)
            .Append("; focus=").Append(directives.Focus)
            .Append("; heat=").Append(directives.Heat)
            .AppendLine();

        AppendList(body, "Rules of thumb", rung.RulesOfThumb);
        AppendList(body, "Heat avoid", rung.Avoid);

        return body.ToString().TrimEnd();
    }

    private static string FormatBody(ChannelFormat format, BeatContract contract)
    {
        var body = new StringBuilder();
        body.AppendLine("Return exactly these channel segments, in this order, and nothing else:");
        body.Append('<').Append(format.PublicTag).Append(">...</").Append(format.PublicTag)
            .AppendLine(">  - exactly one public segment: what everyone at the location perceives.");
        body.Append('<').Append(format.CovertTag).Append(" id=\"<action id>\">...</").Append(format.CovertTag)
            .AppendLine(">  - one segment per covert action this position takes.");

        if (contract.CovertActionIds.Count == 0)
        {
            body.AppendLine("  Allowed covert action ids: none.");
        }
        else
        {
            body.Append("  Allowed covert action ids: ")
                .Append(string.Join(", ", contract.CovertActionIds))
                .AppendLine(".");
        }

        body.Append('<').Append(format.PrivateTag).Append(">...</").Append(format.PrivateTag)
            .AppendLine(">  - optional private interior text; other characters never perceive it.");
        body.Append("Do not write text outside the tags, do not nest segments, and never repeat an id.");

        return body.ToString();
    }

    private static void AppendList(StringBuilder body, string label, IReadOnlyList<string> values)
    {
        if (values.Count == 0)
        {
            return;
        }

        body.Append(label).Append(": ").Append(string.Join(" | ", values)).AppendLine();
    }

    private static string JoinPairs(SortedDictionary<string, decimal> values)
    {
        var text = new StringBuilder();
        var first = true;
        foreach (var pair in values)
        {
            if (!first)
            {
                text.Append(", ");
            }

            text.Append(pair.Key).Append('=').Append(Decimal(pair.Value));
            first = false;
        }

        return text.ToString();
    }

    private static string JoinPairs(SortedDictionary<string, string> values)
    {
        var text = new StringBuilder();
        var first = true;
        foreach (var pair in values)
        {
            if (!first)
            {
                text.Append(", ");
            }

            text.Append(pair.Key).Append('=').Append(pair.Value);
            first = false;
        }

        return text.ToString();
    }

    private static string Decimal(decimal value) => value.ToString(CultureInfo.InvariantCulture);

    private static DramaConfigurationException ConfigError(string message) => new("DRAMA-CFG-002", message);
}
