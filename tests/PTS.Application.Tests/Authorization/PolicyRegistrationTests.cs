using Microsoft.Extensions.DependencyInjection;
using PTS.Application.Abstractions.Persistence;
using PTS.Application.Authorization;
using PTS.Application.Authorization.Policies.Kyc;
using PTS.Application.Features.Kyc.Queries.GetApplicantReview;
using PTS.Application.Features.Kyc.Queries.GetReviewQueue;
using Xunit;

namespace PTS.Application.Tests.Authorization;

public sealed class PolicyRegistrationTests
{
    [Theory]
    [InlineData(true, true, 1)]
    [InlineData(true, false, 1)]
    [InlineData(false, true, 0)]
    public async Task Policies_share_assignment_but_only_final_review_checks_signoff(
        bool assigned, bool signedOff, int expectedSignoffChecks)
    {
        var context = new AuthorizationContext(Guid.NewGuid(), Guid.NewGuid());
        var services = new ServiceCollection();
        services.AddScoped<IKycReviewReader>(_ => new ReviewReader(context, assigned));
        services.AddScoped(_ => new SignoffRule(signedOff));
        services.AddScoped<PolicyProvider>();
        services.AddPolicy(
            KycPolicyNames.ApplicationReview,
            rules => rules.Require<ReviewerAssignedToApplication>()
        );
        services.AddPolicy("test.final-review", rules =>
            rules.Require<ReviewerAssignedToApplication>().Require<SignoffRule>());

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var policies = scope.ServiceProvider.GetRequiredService<PolicyProvider>();
        var review = Assert.IsAssignableFrom<IPolicy>(
            policies.Find(KycPolicyNames.ApplicationReview)
        );
        var finalReview = Assert.IsAssignableFrom<IPolicy>(policies.Find("test.final-review"));

        Assert.False(await review.EvaluateAsync(context with { ResourceId = null }, default));
        Assert.Equal(assigned, await review.EvaluateAsync(context, default));
        Assert.Equal(assigned && signedOff, await finalReview.EvaluateAsync(context, default));
        Assert.Equal(expectedSignoffChecks, scope.ServiceProvider.GetRequiredService<SignoffRule>().Checks);
    }

    [Fact]
    public void Registration_rejects_a_policy_without_rules()
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentException>(() => services.AddPolicy("empty", _ => { }));
        Assert.Empty(services);
    }

    [Fact]
    public async Task Nested_conditions_evaluate_all_any_and_not()
    {
        var services = new ServiceCollection();
        services.AddScoped<PassingRule>();
        services.AddScoped<FailingRule>();
        services.AddScoped<PolicyProvider>();
        services.AddPolicy("test.nested", rules =>
            rules.Require(
                PolicyCondition.All(
                    PolicyCondition.Rule<PassingRule>(),
                    PolicyCondition.Any(
                        PolicyCondition.Rule<FailingRule>(),
                        PolicyCondition.Not(PolicyCondition.Rule<FailingRule>())
                    )
                )
            )
        );

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var policy = scope.ServiceProvider
            .GetRequiredService<PolicyProvider>()
            .Find("test.nested");

        Assert.NotNull(policy);
        Assert.True(await policy.EvaluateAsync(new AuthorizationContext(Guid.NewGuid(), null), default));
        Assert.Equal(1, scope.ServiceProvider.GetRequiredService<PassingRule>().Checks);
        Assert.Equal(2, scope.ServiceProvider.GetRequiredService<FailingRule>().Checks);
    }

    [Fact]
    public async Task Any_short_circuits_after_a_satisfied_condition()
    {
        var services = new ServiceCollection();
        services.AddScoped<PassingRule>();
        services.AddScoped<FailingRule>();
        services.AddScoped<PolicyProvider>();
        services.AddPolicy("test.short-circuit", rules =>
            rules.Require(
                PolicyCondition.Any(
                    PolicyCondition.Rule<PassingRule>(),
                    PolicyCondition.Not(PolicyCondition.Rule<FailingRule>())
                )
            )
        );

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var policy = scope.ServiceProvider
            .GetRequiredService<PolicyProvider>()
            .Find("test.short-circuit");

        Assert.NotNull(policy);
        Assert.True(await policy.EvaluateAsync(new AuthorizationContext(Guid.NewGuid(), null), default));
        Assert.Equal(0, scope.ServiceProvider.GetRequiredService<FailingRule>().Checks);
    }

    [Fact]
    public async Task All_short_circuits_after_a_failed_condition()
    {
        var services = new ServiceCollection();
        services.AddScoped<PassingRule>();
        services.AddScoped<FailingRule>();
        services.AddScoped<PolicyProvider>();
        services.AddPolicy("test.all-short-circuit", rules =>
            rules.Require(
                PolicyCondition.All(
                    PolicyCondition.Rule<FailingRule>(),
                    PolicyCondition.Rule<PassingRule>()
                )
            )
        );

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();
        var policy = scope.ServiceProvider
            .GetRequiredService<PolicyProvider>()
            .Find("test.all-short-circuit");

        Assert.NotNull(policy);
        Assert.False(await policy.EvaluateAsync(new AuthorizationContext(Guid.NewGuid(), null), default));
        Assert.Equal(0, scope.ServiceProvider.GetRequiredService<PassingRule>().Checks);
    }

    [Fact]
    public void Condition_groups_reject_empty_children()
    {
        Assert.Throws<ArgumentException>(() => PolicyCondition.All());
        Assert.Throws<ArgumentException>(() => PolicyCondition.Any());
    }

    private sealed class PassingRule : IAuthorizationRule
    {
        public int Checks { get; private set; }

        public Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct)
        {
            Checks++;
            return Task.FromResult(true);
        }
    }

    private sealed class FailingRule : IAuthorizationRule
    {
        public int Checks { get; private set; }

        public Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct)
        {
            Checks++;
            return Task.FromResult(false);
        }
    }

    private sealed class SignoffRule(bool signedOff) : IAuthorizationRule
    {
        public int Checks { get; private set; }

        public Task<bool> IsSatisfiedAsync(AuthorizationContext context, CancellationToken ct)
        {
            Checks++;
            return Task.FromResult(signedOff);
        }
    }

    private sealed class ReviewReader(AuthorizationContext expected, bool assigned) : IKycReviewReader
    {
        public Task<bool> IsAssignedToApplicationAsync(Guid reviewerId, Guid applicationId, CancellationToken ct)
        {
            Assert.Equal(expected.UserId, reviewerId);
            Assert.Equal(expected.ResourceId, applicationId);
            return Task.FromResult(assigned);
        }

        public Task<string?> GetReviewDocumentKeyAsync(Guid reviewerId, Guid documentId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<List<ReviewQueueItem>> GetQueueAsync(Guid reviewerId, CancellationToken ct) =>
            throw new NotSupportedException();

        public Task<ApplicantReview?> GetApplicantAsync(Guid reviewerId, Guid applicantId, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
