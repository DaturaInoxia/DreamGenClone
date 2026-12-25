-- Cast presets, pairs/couples and origins from ResolvedSetupJson.
SELECT json_extract(ResolvedSetupJson,'$.cast') AS cast, json_extract(ResolvedSetupJson,'$.pairs') AS pairs, json_extract(ResolvedSetupJson,'$.couples') AS couples, json_extract(ResolvedSetupJson,'$.arrangement') AS arrangement FROM DramaSessions WHERE SessionId='{{id}}';
