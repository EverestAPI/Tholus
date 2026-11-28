using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tholus.Api.Extensions;

namespace Tholus.Api.Models.Json;

/// <summary>
///   Source generated JSON serializer context for <see cref="EverestBuildInfo"/>.
/// </summary>
/// <seealso href="https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/source-generation#jsonserializer-methods-that-use-source-generation">
///   System.Text.Json source generation docs
/// </seealso>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Strict, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(EverestBuildInfo))]
[JsonSerializable(typeof(EverestBuildInfo[]))]
public partial class EverestBuildListSerializerContext : JsonSerializerContext;

/// <summary>
///   Represents information about a specific Everest build from Azure Pipelines.
/// </summary>
public record EverestBuildInfo
{
    /// <summary>
    ///   The UTC timestamp at which the pipeline was triggered.
    /// </summary>
    public required DateTime Date { get; set; }

    /// <summary>
    ///   The GitHub branch of the build. Usually <c>dev</c>, <c>beta</c> or <c>stable</c>.
    /// </summary>
    public required string Branch { get; set; }

    /// <summary>
    ///   The Everest version number, derived from the pipeline build number.
    /// </summary>
    public required int Version { get; set; }

    /// <summary>
    ///   Whether this version of Everest runs on .NET Core (core) or .NET Framework (legacy).
    /// </summary>
    [JsonPropertyName("isNative")]
    public required bool IsCore { get; set; }

    /// <summary>
    ///   The description of the build, or <c>null</c> if this is a manual build or one caused by
    ///   fast-forwarding the branch. Usually derived from the commit or PR title.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    ///   The commit author, or <c>null</c> if this is a manual build or one caused by fast-forwarding the branch.
    /// </summary>
    public string? Author { get; set; }

    /// <summary>
    ///   The full commit hash.
    /// </summary>
    public required string Commit { get; set; }

    /// <summary>
    ///   The URL to the <c>main.zip</c> artifact.
    /// </summary>
    public required string MainDownload { get; set; }

    /// <summary>
    ///   The size of the <c>main.zip</c> artifact in bytes.
    /// </summary>
    public required ulong MainFileSize { get; set; }

    /// <summary>
    ///   The URL to the <c>olympus-meta.zip</c> artifact.
    /// </summary>
    /// <remarks>
    ///   The <c>olympus-meta.zip</c> artifact contains the size of the zip inside the <c>olympus-build.zip</c>
    ///   artifact.
    /// </remarks>
    public required string OlympusMetaDownload { get; set; }

    /// <summary>
    ///   The size of the <c>olympus-meta.zip</c> artifact in bytes.
    /// </summary>
    /// <remarks>
    ///   The <c>olympus-meta.zip</c> artifact contains the size of the zip inside the <c>olympus-build.zip</c>
    ///   artifact.
    /// </remarks>
    public required ulong OlympusMetaFileSize { get; set; }

    /// <summary>
    ///   The URL to the <c>olympus-build.zip</c> artifact.
    /// </summary>
    /// <remarks>
    ///   The <c>olympus-build.zip</c> artifact is used by Olympus. It seems to be just <c>main.zip</c>,
    ///   but packaged differently.
    /// </remarks>
    public required string OlympusBuildDownload { get; set; }

    /// <summary>
    ///   The size of the <c>olympus-build.zip</c> artifact in bytes.
    /// </summary>
    /// <remarks>
    ///   The <c>olympus-build.zip</c> artifact is used by Olympus. It seems to be just <c>main.zip</c>,
    ///   but packaged differently.
    /// </remarks>
    public required ulong OlympusBuildFileSize { get; set; }

    /// <summary>
    ///   Downloads information about the available Everest builds.
    /// </summary>
    /// <exception cref="HttpRequestException">
    ///   The HTTP request failed or did not receive a 2xx status code.
    /// </exception>
    /// <exception cref="InvalidDataException">
    ///   The HTTP response does not contain JSON data.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///   The version list is empty or null.
    /// </exception>
    public static async Task<EverestBuildInfo[]> GetVersionList(HttpClient client, CancellationToken token = default)
    {
        // TODO: accept mirrors
        using HttpResponseMessage response = await client.GetAsync(
            "https://maddie480.ovh/celeste/everest-versions", HttpCompletionOption.ResponseHeadersRead, token);

        response.EnsureSuccessStatusCode();
        response.EnsureMimeType("application/json");

        EverestBuildInfo[]? versionList = await response.Content.ReadFromJsonAsync(
            EverestBuildListSerializerContext.Default.EverestBuildInfoArray, token);

        if (versionList is null || versionList.Length == 0)
            throw new InvalidOperationException("The version list is null or empty.");

        return versionList;
    }
}
