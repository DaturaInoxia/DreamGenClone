-- D-576/577/578/579: verify the seeded catalog carries the corrected content ({{id}} unused).
SELECT Kind, EntryId, PackVersion,
       CASE
         WHEN EntryId = 'overheard' THEN (PayloadJson LIKE '%Ken''s name%')
         WHEN EntryId = 'act-closed' THEN (PayloadJson LIKE '%a different act replaced it%')
         WHEN EntryId LIKE 'act.grind.%other%' THEN (PayloadJson LIKE '%grinding her on him%' OR PayloadJson LIKE '%grinding naked against her%' OR PayloadJson LIKE '%grinding against her clothed%')
         ELSE NULL
       END AS CarriesCorrection
FROM DramaCatalogEntries
WHERE EntryId IN (
  'act.grind.her.other','act.grind.her.other.hesitant','act.grind.her.other.hungry','act.grind.her.other.performative',
  'act.grind.bare.other','act.grind.bare.other.hesitant','act.grind.bare.other.hungry','act.grind.bare.other.performative',
  'act.grind.through-cloth.other','act.grind.through-cloth.other.hesitant','act.grind.through-cloth.other.hungry','act.grind.through-cloth.other.performative',
  'overheard','act-closed')
ORDER BY Kind, EntryId;
