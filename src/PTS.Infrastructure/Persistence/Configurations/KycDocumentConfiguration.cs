using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

public sealed class KycDocumentConfiguration : IEntityTypeConfiguration<KycDocument>
{
    public void Configure(EntityTypeBuilder<KycDocument> builder)
    {
        builder.HasOne<BusinessKycApplication>().WithMany().HasForeignKey(d => d.BusinessKycApplicationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasKey(document => document.Id);
        builder.HasOne<PersonalKycApplication>()
            .WithMany()
            .HasForeignKey(document => document.PersonalKycApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(document => new { document.PersonalKycApplicationId, document.DocumentType })
            .IsUnique();

        builder.HasIndex(d => d.PersonalKycApplicationId).HasDatabaseName("IX_KycDocuments_OneLandProof").IsUnique().HasFilter("\"DocumentType\" IN (6,7)");

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_KycDocuments_Section", "(\"BusinessKycApplicationId\" IS NOT NULL) = (\"DocumentType\" > 3)");
            table.HasCheckConstraint("CK_KycDocuments_DocumentType", "\"DocumentType\" BETWEEN 1 AND 7");
            table.HasCheckConstraint("CK_KycDocuments_FileReference", "\"FileReference\" ~ '[^[:space:]]'");
        });
    }
}
