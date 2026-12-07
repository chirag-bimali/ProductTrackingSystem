using PTS.Domain.Entities;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitKyc;

public sealed record SavedPersonalKycSubmission(
    PersonalKycApplication Application,
    Ward? SavedWard,
    IReadOnlyCollection<KycDocumentType> UploadedSlots
);
