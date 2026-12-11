using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

public class KycCaseConfiguration : IEntityTypeConfiguration<KycCase>
{
    public void Configure(EntityTypeBuilder<KycCase> builder)
    {
        builder.HasKey(kycCase => kycCase.Id);

        builder.HasOne<PersonalKycApplication>()
            .WithMany()
            .HasForeignKey(kycCase => kycCase.PersonalKycApplicationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Municipality>()
            .WithMany()
            .HasForeignKey(kycCase => kycCase.ReviewMunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.PersonalKycApplicationId).IsUnique();
        builder.HasOne(c => c.Business).WithOne().HasForeignKey<KycCase>(c => c.BusinessKycApplicationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
