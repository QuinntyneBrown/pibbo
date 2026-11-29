namespace Pibbo.Domain.Kinds;

/// <summary>What reading the kinds gave: a catalog when every kind is well formed, otherwise only the problems.</summary>
public sealed record KindCatalogResult(KindCatalog? Catalog, IReadOnlyList<KindProblem> Problems)
{
    public bool IsValid => Catalog is not null;
}
