using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

public sealed class BusinessKycConfiguration : IEntityTypeConfiguration<BusinessKycApplication>
{
    public void Configure(EntityTypeBuilder<BusinessKycApplication> b)
    {
        b.HasOne<Municipality>()
            .WithMany()
            .HasForeignKey(x => x.MunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Ward>().WithMany().HasForeignKey(x => x.WardId).OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ApprovedBusinessConfiguration : IEntityTypeConfiguration<ApprovedBusiness>
{
    public void Configure(EntityTypeBuilder<ApprovedBusiness> b)
    {
        b.HasOne<BusinessKycApplication>()
            .WithOne()
            .HasForeignKey<ApprovedBusiness>(x => x.ApplicationId);
        b.HasOne<User>()
            .WithOne()
            .HasForeignKey<ApprovedBusiness>(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        b.HasOne<Factory>()
            .WithOne()
            .HasForeignKey<ApprovedBusiness>(x => x.FactoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
