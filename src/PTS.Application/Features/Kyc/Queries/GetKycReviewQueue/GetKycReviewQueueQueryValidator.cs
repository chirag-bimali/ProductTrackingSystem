using FluentValidation;

namespace PTS.Application.Features.Kyc.Queries.GetKycReviewQueue;

public sealed class GetKycReviewQueueQueryValidator : AbstractValidator<GetKycReviewQueueQuery>
{
    public GetKycReviewQueueQueryValidator()
    {
        RuleFor(query => query.PageNumber).GreaterThan(0);
        RuleFor(query => query.PageSize).InclusiveBetween(1, 100);
    }
}
