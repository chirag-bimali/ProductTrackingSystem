# Product requirements: trace packaged goods from origin to retail sale

**Working draft · 15 December 2026 · Original Q1–Q40 and [follow-up review](#open-decisions)**

**Current milestone · 17 December 2026:** Verify [KYC V1](../kyc/README.md) before starting factory receiving. A Business Account registers one Business and its first Business Unit. The unit can declare Factory, Wholesale and Retail in any combination. Review Personal KYC before Business KYC and allow [one successful correction per section](../kyc/application-lifecycle.md#correcting-and-resubmitting). Independent collectors follow the personal-only path. See the [V1 checks](../kyc/acceptance-scenarios.md).

Build and review one business activity at a time. Use the [ginger walkthrough](#walkthrough-ginger-powder) to see how the activities fit together. For each change, agree on an observable result, try it with sample goods and revise the requirements from what we learn. Revisit an open decision when the work depends on it.

## 1. What the product must answer

A customer holding a packet should be able to find out where its contents came from, who handled them and which parts of that history are known. A business investigating a suspect input should be able to find the goods and recipients it may have affected, even after mixing, processing, packaging and distribution.

| Starting point | Who needs the answer? | Expected result |
|---|---|---|
| A package | Customer | The public journey, contributing sources, basis for claims and gaps. Show an exact route only where records support it. |
| A finished batch or individual unit | Authorized business participant | The contributing input batches, transformations, quantities and handoffs the participant is permitted to inspect. |
| A suspect input | Authorized business participant | Potentially affected outputs, recipients, recorded balances, sales and returns. Distinguish affected branches from unrelated ones. |

The network supports independent businesses. Agriculture is the first use case; the concepts of goods, activities and transfers must also make sense outside farming. The initial scope is **packaged goods from a registered factory**. A journey can start earlier, but a downstream seller cannot introduce goods from an unregistered factory.

## 2. Who participates

| Activity | Registration | Responsibility |
|---|---|---|
| Produce or collect raw goods | Optional | Record production or collection when participating. Otherwise, the first participating recipient records what it received and who supplied it, to the extent known. |
| Operate the factory and package goods | Required | Continue existing batches or establish incoming batches, record transformations and packaging, and issue the consumer QR. |
| Redistribute finished goods | Required | Each distributor, wholesaler or dealer records its own receipts and dispatches. |
| Make the final retail sale | Required for the seller | Record each sale and any subsequent return. A factory can sell directly. |
| Transport goods only | Optional | Record custody when participating. Transport alone does not make a carrier a distributor. Transporter KYC is deferred. |
| Buy goods or view the public journey | None | Scan a package before or after purchase without an account or app. |

Farmers and collectors can [supply a factory without registering](../adr/0006-scope-qr-printing-to-packaged-products.md). When an unregistered collector delivers goods, the factory records the delivery and the origin the collector reports. The reported origin remains a declaration.

**Independent collector accounts (provisional).** An independent collector submits the same [citizenship evidence](../kyc/forms-and-documents.md#personal-form) as an owner. The home municipality reviews Personal KYC. The collector can sign in before approval but can record collections, create batches and dispatch goods only after approval.

One business identity can perform several approved activities. Its staff act under their own permissions. Legally separate businesses remain distinct even under one owner. Do not invent a transfer between roles inside one business. The first mutually confirmed transaction establishes a trading relationship without a separate connection request.

Business approval [creates the Business and first Business Unit together](../adr/0013-register-business-and-first-unit.md). A unit selling its own products to consumers can declare both Factory and Retail. Registering the unit does not certify product claims.

### Staff access in V1

Use [role-based access control scoped to the business and operating location](../adr/0012-scope-staff-roles-to-business-and-location.md). A role granted at one site gives no authority at another. Each business owns its roles and permission grants. Roles are data, not hard-coded.

Staff access is a later milestone, separate from Business Account registration. The initial protected staff role is **Factory Admin**. For a factory, the verified owner or authorized co-owner who applied is the intended first administrator. The role covers all permitted actions at the site and cannot be deleted or stripped of permissions. The Factory Admin creates and assigns other roles and chooses their permissions from the system's defined list of actions.

## 3. How the journey is recorded

### Choose products and variants

- Platform administrators maintain shared categories and products. A business searches the catalogue first and can request a missing product. For example, **Spices** is a category and **Ginger powder** is a product.
- The brand owner or its authorized manufacturer maintains the commercial variants. A change from a 100 g packet to a 200 g packet creates a distinct variant. Earlier batches retain their original pack size.
- The business establishing a batch records it against the goods it actually handled. The packaging factory records each run against its variant. Distributors and retailers reuse those definitions, even if they use local names or stock codes.

### Establish origin without requiring a printer

- Continue an existing traceable batch when one is identifiable. Otherwise, the first person or business to record the goods establishes a batch. A receipt from an external farmer is evidence of receipt, not a confirmed harvest record.
- Prefer individual supplier contributions. A collective declaration such as “400 kg from several farms in Ilam” is acceptable when finer detail is unavailable. Preserve the source of the declaration and any uncertainty. Never infer which farm supplied a particular portion from a collective declaration.
- Allow assisted registration. Later registration does not confirm earlier claims. The participant must be reliably linked to a historical transaction and explicitly confirm it.
- Give each batch a unique reference. A physical QR is unnecessary at creation. The business must keep goods distinguishable to the precision it claims. If that link is lost, show the gap.

### Preserve or change batch identity

A product describes the goods, such as ginger powder. A product variant describes a commercial form, such as a particular brand's 100 g packet. A batch identifies goods with a shared production or handling history. The business sets boundaries according to its process and applicable rules.

| Activity | Required result |
|---|---|
| Store, transport, split quantities or transfer goods | Keep the batch identity. Record where each quantity goes. |
| Group identifiable goods in sacks, cartons or pallets | Preserve the contents' identities. Nested grouping is optional. A container movement applies only to items recorded inside it at that time. |
| Mix indistinguishable inputs, separate grades or transform goods | Create distinct output batches. Record quantities consumed from each input and which inputs contributed to each output. Support one or many inputs and outputs. |
| Package goods | Create a finished batch for each variant and packaging run. Link it to the goods used. The factory issues a batch or individual-unit QR on the package. |

Do not use the same quantity twice. Account for usable outputs, by-products, process loss, waste and remaining goods. Label estimates and keep unexplained discrepancies visible until reconciled. A recorded balance is not proof of a physical count.

### Reconcile quantities in different units

Keep each party's original quantity and unit. Compare equivalent measurements in a common unit without counting both representations as stock.

| Situation | How to account for the goods |
|---|---|
| Standard units | Compare like with like: 40,000 g equals 40 kg. A weight alone cannot establish a volume or an item count. |
| Fixed packaging | Use the contents established at packaging. A full carton of 20 × 100 g packets represents 20 packets with 2 kg of declared net contents. This is not an independent weighing. |
| Variable-weight containers | Use measured net weights. Five sacks weighing 48, 52, 46, 50 and 49 kg net total 245 kg, regardless of their nominal capacity. |
| Transformation | Record actual inputs, outputs, losses and waste. The ginger example's 20 kg of powder from 100 kg of fresh ginger is one observed yield, not a conversion factor. |

At collection and receipt, use designated weighing points and maintained equipment. Exclude packaging weight and weigh independently where practical. Businesses can agree on a measurement tolerance. If 100 kg was dispatched and 99.8 kg arrived, preserve both observations and the 0.2 kg difference even if the parties accept it within tolerance.

### Transfer and reconcile goods

1. The sender identifies the recipient, batches and quantities under a unique transfer reference. Dispatch removes the goods from the sender's available balance.
2. Track custody and location separately from ownership. Record ownership changes only when explicitly declared.
3. The registered recipient independently records what arrived, then what it accepts or rejects. Neither party can confirm on behalf of the other. A participating business can record its own side of a transaction with an allowed external participant.
4. Only accepted quantities become available for ordinary processing or onward distribution. Keep rejected goods in custody until their disposition is recorded. Let undisputed quantities proceed while discrepancies remain open.

**Factory receiving in V1.** The receiving worker records only the quantity that physically arrived. Permission to record receipt does not include permission to accept or reject. Even for a clean delivery, the Factory Admin or a staff member with acceptance permission at that site must explicitly accept the goods before they become usable stock.

### Record sales, returns and corrections

- The final seller records each sale separately: seller, date, batch and quantity or specific units. Deduct the sold quantity without collecting buyer identity or contact details. A daily total or a customer scan cannot substitute for a sale.
- Record returns separately. Preserve the original sale, inspect the goods and explicitly approve any quantity for resale. Account for the rest until its disposition is recorded.
- Drafts are editable. Preserve finalized records. A correction records the original and corrected information, who made it, when and why. Finalizing a record does not establish another party's confirmation.
- Apply an authorized correction immediately when related records remain consistent and no other business's confirmed records are affected. Otherwise keep it pending, reconcile with affected parties and prevent further use or dispatch of the disputed quantity. Unrelated operations continue. Authorized users retain the history; the public normally sees the effective corrected information.

## 4. What a scan means

Businesses can select goods or transfers manually. Scanning is a shortcut to the same permitted actions. Optional transfer QRs identify expected deliveries; optional container QRs identify recorded contents. A scan grants no permission and changes no balance, custody, ownership or sale status. Business actions require explicit confirmation by an authorized user.

The **consumer QR** opens a mobile-friendly public page. Reuse the label while it identifies the same goods. Customers can expand a summary to explore the public history, including branches and known gaps.

| Show | Do not imply or disclose |
|---|---|
| Participating businesses, general production areas and recorded activities | An individual farmer's name without consent, home address, phone number or KYC documents |
| Recorded distribution routes of a shared batch | That a specific packet passed through every listed distributor |
| An individual unit's route where supported by unit or container records | Certainty about a missing handoff or an item's route before it was individually identified |
| Claim status: declared, confirmed, certified or unavailable | A blanket authenticity guarantee, private documents, purchase prices or individual supplier quantities |

Receipt confirmation supports receipt only. Certification requires checking the issuer's evidence for authenticity, validity period and coverage of the specific claim. An uploaded file or a recognized QR alone does not establish certification.

## Walkthrough: ginger powder

These quantities illustrate a single journey, not a required yield or recipe. The farmer and collector use no software or printer. The factory is the first registered participant.

| Step | What happens | Result |
|---|---|---|
| 1. Intake | An external collector delivers two separately marked groups of sacks, 100 kg attributed to farm A and 40 kg to farm B. The factory records and accepts both. | Incoming batches A and B. The factory records the collector's declarations; neither farmer has confirmed them. |
| 2. Mixing | The factory mixes 60 kg of A with all 40 kg of B. | Mixed batch M: 100 kg. The remaining 40 kg of A stays separate. |
| 3. Processing | The factory dries and grinds M. | Powder P: 20 kg. Estimated moisture loss: 75 kg. Discarded material: 5 kg. All 100 kg accounted for. |
| 4. Packaging | One run packs 100 × 100 g; another packs 50 × 200 g. | Finished batches F100 and F200 use 10 kg each. The factory prints a shared batch QR for each run. No powder remains unpackaged. |
| 5. Distribution | A registered wholesaler receives and accepts 60 F100 packets and sends all 60 to Shop East. The factory sends 40 F100 packets directly to Shop West. Both registered shops receive and accept their deliveries. | East: 60. West: 40. Wholesaler: 0. Factory: 50 F200. No reprinting. |
| 6. Sale | East sells 10 packets in one anonymous transaction. | East: 50 available. A customer scanning the packet still sees the F100 journey. |
| 7. Return | Two packets come back. East approves one for resale and holds the other for disposal. | East: 51 available and 1 held. West: 40 available. Customers retain 8. All 100 F100 packets accounted for. |

### What the walkthrough must demonstrate

- **Backward:** F100 leads to P, M and both reported sources. The customer can see the wholesaler and direct routes as alternatives. The shared QR cannot identify the customer's shop.
- **Forward:** If B is suspect, investigate M, P, both finished batches, the factory's remaining stock, the wholesaler, both shops, sales and returns. Exclude the 40 kg of A that never entered the mix. East can account for eight packets still with the customer, but the sale does not identify the buyer.
- **Narrower investigation:** If only F100 packaging is defective, F200 is outside that packaging run. Sharing powder does not imply sharing a packaging defect.
- **Different tracking choice:** If packets are individually identified, the carton containing each packet at dispatch can establish its route. Repacking tomorrow must not rewrite yesterday's route.

## 5. Additional acceptance checks

Use the checks relevant to the activity under review. Add or revise examples as the team tries the workflow. This list can grow throughout implementation.

| Situation | Expected behaviour |
|---|---|
| A manufacturer introduces a 200 g packet alongside an existing 100 g packet | Both variants share one product. The retailer can still identify the earlier 100 g batch and its original pack size. |
| A sender records 40 kg and a receiver records 40,000 g | Both measurements remain visible. They reconcile to the same quantity with no discrepancy. |
| A factory receives only a collective origin declaration | Start traceability at receipt, display the known region and gap, and do not invent farmers or harvest dates. |
| A sender dispatches 100 kg; 95 arrive and 5 of those are rejected | Make 90 kg available, hold 5 kg as rejected and reconcile 5 kg missing. Preserve both parties' statements. |
| A business tries to dispatch the same available quantity twice | The second dispatch cannot consume quantity already in transit. |
| A receipt of 1,000 kg is corrected to 700 kg after 800 kg has already been used or dispatched | Keep the correction pending. Restrict the disputed balance and resolve the conflict before applying it. Do not change unrelated batches. |
| A user scans the same transfer repeatedly | No receipt or sale occurs until an authorized person records the action. |
| A factory sells directly to a consumer | The factory records an anonymous retail sale under its existing business identity, without creating an intermediary. |

## 6. Scope boundaries

**Core:** bidirectional tracing, quantity accountability, the registered factory and downstream network, packaging, anonymous sales and returns, corrections, and the public journey. Businesses choose batch or unit precision and whether to use tracked containers. The optional workflow choices do not make required handoffs or retail sales optional.

**Deferred:** formal recalls and public recall warnings, loose retail goods without packaging, journeys introduced downstream of an unregistered factory, advanced anti-counterfeiting, public certificate details or document access, and identified customer services. Forward investigation remains available independently of recall management.

**Outside traceability:** purchase orders, invoices, payments, refunds, tax and accounting. The product records physical goods and activities even when another system handles the finances.

## Open decisions

All nine follow-up questions have been reviewed. Their numbering is separate from the original Q1–Q40.

| Topic | Status | Decision or point to revisit |
|---|---|---|
| Q1 · Individual collectors | Decided (provisional) | [Option B: verify personal identity before activating an independent collector's account](../adr/0011-verify-independent-collector-identity.md). Activity verification is deferred, not rejected. Revisit it if independent collection recording causes unreliable trace data or disputes. |
| Q2 · Business activities, locations and staff | Partially decided | [Scoped RBAC and explicit acceptance](../adr/0012-scope-staff-roles-to-business-and-location.md) are decided for V1 and revisable. See [remaining decisions](#q2-remaining-decisions). |
| Q3 · Shared catalogue | Agreed | [Shared products and business-managed variants](#choose-products-and-variants). |
| Q4 · Measurement units | Agreed | [Preserve original measurements and reconcile equivalent quantities](#reconcile-quantities-in-different-units). |
| Q5 · Manufacturing and expiry details | Unresolved · very low priority | Revisit only when a feature needs manufacturing, packaging, shelf-life or expiry rules. |
| Q6 · Matching anonymous returns | Unresolved | Revisit with retail returns. Several sales can share one batch QR. An anonymous sale reference and a retailer return policy are a proposal for review. |
| Q7 · Smallest end-to-end journey | Deferred | Choose the journey when preparing the first pilot. The ginger walkthrough is an illustration. |
| Q8 · Optional handling methods | Deferred | Choose which methods to demonstrate when planning pilot operations. |
| Q9 · Sufficiency of acceptance checks | Ongoing | Review [the relevant checks](#5-additional-acceptance-checks) as each activity is implemented and tried. |

### Discussion note · 14 December 2026 · Q1: collector participation

The team currently thinks of a collector as a person who gathers goods from several farmers and supplies them to a factory. That person may have no separate business. The walkthrough already covers a collector who stays outside the network.

**On hold:** We discussed allowing a registered company to participate as a collector under its own business identity. Revisit this option if a company needs to take responsibility for collections made by its staff. The team has not adopted this option or agreed to require company registration for individual collectors.

### Discussion note · 15 December 2026 · Q2: operating locations, staff accounts and permission history

**KYC V1 update · 17 December 2026.** For all [Business Unit types](../kyc/forms-and-documents.md#first-business-unit), the first unit’s operating municipality reviews both sections, even if the registered office is elsewhere. The first-unit requirement is separate from [farm verification](../kyc/forms-and-documents.md#add-farm-planned).

**Provisional for V1:**

- **Staff identity:** A verified employer vouches for employees acting on its behalf. Employees do not need separate Personal KYC for that work. Revisit this with staff management.
- **Staff accounts:** The Factory Admin would create employee accounts directly, without platform approval.
- **Permission history:** Each action's record would preserve the permissions the person held at that moment, so the business could explain why the action was allowed even after a role changed.

### Q2 remaining decisions

- **Sites:** A Business can own multiple units under one PAN and registration number. Registration and separate verification of additional units are deferred.
- **Activities:** When [multiple activities](../kyc/README.md#outside-this-release) are supported, decide how to add and approve an activity, reuse existing evidence and handle existing activity access during review.
- **Staff accounts:** Who can create a staff account, and does activation require approval?
- **Access changes and departures:** Who besides the Factory Admin, if anyone, can assign, change or withdraw roles? How is access removed when someone leaves, especially the last active admin?
- **Audit trail:** When a role's permissions change, what evidence of the person's authority at the time stays with the record? [Finalized records and correction history](../adr/0008-preserve-finalized-traceability-records.md) remain protected.
- **Acceptance:** If someone holds both permissions, may they accept a delivery they recorded, or must a different person accept it?

## Decision references

Use the [glossary](../../GLOSSARY.md) for agreed terminology and the [decision index](../adr/README.md) for the reasons behind each choice. For the first receiving workflow, see the [staff access comparison](access-control-comparison.md) and [factory receiving checkpoint](factory-receiving-checkpoint.md).
