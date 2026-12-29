using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EpicCloud.Persistence.Configurations;

public sealed class FileRecordConfiguration : IEntityTypeConfiguration<FileRecord>
{
    public void Configure(EntityTypeBuilder<FileRecord> builder)
    {
        builder.ToTable("Files").HasKey(file => file.Id);
        builder.HasIndex(file => new { file.OwnerId, file.FolderId, file.NameNormalized }).IsUnique();
        builder.HasOne<FolderRecord>().WithMany().HasForeignKey(file => file.FolderId).OnDelete(DeleteBehavior.Cascade);
    }
}
