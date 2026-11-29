using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Content;
using Pibbo.Application.Content.Queries;
using Pibbo.Application.Content.Serving;
using Pibbo.Domain.Documents;

namespace Pibbo.Application.Administration;

/// <summary>
/// The draft made ready to serve, exactly as a release of it would be: what staff preview. It is
/// built for each request and never held; nothing in it is ever served to a child.
/// </summary>
public static class DraftServing
{
    public const string Version = "draft";

    public static async Task<ServedContent?> BuildAsync(IDraftStore drafts, ContentModel model, CancellationToken cancellationToken)
    {
        if (model.Current is not { } kinds)
        {
            return null;
        }

        var draft = await drafts.ReadAsync(cancellationToken);
        var named = Named(kinds, draft);
        return ContentServing.Build(
            kinds,
            draft.ToSet(),
            draft.Assets.Where(asset => named.Contains(asset.Path)).Select(asset => new ServedAsset(asset.Path, asset.Hash, asset.Size, asset.ContentType)),
            Version,
            publishedAt: null,
            manifestETag: null);
    }

    /// <summary>Every path a document of the draft names in its own body.</summary>
    public static HashSet<string> Named(CheckedKinds kinds, Draft draft) =>
        draft.Documents
            .SelectMany(document => kinds.Catalog.Find(document.Document.Kind) is { } kind ? DocumentAssets.Of(kind, document.Document.Body) : [])
            .ToHashSet(StringComparer.Ordinal);
}

public sealed record PreviewManifestQuery : IRequest<ContentResult<ServedManifest>>;

public sealed class PreviewManifestQueryHandler(IDraftStore drafts, ContentModel model)
    : IRequestHandler<PreviewManifestQuery, ContentResult<ServedManifest>>
{
    public async Task<ContentResult<ServedManifest>> Handle(PreviewManifestQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await DraftServing.BuildAsync(drafts, model, cancellationToken), content => content.Manifest, manifest => manifest.ETag);
}

public sealed record PreviewActivityQuery(string Id) : IRequest<ContentResult<ServedActivity>>;

public sealed class PreviewActivityQueryValidator : AbstractValidator<PreviewActivityQuery>
{
    public PreviewActivityQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class PreviewActivityQueryHandler(IDraftStore drafts, ContentModel model)
    : IRequestHandler<PreviewActivityQuery, ContentResult<ServedActivity>>
{
    public async Task<ContentResult<ServedActivity>> Handle(PreviewActivityQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await DraftServing.BuildAsync(drafts, model, cancellationToken), content => content.Activity(request.Id), activity => activity.ETag);
}

public sealed record PreviewLessonQuery(string Id) : IRequest<ContentResult<ServedLesson>>;

public sealed class PreviewLessonQueryValidator : AbstractValidator<PreviewLessonQuery>
{
    public PreviewLessonQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class PreviewLessonQueryHandler(IDraftStore drafts, ContentModel model)
    : IRequestHandler<PreviewLessonQuery, ContentResult<ServedLesson>>
{
    public async Task<ContentResult<ServedLesson>> Handle(PreviewLessonQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await DraftServing.BuildAsync(drafts, model, cancellationToken), content => content.Lesson(request.Id), lesson => lesson.ETag);
}

public sealed record PreviewDocumentQuery(string Id) : IRequest<ContentResult<ServedDocument>>;

public sealed class PreviewDocumentQueryValidator : AbstractValidator<PreviewDocumentQuery>
{
    public PreviewDocumentQueryValidator() => RuleFor(query => query.Id).ContentId().OverridePropertyName("id");
}

public sealed class PreviewDocumentQueryHandler(IDraftStore drafts, ContentModel model)
    : IRequestHandler<PreviewDocumentQuery, ContentResult<ServedDocument>>
{
    public async Task<ContentResult<ServedDocument>> Handle(PreviewDocumentQuery request, CancellationToken cancellationToken) =>
        ContentLookup.Find(await DraftServing.BuildAsync(drafts, model, cancellationToken), content => content.Document(request.Id), document => document.ETag);
}
