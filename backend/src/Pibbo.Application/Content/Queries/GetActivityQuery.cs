using FluentValidation;
using MediatR;
using Pibbo.Application.Content.Serving;

namespace Pibbo.Application.Content.Queries;

/// <summary>One activity of the release now served: a document whose kind is an activity kind.</summary>
public sealed record GetActivityQuery(string Id) : IRequest<ContentResult<ServedActivity>>;

public sealed class GetActivityQueryValidator : AbstractValidator<GetActivityQuery>
{
    public GetActivityQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class GetActivityQueryHandler(IPublishedContent published)
    : IRequestHandler<GetActivityQuery, ContentResult<ServedActivity>>
{
    public async Task<ContentResult<ServedActivity>> Handle(GetActivityQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await published.CurrentAsync(cancellationToken), content => content.Activity(request.Id), activity => activity.ETag);
}
