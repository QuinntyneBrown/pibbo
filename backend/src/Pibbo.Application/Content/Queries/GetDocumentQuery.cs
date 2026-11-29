using FluentValidation;
using MediatR;
using Pibbo.Application.Content.Serving;

namespace Pibbo.Application.Content.Queries;

/// <summary>Any document of the release now served.</summary>
public sealed record GetDocumentQuery(string Id) : IRequest<ContentResult<ServedDocument>>;

public sealed class GetDocumentQueryValidator : AbstractValidator<GetDocumentQuery>
{
    public GetDocumentQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class GetDocumentQueryHandler(IPublishedContent published)
    : IRequestHandler<GetDocumentQuery, ContentResult<ServedDocument>>
{
    public async Task<ContentResult<ServedDocument>> Handle(GetDocumentQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await published.CurrentAsync(cancellationToken), content => content.Document(request.Id), document => document.ETag);
}

/// <summary>How a read of served content answers: unavailable with nothing to serve, found, or not found.</summary>
public static class ContentLookup
{
    public static ContentResult<T> Find<T>(ServedContent? content, Func<ServedContent, T?> find, Func<T, string> eTag)
        where T : class
    {
        if (content is null)
        {
            return ContentResult<T>.Unavailable();
        }

        return find(content) is { } found ? ContentResult<T>.Found(found, eTag(found)) : ContentResult<T>.NotFound();
    }
}
