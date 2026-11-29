using Microsoft.EntityFrameworkCore;

namespace Pibbo.Infrastructure.Persistence;

/// <summary>The content database: the draft and the releases. It has tables for content and for nothing else.</summary>
public sealed class ContentDbContext(DbContextOptions<ContentDbContext> options) : DbContext(options)
{
    private const int MaxIdLength = 64;
    private const int MaxPathLength = Domain.Assets.AssetPath.MaxLength;
    private const int MaxHashLength = 64;
    private const int MaxTagLength = 66;
    private const int MaxByLength = 128;
    private const int MaxTypeLength = 32;
    private const int MaxNoteLength = 400;

    public DbSet<DraftStateRow> DraftState => Set<DraftStateRow>();

    public DbSet<DraftDocumentRow> DraftDocuments => Set<DraftDocumentRow>();

    public DbSet<AssetRow> Assets => Set<AssetRow>();

    public DbSet<ReleaseRow> Releases => Set<ReleaseRow>();

    public DbSet<ReleaseDocumentRow> ReleaseDocuments => Set<ReleaseDocumentRow>();

    public DbSet<ReleaseAssetRow> ReleaseAssets => Set<ReleaseAssetRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DraftStateRow>(state =>
        {
            state.ToTable("draft_state");
            state.Property(row => row.Id).ValueGeneratedNever();
            state.Property(row => row.Version).IsConcurrencyToken();
            state.HasData(new DraftStateRow { Id = DraftStateRow.OnlyId, Version = 0 });
        });

        modelBuilder.Entity<DraftDocumentRow>(document =>
        {
            document.ToTable("draft_documents");
            document.HasKey(row => row.Id);
            document.Property(row => row.Id).HasMaxLength(MaxIdLength);
            document.Property(row => row.Kind).HasMaxLength(MaxIdLength);
            document.Property(row => row.ETag).HasMaxLength(MaxTagLength);
            document.Property(row => row.SavedBy).HasMaxLength(MaxByLength);
        });

        modelBuilder.Entity<AssetRow>(asset =>
        {
            asset.ToTable("assets");
            asset.HasKey(row => row.Path);
            asset.Property(row => row.Path).HasMaxLength(MaxPathLength);
            asset.Property(row => row.Hash).HasMaxLength(MaxHashLength);
            asset.Property(row => row.ContentType).HasMaxLength(MaxTypeLength);
            asset.Property(row => row.UploadedBy).HasMaxLength(MaxByLength);
        });

        modelBuilder.Entity<ReleaseRow>(release =>
        {
            release.ToTable("releases");
            release.HasKey(row => row.Number);

            // The number is chosen by the publisher; the key refuses a second release with it.
            release.Property(row => row.Number).ValueGeneratedNever();
            release.Property(row => row.ETag).HasMaxLength(MaxTagLength);
            release.Property(row => row.PublishedBy).HasMaxLength(MaxByLength);
            release.Property(row => row.Note).HasMaxLength(MaxNoteLength);
        });

        modelBuilder.Entity<ReleaseDocumentRow>(document =>
        {
            document.ToTable("release_documents");
            document.HasKey(row => new { row.ReleaseNumber, row.DocumentId });
            document.Property(row => row.DocumentId).HasMaxLength(MaxIdLength);
            document.Property(row => row.Kind).HasMaxLength(MaxIdLength);
            document.Property(row => row.ETag).HasMaxLength(MaxTagLength);
            document.HasOne<ReleaseRow>().WithMany().HasForeignKey(row => row.ReleaseNumber);
        });

        modelBuilder.Entity<ReleaseAssetRow>(asset =>
        {
            asset.ToTable("release_assets");
            asset.HasKey(row => new { row.ReleaseNumber, row.Path });
            asset.Property(row => row.Path).HasMaxLength(MaxPathLength);
            asset.Property(row => row.Hash).HasMaxLength(MaxHashLength);
            asset.Property(row => row.ContentType).HasMaxLength(MaxTypeLength);
            asset.HasOne<ReleaseRow>().WithMany().HasForeignKey(row => row.ReleaseNumber);
        });
    }
}
