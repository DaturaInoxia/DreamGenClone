using System.Text;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.Templates;

namespace DreamGenClone.Web.Application.RolePlay.Drama.Prompts;

/// <summary>
/// D-496 (operator, 2026-12-19): the physical and sexual bands are source labels, not writer instructions. The operator
/// read the prompt's "skill Skilled - above average with good technique; drive High - regularly eager; an extremely
/// tight cunt; ..." and said it was "concept and idea brainstorming not direct instructions": the model was told the
/// band but not what it means for the prose, how it should show in ordinary scenes as well as sex, or how one character's
/// body should be felt by the other. This class translates the authored bands into DIRECT writer instructions.
/// <para>
/// The meanings are the authored <c>PhysicalAttributesCatalog</c> option meanings (the "research" the operator asked
/// for): Skilled means good in bed above average, High drive means regularly eager, Extremely tight is a gripping body,
/// Highly sensitive is easily pleased, Very wet is quickly soaked, and Multi-orgasmic is frequent and easy climaxes. The
/// guide is built from the character's own values; an unauthored field is omitted, never invented.
/// </para>
/// <para>
/// D-499: the values and presence come from the <see cref="CharacterDefinition.PhysicalAttributes"/> content; the
/// wording, tier rules and pair conditions are authored in this class, and the option lists are code in
/// <c>PhysicalAttributesCatalog</c>. So an edit among existing catalog options changes the prompt values and the
/// tier-selected phrases with no guide-code change, but changing an option's meaning, adding a new option, or adding a
/// new trait still needs code (or a content-table design; see D-499). The pair now prints every authored trait on both
/// sides and the "this skilled" orgasm clause is conditioned on the other man's actual skill and staying power.
/// </para>
/// </summary>
public static class SexualTraitGuide
{
    /// <summary>The per-character writer guide, or null when the definition carries no sexual trait to translate.</summary>
    public static string? Summary(CharacterDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        var attributes = definition.PhysicalAttributes;
        if (attributes is null)
        {
            return null;
        }

        var female = IsFemale(attributes);
        var male = IsMale(attributes);
        var she = female && !male;
        var he = male && !female;
        var subject = she ? "she" : he ? "he" : "they";
        var possessive = she ? "her" : he ? "his" : "their";
        var theyAre = she ? "She is" : he ? "He is" : "They are";
        var bullets = new List<string>();

        if (attributes.SexualSkill is { Length: > 0 } skill)
        {
            var quality = SkillQuality(Band(skill, PhysicalAttributesCatalog.SexualSkillOptions), she, he);
            bullets.Add(
                $"- {theyAre} {quality} (sexual skill: {skill}): show it in how {subject} reads a partner and uses "
                + $"{possessive} hands, mouth and hips; let it show in ordinary scenes as confidence and in sex as "
                + "technique.");
        }

        if (attributes.SexualDrive is { Length: > 0 } drive)
        {
            var meaning = DriveMeaning(drive);
            bullets.Add(
                $"- {theyAre} {meaning} (sexual drive: {drive}): show it in {possessive} thoughts, glances, initiation "
                + "and responsiveness, in ordinary scenes as well as sex.");
        }

        if (attributes.SexualConfidence is { Length: > 0 } confidence)
        {
            bullets.Add(
                $"- Sexual confidence: {confidence}. Show it in how {subject} carries {possessive} body and whether "
                + $"{subject} leads, adapts or yields.");
        }

        if (attributes.OralSkill is { Length: > 0 } oral)
        {
            bullets.Add(
                $"- Oral skill: {oral}. Show it in how {subject} uses {possessive} mouth and reads the partner's "
                + "reaction.");
        }

        if (female)
        {
            var tightness = attributes.ResolvedFemaleGenitalia();
            if (!string.IsNullOrWhiteSpace(tightness))
            {
                var her = she ? "Her" : "Their";
                bullets.Add(
                    $"- {her} cunt is {LowerFirst(tightness)}: in sex, {possessive} partner feels it and notices; "
                    + "show the reaction and the grip.");
            }

            if (!string.IsNullOrWhiteSpace(attributes.Sensitivity))
            {
                bullets.Add(
                    $"- Sensitivity: {attributes.Sensitivity}. Every touch lands with the strength the band says; show "
                    + $"it in {possessive} breath, shivers and how quickly {subject} is pleased or overwhelmed.");
            }

            if (!string.IsNullOrWhiteSpace(attributes.Lubrication))
            {
                bullets.Add(
                    $"- Lubrication: {attributes.Lubrication}. Show the wetness the band says and the partner's reaction.");
            }

            if (!string.IsNullOrWhiteSpace(attributes.OrgasmicCapacity))
            {
                var meaning = OrgasmicMeaning(attributes.OrgasmicCapacity);
                bullets.Add(
                    $"- Orgasmic capacity: {attributes.OrgasmicCapacity}. Show it: {subject} {meaning}.");
            }
        }

        if (male)
        {
            var cock = EndowmentPhrase(attributes);
            if (cock is not null)
            {
                bullets.Add(
                    $"- He has {cock}: the partner feels it; show the partner's reaction and his awareness of their "
                    + "body.");
            }

            if (!string.IsNullOrWhiteSpace(attributes.Stamina))
            {
                bullets.Add(
                    $"- Stamina: {attributes.Stamina}. Show it in how long {subject} lasts and how {subject} paces.");
            }

            if (!string.IsNullOrWhiteSpace(attributes.Recovery))
            {
                bullets.Add(
                    $"- Recovery: {attributes.Recovery}. Show it in how quickly {subject} is ready again and whether "
                    + $"{subject} uses it for more rounds.");
            }

            if (!string.IsNullOrWhiteSpace(attributes.EjaculationIntensity))
            {
                bullets.Add(
                    $"- Ejaculation: {attributes.EjaculationIntensity}. Show the force and volume and the partner's "
                    + "reaction.");
            }
        }

        if (bullets.Count == 0)
        {
            return null;
        }

        return "How to show these traits - they are the lens for every scene, especially sex; show them, never just name them:"
            + Environment.NewLine
            + string.Join(Environment.NewLine, bullets);
    }

    /// <summary>
    /// The wife-and-other-man cross-reference: what their two bodies mean when they are together. It is added to the
    /// wife's knowledge block only after the crossing, so the pre-crossing exception still holds. The high-band case is
    /// explicit (Dean's Virtuoso skill and long, thick cock; Becky's extremely tight, very wet, highly sensitive,
    /// multi-orgasmic body) because that is the operator's example: he feels and knows her tightness and wetness, and she
    /// should come easily and repeatedly, not once.
    /// </summary>
    public static string? Pair(
        CharacterDefinition wife,
        CharacterDefinition other,
        string wifeName,
        string otherName)
    {
        ArgumentNullException.ThrowIfNull(wife);
        ArgumentNullException.ThrowIfNull(other);
        ArgumentException.ThrowIfNullOrWhiteSpace(wifeName);
        ArgumentException.ThrowIfNullOrWhiteSpace(otherName);

        var w = wife.PhysicalAttributes;
        var o = other.PhysicalAttributes;
        if (w is null || o is null)
        {
            return null;
        }

        var tightness = w.ResolvedFemaleGenitalia();
        var otherBody = !string.IsNullOrWhiteSpace(o.SexualSkill) || !string.IsNullOrWhiteSpace(o.SexualDrive)
            || !string.IsNullOrWhiteSpace(o.SexualConfidence) || !string.IsNullOrWhiteSpace(o.OralSkill)
            || EndowmentPhrase(o) is not null || !string.IsNullOrWhiteSpace(o.Stamina)
            || !string.IsNullOrWhiteSpace(o.Recovery) || !string.IsNullOrWhiteSpace(o.EjaculationIntensity);
        var wifeBody = !string.IsNullOrWhiteSpace(w.SexualSkill) || !string.IsNullOrWhiteSpace(w.SexualDrive)
            || !string.IsNullOrWhiteSpace(w.SexualConfidence) || !string.IsNullOrWhiteSpace(w.OralSkill)
            || !string.IsNullOrWhiteSpace(tightness) || !string.IsNullOrWhiteSpace(w.Sensitivity)
            || !string.IsNullOrWhiteSpace(w.Lubrication) || !string.IsNullOrWhiteSpace(w.OrgasmicCapacity);
        if (!wifeBody || !otherBody)
        {
            return null;
        }

        var his = new List<string>();
        if (!string.IsNullOrWhiteSpace(o.SexualSkill))
        {
            var quality = SkillQuality(Band(o.SexualSkill, PhysicalAttributesCatalog.SexualSkillOptions), she: false, he: true);
            his.Add($"{quality} (sexual skill: {o.SexualSkill})");
        }

        AddTrait(his, "drive", o.SexualDrive);
        AddTrait(his, "confidence", o.SexualConfidence);
        AddTrait(his, "oral skill", o.OralSkill);
        if (EndowmentPhrase(o) is { } cock)
        {
            his.Add("cock: " + cock);
        }

        AddTrait(his, "stamina", o.Stamina);
        AddTrait(his, "recovery", o.Recovery);
        AddTrait(his, "finish", o.EjaculationIntensity);

        var her = new List<string>();
        if (!string.IsNullOrWhiteSpace(w.SexualSkill))
        {
            var quality = SkillQuality(Band(w.SexualSkill, PhysicalAttributesCatalog.SexualSkillOptions), she: true, he: false);
            her.Add($"{quality} (sexual skill: {w.SexualSkill})");
        }

        AddTrait(her, "drive", w.SexualDrive);
        AddTrait(her, "confidence", w.SexualConfidence);
        AddTrait(her, "oral skill", w.OralSkill);
        if (!string.IsNullOrWhiteSpace(tightness))
        {
            her.Add("cunt: " + LowerFirst(tightness));
        }

        AddTrait(her, "sensitivity", w.Sensitivity);
        AddTrait(her, "lubrication", w.Lubrication);
        AddTrait(her, "orgasms", w.OrgasmicCapacity);
        if (his.Count == 0 || her.Count == 0)
        {
            return null;
        }

        var skillTop = !string.IsNullOrWhiteSpace(o.SexualSkill)
            && Band(o.SexualSkill, PhysicalAttributesCatalog.SexualSkillOptions) == 0;
        var staminaTop = !string.IsNullOrWhiteSpace(o.Stamina)
            && Band(o.Stamina, PhysicalAttributesCatalog.StaminaOptions) == 0;
        var recoveryTop = !string.IsNullOrWhiteSpace(o.Recovery)
            && Band(o.Recovery, PhysicalAttributesCatalog.RecoveryOptions) == 0;
        var enduranceTop = staminaTop || recoveryTop;
        var orgasmClause = PairOrgasmClause(w, o, skillTop, enduranceTop);

        var tightAndWet = tightness is not null && w.Lubrication is not null
            && (tightness.StartsWith("Impossibly tight", StringComparison.OrdinalIgnoreCase)
                || tightness.StartsWith("Extremely tight", StringComparison.OrdinalIgnoreCase)
                || tightness.StartsWith("Very tight", StringComparison.OrdinalIgnoreCase))
            && (w.Lubrication.StartsWith("Exceptionally wet", StringComparison.OrdinalIgnoreCase)
                || w.Lubrication.StartsWith("Very wet", StringComparison.OrdinalIgnoreCase));
        var bodyClause = tightAndWet
            ? "he feels how tight and wet she is and knows what a good pussy she has"
            : "he feels her body as those bands say and responds to it";

        var sexClauses = new List<string>();
        if (tightness is not null || w.Sensitivity is not null || w.Lubrication is not null || w.OrgasmicCapacity is not null)
        {
            sexClauses.Add(bodyClause);
        }

        if (!string.IsNullOrWhiteSpace(orgasmClause))
        {
            sexClauses.Add(orgasmClause);
        }

        var herResponse = new List<string>();
        if (!string.IsNullOrWhiteSpace(w.Sensitivity))
        {
            herResponse.Add(LowerFirst(w.Sensitivity));
        }

        if (!string.IsNullOrWhiteSpace(w.Lubrication))
        {
            herResponse.Add(LowerFirst(w.Lubrication));
        }

        if (!string.IsNullOrWhiteSpace(o.OralSkill) && herResponse.Count > 0)
        {
            sexClauses.Add(
                $"His oral skill is {o.OralSkill}; show what his mouth does to her, because she is "
                + string.Join(" and ", herResponse) + ".");
        }

        var sexLine = sexClauses.Count > 0 ? "In sex: " + string.Join("; ", sexClauses) + "." : string.Empty;

        var ordinary = new List<string>();
        AddTrait(ordinary, "her drive is", w.SexualDrive);
        AddTrait(ordinary, "his drive is", o.SexualDrive);
        AddTrait(ordinary, "his confidence is", o.SexualConfidence);
        var ordinaryClause = ordinary.Count == 0
            ? "Let these traits color their ordinary scenes too."
            : "Let these traits color their ordinary scenes too: " + string.Join("; ", ordinary) + ".";

        var text = new StringBuilder();
        text.AppendLine($"When {otherName} and {wifeName} are together, their bodies and skills combine.");
        text.Append("- His side: ").Append(string.Join("; ", his)).AppendLine(".");
        text.Append("- Her side: ").Append(string.Join("; ", her)).AppendLine(".");
        if (sexLine.Length > 0)
        {
            text.AppendLine(sexLine);
        }

        text.Append(ordinaryClause);
        return text.ToString().TrimEnd();
    }

    private static bool IsFemale(CharacterPhysicalAttributes attributes)
        => attributes.FemaleGenitalia is not null || attributes.VaginalTightness is not null
            || attributes.BustSize is not null;

    private static bool IsMale(CharacterPhysicalAttributes attributes)
        => attributes.EndowmentLength is not null || attributes.EndowmentGirth is not null
            || attributes.EjaculationIntensity is not null;

    private static string SkillQuality(int band, bool she, bool he) => band switch
    {
        0 => she ? "good in bed" : he ? "a really good lover" : "good in bed",
        1 => "competent in bed",
        2 => "less skilled in bed",
        _ => "a lover whose skill the band describes",
    };

    private static string DriveMeaning(string drive)
    {
        // Check the full prefix, not just the first word: "Very high" and "Very low" share the head "Very".
        if (drive.StartsWith("Insatiable", StringComparison.OrdinalIgnoreCase))
        {
            return "wants sex constantly and is eager for it";
        }

        if (drive.StartsWith("Very high", StringComparison.OrdinalIgnoreCase))
        {
            return "craves sex daily and is eager for it";
        }

        if (drive.StartsWith("High", StringComparison.OrdinalIgnoreCase))
        {
            return "wants sex regularly and is eager for it";
        }

        if (drive.StartsWith("Average", StringComparison.OrdinalIgnoreCase))
        {
            return "is interested when the mood is right";
        }

        if (drive.StartsWith("Very low", StringComparison.OrdinalIgnoreCase)
            || drive.StartsWith("Low", StringComparison.OrdinalIgnoreCase))
        {
            return "has little appetite for sex and rarely initiates";
        }

        return "has the drive the band describes";
    }

    private static string OrgasmicMeaning(string capacity)
    {
        if (capacity.StartsWith("Multi-orgasmic", StringComparison.OrdinalIgnoreCase))
        {
            return "comes easily and can come again and again, especially with a skilled lover; show her orgasms regularly "
                + "and do not reduce her to one token climax";
        }

        if (capacity.StartsWith("Easily orgasmic", StringComparison.OrdinalIgnoreCase))
        {
            return "comes easily; show her orgasms readily";
        }

        if (capacity.StartsWith("Above average", StringComparison.OrdinalIgnoreCase))
        {
            return "reliably reaches climax; show her orgasm when the build earns it";
        }

        if (capacity.StartsWith("Average", StringComparison.OrdinalIgnoreCase))
        {
            return "can come when worked up; show the effort and the payoff";
        }

        if (capacity.StartsWith("Needs significant effort", StringComparison.OrdinalIgnoreCase))
        {
            return "needs significant effort to come; show the effort";
        }

        if (capacity.StartsWith("Rarely", StringComparison.OrdinalIgnoreCase))
        {
            return "rarely orgasms; show the rarity";
        }

        if (capacity.StartsWith("Anorgasmic", StringComparison.OrdinalIgnoreCase))
        {
            return "does not reach orgasm; show that limit";
        }

        return "comes as her capacity allows; show what she can reach";
    }

    private static string PairOrgasmClause(
        CharacterPhysicalAttributes w,
        CharacterPhysicalAttributes o,
        bool skillTop,
        bool enduranceTop)
    {
        var capacity = w.OrgasmicCapacity;
        if (string.IsNullOrWhiteSpace(capacity))
        {
            return string.Empty;
        }

        if (capacity.StartsWith("Multi-orgasmic", StringComparison.OrdinalIgnoreCase))
        {
            if (skillTop && enduranceTop)
            {
                return "she can come easily and again and again with a lover this skilled and this able to keep going; "
                    + "show her orgasms regularly, not as a single token climax";
            }

            if (skillTop)
            {
                return $"she comes easily and again and again with a lover this skilled, but his stamina is "
                    + $"{o.Stamina ?? "not authored"} and recovery is {o.Recovery ?? "not authored"}; show what his body "
                    + "can sustain, not endless rounds";
            }

            return $"her body can come easily and again and again, but his skill is {o.SexualSkill ?? "not authored"}; "
                + "show what his actual skill and attention draw out of her, not more than he is bringing";
        }

        if (capacity.StartsWith("Easily orgasmic", StringComparison.OrdinalIgnoreCase))
        {
            return skillTop
                ? "she comes easily with a lover this skilled; show her orgasms readily"
                : "she comes easily; show what his actual skill draws out of her, not more than he is bringing";
        }

        return "she " + OrgasmicMeaning(capacity);
    }

    private static string LowerFirst(string value)
        => value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value[1..];

    private static void AddTrait(List<string> parts, string label, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parts.Add($"{label} {value}");
        }
    }

    /// <summary>
    /// The endowment in words with the correct article for the first descriptor. The old "a {length}" produced
    /// "a above average length" for the authored above-average options; D-499 fixes both the raw Body line and the guide.
    /// </summary>
    public static string? EndowmentPhrase(CharacterPhysicalAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        if (attributes.EndowmentLength is null && attributes.EndowmentGirth is null)
        {
            return null;
        }

        var length = attributes.EndowmentLength?.ToLowerInvariant();
        var girth = attributes.EndowmentGirth?.ToLowerInvariant();
        return (length, girth) switch
        {
            (not null, not null) => WithArticle($"{length}, {girth} cock"),
            (not null, null) => WithArticle($"{length} cock"),
            (null, not null) => WithArticle($"{girth} cock"),
            _ => null,
        };
    }

    private static string WithArticle(string phrase)
    {
        var article = phrase[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an" : "a";
        return $"{article} {phrase}";
    }

    /// <summary>The option index on the authored scale, mapped to 0 (top), 1 (middle), 2 (bottom); -1 when absent/unknown.</summary>
    private static int Band(string value, string[] options)
    {
        var index = Array.FindIndex(options, option => string.Equals(option, value, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return -1;
        }

        if (index <= options.Length / 3)
        {
            return 0;
        }

        return index >= (options.Length * 2) / 3 ? 2 : 1;
    }
}
