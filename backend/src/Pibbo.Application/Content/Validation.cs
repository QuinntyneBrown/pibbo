using FluentValidation;
using Pibbo.Domain.Content;

namespace Pibbo.Application.Content;

/// <summary>The rules requests share. A message never repeats what was sent.</summary>
public static class RequestRules
{
    public static IRuleBuilderOptions<T, string> ContentId<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(Domain.Content.ContentId.IsWellFormed)
            .WithErrorCode("content-id")
            .WithMessage($"An id matches {Domain.Content.ContentId.Pattern}.");

    /// <summary>A note: the text allow-list, at most <paramref name="max"/> characters, and it may be empty.</summary>
    public static IRuleBuilderOptions<T, string?> Note<T>(this IRuleBuilder<T, string?> rule, int max) =>
        rule.Must(note => string.IsNullOrEmpty(note)
                || (ContentText.LengthOf(note) <= max && ContentText.HasOnlyAllowedCharacters(note) && ContentText.HasNoOuterSpace(note)))
            .WithErrorCode("text-characters")
            .WithMessage($"A note is at most {max} characters of {ContentText.Allowed}, with no space at either end.");
}
