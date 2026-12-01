using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PTS.Domain.Entities;
using PTS.Domain.Entities.Identities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Infrastructure.Persistence.Configurations;

internal sealed class KycConfiguration
    : IEntityTypeConfiguration<BusinessProfile>,
        IEntityTypeConfiguration<KycSubmission>,
        IEntityTypeConfiguration<KycApplication>,
        IEntityTypeConfiguration<PersonalKycApplication>,
        IEntityTypeConfiguration<KycDocument>,
        IEntityTypeConfiguration<KycDocumentPage>
{
    internal const string InitialFilingIndex = "IX_KycSubmissions_BusinessProfileId";
    internal const string ApplicantRequestIndex = "IX_KycSubmissions_ApplicantId_RequestId";

    public void Configure(EntityTypeBuilder<BusinessProfile> builder)
    {
        builder.Property(profile => profile.Type).HasConversion<string>().HasMaxLength(24);
        builder.Property(profile => profile.NameEn).HasMaxLength(200);
        builder.Property(profile => profile.NameNp).HasMaxLength(200);
        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(profile => profile.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Ward>()
            .WithMany()
            .HasForeignKey(profile => profile.PrimaryWardId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<KycSubmission> builder)
    {
        builder.HasKey(submission => submission.Reference);
        builder.Property(submission => submission.RequestFingerprint).HasMaxLength(64);
        builder
            .HasIndex(submission => submission.BusinessProfileId)
            .IsUnique()
            .HasDatabaseName(InitialFilingIndex);
        builder
            .HasIndex(submission => new { submission.ApplicantId, submission.RequestId })
            .IsUnique()
            .HasDatabaseName(ApplicantRequestIndex);
        builder
            .HasOne(submission => submission.BusinessProfile)
            .WithMany()
            .HasForeignKey(submission => new
            {
                submission.BusinessProfileId,
                submission.ApplicantId,
            })
            .HasPrincipalKey(profile => new { profile.Id, profile.OwnerId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Municipality>()
            .WithMany()
            .HasForeignKey(submission => submission.ReviewMunicipalityId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(submission => submission.Applications)
            .WithOne()
            .HasForeignKey(application => application.SubmissionReference);
    }

    public void Configure(EntityTypeBuilder<KycApplication> builder)
    {
        builder.ToTable("KycApplications");
        builder
            .HasDiscriminator<string>("Kind")
            .HasValue<PersonalKycApplication>("Personal")
            .HasValue<BusinessKycApplication>("Business");
        builder.Property("Kind").HasMaxLength(24);
        builder.HasIndex(nameof(KycApplication.SubmissionReference), "Kind").IsUnique();
        builder
            .Property(application => application.Status)
            .HasConversion<string>()
            .HasMaxLength(24);
        builder.Property(application => application.NameEn).HasMaxLength(200);
        builder.Property(application => application.NameNp).HasMaxLength(200);
        builder
            .HasOne(application => application.Ward)
            .WithMany()
            .HasForeignKey(application => application.WardId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasMany(application => application.Documents)
            .WithOne()
            .HasForeignKey(document => document.ApplicationId);
    }

    public void Configure(EntityTypeBuilder<PersonalKycApplication> builder)
    {
        builder.Property(application => application.BirthDateBs).HasMaxLength(10);
        builder.Property(application => application.CitizenshipIssueDateBs).HasMaxLength(10);
        builder
            .Property(application => application.RejectionReason)
            .HasMaxLength(PersonalKycApplication.MaximumRejectionReasonLength);
        builder
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(application => application.ReviewedById)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<District>()
            .WithMany()
            .HasForeignKey(application => application.CitizenshipIssuingDistrictId)
            .OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<KycDocument> builder)
    {
        builder.ToTable("KycDocuments");
        builder.Property(document => document.Category).HasConversion<string>().HasMaxLength(24);
        builder.Property(document => document.Number).HasMaxLength(200);
        builder.HasIndex(document => new { document.ApplicationId, document.Category }).IsUnique();
        builder
            .HasMany(document => document.Pages)
            .WithOne()
            .HasForeignKey(page => page.DocumentId);
    }

    public void Configure(EntityTypeBuilder<KycDocumentPage> builder)
    {
        builder.ToTable("KycDocumentPages");
        builder.HasKey(page => new { page.DocumentId, page.PageNumber });
        builder.Property(page => page.Label).HasConversion<string>().HasMaxLength(24);
        builder.Property(page => page.ContentType).HasMaxLength(24);
    }
}
