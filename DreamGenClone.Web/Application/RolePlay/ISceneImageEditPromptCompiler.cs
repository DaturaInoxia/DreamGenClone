using System.Text.Json;
using DreamGenClone.Domain.RolePlay;
using DreamGenClone.Web.Application.RolePlay.Editing;

namespace DreamGenClone.Web.Application.RolePlay;

public sealed record SceneImageEditCompilerContext(
    string RawIntent,
    IReadOnlyList<string> ClarificationHistory,
    MediaEditRegionOperation? Region = null,
    MediaEditOutpaintOperation? Outpaint = null);

public sealed record SceneImageEditCompilerMessages(
    string SchemaVersion,
    string SystemPromptVersion,
    string SystemMessage,
    string UserMessage,
    string ResponseSchemaName,
    JsonElement ResponseSchema);

public interface ISceneImageEditPromptCompiler
{
    SceneImageEditCompilerMessages BuildMessages(SceneImageEditCompilerContext context);

    /// <summary>
    /// Parses the compiler's raw answer. <paramref name="region"/> is the run's rectangle, when there is one, and is
    /// appended to the compiled prompt verbatim — a region is a fact the operator drew, so its geometry must reach the
    /// stored revision deterministically rather than depending on the vision model's prose.
    /// </summary>
    SceneImageEditCompilationResult Parse(
        string rawResponse, int imageWidth, int imageHeight, MediaEditRegionOperation? region = null);
}