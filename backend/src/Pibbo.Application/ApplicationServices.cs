using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Pibbo.Application.Behaviors;
using Pibbo.Application.Content;

namespace Pibbo.Application;

public static class ApplicationServices
{
    /// <summary>
    /// The use cases, their validators, and the pipeline: a request is validated first, then the
    /// store is made ready, then it is handled.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(ApplicationServices).Assembly;
        services.AddValidatorsFromAssembly(assembly);
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ContentModel>();
        services.AddSingleton<ReleaseCache>();
        services.AddScoped<IPublishedContent, PublishedContent>();
        services.AddMediatR(mediatr =>
        {
            mediatr.RegisterServicesFromAssembly(assembly);
            mediatr.AddOpenBehavior(typeof(ValidationBehavior<,>));
            mediatr.AddOpenBehavior(typeof(ContentStoreBehavior<,>));
        });
        return services;
    }
}
