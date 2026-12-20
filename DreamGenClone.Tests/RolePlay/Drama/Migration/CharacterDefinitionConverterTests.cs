using System.Text.Json;
using DreamGenClone.Domain.RolePlay.Drama;
using DreamGenClone.Domain.RolePlay.Drama.Catalog.Payloads;
using DreamGenClone.Domain.RolePlay.Drama.State;
using DreamGenClone.Infrastructure.RolePlay.Drama.Catalog;
using DreamGenClone.Infrastructure.RolePlay.Drama.Migration;

namespace DreamGenClone.Tests.RolePlay.Drama.Migration;

/// <summary>
/// The <c>CharacterDefinition</c> converter carries the scenario row's authored description, physical attributes, and
/// base stats. Identity is the scenario character <c>Id</c> the setup's cast member names in its <c>agentId</c> — never
/// the display name, which the editor can duplicate. These tests pin that, the fail-fast cases, and the valid
/// no-authored-material cases (background cast, or a principal whose entry has no description).
/// </summary>
public sealed class CharacterDefinitionConverterTests
{
    private const string ScenarioId = "a3f6e87d-a6b0-4161-9888-efec7db35039";
    private const string CharacterDefinitionConverterScenario = ScenarioId;
    private const string BeckyAgent = "4a3e7417-119a-4a86-a1b0-2284f9032d0b";
    private const string DeanAgent = "a9e0782a-137e-4016-8e9c-d99fdc16a94e";
    private const string KenAgent = "e5043e83-e414-4ced-9f79-239623df0ab3";

    [Fact]
    public async Task ConvertsPrincipalCastById_WhenTwoCharactersShareTheSameName()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            // Two entries are both named Ken (and share the persona template). The cast's husband is e5043e83, so only
            // that entry's material may reach char.party-husband. Matching by name would be ambiguous; matching by id
            // is deterministic.
            await InsertScenarioAsync(db, JsonSerializer.Serialize(new
            {
                Id = ScenarioId,
                Name = "The Party",
                Characters = new object[]
                {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                    new
                    {
                        Id = BeckyAgent,
                        Name = "Becky",
                        TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed",
                        Description = "Becky's authored description.",
                        PhysicalAttributes = Physical("50", "Blue"),
                        BaseStats = Stats(40, 85, 45, 95, 80),
                    },
                    new
                    {
                        Id = DeanAgent,
                        Name = "Dean",
                        TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed",
                        Description = "Dean's authored description.",
                        PhysicalAttributes = Physical("45", "Green"),
                        BaseStats = Stats(70, 85, 90, 15, 90),
                    },
                    new
                    {
                        Id = KenAgent,
                        Name = "Ken",
                        TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71",
                        Description = "The cast husband's authored description.",
                        PhysicalAttributes = Physical("51", "Blue"),
                        BaseStats = Stats(80, 35, 55, 65, 50),
                    },
                    new
                    {
                        Id = "c3246c33-b3d2-4e24-9bfb-3fdd81f24aba",
                        Name = "Ken",
                        TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71",
                        Description = "A duplicate that must not be used.",
                        PhysicalAttributes = Physical("99", "Red"),
                        BaseStats = Stats(1, 2, 3, 4, 5),
                    },
                },
            }));

            var husband = await ConvertAsync(db, "char.party-husband");

            Assert.Equal("The cast husband's authored description.", husband.Description);
            Assert.NotNull(husband.PhysicalAttributes);
            Assert.Equal("51", husband.PhysicalAttributes!.Age);
            Assert.Equal("Blue", husband.PhysicalAttributes.EyeColour);
            Assert.NotNull(husband.BaseStats);
            Assert.Equal(80, husband.BaseStats!.Desire);
            Assert.Equal(35, husband.BaseStats.Restraint);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task EveryConvertedCharacter_CarriesItsAuthoredSpeechProfile()
    {
        // D-437 (§0 rulings 2-4): the migrated cast's profiles are authored in the generator source and emitted with
        // the payload — the same template across scenarios carries the same range, and the quiet/bold extremes are the
        // authored data the planner reads.
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await InsertScenarioAsync(db, JsonSerializer.Serialize(new
            {
                Id = ScenarioId,
                Name = "The Party",
                Characters = new object[]
                {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                    new
                    {
                        Id = BeckyAgent,
                        Name = "Becky",
                        TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed",
                        Description = "Becky's authored description.",
                    },
                    new
                    {
                        Id = KenAgent,
                        Name = "Ken",
                        TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71",
                        Description = "The cast husband's authored description.",
                    },
                    new
                    {
                        Id = DeanAgent,
                        Name = "Dean",
                        TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed",
                        Description = "Dean's authored description.",
                    },
                },
            }));

            var becky = await ConvertAsync(db, "char.becky");
            var dean = await ConvertAsync(db, "char.dean");

            Assert.NotNull(becky.SpeechProfile);
            Assert.Equal(0, becky.SpeechProfile!.VocalMin);
            Assert.Equal(3, becky.SpeechProfile.VocalMax);
            Assert.Equal(2, becky.SpeechProfile.ExplicitMax);
            Assert.Equal(SpeechHusbandReference.Mention, becky.SpeechProfile.Husband);

            Assert.NotNull(dean.SpeechProfile);
            Assert.Equal(5, dean.SpeechProfile!.VocalMax);
            Assert.Equal(3, dean.SpeechProfile.ExplicitMax);
            Assert.Equal(SpeechHusbandReference.Compare, dean.SpeechProfile.Husband);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task PrincipalWithoutDescriptionPhysicalAttributesOrBaseStats_StillConverts()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            // The entry exists and is the cast's own id, but the scenario author left the descriptive fields out. That
            // is a valid entry: the fields stay null and conversion does not fail fast.
            await InsertScenarioAsync(db, JsonSerializer.Serialize(new
            {
                Id = ScenarioId,
                Name = "The Party",
                Characters = new object[]
                {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                    new
                    {
                        Id = BeckyAgent,
                        Name = "Becky",
                        TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed",
                        Description = "Becky's authored description.",
                        PhysicalAttributes = Physical("50", "Blue"),
                        BaseStats = Stats(40, 85, 45, 95, 80),
                    },
                    new
                    {
                        Id = DeanAgent,
                        Name = "Dean",
                        TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed",
                        Description = "Dean's authored description.",
                        PhysicalAttributes = Physical("45", "Green"),
                        BaseStats = Stats(70, 85, 90, 15, 90),
                    },
                    new
                    {
                        Id = KenAgent,
                        Name = "Ken",
                        TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71",
                    },
                },
            }));

            var entries = await RunAsync(db);
            var husband = Payload(entries, "char.party-husband");

            Assert.Null(husband.Description);
            Assert.Null(husband.PhysicalAttributes);
            Assert.Null(husband.BaseStats);

            // The generated background cast has no scenario entry at all, and is equally valid with all three null.
            foreach (var background in new[] { "char.host", "char.guest-1", "char.guest-2", "char.guest-3" })
            {
                var definition = Payload(entries, background);
                Assert.Null(definition.Description);
                Assert.Null(definition.PhysicalAttributes);
                Assert.Null(definition.BaseStats);
            }
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task PrincipalIdWithNoScenarioCharacter_IsDramaConfiguration002()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await InsertScenarioAsync(db, JsonSerializer.Serialize(new
            {
                Id = ScenarioId,
                Name = "The Party",
                Characters = new object[]
                {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                    new { Id = BeckyAgent, Name = "Becky", TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed" },
                    new { Id = DeanAgent, Name = "Dean", TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed" },
                },
            }));

            var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() => RunAsync(db));

            Assert.Equal("DRAMA-CFG-002", exception.Code);
            Assert.Contains(KenAgent, exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    /// <summary>
    /// A registered scenario whose row is absent must stay a named fail-fast error. Production conversion passes every
    /// registered spec, so a fixture that seeds only one scenario row is not a licence to skip the others: this is the
    /// exact regression the whole-pack <c>ConvertRunner</c> test hit. Both conversions that read the row carry the
    /// guarantee and must name the missing id.
    /// </summary>
    [Fact]
    public async Task MissingScenarioRow_IsDramaConfiguration002NamingTheId()
    {
        const string missingScenarioId = ScenarioSetupConverter.CampgroundScenarioId;

        await using var db = await MigrationTestDb.CreateAsync();
        try
        {
            await using var connection = db.OpenConnection();
            await connection.OpenAsync();

            // CharacterDefinition is the first conversion that reads the scenario row.
            var characterError = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => CharacterDefinitionConverter.ConvertAsync(
                    connection,
                    [missingScenarioId],
                    CancellationToken.None));

            Assert.Equal("DRAMA-CFG-002", characterError.Code);
            Assert.Contains(missingScenarioId, characterError.Message, StringComparison.Ordinal);
            Assert.Contains("was not found", characterError.Message, StringComparison.Ordinal);

            // ScenarioSetup derives cast, locations, opening and premise from the same row; it must fail the same way.
            var setupError = await Assert.ThrowsAsync<DramaConfigurationException>(
                () => ScenarioSetupConverter.ConvertAsync(
                    connection,
                    [missingScenarioId],
                    CancellationToken.None));

            Assert.Equal("DRAMA-CFG-002", setupError.Code);
            Assert.Contains(missingScenarioId, setupError.Message, StringComparison.Ordinal);
            Assert.Contains("was not found", setupError.Message, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task DuplicateScenarioCharacterId_IsDramaConfiguration002()
    {
        var db = await MigrationTestDb.CreateAsync();
        try
        {
            await InsertScenarioAsync(db, JsonSerializer.Serialize(new
            {
                Id = ScenarioId,
                Name = "The Party",
                Characters = new object[]
                {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                    new { Id = BeckyAgent, Name = "Becky", TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed" },
                    new { Id = DeanAgent, Name = "Dean", TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed" },
                    new { Id = KenAgent, Name = "Ken", TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71" },
                    new { Id = KenAgent, Name = "Ken again", TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71" },
                },
            }));

            var exception = await Assert.ThrowsAsync<DramaConfigurationException>(() => RunAsync(db));

            Assert.Equal("DRAMA-CFG-002", exception.Code);
            Assert.Contains("exactly one", exception.Message, StringComparison.Ordinal);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public async Task ConvertsTheCampgroundCastFromItsOwnScenarioRow()
    {
        const string campgroundId = ScenarioSetupConverter.CampgroundScenarioId;
        const string beckyId = "f58f959a-8050-4388-a219-99d2df3446a1";
        const string kenId = "55ed2a0a-e77e-4d5c-aed1-e5aea5d75345";
        const string deanId = "faee1ec0-1cf3-459e-97d2-ad59717c41ba";

        await using var db = await MigrationTestDb.CreateAsync();
        try
        {
            await InsertScenarioAsync(db, campgroundId, "Campground Intimacy", JsonSerializer.Serialize(new
            {
                Id = campgroundId,
                Name = "Campground Intimacy",
                Characters = new object[]
                {
                    // E1 (2026-12-01): Sam is a proper Party character, so the converter's Party specs include him.
                    new
                    {
                        Id = "28d673b0-88ce-4932-a99e-65c5b4957412",
                        Name = "Sam",
                        Role = "OtherMan",
                        TemplateId = "4684be8f-73d4-4599-bd9b-3369eddba7d3",
                        Description = "Sam's authored description.",
                    },
                    new
                    {
                        Id = beckyId,
                        Name = "Becky",
                        Role = "Wife",
                        TemplateId = "de351eb3-69d3-421a-a762-79ae8ee183ed",
                        Description = "Becky at the campground.",
                        PhysicalAttributes = Physical("50", "Blue"),
                        BaseStats = Stats(40, 85, 45, 95, 80),
                    },
                    new
                    {
                        Id = kenId,
                        Name = "Ken",
                        Role = "Husband",
                        TemplateId = "51923303-fe6a-4e65-a657-bfa1b5995f71",
                        Description = "Ken at the campground.",
                        PhysicalAttributes = Physical("51", "Blue"),
                        BaseStats = Stats(80, 35, 55, 65, 50),
                    },
                    new
                    {
                        Id = deanId,
                        Name = "Dean",
                        Role = "OtherMan",
                        TemplateId = "a4894571-2513-4063-9e16-ef8c4f8134ed",
                        Description = "Dean at the campground.",
                        PhysicalAttributes = Physical("45", "Green"),
                        BaseStats = Stats(70, 85, 90, 15, 90),
                    },
                },
            }));

            await using var connection = db.OpenConnection();
            await connection.OpenAsync();
            var entries = await CharacterDefinitionConverter.ConvertAsync(
                connection,
                [campgroundId],
                CancellationToken.None);

            var ken = Payload(entries, "char.campground-ken");
            Assert.Equal("Ken at the campground.", ken.Description);
            Assert.Equal("51", ken.PhysicalAttributes!.Age);
            Assert.Equal(80, ken.BaseStats!.Desire);
            Assert.Equal("Quiet, easy-going, and slow to notice.", ken.Voice);
            Assert.Contains(ken.Presets.Personality.Options, option => option.PresetId == "husband.oblivious");

            var host = Payload(entries, "char.campground-host");
            Assert.Null(host.Description);
            Assert.Null(host.PhysicalAttributes);
            Assert.Null(host.BaseStats);
        }
        finally
        {
            await db.DisposeAsync();
        }
    }

    private static Dictionary<string, object?> Physical(string age, string eyeColour)
        => new(StringComparer.Ordinal)
        {
            ["Age"] = age,
            ["EyeColour"] = eyeColour,
            ["HairColour"] = "Brown",
        };

    private static object Stats(int desire, int restraint, int dominance, int loyalty, int selfRespect)
        => new
        {
            Desire = desire,
            Restraint = restraint,
            Dominance = dominance,
            Loyalty = loyalty,
            SelfRespect = selfRespect,
        };

    private static async Task InsertScenarioAsync(MigrationTestDb db, string payloadJson)
        => await InsertScenarioAsync(db, ScenarioId, "The Party", payloadJson);

    private static async Task InsertScenarioAsync(MigrationTestDb db, string scenarioId, string name, string payloadJson)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO Scenarios (Id, Name, PayloadJson, UpdatedUtc) VALUES ($id, $name, $payload, $now);";
        command.Parameters.AddWithValue("$id", scenarioId);
        command.Parameters.AddWithValue("$name", name);
        command.Parameters.AddWithValue("$payload", payloadJson);
        command.Parameters.AddWithValue("$now", "2026-11-03T00:00:00Z");
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<IReadOnlyList<ContentPackEntry>> RunAsync(MigrationTestDb db)
    {
        await using var connection = db.OpenConnection();
        await connection.OpenAsync();
        return await CharacterDefinitionConverter.ConvertAsync(
            connection,
            [CharacterDefinitionConverterScenario],
            CancellationToken.None);
    }

    private static async Task<CharacterDefinition> ConvertAsync(MigrationTestDb db, string entryId)
        => Payload(await RunAsync(db), entryId);

    private static CharacterDefinition Payload(
        IReadOnlyList<ContentPackEntry> entries,
        string entryId)
    {
        var entry = entries.Single(candidate => string.Equals(candidate.EntryId, entryId, StringComparison.Ordinal));
        return JsonSerializer.Deserialize<CharacterDefinition>(entry.PayloadJson, DramaJson.Options)
            ?? throw new InvalidOperationException($"'{entryId}' did not deserialize.");
    }
}
