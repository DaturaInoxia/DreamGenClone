-- Proof that no image carries a model tag made of a registered model's ROW ID.
--
-- A model tag's value must be the model's registered DISPLAY NAME — the label an operator picks and searches for.
-- A GUID-shaped value is the registration's row id: provenance that finds nothing. Both tag stores are checked
-- (the asset library and the app's own rendered images) because either can be edited by hand, and the same axis has
-- to mean the same thing in both.
--
-- Expected result: no rows. A GUID left here is a tag the repair file does not know how to name — inspect the
-- image's ModelSnapshotJson and either extend that file's mapping or leave the tag as recorded.
--
-- Run with: helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/fix-image-model-tag-display-name-verify.sql
SELECT store, Id AS ImageId, tag AS ModelTag
FROM (
    SELECT 'SceneAssetImages' AS store, image.Id AS Id, json_each.value AS tag
    FROM SceneAssetImages AS image, json_each(image.TagsJson)
    WHERE json_valid(image.TagsJson)

    UNION ALL

    SELECT 'SceneImages' AS store, image.Id AS Id, json_each.value AS tag
    FROM SceneImages AS image, json_each(image.TagsJson)
    WHERE json_valid(image.TagsJson)
)
WHERE tag LIKE 'model:%'
  -- A GUID with or without its dashes: 32 hex characters once the separators are removed.
  AND length(replace(substr(tag, 7), '-', '')) = 32
  AND lower(replace(substr(tag, 7), '-', '')) NOT GLOB '*[^0-9a-f]*';
