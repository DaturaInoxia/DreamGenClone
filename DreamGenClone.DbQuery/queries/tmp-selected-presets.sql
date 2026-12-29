-- One-off: the Descriptions of the presets the session's genesis seed selected.
SELECT EntryId, Version, Status, Description
FROM DramaCatalogEntries
WHERE Kind = 'CharacterPreset'
  AND EntryId IN ('wife.uninhibited', 'om.dominant', 'husband.observer',
                  'sexself.voyeur', 'sexself.high-libido', 'sexself.balanced',
                  'bg.guest', 'bg.reveller', 'bg.host', 'bg.observant-friend')
  AND Status = 'Active'
ORDER BY EntryId;