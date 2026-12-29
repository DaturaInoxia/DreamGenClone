using DreamGenClone.Domain.RolePlay.Drama.Journal;

namespace DreamGenClone.Domain.RolePlay.Drama.Extraction;

/// <summary>Advisory public passages remain readable prose, but cannot earn new facts or confirm a check.</summary>
public static class LiteraryEvidence
{
    public static string WithoutPassages(string scene, IReadOnlyList<string> passages)
    {
        var characters = scene.ToCharArray();
        foreach (var passage in passages.Distinct(StringComparer.Ordinal))
        {
            if (string.IsNullOrWhiteSpace(passage))
                throw new DramaConfigurationException("DRAMA-CFG-002", "Literary evidence requires a non-empty rendered passage.");
            var index = scene.IndexOf(passage, StringComparison.Ordinal);
            if (index < 0 || index != scene.LastIndexOf(passage, StringComparison.Ordinal))
                throw new DramaConfigurationException("DRAMA-CFG-002", "Literary evidence must identify one exact passage in the current scene.");
            Array.Fill(characters, ' ', index, passage.Length);
        }
        return new string(characters);
    }

    public static IReadOnlyList<ExtractedFact> KeepNewFacts(
        IReadOnlyList<ExtractedFact> facts,
        IReadOnlyList<string> passages,
        List<ExtractionDiscard> discards,
        string newSceneText)
    {
        var kept = new List<ExtractedFact>(facts.Count);
        foreach (var fact in facts)
        {
            if (passages.Count > 0
                && string.Equals(fact.Channel, FactChannels.Public, StringComparison.Ordinal)
                && (!ProseClaimGrounding.IsGrounded(newSceneText, fact.EvidenceSpan)
                    || passages.Any(passage => passage.Contains(fact.EvidenceSpan, StringComparison.OrdinalIgnoreCase)
                        || fact.EvidenceSpan.Contains(passage, StringComparison.OrdinalIgnoreCase))))
            {
                discards.Add(new ExtractionDiscard(
                    null, fact.AgentId, fact.FactTypeId,
                    "DRAMA-EXT-004: advisory-pass public evidence is literary or absent from the new scene; "
                    + "no new event or planned outcome credit."));
            }
            else
            {
                kept.Add(fact);
            }
        }
        return kept;
    }
}
