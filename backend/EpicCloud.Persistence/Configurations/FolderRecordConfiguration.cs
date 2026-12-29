using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EpicCloud.Persistence.Configurations;

public sealed class FolderRecordConfiguration : IEntityTypeConfiguration<FolderRecord>
{
    public void Configure(EntityTypeBuilder<FolderRecord> builder)
    {
        builder.ToTable("Folders").HasKey(folder => folder.Id);
        builder.HasIndex(folder => new { folder.OwnerId, folder.ParentId, folder.NameNormalized }).IsUnique();
        builder.HasOne<FolderRecord>().WithMany().HasForeignKey(folder => folder.ParentId).OnDelete(DeleteBehavior.Cascade);
    }
}
