using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
namespace DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

/// <summary>
/// EROTIC-ARC PHASE 3 (2026-12-02, EROTIC-ARC-PLAN Ãƒâ€šÃ‚Â§8 D2, final batch): THE OTHER TWENTY-FOUR ACTS OF THE LADDER.
/// <para>
/// <see cref="ActRegisterConverter"/> shipped the register mechanism against the six pivotal acts. Ãƒâ€šÃ‚Â§8 D2 puts the WHOLE
/// ladder in scope: every rung keeps its intensity band and its mechanical effects, and offers the three opposed
/// registers of the same act (<c>hesitant</c> / <c>hungry</c> / <c>performative</c>). This file is the remaining
/// twenty-four bases ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â the warm-ups (<c>gaze</c>, <c>hand-brush</c>, <c>hold</c>, <c>neck</c>, <c>touch.clothed</c>,
/// <c>bare-skin</c>, <c>undress</c>), the middle rungs (<c>breast</c>, <c>show.him</c>, <c>manual.*</c>, <c>oral.*</c>)
/// and the rest of the penetrative family (<c>bent-over</c>, <c>lap</c>, <c>legs-up</c>, <c>prone</c>, <c>pounding</c>,
/// <c>spoon</c>, <c>standing</c>, <c>wall</c>) ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â restated as spec rows so the variants can be emitted from a table
/// (D1: generated rows, no hand-written files).
/// </para>
/// <para>
/// <b>Where these values come from.</b> The <c>act.*</c> family has no converter (Ãƒâ€šÃ‚Â§13): the thirty entries are authored
/// pack files, so the base data cannot be read at convert time (the source database and <c>content/drama</c> are separate
/// inputs). Each row below is the published payload of its base ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â the willingness gate's base number, its rung
/// <c>code</c>, its <c>intimacy-step</c> effect, its mechanical deltas, its band, its relocation and exclusivity, its
/// tags, its six mechanics, its contract and its betrayal weight ÃƒÂ¢Ã¢â€šÂ¬Ã¢â‚¬Â copied verbatim from
/// <c>content/drama/Storylet/act.&lt;name&gt;.md</c>. The copy is the reviewable spec; a later edit to an authored base
/// does not silently change a variant.
/// </para>
/// <para>
/// <b>The one normalization.</b> The authored bases carry a cp1252-mojibake em dash (E2 80 94 read as three characters)
/// in their must-include clauses. The variants state the clean em dash, exactly as the eighteen variants already in
/// <see cref="ActRegisterConverter"/> do. Nothing else is reworded: every mechanical value is the base's own.
/// </para>
/// </summary>
public static partial class ActRegisterConverter
{
    /// <summary>
    /// The twenty-four bases this file adds to the six pivotal ones. Their variant ids follow the same rule
    /// (<see cref="ActRegisterConverter.EntryIdOf"/>): <c>act.touch.clothed.hesitant</c>, and so on.
    /// </summary>
    internal static readonly IReadOnlyList<BaseAct> RemainingBaseActs =
    [
        new("act.bare-skin",
            "act.bare-skin",
            GateBase: 40,
            NeedsWindow: false,
            Code: "2a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '2a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 10)",
                "add(agent(wife).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 5)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(2, 3),
            Relocation: null,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his palms flat on her bare waist, then her back, then lower; her hands under his shirt",
                Body: "skin to skin from the waist up, her top pushed up, his shirt open",
                Sound: "the catch in her breath at the first touch of his hands",
                Response: "she arches into his palms and stays there",
                Pacing: "slow mapping, one place then the next",
                StopHint: "before he takes anything off"),
            MustInclude:
            [
                "Hands on bare skin, and the map he makes of it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 15,
            BetrayalWhat: "his hands on her bare skin"),

        new("act.breast",
            "act.breast",
            GateBase: 44,
            NeedsWindow: false,
            Code: "2d",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '2d', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 11)",
                "add(agent(wife).affect.thrill, 5)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 6)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(2, 4),
            Relocation: null,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands and mouth on her breasts, her fingers in his hair",
                Body: "her back arched, her top gone, his mouth working at her",
                Sound: "her breathing going to pieces, a sound she tries to keep in",
                Response: "her hips shifting against nothing, her hands holding him there",
                Pacing: "one breast then the other, slow",
                StopHint: "before he goes lower"),
            MustInclude:
            [
                "Her breast bared and taken Ã¢â‚¬â€ his mouth, his hand, and what it makes her do.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 18,
            BetrayalWhat: "his mouth on her breast"),

        new("act.gaze",
            "act.gaze",
            GateBase: 18,
            NeedsWindow: false,
            Code: "1a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 6)",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 3)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 2),
            Relocation: null,
            ExclusivePair: false,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "nothing - her hands stay where they are",
                Body: "she does not move closer, she simply holds his eyes while the room goes on around them",
                Sound: "a breath she does not quite finish",
                Response: "he holds the look longer than he meant to",
                Pacing: "still, then one beat too long",
                StopHint: "before either of them speaks"),
            MustInclude:
            [
                "The look that lingers past comfort: held too long, and neither of them looks away. Nothing is "
                + "touched.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 5,
            BetrayalWhat: "looking too long"),

        new("act.grind.her",
            "act.grind.her",
            GateBase: 50,
            NeedsWindow: true,
            Code: "4c",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '4c', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 13)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 7)",
                "add(agent(other).affect.tension, 2)",
            ],
            Band: new IntensityBand(4, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands on her hips, or hers braced on his chest, keeping her over him",
                Body: "she is over him, naked, her pussy sliding up and down the length of his cock, slow then "
                    + "faster, and he is not inside her",
                Sound: "the wet drag of her, her breath breaking on every stroke",
                Response: "she comes grinding down on him and does not stop until it has her",
                Pacing: "steady, faster as she gets close, held through it",
                StopHint: "after she finishes and before he moves"),
            MustInclude:
            [
                "She grinds herself on his cock until she comes: her pussy sliding along him, bare, and he is not "
                + "inside her — what it does to her and the noise she makes at the end of it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 30,
            BetrayalWhat: "grinding herself on his cock"),

        new("act.hand-brush",
            "act.hand-brush",
            GateBase: 22,
            NeedsWindow: false,
            Code: "1b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 7)",
                "add(agent(wife).affect.thrill, 3)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 4)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 2),
            Relocation: null,
            ExclusivePair: false,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her fingertips along his forearm, a palm across his shoulder as she passes, and no apology",
                Body: "she stays in motion, half turned away, close enough that the touch is not an accident",
                Sound: "the room noise; neither of them says anything",
                Response: "he looks at where she touched him, then at her",
                Pacing: "one pass, once",
                StopHint: "when she has stepped away"),
            MustInclude:
            [
                "The deliberate hand brush: fingertips on her forearm, his palm on her shoulder, and it is not an "
                + "accident.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 5,
            BetrayalWhat: "his hand on her arm"),

        new("act.hold",
            "act.hold",
            GateBase: 28,
            NeedsWindow: false,
            Code: "1e",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1e', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 9)",
                "add(agent(wife).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 5)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 3),
            Relocation: null,
            ExclusivePair: false,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hand at her waist, hers at his elbow, the two of them fitted together where they stand",
                Body: "bodies pressed from hip to chest, still dressed, nothing else happening",
                Sound: "their breathing, and his voice low at her ear",
                Response: "she leans in without deciding to",
                Pacing: "slow, neither of them breaking it",
                StopHint: "while they are still only standing together"),
            MustInclude:
            [
                "His hand on her waist, hip or lower back, and their bodies pressed together with nothing else "
                + "happening yet.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 8,
            BetrayalWhat: "his hand on her waist"),

        new("act.manual.her",
            "act.manual.her",
            GateBase: 45,
            NeedsWindow: true,
            Code: "3b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '3b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 12)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 6)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(3, 4),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his fingers inside her, his thumb circling, his other hand holding her hip still",
                Body: "she is on her back or braced against him, her legs apart, her skirt up",
                Sound: "the wet of his fingers, her voice going high",
                Response: "she tightens round his fingers and pushes down onto them",
                Pacing: "slow to deep, then a rhythm she starts to meet",
                StopHint: "before she comes"),
            MustInclude:
            [
                "His hand between her legs Ã¢â‚¬â€ the wet of her, what he does there, and what it makes her say or do.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 35,
            BetrayalWhat: "his fingers inside her"),

        new("act.manual.him",
            "act.manual.him",
            GateBase: 45,
            NeedsWindow: true,
            Code: "3a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '3a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 12)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 6)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(3, 4),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hand wrapped round his shaft, grip firm and wet, thumb over the head on the upstroke, "
                + "wrist turning as she goes",
                Body: "she sits or kneels at his hip, close, her weight on one hip, her other hand braced on his "
                + "thigh",
                Sound: "the wet slide of her fist, his breath catching, the small noise at the back of his throat",
                Response: "he thickens in her hand, his hips move to meet her, his hand finds her hair or her "
                + "shoulder",
                Pacing: "slow to start, then steady, faster only when his hips ask for it",
                StopHint: "the moment he is close but not finished"),
            MustInclude:
            [
                "Her hand on his cock Ã¢â‚¬â€ opening him, taking him out, the stroke and what it does to him, in plain "
                + "words.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 40,
            BetrayalWhat: "her hand on his cock"),

        new("act.manual.mutual",
            "act.manual.mutual",
            GateBase: 50,
            NeedsWindow: true,
            Code: "3c",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '3c', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 13)",
                "add(agent(wife).affect.thrill, 6)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 7)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(3, 4),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hand round him and his hand between her legs at the same time, both of them working",
                Body: "face to face or side by side, close enough to breathe each other",
                Sound: "two sets of breathing going ragged, the wet sounds of both",
                Response: "she matches his pace and loses hers when he changes",
                Pacing: "matched at first, then racing each other",
                StopHint: "before either finishes"),
            MustInclude:
            [
                "Both hands at once Ã¢â‚¬â€ his between her legs while hers are on him.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 42,
            BetrayalWhat: "both hands at once"),

        new("act.neck",
            "act.neck",
            GateBase: 24,
            NeedsWindow: false,
            Code: "1d",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1d', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 8)",
                "add(agent(wife).affect.thrill, 4)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 4)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 2),
            Relocation: null,
            ExclusivePair: false,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hand in her hair, tilting her head away; her fingers at his shoulder",
                Body: "her neck open to him, her weight against the wall or his chest",
                Sound: "her breath catching each time his mouth moves",
                Response: "she shivers and does not pull away, her hips shifting",
                Pacing: "slow, one spot then the next",
                StopHint: "before he goes lower"),
            MustInclude:
            [
                "His mouth on her throat Ã¢â‚¬â€ jaw, neck, below the ear, and what it does to her.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 12,
            BetrayalWhat: "his mouth on her throat"),

        new("act.oral.her",
            "act.oral.her",
            GateBase: 55,
            NeedsWindow: true,
            Code: "5a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '5a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 14)",
                "add(agent(wife).affect.thrill, 7)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 7)",
                "add(agent(other).affect.tension, 2)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands on her thighs holding them open, hers in his hair",
                Body: "she is on her back, her hips lifted to his mouth, her knees over his shoulders",
                Sound: "the wet of his mouth, her voice coming apart",
                Response: "her hips move against his mouth and she stops trying to be quiet",
                Pacing: "slow and flat then harder, no hurry",
                StopHint: "before she comes"),
            MustInclude:
            [
                "His mouth on her Ã¢â‚¬â€ where it goes, what he does there, and what it makes her say.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 45,
            BetrayalWhat: "his mouth on her"),

        new("act.oral.him",
            "act.oral.him",
            GateBase: 55,
            NeedsWindow: true,
            Code: "5b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '5b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 14)",
                "add(agent(wife).affect.thrill, 7)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 7)",
                "add(agent(other).affect.tension, 2)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hand round the base of him, her mouth working the rest",
                Body: "she kneels or leans over him, her hair falling forward, one hand braced on his thigh",
                Sound: "the wet slide of her mouth, his breath going rough",
                Response: "his hand finds her hair and follows her rhythm without pushing",
                Pacing: "slow and deep, then quicker when he asks",
                StopHint: "the moment before he finishes"),
            MustInclude:
            [
                "Her mouth on his cock Ã¢â‚¬â€ taking him in, what she does with her tongue and her hand, and the sound of "
                + "it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 45,
            BetrayalWhat: "her mouth on his cock"),

        new("act.oral.mutual",
            "act.oral.mutual",
            GateBase: 58,
            NeedsWindow: true,
            Code: "6a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '6a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 15)",
                "add(agent(wife).affect.thrill, 7)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 2)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her mouth on him and his hands on her hips; his mouth finding her at the same time",
                Body: "one over the other, or both of them on their sides, mouths busy at once",
                Sound: "muffled sounds from both, breathing through it",
                Response: "she loses her rhythm when he finds the right place",
                Pacing: "messy, neither in charge",
                StopHint: "before either of them finishes"),
            MustInclude:
            [
                "Both mouths at once, and neither of them able to keep quiet.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 50,
            BetrayalWhat: "both mouths at once"),

        new("act.penetrative.bent-over",
            "act.penetrative.bent-over",
            GateBase: 67,
            NeedsWindow: true,
            Code: "7a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '7a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hands braced on the edge of the bed or the desk, his hands at her hips",
                Body: "she is on her feet, bent over, him behind her and inside her",
                Sound: "the furniture moving, her breath driven out of her",
                Response: "she looks back at him and then stops looking at anything",
                Pacing: "fast and steady",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Bent over the end of the bed or the desk, on her feet with her hands braced, him behind her: the act "
                + "named plainly, the rhythm and the noise of it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.lap",
            "act.penetrative.lap",
            GateBase: 72,
            NeedsWindow: true,
            Code: "8f",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8f', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her arms round his neck, his hands under her and at her back",
                Body: "her in his lap facing him, her legs round his waist, him inside her",
                Sound: "her breath at his mouth, the chair or the bed shifting",
                Response: "she rocks on him and holds his eyes",
                Pacing: "close and slow, then quick",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Her in his lap facing him, riding him close: the act named plainly, the rhythm and the noise of it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.legs-up",
            "act.penetrative.legs-up",
            GateBase: 68,
            NeedsWindow: true,
            Code: "8a",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8a', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands behind her knees pressing her legs back, hers gripping the sheets",
                Body: "her legs up and back, her hips tilted, him deep",
                Sound: "the bed, her breathing cut short",
                Response: "she gasps and cannot keep her eyes open",
                Pacing: "deep and slow, then quick",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Her legs up and back and him deep: the act named plainly, no fade and no cut away.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.pounding",
            "act.penetrative.pounding",
            GateBase: 74,
            NeedsWindow: true,
            Code: "8g",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8g', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 18)",
                "add(agent(wife).affect.thrill, 9)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 9)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands in her hair or pinning her hips; hers fisted in the sheets",
                Body: "whatever the position was, now it is just the two of them driving together",
                Sound: "the bed knocking the wall, her voice out of control, his breathing ragged",
                Response: "she comes and he does not stop",
                Pacing: "long and hard and fast, no let up",
                StopHint: "after he finishes"),
            MustInclude:
            [
                "He takes her long and hard, fast and deep - pounding into her until the bed knocks the wall and she "
                + "cannot keep quiet: the act named plainly, no fade and no cut away.",
                WillingParticipant,
                OneActPerBeat,
                // RULING C (2026-12-06): the act does not own a finish. Her climax may happen here and is recorded
                // (non-terminal); HIS finish is its own beat, written by the finish model.
                "This beat covers this act only: show the act; her climax may happen and is recorded, but do not write "
                + "his finish here - the finish is its own beat.",
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.prone",
            "act.penetrative.prone",
            GateBase: 65,
            NeedsWindow: true,
            Code: "8b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "her hands above her head or under her, his hands on the bed beside her shoulders",
                Body: "face down on the bed with his weight along her back and him inside her from behind",
                Sound: "muffled into the sheet, his breath at her ear",
                Response: "she lifts her hips as far as she can under him",
                Pacing: "slow, close, relentless",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "On her front, face down with her cheek on the sheet and his weight along her back, him inside her "
                + "from behind: the act named plainly, no fade and no cut away.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.spoon",
            "act.penetrative.spoon",
            GateBase: 70,
            NeedsWindow: true,
            Code: "8e",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8e', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hand on her hip and then between her legs; hers over his",
                Body: "both on their sides, him behind her, her leg lifted over his",
                Sound: "his breath at the back of her neck, the sheets",
                Response: "she presses back into him and lets him set it",
                Pacing: "slow and even, almost lazy",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Both on their sides, him behind her and inside her, slow: the act named plainly.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.standing",
            "act.penetrative.standing",
            GateBase: 66,
            NeedsWindow: true,
            Code: "7b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '7b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands under her thighs holding her up, her arms round his neck",
                Body: "she is lifted against the wall or held in his arms, her feet off the floor",
                Sound: "her breath at his ear, the wall taking the weight",
                Response: "she clings and moves with him as much as she can",
                Pacing: "slow because of the effort, then urgent",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Standing, her held up against him with her feet off the floor: the act named plainly, the rhythm and "
                + "the noise of it.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.penetrative.wall",
            "act.penetrative.wall",
            GateBase: 70,
            NeedsWindow: true,
            Code: "8c",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '8c', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 16)",
                "add(agent(wife).affect.thrill, 8)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 8)",
                "add(agent(other).affect.tension, 1)",
            ],
            Band: new IntensityBand(5, 5),
            Relocation: StoryletRelocations.PrivateIfNeeded,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands under her thigh and at her hip; hers braced on his shoulders",
                Body: "her back to the wall, one leg up over his arm, him standing into her",
                Sound: "the wall, her sharp breath, the room very close",
                Response: "she hooks her heel behind him and pulls him deeper",
                Pacing: "short fast strokes",
                StopHint: "before he finishes"),
            MustInclude:
            [
                "Standing with her back to a wall and her leg up, him inside her.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 80,
            BetrayalWhat: "him inside her"),

        new("act.show.him",
            "act.show.him",
            GateBase: 30,
            NeedsWindow: false,
            Code: "2c",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '2c', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "fact('displayed', {a: other, b: wife, what: 'cock', deniability: 'unmistakable', aim: 'direct'}, "
                + "channel: 'Private')",
                "add(agent(wife).affect.arousal, 10)",
                "add(agent(wife).affect.thrill, 7)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 6)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(2, 3),
            Relocation: null,
            ExclusivePair: true,
            Tags: ["agenda:pursue", "content:om", "display-answer", "ladder"],
            Mechanics: new StoryletMechanics(
                Hands: "his hand wrapped round himself, slow and deliberate; hers flat on her own thigh, then not on "
                + "her thigh",
                Body: "his cock out and hard in his hand, her eyes on it, her own hand sliding down between her legs "
                + "if she takes the invitation",
                Sound: "the wet sound of his fist, her breathing changing, the small noise she makes when she touches "
                + "herself",
                Response: "she watches him stroke it, and her hand or her mouth goes to him when she has looked long "
                + "enough",
                Pacing: "his hand setting the pace, hers following it",
                StopHint: "the moment before she takes him in her hand or her mouth"),
            MustInclude:
            [
                "He takes his cock out for her and lets her look: he strokes it while she watches, and she may touch "
                + "herself, put her hand to him, or take him in her mouth.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 18,
            BetrayalWhat: "his cock out for her",
            ExtraPresenceGate: "(exists(fact('displayed', {a: wife, b: other, what: 'flash.pussy'})) or "
                + "exists(fact('displayed', {a: wife, b: other, what: 'upskirt.showpussy'})))",
            IntentionPath: "agent(other).affect.arousal", Initiator: "other"),

        new("act.touch.clothed",
            "act.touch.clothed",
            GateBase: 32,
            NeedsWindow: false,
            Code: "1f",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '1f', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 10)",
                "add(agent(wife).affect.thrill, 5)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 5)",
                "add(agent(other).affect.tension, 4)",
            ],
            Band: new IntensityBand(1, 3),
            Relocation: null,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hand cupping her through the fabric, his thumb finding the shape of her",
                Body: "she stands or sits with her thighs apart enough to let him, still dressed",
                Sound: "her breath going shallow, the rustle of cloth",
                Response: "her hips tilt into his hand without her deciding to",
                Pacing: "light then firmer, staying where it is",
                StopHint: "before anything comes off"),
            MustInclude:
            [
                "Hands on each other through clothing Ã¢â‚¬â€ her breast or her arse cupped, her palm flat on the front of "
                + "his trousers, the shape felt through the cloth.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 10,
            BetrayalWhat: "his hands on her through her clothes"),

        new("act.undress",
            "act.undress",
            GateBase: 42,
            // CIRCUMSTANCE (2026-12-03): the undress act needs the window, not the bedroom. The living-room is legal
            // when the pair are ALONE (everyone in bed) or covered; with people around, the window is closed.
            NeedsWindow: true,
            Code: "2b",
            IntimacyStep: "fact('intimacy-step', {a: wife, b: other, code: '2b', scene: world.scene.number}, channel: 'Private')",
            Effects:
            [
                "add(agent(wife).affect.arousal, 10)",
                "add(agent(wife).affect.thrill, 5)",
                "add(agent(wife).affect.tension, 3)",
                "add(agent(wife).disposition.boundaryFirmness, -0.5)",
                "add(agent(other).affect.arousal, 5)",
                "add(agent(other).affect.tension, 3)",
            ],
            Band: new IntensityBand(2, 3),
            Relocation: null,
            ExclusivePair: true,
            Tags: BaseTags,
            Mechanics: new StoryletMechanics(
                Hands: "his hands at the buttons, hers at his belt; the clothes coming away between them",
                Body: "she lets him undress her and does not cover herself after",
                Sound: "the buttons, the zip, her breathing in the quiet",
                Response: "she stands still and lets him look",
                Pacing: "unhurried, one garment at a time",
                StopHint: "when they are both undressed"),
            MustInclude:
            [
                "Buttons, straps and hooks giving way under his fingers, and what is under them.",
                WillingParticipant,
                OneActPerBeat,
            ],
            BaseMustNot,
            BaseStopCondition,
            BetrayalGravity: 15,
            BetrayalWhat: "undressing for him",
            ExtraWindowGate: "alone(wife, other)"),
    ];
}
