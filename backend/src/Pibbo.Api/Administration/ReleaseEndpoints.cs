using System.Security.Claims;
using MediatR;
using Pibbo.Api.Contracts;
using Pibbo.Application.Releases;

namespace Pibbo.Api.Administration;

/// <summary>Publishing the draft, the releases, and restoring one into the draft.</summary>
public static class ReleaseEndpoints
{
    public static RouteGroupBuilder MapReleaseEndpoints(this RouteGroupBuilder admin)
    {
        admin.MapGet("/releases", async (int? before, int? limit, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(
                    await sender.Send(new ListReleasesQuery(before, limit ?? ListReleasesQuery.DefaultLimit), cancellation),
                    ReleasesResponse.From,
                    "The releases"))
            .WithName("listReleases")
            .WithSummary("One page of releases, newest first.")
            .WithDescription("before is the number to continue below; limit is 1 to 100, 20 when absent.")
            .Produces<ReleasesResponse>()
            .ProducesValidationProblem();

        admin.MapGet("/releases/{number:int}", async (int number, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Read(await sender.Send(new GetReleaseQuery(number), cancellation), ReleaseResponse.From, "The release"))
            .WithName("getRelease")
            .WithSummary("One release, with its documents and files.")
            .Produces<ReleaseResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin.MapPost("/releases", async (PublishRequest? request, ClaimsPrincipal user, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Change(
                    await sender.Send(new PublishReleaseCommand(request?.Note, AdministrationEndpoints.By(user)), cancellation),
                    ReleaseSummaryResponse.From,
                    created: release => $"{AdministrationServices.PathPrefix}/releases/{release.Number}"))
            .WithName("publishRelease")
            .WithSummary("Publishes the draft as the next release, served from the next request on.")
            .WithDescription("400 names each problem when the draft no longer passes every check; 409 when it equals the release served.")
            .Produces<ReleaseSummaryResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        admin.MapPost("/releases/{number:int}/restore", async (int number, ClaimsPrincipal user, ISender sender, CancellationToken cancellation) =>
                AdministrationResults.Change(
                    await sender.Send(new RestoreReleaseCommand(number, AdministrationEndpoints.By(user)), cancellation),
                    restored => new RestoreResponse { Documents = restored.Documents, Assets = restored.Assets }))
            .WithName("restoreRelease")
            .WithSummary("Makes the draft an earlier release's documents and files. It publishes nothing.")
            .WithDescription("409 names each problem when that release no longer passes the kinds read now; the draft is then unchanged.")
            .Produces<RestoreResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return admin;
    }
}
