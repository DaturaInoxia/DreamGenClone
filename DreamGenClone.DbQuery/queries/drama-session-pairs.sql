-- Setup pairs/couples and the genesis seed mode for a session.
SELECT json_extract(ResolvedSetupJson,'$.pairs') AS pairs, json_extract(ResolvedSetupJson,'$.couples') AS couples FROM DramaSessions WHERE SessionId='{{id}}';
