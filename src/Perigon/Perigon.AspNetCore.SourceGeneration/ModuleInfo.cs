using System;

namespace Perigon.AspNetCore.SourceGeneration;

/// <summary>
/// 模块信息
/// </summary>
internal readonly struct ModuleInfo(string assemblyName) : IEquatable<ModuleInfo>
{
    public string AssemblyName { get; } = assemblyName;

    public bool Equals(ModuleInfo other) => AssemblyName == other.AssemblyName;

    public override bool Equals(object obj) => obj is ModuleInfo other && Equals(other);

    public override int GetHashCode() => AssemblyName?.GetHashCode() ?? 0;
}
