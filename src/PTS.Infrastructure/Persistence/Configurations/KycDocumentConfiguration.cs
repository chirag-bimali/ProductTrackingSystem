using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

public sealed class KycDocumentConfiguration : IEntityTypeConfiguration<KycDocument>
{
    public void Configure(EntityTypeBuilder<KycDocument> builder)
    {
        builder.HasKey(document => document.Id);
        builder.HasOne<PersonalKycApplication>()
            .WithMany()
            .HasForeignKey(document => document.PersonalKycApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(document => new { document.PersonalKycApplicationId, document.DocumentType })
            .IsUnique();

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_KycDocuments_DocumentType", "\"DocumentType\" IN (1, 2, 3)");
            table.HasCheckConstraint("CK_KycDocuments_FileReference", "\"FileReference\" ~ '[^[:space:]]'");
        });
    }
}
