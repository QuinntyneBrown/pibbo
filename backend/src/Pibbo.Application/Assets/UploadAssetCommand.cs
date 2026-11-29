using FluentValidation;
using MediatR;
using Pibbo.Application.Abstractions;
using Pibbo.Application.Administration;
using Pibbo.Application.Content;
using Pibbo.Domain.Assets;

namespace Pibbo.Application.Assets;

/// <summary>
/// Keeps a picture or a recording in the asset library: its bytes under their hash, and the path
/// pointing at that hash. Nothing is public until a release names it. <see cref="Content"/> holds
/// at most one byte more than <see cref="MediaType.MaxUploadBytes"/>: anything longer was not read.
/// </summary>
public sealed record UploadAssetCommand(string Path, byte[] Content, string By) : IRequest<ChangeResult<AssetEntry>>;

/// <summary>The error codes the API answers with 413 and 415; any other failure is 400.</summary>
public static class UploadErrorCodes
{
    public const string TooLarge = "payload-too-large";
    public const string Unsupported = "unsupported-media-type";
}

public sealed class UploadAssetCommandValidator : AbstractValidator<UploadAssetCommand>
{
    public UploadAssetCommandValidator()
    {
        ClassLevelCascadeMode = CascadeMode.Stop;

        RuleFor(command => command.Path)
            .Must(AssetPath.IsWellFormed)
            .OverridePropertyName("path")
            .WithErrorCode("asset-path")
            .WithMessage("A path is /pictures/… or /recordings/… in lowercase letters, digits, hyphens and underscores.");

        RuleFor(command => command.Content)
            .Must(content => content.Length <= MediaType.MaxUploadBytes)
            .OverridePropertyName("file")
            .WithErrorCode(UploadErrorCodes.TooLarge)
            .WithMessage($"No file may be larger than {MediaType.MaxUploadBytes / MediaType.Megabyte} MB.");

        RuleFor(command => command)
            .Must(command => MediaType.Sniff(command.Content) is { } type
                && type.FitsPath(command.Path)
                && (type != MediaType.Svg || SvgSanitiser.Sanitise(command.Content) is not null))
            .OverridePropertyName("file")
            .WithErrorCode(UploadErrorCodes.Unsupported)
            .WithMessage("A file is MP3, Ogg or WAV audio under /recordings, or a WebP, JPEG or SVG picture under /pictures, named for what it is.");

        RuleFor(command => command)
            .Must(command => command.Content.Length <= MediaType.Sniff(command.Content)!.MaxBytes)
            .OverridePropertyName("file")
            .WithErrorCode(UploadErrorCodes.TooLarge)
            .WithMessage("A recording may be at most 1 MB and a picture at most 2 MB.");
    }
}

/// <summary>
/// An upload only adds a path or points it at new bytes, so it never takes away anything a
/// document names: it needs no check of the draft. It is still written against the draft it read.
/// </summary>
public sealed class UploadAssetCommandHandler(IDraftStore drafts, IBlobStore blobs, TimeProvider clock)
    : IRequestHandler<UploadAssetCommand, ChangeResult<AssetEntry>>
{
    public async Task<ChangeResult<AssetEntry>> Handle(UploadAssetCommand request, CancellationToken cancellationToken)
    {
        var type = MediaType.Sniff(request.Content)!;
        var content = type == MediaType.Svg ? SvgSanitiser.Sanitise(request.Content)! : request.Content;
        var hash = ContentHash.OfBytes(content);

        // The blob first: the library never names a hash with no bytes behind it.
        await blobs.SaveAsync(hash, content, cancellationToken);
        var entry = new AssetEntry(request.Path, hash, type.ContentType, content.Length, request.By, clock.GetUtcNow());
        return await DraftWrites.WriteAsync(
            drafts,
            draft => DraftPlan<AssetEntry>.Write(
                DraftChange.Assets([entry], []),
                draft.Asset(request.Path) is null ? ChangeResult<AssetEntry>.Created(entry) : ChangeResult<AssetEntry>.Done(entry)),
            cancellationToken);
    }
}
