using DreamGenClone.Domain.RolePlay;

namespace DreamGenClone.Application.RolePlay;

public interface ICharacterAppearanceVersionRepository
{
    Task<CharacterBodyProfileVersion?> GetBodyProfileAsync(string id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CharacterBodyProfileVersion>> ListBodyProfilesAsync(string characterProfileId, CancellationToken cancellationToken = default);
    Task<CharacterBodyProfileVersion?> GetLatestApprovedBodyProfileAsync(string characterProfileId, CancellationToken cancellationToken = default);
    Task<CharacterBodyProfileVersion> CreateBodyProfileDraftAsync(CharacterBodyProfileVersion version, CancellationToken cancellationToken = default);
    Task AddBodyAssetBindingAsync(CharacterBodyAssetBinding binding, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CharacterBodyAssetBinding>> ListBodyAssetBindingsAsync(string bodyProfileVersionId, CancellationToken cancellationToken = default);
    Task<CharacterBodyProfileVersion> ApproveBodyProfileAsync(string id, string descriptorSnapshotJson, CancellationToken cancellationToken = default);
    Task<CharacterBodyProfileVersion> SupersedeBodyProfileAsync(string id, CancellationToken cancellationToken = default);
    Task DeleteBodyProfileAsync(string id, CancellationToken cancellationToken = default);
}