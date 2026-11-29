using System.Security.Claims;
using MediatR;
using Microsoft.OpenApi;
using Pibbo.Api.Contracts;
using Pibbo.Application.Administration;
using Pibbo.Application.Assets;
using Pibbo.Domain.Assets;

namespace Pibbo.Api.Administration;

/// <summary>The only endpoints that accept writes: for staff with the content-editor role.</summary>
public static class AdministrationEndpoints
{
    public const string Document = "admin";

    public static IEndpointRouteBuilder MapAdministrationEndpoints(this IEndpointRouteBuilder routes)
    {
        var admin = routes.MapGroup(AdministrationServices.PathPrefix)
            .RequireAuthorization(AdministrationServices.ContentEditorPolicy)
            .WithGroupName(Document)
            .WithTags("Administration")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin.MapPut("/assets/{folder}/{**path}", UploadAsync)
            .WithName("uploadAsset")
            .WithSummary("Keeps a picture or a recording in the asset library.")
            .WithDescription(
                "The body is the file. Its type is found from its content, not from Content-Type: MP3, Ogg or WAV "
                + "audio (at most 1 MB) under /recordings, WebP, JPEG or SVG pictures (at most 2 MB) under /pictures. "
                + "An SVG is kept sanitised. The file is kept by its hash, and is public only once a release names it.")
            // Described for the contract only: a Content-Type filter on the route would answer
            // before authentication, and the declared type is never trusted anyway.
            .AddOpenApiOperationTransformer((operation, _, _) =>
            {
                operation.RequestBody = new OpenApiRequestBody
                {
                    Required = true,
                    Description = "The file.",
                    Content = new Dictionary<string, OpenApiMediaType>
                    {
                        ["application/octet-stream"] = new() { Schema = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" } },
                    },
                };
                return Task.CompletedTask;
            })
            .Produces<UploadedAssetResponse>(StatusCodes.Status201Created)
            .Produces<UploadedAssetResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType);

        admin.MapGet("/assets", async (string? folder, string? after, int? limit, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(
                    await sender.Send(new ListAssetsQuery(folder, after, limit ?? ListAssetsQuery.DefaultLimit), cancellation),
                    LibraryResponse.From,
                    "The library"))
            .WithName("listAssets")
            .WithSummary("One page of the asset library, by folder, with the documents that use each file.")
            .WithDescription("folder is pictures or recordings, or a folder below one; after is the last path of the page before; limit is 1 to 200, 100 when absent.")
            .Produces<LibraryResponse>()
            .ProducesValidationProblem();

        admin.MapGet("/assets/{folder}/{**path}", async (string folder, string path, HttpContext http, ISender sender, CancellationToken cancellation) =>
                Endpoints.Responses.RespondFile(http, await sender.Send(new GetDraftAssetQuery($"/{folder}/{path}"), cancellation)))
            .WithName("getDraftAsset")
            .WithSummary("The bytes the asset library holds at a path, published or not.")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .Produces(StatusCodes.Status304NotModified)
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapDelete("/assets/{folder}/{**path}", async (string folder, string path, ClaimsPrincipal user, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Removal(await sender.Send(new RemoveAssetCommand($"/{folder}/{path}", By(user)), cancellation)))
            .WithName("removeAsset")
            .WithSummary("Takes a path out of the asset library, unless a document still names it.")
            .WithDescription("409 carries usedBy: the documents to change first. The bytes are kept: a release may hold them.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        admin.MapKindEndpoints();
        admin.MapDocumentEndpoints();
        admin.MapReleaseEndpoints();
        return routes;
    }

    private static async Task<IResult> UploadAsync(
        string folder,
        string path,
        HttpRequest request,
        ClaimsPrincipal user,
        ISender sender,
        CancellationToken cancellationToken)
    {
        // Nothing past the largest file any kind allows is read.
        var content = await ReadAtMostAsync(request.Body, MediaType.MaxUploadBytes + 1, cancellationToken);
        var asset = $"/{folder}/{path}";
        var result = await sender.Send(new UploadAssetCommand(asset, content, By(user)), cancellationToken);
        return AdministrationResults.Change(result, UploadedAssetResponse.From, created: _ => $"{AdministrationServices.PathPrefix}/assets{asset}");
    }

    /// <summary>Who did it: the token's subject. Never anything about a child.</summary>
    public static string By(ClaimsPrincipal user) =>
        user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub") ?? AdministrationServices.ContentEditorRole;

    private static async Task<byte[]> ReadAtMostAsync(Stream body, int limit, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while (buffer.Length < limit && (read = await body.ReadAsync(chunk.AsMemory(0, (int)Math.Min(chunk.Length, limit - buffer.Length)), cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
