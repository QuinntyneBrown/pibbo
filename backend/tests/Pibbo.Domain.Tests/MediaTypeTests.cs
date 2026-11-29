using Pibbo.Domain.Assets;

namespace Pibbo.Domain.Tests;

public sealed class MediaTypeTests
{
    [Fact]
    public void Given_the_start_of_a_wav_file_When_sniffed_Then_it_is_a_wav_recording_of_at_most_1_mb()
    {
        byte[] bytes = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WAVEfmt "u8];

        var type = MediaType.Sniff(bytes);

        Assert.Same(MediaType.Wav, type);
        Assert.Equal("audio/wav", type!.ContentType);
        Assert.Equal("wav", type.Extension);
        Assert.Equal(AssetPath.Recordings, type.Folder);
        Assert.Equal(MediaType.Megabyte, type.MaxBytes);
    }

    [Fact]
    public void Given_the_start_of_a_jpeg_file_When_sniffed_Then_it_is_a_jpeg_picture_of_at_most_2_mb()
    {
        byte[] bytes = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, .. "JFIF"u8];

        var type = MediaType.Sniff(bytes);

        Assert.Same(MediaType.Jpeg, type);
        Assert.Equal("image/jpeg", type!.ContentType);
        Assert.Equal("jpg", type.Extension);
        Assert.Equal(AssetPath.Pictures, type.Folder);
        Assert.Equal(2 * MediaType.Megabyte, type.MaxBytes);
    }

    [Fact]
    public void Given_a_riff_file_that_is_neither_wave_nor_webp_When_sniffed_Then_it_is_nothing()
    {
        byte[] bytes = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "AVI LIST"u8];

        Assert.Null(MediaType.Sniff(bytes));
    }

    [Fact]
    public void Given_a_riff_header_cut_short_When_sniffed_Then_it_is_nothing()
    {
        Assert.Null(MediaType.Sniff("RIFF\0\0\0\0WAV"u8));
        Assert.Null(MediaType.Sniff([0xFF, 0xD8]));
    }

    [Fact]
    public void Given_a_webp_file_When_sniffed_Then_it_is_still_webp()
    {
        byte[] bytes = [.. "RIFF"u8, 0x24, 0, 0, 0, .. "WEBPVP8 "u8];

        Assert.Same(MediaType.Webp, MediaType.Sniff(bytes));
    }

    [Theory]
    [InlineData("wav", "audio/wav")]
    [InlineData("jpg", "image/jpeg")]
    [InlineData("mp3", "audio/mpeg")]
    [InlineData("ogg", "audio/ogg")]
    [InlineData("webp", "image/webp")]
    [InlineData("svg", "image/svg+xml")]
    public void Given_an_extension_When_looked_up_Then_its_type_is_given(string extension, string contentType)
    {
        Assert.Equal(contentType, MediaType.ForExtension(extension)?.ContentType);
    }

    [Theory]
    [InlineData("jpeg")]
    [InlineData("WAV")]
    [InlineData("png")]
    [InlineData("")]
    public void Given_an_extension_no_type_has_When_looked_up_Then_it_is_nothing(string extension)
    {
        Assert.Null(MediaType.ForExtension(extension));
    }

    [Fact]
    public void Given_every_type_When_listed_Then_wav_and_jpeg_are_among_them()
    {
        Assert.Contains(MediaType.Wav, MediaType.All);
        Assert.Contains(MediaType.Jpeg, MediaType.All);
    }

    [Theory]
    [InlineData("/recordings/words/cat.wav", true)]
    [InlineData("/pictures/words/cat.wav", false)]
    [InlineData("/recordings/words/cat.mp3", false)]
    public void Given_a_path_When_a_wav_is_fitted_to_it_Then_only_a_recording_path_ending_in_wav_fits(string path, bool fits)
    {
        Assert.Equal(fits, MediaType.Wav.FitsPath(path));
    }
}
