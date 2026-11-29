using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Seeding;

namespace Pibbo.Application.Behaviors;

/// <summary>
/// Makes the content store ready before a request reads it: built, and seeded when empty. Runs
/// after validation, so a malformed request reaches no store at all.
/// </summary>
public sealed class ContentStoreBehavior<TRequest, TResponse>(IContentStoreReadiness readiness)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        // Seeding is how the store becomes ready; it does not wait for itself.
        if (request is not SeedContentCommand)
        {
            await readiness.EnsureAsync(cancellationToken);
        }

        return await next(cancellationToken);
    }
}
