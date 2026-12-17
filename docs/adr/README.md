# Architecture decision records

An architecture decision record (ADR) explains **why** we chose a design. Use the [requirements and implementation guides](../README.md) to check what is in scope and what runs today.

**Current** guides new work. **Provisional** is a working choice that needs confirmation. **Superseded** explains an earlier design. These labels describe decisions, not implementation progress. The [numbered files](./) give the decision order; the tables below group them by topic.

## Registration and access

| ADR | Decision | Status |
|---|---|---|
| [0013](0013-register-business-and-first-unit.md) | Create the Business and its first Business Unit together | Current |
| [0011](0011-verify-independent-collector-identity.md) | Verify an independent collector’s identity before activation | Provisional |
| [0012](0012-scope-staff-roles-to-business-and-location.md) | Scope staff roles to a business and operating location | Current |

## Products, batches and quantities

| ADR | Decision | Status |
|---|---|---|
| [0009](0009-share-products-and-delegate-variants.md) | Share product definitions and let businesses manage variants | Current |
| [0002](0002-distinguish-batch-and-unit-journeys.md) | Distinguish a batch’s history from an individual item’s journey | Current |
| [0003](0003-preserve-batch-identity-across-transfers.md) | Preserve batch identity on transfer and link transformed outputs to inputs | Current |
| [0010](0010-preserve-original-measurements.md) | Keep the original measurements when reconciling quantities | Current |

## Tracking goods from origin to sale

| ADR | Decision | Status |
|---|---|---|
| [0005](0005-start-traceability-at-first-participation.md) | Start the recorded journey at the first participating business | Current |
| [0004](0004-track-custody-and-reconcile-transfers.md) | Track custody separately from ownership and reconcile transfers | Current |
| [0006](0006-scope-qr-printing-to-packaged-products.md) | Start with packaged products and separate batch identity from QR printing | Current |
| [0008](0008-preserve-finalized-traceability-records.md) | Preserve finalized records when correcting mistakes | Current |
| [0007](0007-separate-recalls-from-traceability.md) | Defer recall management while supporting traceability | Current |

## Earlier decisions

| ADR | Decision | Status |
|---|---|---|
| [0001](0001-link-approved-factory-business.md) | Optionally link a matching factory on approval in the [existing portal](../kyc/implementation.md) | Superseded by ADR-0013 for Business Accounts |

## Adding or replacing a decision

1. Use the next unused four-digit number and a short filename, for example `0014-short-decision.md`. Keep IDs and paths stable when grouping records.
2. Describe the problem, choice and reason in a few sentences. Link to the relevant requirement for the detailed rules.
3. Add one row under the relevant heading here. If a decision replaces another, link the records in both directions and move the old row to **Earlier decisions** while it still explains running code.
