namespace PTS.Application.Features.Kyc.Queries.GetMyBusiness;

public sealed record ActiveBusiness(Guid Id, string Name, string Kind, Guid? FactoryId);
