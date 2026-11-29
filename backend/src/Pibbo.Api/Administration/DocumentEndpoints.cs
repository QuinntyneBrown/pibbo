using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Pibbo.Api.Contracts;
using Pibbo.Api.Endpoints;
using Pibbo.Application.Administration;

namespace Pibbo.Api.Administration;

/// <summary>The kinds, the draft's documents, changes, checks, previews and export.</summary>
public static class DocumentEndpoints
{
    /// <summary>The most a document or a change may be: far more than any content pack holds.</summary>
    public const long MaxDocumentBytes = 1024 * 1024;
    public const long MaxChangeBytes = 4 * 1024 * 1024;

    public static RouteGroupBuilder MapKindEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/kinds", async (ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(
                    await sender.Send(new ListKindsQuery(), cancellation),
                    kinds => new KindsResponse { Definitions = kinds.Definitions, Kinds = kinds.Kinds },
                    "The kinds"))
            .WithName("listKinds")
            .WithSummary("Every kind and the shared definitions, to draw an editor's form from.")
            .Produces<KindsResponse>()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        admin.MapGet("/kinds/{kind}", async (string kind, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(await sender.Send(new GetKindQuery(kind), cancellation), view => view.Source, "The kind"))
            .WithName("getKind")
            .WithSummary("One kind's file, with the shared definitions it uses merged into definitions.")
            .WithDescription("The kind matches the kind language of backend/content/README.md.")
            .Produces<System.Text.Json.Nodes.JsonObject>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return admin;
    }

    public static RouteGroupBuilder MapDocumentEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/documents", async (ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(await sender.Send(new ListDraftDocumentsQuery(), cancellation), DraftDocumentsResponse.From, "The draft"))
            .WithName("listDocuments")
            .WithSummary("Every document of the draft, and whether it differs from the release served.")
            .Produces<DraftDocumentsResponse>();

        admin.MapGet("/documents/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new GetDraftDocumentQuery(id), cancellation), DraftDocumentResponse.From, "The document"))
            .WithName("getDraftDocument")
            .WithSummary("One document of the draft, with its body as saved and its ETag.")
            .Produces<DraftDocumentResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapPut("/documents/{id}", async (string id, SaveDocumentRequest request, HttpContext http, ClaimsPrincipal user, ISender sender, CancellationToken cancellation) =>
            {
                var result = await sender.Send(new SaveDocumentCommand(id, request.Kind, request.Body, IfMatch(http), AdministrationEndpoints.By(user)), cancellation);
                return AdministrationResults.Change(
                    result,
                    SavedDocumentResponse.From,
                    created: saved => $"{AdministrationServices.PathPrefix}/documents/{saved.Document.Id}",
                    onSuccess: saved => http.Response.Headers.ETag = saved.Document.ETag);
            })
            .WithName("saveDocument")
            .WithSummary("Saves one document into the draft, checked as the draft it would leave.")
            .WithDescription(
                "A document that exists needs If-Match with the ETag it was read with (428 without, 412 when it is no longer current). "
                + "400 names each problem in the document sent; 409 names the documents a change would leave failing.")
            .WithMetadata(new RequestSizeLimitAttribute(MaxDocumentBytes))
            .Produces<SavedDocumentResponse>(StatusCodes.Status201Created)
            .Produces<SavedDocumentResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        admin.MapDelete("/documents/{id}", async (string id, HttpContext http, ClaimsPrincipal user, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Removal(await sender.Send(new RemoveDocumentCommand(id, IfMatch(http), AdministrationEndpoints.By(user)), cancellation)))
            .WithName("removeDocument")
            .WithSummary("Removes one document from the draft, unless another document still refers into it.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        admin.MapPost("/changes", async (ChangeRequest request, ClaimsPrincipal user, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Change(
                    await sender.Send(new ApplyChangesCommand(request.SaveItems(), request.RemoveItems(), request.ReplaceAll ?? false, AdministrationEndpoints.By(user)), cancellation),
                    ChangeResponse.From))
            .WithName("applyChanges")
            .WithSummary("Saves and removes several documents as one change: all of it or none of it.")
            .WithDescription(
                "With replaceAll the documents saved become the whole draft. An item for a document that exists needs ifMatch with the ETag "
                + "it was read with, or \"*\" (428 without, unless replaceAll); an ifMatch that is given must still be current (412).")
            .WithMetadata(new RequestSizeLimitAttribute(MaxChangeBytes))
            .Produces<ChangeResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status412PreconditionFailed)
            .ProducesProblem(StatusCodes.Status428PreconditionRequired);

        admin.MapPost("/checks", async (ChangeRequest request, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(
                    await sender.Send(new CheckChangesQuery(request.SaveItems(), request.RemoveItems(), request.ReplaceAll ?? false), cancellation),
                    CheckResponse.From,
                    "The check"))
            .WithName("checkChanges")
            .WithSummary("Checks a change as POST /changes would, and saves nothing.")
            .WithMetadata(new RequestSizeLimitAttribute(MaxChangeBytes))
            .Produces<CheckResponse>()
            .ProducesValidationProblem();

        admin.MapGet("/preview/manifest", async (HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new PreviewManifestQuery(), cancellation), ManifestResponse.From, "The manifest"))
            .WithName("previewManifest")
            .WithSummary("The draft's manifest, in the shape the public API serves; contentVersion is \"draft\".")
            .Produces<ManifestResponse>()
            .Produces(StatusCodes.Status304NotModified);

        admin.MapGet("/preview/activities/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new PreviewActivityQuery(id), cancellation), ActivityResponse.From, "The activity"))
            .WithName("previewActivity")
            .WithSummary("One activity of the draft, in the shape the public API serves.")
            .Produces<ActivityResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapGet("/preview/lessons/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new PreviewLessonQuery(id), cancellation), LessonResponse.From, "The lesson"))
            .WithName("previewLesson")
            .WithSummary("One lesson of the draft, in the shape the public API serves.")
            .Produces<LessonResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapGet("/preview/documents/{id}", async (string id, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Responses.Respond(http, await sender.Send(new PreviewDocumentQuery(id), cancellation), DocumentResponse.From, "The document"))
            .WithName("previewDocument")
            .WithSummary("One document of the draft, in the shape the public API serves.")
            .Produces<DocumentResponse>()
            .Produces(StatusCodes.Status304NotModified)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapGet("/export", async (ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(await sender.Send(new ExportDraftQuery(), cancellation), ExportResponse.From, "The draft"))
            .WithName("exportDraft")
            .WithSummary("The draft as one content pack, and every file of the library by hash.")
            .WithDescription("Sent to POST /changes as save items (with replaceAll on another store), the pack gives the same ETags.")
            .Produces<ExportResponse>();
        return admin;
    }

    /// <summary>The tags of If-Match, compared strongly later: a weak one keeps its W/ and so never matches. Null when it was not sent.</summary>
    private static string[]? IfMatch(HttpContext http)
    {
        var tags = http.Request.GetTypedHeaders().IfMatch;
        return http.Request.Headers.IfMatch.Count == 0
            ? null
            : [.. tags.Select(tag => tag.IsWeak ? $"W/{tag.Tag}" : tag.Tag.ToString())];
    }
}
