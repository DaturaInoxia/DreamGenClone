SELECT p.Id, p.PromptStyle, p.Status, p.Pov, substr(p.OutputPrompt, 1, 4000) AS PromptHead
FROM SceneImagePrompts p
WHERE p.ProductionGroupId = '38609edb-a585-4f99-8018-27f4baa0a789'
ORDER BY p.CreatedUtc DESC
LIMIT 2;