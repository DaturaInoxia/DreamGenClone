-- The model tag is the model's registered DISPLAY NAME — the label the operator picks in Model Manager, e.g.
-- "Qwen-Image-2.1 Noct Q Uncensored (Local ComfyUI)" — normalized the way every tag value is.
--
-- Two earlier spellings are on image rows. Both named the model, but neither is the word the model is CALLED by,
-- so a search for the model could not find its images:
--   * RegisteredModels.Id  — a GUID. Written before 2026-11-15; found live on the asset review page as
--                            "model 5c7e1a90 8b3d 4f42 9a61 2d8e7f3c4b19": provenance that finds nothing.
--   * ModelIdentifier      — a checkpoint FILE name ("noctQUncensored…safetensors"). Written between the two
--                            fixes, 2026-11-15, and no more searchable by the registered name than the GUID.
-- The completion step now writes the display name, so this file exists only to re-point the rows the earlier
-- writers left behind. Re-runnable: it matches an old spelling, so a row already carrying the display name is
-- untouched, and the guard below stops a row from ending up with the same model twice.
--
-- The mapping is per registered model. Each old spelling names exactly ONE model (a registration id and a
-- checkpoint file are both unique to it), so a replacement cannot relabel an image as a model it did not use.
-- A GUID is additionally confirmed against the image's own ModelSnapshotJson, so a hand-typed GUID-shaped tag is
-- never renamed on the strength of a guess — it is reported by the inventory instead.
--
-- Left alone on purpose: a model tag matching none of the spellings below (a model whose registration was since
-- deleted, or a hand-typed tag). A repair must not invent which checkpoint made a picture.
--
-- Expected result — the model axis carries only display-name tags:
--   model:qwen-image-2-1-noct-q-uncensored-local-comfyui
--   model:qwen-image-2-1-local-comfyui
--   model:krea-2-turbo-local-comfyui
--   model:flux-1-dev-fp8-local-comfyui
--
-- Run with: helpers/dbq.ps1 sql DreamGenClone.DbQuery/queries/fix-image-model-tag-display-name.sql
-- Then check with: ...-verify.sql (no GUID-shaped model tag may remain).
UPDATE SceneAssetImages
SET TagsJson = replace(
        TagsJson,
        '"model:' || mapping.old_tag_value || '"',
        '"model:' || mapping.new_tag_value || '"')
FROM (
    -- registered row id -> display-name tag (confirmed by the image's own snapshot)
    SELECT '5c7e1a90-8b3d-4f42-9a61-2d8e7f3c4b19' AS old_tag_value,
           'qwen-image-2-1-noct-q-uncensored-local-comfyui' AS new_tag_value,
           'noctQUncensoredRealismBuiltOn_v40Base_3260131.safetensors' AS snapshot_identifier
    UNION ALL
    -- checkpoint identifier -> display-name tag (the tag itself is the evidence)
    SELECT 'noctquncensoredrealismbuilton-v40base-3260131-safetensors',
           'qwen-image-2-1-noct-q-uncensored-local-comfyui', NULL
    UNION ALL
    SELECT 'qwen-image-2-1-int8-convrot-safetensors',
           'qwen-image-2-1-local-comfyui', NULL
    UNION ALL
    SELECT 'krea2-turbo-fp8-scaled-safetensors',
           'krea-2-turbo-local-comfyui', NULL
    UNION ALL
    SELECT 'flux1-dev-fp8-safetensors',
           'flux-1-dev-fp8-local-comfyui', NULL
) AS mapping
WHERE SceneAssetImages.TagsJson LIKE '%"model:' || mapping.old_tag_value || '"%'
  AND (mapping.snapshot_identifier IS NULL
       OR json_extract(SceneAssetImages.ModelSnapshotJson, '$.modelIdentifier') = mapping.snapshot_identifier)
  AND SceneAssetImages.TagsJson NOT LIKE '%"model:' || mapping.new_tag_value || '"%';
