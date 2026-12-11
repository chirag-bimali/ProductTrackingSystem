using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

public sealed class KycReviewHistoryConfiguration : IEntityTypeConfiguration<KycReviewHistory>
{
    public void Configure(EntityTypeBuilder<KycReviewHistory> builder)
    {
        builder.HasOne<BusinessKycApplication>().WithMany().HasForeignKey(h => h.BusinessKycApplicationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasKey(h => h.Id);
        builder.HasOne<PersonalKycApplication>().WithMany()
            .HasForeignKey(h => h.PersonalKycApplicationId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany()
            .HasForeignKey(h => h.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Municipality>().WithMany()
            .HasForeignKey(h => h.ReviewMunicipalityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(h => new { h.PersonalKycApplicationId, h.ReviewedAt, h.Id });
        builder.ToTable(nameof(KycReviewHistory), table =>
        {
            table.HasCheckConstraint("CK_KycReviewHistory_Decision",
                $"\"Decision\" IN ({(int)KycReviewDecision.Approved}, {(int)KycReviewDecision.Rejected})");
            table.HasCheckConstraint("CK_KycReviewHistory_RejectionReason",
                $"\"Decision\" <> {(int)KycReviewDecision.Rejected} OR (\"Reason\" IS NOT NULL AND \"Reason\" ~ '[^[:space:]]')");
        });
    }
}
