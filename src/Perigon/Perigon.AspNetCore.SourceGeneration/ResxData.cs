using System;
using System.Collections.Immutable;
using System.Linq;

namespace Perigon.AspNetCore.SourceGeneration;

internal readonly struct ResxData(string className, ImmutableArray<string> keys) : IEquatable<ResxData>
{
    public string ClassName { get; } = className;
    public ImmutableArray<string> Keys { get; } = keys;

    public bool Equals(ResxData other)
    {
        return ClassName == other.ClassName && Keys.SequenceEqual(other.Keys);
    }

    public override bool Equals(object obj) => obj is ResxData other && Equals(other);

    public override int GetHashCode()
    {
        var hash = ClassName?.GetHashCode() ?? 0;
        foreach (var key in Keys)
        {
            hash = (hash * 31) + (key?.GetHashCode() ?? 0);
        }
        return hash;
    }
}
