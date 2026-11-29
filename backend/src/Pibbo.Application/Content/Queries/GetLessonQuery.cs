using FluentValidation;
using MediatR;
using Pibbo.Application.Content.Serving;

namespace Pibbo.Application.Content.Queries;

/// <summary>One lesson of the release now served, from its <c>lessons</c> document.</summary>
public sealed record GetLessonQuery(string Id) : IRequest<ContentResult<ServedLesson>>;

public sealed class GetLessonQueryValidator : AbstractValidator<GetLessonQuery>
{
    public GetLessonQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class GetLessonQueryHandler(IPublishedContent published)
    : IRequestHandler<GetLessonQuery, ContentResult<ServedLesson>>
{
    public async Task<ContentResult<ServedLesson>> Handle(GetLessonQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await published.CurrentAsync(cancellationToken), content => content.Lesson(request.Id), lesson => lesson.ETag);
}
