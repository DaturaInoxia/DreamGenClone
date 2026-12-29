-- One-off: the pinned CharacterDefinition payloads' description fields (the text the CHARACTERS block renders).
SELECT EntryId, Version,
       json_extract(PayloadJson, '$.description')  AS PayloadDescription,
       json_extract(PayloadJson, '$.voice')        AS Voice,
       json_extract(PayloadJson, '$.identity.ref') AS IdentityRef
FROM DramaCatalogEntries
WHERE Kind = 'CharacterDefinition'
  AND ((EntryId = 'char.becky' AND Version = 10)
    OR (EntryId = 'char.dean' AND Version = 6)
    OR (EntryId = 'char.party-husband' AND Version = 5)
    OR (EntryId = 'char.sam' AND Version = 5))
ORDER BY EntryId;