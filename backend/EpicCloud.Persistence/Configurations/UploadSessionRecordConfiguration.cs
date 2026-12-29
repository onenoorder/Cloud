using EpicCloud.Persistence.Gateways;
using EpicCloud.Persistence.Infrastructure;
using EpicCloud.Persistence.Mappers;
using EpicCloud.Persistence.Records;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EpicCloud.Persistence.Configurations;

public sealed class UploadSessionRecordConfiguration : IEntityTypeConfiguration<UploadSessionRecord>
{
    public void Configure(EntityTypeBuilder<UploadSessionRecord> builder)
    {
        builder.ToTable("UploadSessions").HasKey(session => session.Id);
        builder.HasIndex(session => session.OwnerId);
        builder.HasOne<FolderRecord>().WithMany().HasForeignKey(session => session.TargetFolderId).OnDelete(DeleteBehavior.Cascade);
    }
}
