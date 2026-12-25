-- Session defaults (genesisMode) from ResolvedSetupJson and the session SettingsJson.
SELECT json_extract(ResolvedSetupJson,'$.sessionDefaults') AS setupDefaults, json_extract(SettingsJson,'$.sessionDefaults') AS settingsDefaults, json_extract(SettingsJson,'$.genesisMode') AS settingsGenesisMode FROM DramaSessions WHERE SessionId='{{id}}';
