using Pibbo.Domain.Kinds;

namespace Pibbo.Application.Abstractions;

/// <summary>The reviewed kinds, read once when they are there and never edited at run time.</summary>
public interface IKindSource
{
    /// <summary>A catalog when every kind is well formed, otherwise the problems that keep the service unready.</summary>
    KindCatalogResult Kinds { get; }
}
