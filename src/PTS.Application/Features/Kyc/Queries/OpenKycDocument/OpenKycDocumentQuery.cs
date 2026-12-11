using PTS.Application.Abstractions.Messaging;
using PTS.Application.Authorization;

namespace PTS.Application.Features.Kyc.Queries.OpenKycDocument;

[RequirePermission(Permissions.Kyc.ReadFile)]
public sealed record OpenKycDocumentQuery(Guid DocumentId) : IQuery<Stream>;
