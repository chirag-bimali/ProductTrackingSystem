using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

public class PersonalKycApplicationConfiguration : IEntityTypeConfiguration<PersonalKycApplication>
{
    public void Configure(EntityTypeBuilder<PersonalKycApplication> builder)
    {
        builder.HasKey(application => application.Id);
        builder.Property(application => application.Version).IsRowVersion();

        builder.HasIndex(application => application.CitizenshipNumber)
            .IsUnique()
            .HasFilter(
                $"\"Status\" IN ({(int)KycApplicationStatus.PendingReview}, {(int)KycApplicationStatus.Approved})"
            );

        builder.HasOne<User>()
            .WithOne()
            .HasForeignKey<PersonalKycApplication>(application => application.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Municipality>()
            .WithMany()
            .HasForeignKey(application => application.ResidentialMunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Ward>()
            .WithMany()
            .HasForeignKey(application => application.ResidentialWardId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
