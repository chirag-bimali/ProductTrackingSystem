using PTS.Application.Abstractions.Messaging;

namespace PTS.Application.Features.Kyc.Queries.OpenKycDocument;

public sealed record OpenKycDocumentQuery(Guid DocumentId) : IQuery<Stream>;
