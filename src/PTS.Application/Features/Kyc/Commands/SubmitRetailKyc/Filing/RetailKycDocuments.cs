using PTS.Application.Abstractions.Persistence;
using PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Evidence;
using PTS.Domain.Entities.Kyc;

namespace PTS.Application.Features.Kyc.Commands.SubmitRetailKyc.Filing;

internal sealed class RetailKycDocuments(IReadOnlyList<ValidatedKycUpload> evidence)
{
    private readonly List<KycFileWrite> _staged = [];

    public IReadOnlyList<KycFileWrite> Staged => _staged;

    public KycDocument Create(KycDocumentCategory category, string? number = null)
    {
        var pages = new List<KycDocumentPage>();
        foreach (var file in evidence.Where(file => file.Category == category))
        {
            var key = Guid.NewGuid();
            _staged.Add(new(key, file.Upload.OpenReadStream));
            pages.Add(
                new(pages.Count + 1, file.Label, key, file.Format.ContentType, file.Upload.Length)
            );
        }

        return new(category, number, pages);
    }
}
