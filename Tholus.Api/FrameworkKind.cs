namespace Tholus.Api;

/// <summary>
///   The kind of framework used by a <see cref="CelesteInstance"/>.
/// </summary>
public enum FrameworkKind
{
    /// <summary>
    ///   This <see cref="CelesteInstance"/> uses the original XNA Game Studio 4.0 Refresh libraries.
    /// </summary>
    /// <seealso href="https://learn.microsoft.com/en-us/previous-versions/windows/xna/bb200104(v=xnagamestudio.41)">XNA Documentation</seealso>
    Xna,

    /// <summary>
    ///   This <see cref="CelesteInstance"/> uses a reimplementation of the XNA Game Studio 4.0 Refresh libraries, FNA.
    /// </summary>
    /// <seealso href="https://fna-xna.github.io/">FNA Homepage</seealso>
    /// <seealso href="https://learn.microsoft.com/en-us/previous-versions/windows/xna/bb200104(v=xnagamestudio.41)">XNA Documentation</seealso>
    Fna,
}
