using System.Diagnostics.CodeAnalysis;
using AsmResolver.DotNet;
using AsmResolver.DotNet.Code.Cil;
using AsmResolver.DotNet.Signatures;
using AsmResolver.PE.DotNet.Cil;
using JetBrains.Annotations;

namespace Tholus.Api;

/// <summary>
///   Refers to an installed copy of Celeste.
/// </summary>
[PublicAPI]
public class CelesteInstance
{
    /// <summary>
    ///   The path to the folder Celeste has been installed to.
    ///   Does not contain a trailing directory separator.
    /// </summary>
    public string Location { get; set; }

    /// <summary>
    ///   Contains the last return value of <see cref="GetVersion"/>.
    /// </summary>
    public CelesteVersion? CachedVersion { get; private set; }

    /// <summary>
    ///   Creates a <see cref="CelesteInstance"/> pointing to the specified folder.
    /// </summary>
    /// <exception cref="DirectoryNotFoundException">
    ///   The specified directory does not exist.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///   The specified directory does not contain a valid Celeste installation.
    /// </exception>
    public CelesteInstance(string location)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(location);

        if (!Path.IsPathFullyQualified(location))
            location = Path.GetFullPath(location);
        location = location.AsSpan().TrimEnd([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]).ToString();

        if (!Directory.Exists(location))
            throw new DirectoryNotFoundException(
                $"The specified directory does not exist: \"{location}\"");

        if (GetCelesteAssemblyPath(location) is null)
            throw new ArgumentException(
                $"The specified directory does not contain a Celeste assembly: \"{location}\"");

        if (Path.GetDirectoryName(location) is { } parent
            && GetCelesteAssemblyPath(parent) is not null
            && Path.GetFileName(parent) == "orig"
        )
            throw new ArgumentException(
                $"The specified directory points to a vanilla (orig) copy of an existing Celeste install: \"{location}\". "
                + $"These copies are not valid {nameof(CelesteInstance)} targets, and should instead point to the parent directory.");

        Location = location;
    }

    private static string? GetCelesteAssemblyPath(string location)
    {
        string assemblyPath = Path.Join(location, "Celeste.dll");
        if (File.Exists(assemblyPath))
            return assemblyPath;

        assemblyPath = Path.Join(location, "Celeste.exe");
        if (File.Exists(assemblyPath))
            return assemblyPath;

        return null;
    }

    /// <summary>
    ///   Determine the version(s) of the Celeste assembly.
    ///   The version is automatically cached in <see cref="CachedVersion"/> when the function returns.
    /// </summary>
    /// <exception cref="InvalidCelesteAssemblyException">
    ///   The Celeste assembly in the specified directory does not exist or is not valid.
    /// </exception>
    public CelesteVersion GetVersion()
    {
        if (GetCelesteAssemblyPath(Location) is not {} celestePath)
            throw new InvalidCelesteAssemblyException("The specified directory does not contain a valid Celeste assembly.");

        string fileName = Path.GetFileName(celestePath);

        AssemblyDefinition celesteAssembly;
        try
        {
            celesteAssembly = AssemblyDefinition.FromFile(celestePath);
        }
        catch (BadImageFormatException e)
        {
            throw new InvalidCelesteAssemblyException($"\"{fileName}\" is not a valid .NET assembly.", e);
        }

        const string CelesteTypeFqn = "Celeste.Celeste";
        if (celesteAssembly.ManifestModule is not { } celesteModule)
            throw new InvalidCelesteAssemblyException($"\"{fileName}\" does not contain an assembly manifest.");

        if (celesteModule.TopLevelTypes.FirstOrDefault(t => t.FullName == CelesteTypeFqn)
            is not { } celesteType
        )
            throw new InvalidCelesteAssemblyException(
                $"The {CelesteTypeFqn} type could not be found.");

        FrameworkKind framework = celesteModule.AssemblyReferences.Any(static asmRef => asmRef.Name == "FNA")
            ? FrameworkKind.Fna
            : FrameworkKind.Xna;

        bool isModded = true;
        MethodDefinition? celesteCtor = celesteType.Methods.FirstOrDefault(m => m.Name == "orig_ctor_Celeste");
        if (celesteCtor is null)
        {
            celesteCtor = celesteType.GetConstructor();
            isModded = false;
        }

        if (celesteCtor is null)
            throw new InvalidCelesteAssemblyException($"The {CelesteTypeFqn} type constructor could not be found.");

        CilInstructionCollection celesteCtorIl = celesteCtor.CilMethodBody!.Instructions;

        const string VersionTypeFqn = "System.Version";

        if (!TryFindInstruction(
            celesteCtorIl,
            static instr => instr.OpCode == CilOpCodes.Newobj && instr.Operand is IMethodDescriptor {
                DeclaringType.FullName: VersionTypeFqn,
            },
            out CilInstruction? versionInstantiation,
            out int versionInstantiationIndex)
        )
            throw new InvalidCelesteAssemblyException(
                $"The {CelesteTypeFqn} type constructor does not construct a {VersionTypeFqn}.");

        // assume the version ctor the 4-int one
        const int ExpectedVersionCtorParamCount = 4;
        IMethodDescriptor versionCtor = (versionInstantiation.Operand as IMethodDescriptor)!;
        int paramCount = 0;
        for (; paramCount < versionCtor.Signature!.ParameterTypes.Count; paramCount++)
        {
            TypeSignature paramType = versionCtor.Signature!.ParameterTypes[paramCount];
            if (paramType != celesteAssembly.ManifestModule.CorLibTypeFactory.Int32)
                throw new InvalidCelesteAssemblyException(
                    $"Unexpected parameter type for {VersionTypeFqn} constructor at index {paramCount}: {paramType.FullName}.");
        }
        if (paramCount != ExpectedVersionCtorParamCount)
            throw new InvalidCelesteAssemblyException(
                $"Unexpected parameter count for {VersionTypeFqn} constructor: expected {ExpectedVersionCtorParamCount}, but got {paramCount}.");

        CilInstruction majorConstant = celesteCtorIl[versionInstantiationIndex - 4];
        CilInstruction minorConstant = celesteCtorIl[versionInstantiationIndex - 3];
        CilInstruction patchConstant = celesteCtorIl[versionInstantiationIndex - 2];
        CilInstruction revisionConstant = celesteCtorIl[versionInstantiationIndex - 1];
        if (!(majorConstant.IsLdcI4() && minorConstant.IsLdcI4() && patchConstant.IsLdcI4() && revisionConstant.IsLdcI4()))
            throw new InvalidCelesteAssemblyException(
                $"Unexpected {VersionTypeFqn} constructor parameters: expected four consecutive ldc.i4 instructions, but got [{majorConstant}, {minorConstant}, {patchConstant}, {revisionConstant}]");

        Version celesteVersion = new(
            majorConstant.GetLdcI4Constant(),
            minorConstant.GetLdcI4Constant(),
            patchConstant.GetLdcI4Constant(),
            revisionConstant.GetLdcI4Constant());

        if (!isModded)
            return CachedVersion = new CelesteVersion {
                VanillaVersion = celesteVersion,
                Framework = framework,
                IsModded = false,
            };

        const string EverestTypeFqn = "Celeste.Mod.Everest";
        if (celesteAssembly.ManifestModule.TopLevelTypes.FirstOrDefault(t => t.FullName == EverestTypeFqn)
            is not { } everestType
        )
            throw new InvalidCelesteAssemblyException(
                $"The Celeste assembly is modded, but the type {EverestTypeFqn} could not be found.");

        MethodDefinition? everestCctor = everestType.GetStaticConstructor();
        if (everestCctor is null)
            throw new InvalidCelesteAssemblyException(
                $"The {EverestTypeFqn} static type constructor could not be found.");

        CilInstructionCollection everestCtorIl = everestCctor.CilMethodBody!.Instructions;

        const string VersionStringFieldName = "VersionString";
        if (!TryFindInstruction(
            everestCtorIl,
            static instr => instr.OpCode == CilOpCodes.Stsfld && instr.Operand is IFieldDescriptor {
                Name.Value: VersionStringFieldName,
            },
            out _,
            out int versionStringStoreIndex)
        )
            throw new InvalidCelesteAssemblyException($"The {EverestTypeFqn} static type constructor does not assign to {VersionStringFieldName}.");

        ReadOnlySpan<char> everestVersionString = (everestCtorIl[versionStringStoreIndex - 1].Operand as string).AsSpan();
        Version? everestVersion;

        const char VersionFieldSeparatorChar = '-';
        int separatorIndex = everestVersionString.IndexOf(VersionFieldSeparatorChar);
        if (separatorIndex == -1)
        {
            // no hyphens, assume it's just a version specifier
            if (!Version.TryParse(everestVersionString, out everestVersion))
                everestVersion = null;

            return CachedVersion = new CelesteVersion {
                VanillaVersion = celesteVersion,
                Framework = framework,
                IsModded = true,
                EverestVersionString = everestVersionString.ToString(),
                EverestVersion = everestVersion,
            };
        }

        ReadOnlySpan<char> everestVersionSpecifierString = everestVersionString[..separatorIndex];
        if (!Version.TryParse(everestVersionSpecifierString, out everestVersion))
            everestVersion = null;

        ReadOnlySpan<char> everestVersionSuffixString = everestVersionString[(separatorIndex + 1)..];
        separatorIndex = everestVersionSuffixString.IndexOf(VersionFieldSeparatorChar);
        if (separatorIndex == -1)
            // assume it's a locally compiled 0.0.0-dev version
            return CachedVersion = new CelesteVersion {
                VanillaVersion = celesteVersion,
                Framework = framework,
                IsModded = true,
                EverestVersionString = everestVersionString.ToString(),
                EverestVersion = everestVersion,
                EverestVersionBranch = everestVersionSuffixString.ToString(),
            };

        string everestVersionTagString = everestVersionSuffixString[..separatorIndex].ToString();
        ReadOnlySpan<char> everestCommitString = everestVersionSuffixString[(separatorIndex + 1)..];
        separatorIndex = everestVersionSuffixString.IndexOf(VersionFieldSeparatorChar);
        if (separatorIndex == -1)
            // assume it's an old 1.1234.0-azure-abcde version
            return CachedVersion = new CelesteVersion {
                VanillaVersion = celesteVersion,
                Framework = framework,
                IsModded = true,
                EverestVersionString = everestVersionString.ToString(),
                EverestVersion = everestVersion,
                EverestVersionTag = everestVersionTagString,
                EverestVersionCommit = everestCommitString.ToString(),
            };

        // assume it's a new 1.1234.0-azure-abcde-dev version
        ReadOnlySpan<char> everestBranchString = everestCommitString[(separatorIndex+1)..];
        everestCommitString = everestCommitString[..separatorIndex];
        return CachedVersion = new CelesteVersion {
            VanillaVersion = celesteVersion,
            Framework = framework,
            IsModded = true,
            EverestVersionString = everestVersionString.ToString(),
            EverestVersion = everestVersion,
            EverestVersionTag = everestVersionTagString,
            EverestVersionCommit = everestCommitString.ToString(),
            EverestVersionBranch = everestBranchString.ToString(),
        };
    }


    private static bool TryFindInstruction(
        CilInstructionCollection methodIl,
        Func<CilInstruction, bool> predicate,
        [NotNullWhen(true)] out CilInstruction? instruction,
        out int index)
    {
        for (int i = 0; i < methodIl.Count; i++)
        {
            CilInstruction instr = methodIl[i];
            if (!predicate(instr))
                continue;

            instruction = instr;
            index = i;
            return true;
        }
        instruction = null;
        index = 0;
        return false;
    }
}
