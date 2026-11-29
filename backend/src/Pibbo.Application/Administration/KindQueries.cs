using System.Text.Json;
using FluentValidation;
using MediatR;
using Pibbo.Application.Content;

namespace Pibbo.Application.Administration;

/// <summary>The kinds, so an editor's form can be drawn from them.</summary>
public sealed record KindListing(JsonElement Definitions, IReadOnlyList<JsonElement> Kinds);

/// <summary>One kind's file, with the shared definitions it uses merged in.</summary>
public sealed record KindView(JsonElement Source);

/// <summary>Every kind, by name, and the shared definitions.</summary>
public sealed record ListKindsQuery : IRequest<ContentResult<KindListing>>;

public sealed class ListKindsQueryHandler(ContentModel model) : IRequestHandler<ListKindsQuery, ContentResult<KindListing>>
{
    public Task<ContentResult<KindListing>> Handle(ListKindsQuery request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return Task.FromResult(ContentResult<KindListing>.Unavailable());
        }

        var listing = new KindListing(
            kinds.Catalog.Definitions,
            [.. kinds.Catalog.Kinds.Values.OrderBy(kind => kind.Name, StringComparer.Ordinal).Select(kind => kind.Source)]);
        return Task.FromResult(ContentResult<KindListing>.Found(listing, string.Empty));
    }
}

public sealed record GetKindQuery(string Kind) : IRequest<ContentResult<KindView>>;

public sealed class GetKindQueryValidator : AbstractValidator<GetKindQuery>
{
    public GetKindQueryValidator() => RuleFor(query => query.Kind).ContentId().OverridePropertyName("kind");
}

public sealed class GetKindQueryHandler(ContentModel model) : IRequestHandler<GetKindQuery, ContentResult<KindView>>
{
    public Task<ContentResult<KindView>> Handle(GetKindQuery request, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return Task.FromResult(ContentResult<KindView>.Unavailable());
        }

        return Task.FromResult(kinds.Catalog.Find(request.Kind) is { } kind
            ? ContentResult<KindView>.Found(new KindView(kind.Source), string.Empty)
            : ContentResult<KindView>.NotFound());
    }
}
