-- One-off: every version of the pinned CharacterDefinition/CharacterPreset entries, with their descriptions.
SELECT Kind, EntryId, Version, Status, Origin, Title, Description
FROM DramaCatalogEntries
WHERE Kind IN ('CharacterDefinition', 'CharacterPreset')
  AND EntryId IN ('char.becky', 'char.dean', 'char.sam', 'char.party-husband',
                  'husband.watchful', 'husband.observer', 'om.charmer', 'om.nice-guy',
                  'sexself.high-libido', 'sexself.balanced', 'bg.guest', 'bg.host',
                  'bg.observant-friend', 'bg.reveller')
ORDER BY Kind, EntryId, Version;