-- One-off: the pinned CharacterDefinition payloads' preset option pools (personality + sexualSelf).
SELECT EntryId, Version,
       json_extract(PayloadJson, '$.presets.personality.options') AS PersonalityOptions,
       json_extract(PayloadJson, '$.presets.sexualSelf.options')  AS SexualSelfOptions
FROM DramaCatalogEntries
WHERE Kind = 'CharacterDefinition'
  AND ((EntryId = 'char.becky' AND Version = 10)
    OR (EntryId = 'char.dean' AND Version = 6)
    OR (EntryId = 'char.party-husband' AND Version = 5)
    OR (EntryId = 'char.guest-1' AND Version = 4)
    OR (EntryId = 'char.guest-3' AND Version = 4)
    OR (EntryId = 'char.host' AND Version = 4))
ORDER BY EntryId;