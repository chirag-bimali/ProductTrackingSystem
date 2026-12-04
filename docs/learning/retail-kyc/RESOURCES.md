# Retail KYC Profile Resolution Resources

## Knowledge

- [Code: RetailKycProfileResolution.cs](../../../src/PTS.Application/Features/Kyc/Commands/SubmitRetailKyc/Filing/RetailKycProfileResolution.cs)
  The policy under review: ordered guards, three-state result, repository reads.
- [Executable spec: RetailKycTests.cs](../../../tests/PTS.API.Tests/Kyc/RetailKycTests.cs)
  Use for: actual HTTP outcomes — ownership, replay, concurrent filings, retry after a failed write.
- [API contract: docs/retail-kyc.md](../../../docs/retail-kyc.md)
  Use for: what clients are promised — optional profile ID, 201/409 semantics, receipt replay.
- [ADR 0001: Group Personal and Business KYC Applications](../../../docs/adr/0001-group-personal-and-business-kyc.md)
  Use for: why one submission carries two applications and why business fields are snapshotted.
- [Schema: KycConfiguration.cs](../../../src/PTS.Infrastructure/Persistence/Configurations/KycConfiguration.cs)
  Use for: the unique indexes that enforce one initial filing per profile and per request.
- [Repository: KycSubmissionRepository.cs](../../../src/PTS.Infrastructure/Persistence/Repositories/KycSubmissionRepository.cs)
  Use for: ownership scoping, unique-violation handling, and commit semantics in `TryFileAsync`.
- [Microsoft Learn: Pattern matching](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/functional/pattern-matching)
  Use for: the `is not { }` null-check-and-unwrap idiom.
- [Microsoft Learn: EF Core indexes](https://learn.microsoft.com/en-us/ef/core/modeling/indexes)
  Use for: unique constraints as invariants, not just performance.
- [Microsoft Learn: EF Core transactions](https://learn.microsoft.com/en-us/ef/core/saving/transactions)
  Use for: explicit transactions and commit-failure behavior.

## Wisdom (Communities)

- [EF Core GitHub discussions](https://github.com/dotnet/efcore/discussions)
  Use for: concurrency, transaction, and unique-constraint questions answered by framework maintainers.
- [Software Engineering Stack Exchange](https://softwareengineering.stackexchange.com/)
  Use for: design-review critique of error semantics and layering.

## Gaps

- No ADR records why profile resolution returns `AlreadyFiled` as a success value instead of an error. Candidate for a design record.
