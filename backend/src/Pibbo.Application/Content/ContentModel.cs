using Pibbo.Application.Abstractions;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Kinds;
using Pibbo.Domain.Serving;

namespace Pibbo.Application.Content;

/// <summary>The kinds, and the check and the resolver built from them: what every use case reads content through.</summary>
public sealed record CheckedKinds(KindCatalog Catalog, ContentChecker Checker, ContentResolver Resolver);

/// <summary>
/// Builds the check and the resolver once from the kinds the source holds. While the kinds are
/// missing or not well formed there is nothing to check or serve with, and <see cref="Current"/> is null.
/// </summary>
public sealed class ContentModel(IKindSource source)
{
    private CheckedKinds? _built;

    public KindCatalogResult Kinds => source.Kinds;

    public CheckedKinds? Current
    {
        get
        {
            if (source.Kinds.Catalog is not { } catalog)
            {
                return null;
            }

            var built = _built;
            if (built is null || !ReferenceEquals(built.Catalog, catalog))
            {
                built = new CheckedKinds(catalog, new ContentChecker(catalog, RuleLibrary.Standard), new ContentResolver(catalog, RuleLibrary.Standard));
                _built = built;
            }

            return built;
        }
    }
}
