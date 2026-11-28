using System.Globalization;
using System.Text;

namespace Tholus.Api;

/// <summary>
///   Version information for a <see cref="CelesteInstance"/>.
/// </summary>
public record CelesteVersion
{
    /// <summary>
    ///   The version of Celeste.
    /// </summary>
    public required Version VanillaVersion { get; init; }

    /// <summary>
    ///   The framework used by Celeste.
    /// </summary>
    public required FrameworkKind Framework { get; init; }

    /// <summary>
    ///   Whether Celeste is modded with Everest.
    /// </summary>
    public required bool IsModded { get; init; }

    /// <summary>
    ///   The raw Everest version string.
    ///   <c>null</c> if <see cref="IsModded"/> is <c>false</c>.
    /// </summary>
    public string? EverestVersionString { get; init; }

    /// <summary>
    ///   The version of Everest.
    ///   <c>null</c> if <see cref="IsModded"/> is <c>false</c>, or the version string could not be parsed
    ///   as a <see cref="Version"/>.
    /// </summary>
    public Version? EverestVersion { get; init; }

    /// <summary>
    ///   The Everest version tag.
    ///   <c>null</c> if <see cref="IsModded"/> is <c>false</c>, or the tag is not part of the version string.
    /// </summary>
    public string? EverestVersionTag { get; init; }

    /// <summary>
    ///   The short Everest version commit hash.
    ///   <c>null</c> if <see cref="IsModded"/> is <c>false</c>, or the commit hash is not part of the version string.
    /// </summary>
    public string? EverestVersionCommit { get; init; }

    /// <summary>
    ///   The Everest version branch.
    ///   <c>null</c> if <see cref="IsModded"/> is <c>false</c>, or the branch is not part of the version string.
    /// </summary>
    public string? EverestVersionBranch { get; init; }

    /// <summary>
    ///   Returns a short <see cref="CelesteInstance"/> version description.
    /// </summary>
    public override string ToString()
    {
        StringBuilder versionBuilder = new();
        versionBuilder.Append($"Celeste {VanillaVersion}-{Framework.ToString().ToLower(CultureInfo.InvariantCulture)}");
        if (IsModded)
            versionBuilder.Append($" with Everest {EverestVersionString}");

        return versionBuilder.ToString();
    }
}
