# Glossary

## Onboarding

**Initial onboarding**: The process by which an owner establishes their identity and gains approval to operate their first business.

**Assisted registration**: Registration in which a participant helps another person or business establish its own identity in the **Traceability network**.

**Personal KYC**: A review of an individual’s identity using the same [citizenship documents and personal details](docs/kyc/forms-and-documents.md#personal-form) for business owners and **Independent collectors**. For a business owner, approval makes **Business KYC** eligible for review but does not authorize business operation.

**Collector account activation**: Permission for an **Independent collector** to record collections, create batches and dispatch goods once **Personal KYC** is approved. Before activation, the collector can sign in to submit documents, check the review status and correct and resubmit a rejected application.

**Business KYC**: The review of a **Business**, its ownership and supporting evidence. For a **Business Account**, this review includes the first **Business Unit** and its establishment proof.

**Business registration reservation**: A hold on a submitted application’s PAN and registration number. It prevents another application from using either identifier, regardless of **Business Unit Type**.

**Reviewing municipality**: The municipality whose authorized Local Admins review a case. It follows the first **Business Unit**’s **Operating location**, the **Farm** address for farm applications, or the home address for an **Independent collector**’s **Personal KYC**.

**Transferred correction**: A rejected application reassigned on resubmission because the corrected address changes the **Reviewing municipality**. Review access follows the new assignment immediately, while earlier decisions remain attributed to the municipality that made them.

## Business participation

**Business Account**: The account a sole owner or **Authorized co-owner** uses to register a **Business** and its first **Business Unit**.

**Business**: The organization that owns its **Business Units**. Its PAN, registration number and registered address belong to the organization as a whole.

**Business identity**: The identity a **Business** shares across its establishments and activities. Two legally distinct businesses have separate identities even if they share an owner.

**Business Unit**: A physical establishment of one **Business**. Two factories can be separate units of one business, while a single shop selling wholesale and retail is one unit.

**Business Unit Type**: A classification the owner declares for a **Business Unit**. Factory, Wholesale and Retail can apply individually or in any combination to the same establishment.

**Operating location**: The physical site of a **Business Unit**, which can differ from the **Business**’s registered address.

**Establishment proof**: A factory registration certificate, property ownership document or rental or lease agreement identifying a **Business Unit**’s **Operating location**.

**Authorized co-owner**: A legal co-owner with authority to represent the business during **Initial onboarding**.

**Farm**: A farming operation verified separately under a farmer’s **Business identity**, which may cover several farms. A farm can include several plots in the same ward when one land ownership document covers them all.

**Proof of Land Use**: The document that establishes a farmer’s right to use the land for a particular **Farm**. It is either a Land Ownership Document or a Land Lease Agreement.

**Farm name**: The name a farmer uses for their farm, distinct from the farmer’s legal name used for **Personal KYC**. It may be informal, and different farms may share it without sharing a **Business identity**.

**Farm type**: The farmer’s description of the kind of farming they do at the time of **Business KYC**. It does not limit which crops they can grow.

**Business activity**: Work a business performs, such as growing, processing or selling goods. A business can perform multiple activities under one **Business identity**, subject to the approvals each activity requires.

**Supply-chain role**: The part a business plays in a particular **Recorded journey**, determined by the **Business activities** it performs. The same business can be both producer and retailer.

**Collector**: A person who gathers raw goods from producers and supplies them to a factory. Collectors can supply goods without registering.

**Independent collector**: A **Collector** who acts in their own name. Activating their own account requires **Personal KYC** without **Business KYC** ([provisional decision](docs/adr/0011-verify-independent-collector-identity.md)).

**Distributor**: A business that receives finished goods for commercial redistribution to other businesses. Wholesalers and dealers act as distributors when they perform this activity, regardless of their trading title.

**Carrier**: A business that transports goods on another party's behalf. Taking **Custody** solely for transport does not make a carrier a **Distributor**.

**Retailer**: The business that makes the final sale to a customer. A factory or **Distributor** acts as the retailer when it sells directly to a customer.

**User permission**: Authority given to a person to perform a specific action on behalf of a business, such as confirming receipt of goods.

**Staff role**: A set of **User permissions** that a business groups together for its staff, distinct from the business's **Supply-chain role**.

**Role assignment**: A grant of a **Staff role** to a person within a business. An assignment at one operating location gives no authority at another.

**Factory owner**: A sole legal owner or legal co-owner of the factory business. The sole owner or one **Authorized co-owner** applies for **Initial onboarding**.

**Factory type**: The owner’s description of what a **Business Unit** registered as Factory processes or makes, such as ginger processing. It does not limit the products the factory can make within an approved **Business activity**.

**Factory Admin**: The [protected staff role](docs/adr/0012-scope-staff-roles-to-business-and-location.md) provided to each business. It carries full authority within that business’s approved activities, but the role alone does not establish legal ownership.

## Goods and quantities

**Product category**: A shared grouping of related products, such as spices.

**Product**: A kind of goods shared across the **Traceability network**, such as fresh ginger or ginger powder, independent of brand, batch or place of production.

**Product variant**: A commercial form of a **Product** distinguished by brand, pack size or presentation, such as ABC Ginger Powder 100 g.

**Batch**: A quantity of goods that a business treats as one traceable group based on shared production or handling history. Its boundaries reflect how the goods were produced or received and any applicable rules.

**Batch reference**: The unique identifier of a **Batch** throughout its recorded journey, whether or not a label is printed.

**Batch QR**: A scannable code that identifies a **Batch**. Several packages can carry the same code without identifying each package individually.

**Individual unit**: A single physical item, such as one packet of ginger powder, that can be distinguished from other items in the same **Batch**.

**Grouping**: Bringing goods together for handling or transport while keeping their separate identities distinguishable.

**Tracked container**: A sack, crate, carton or other physical grouping identified separately so its recorded contents can be handled together. A **Container QR** is an optional way to identify it.

**Hierarchical grouping**: An optional arrangement in which one **Tracked container** holds others, such as a pallet holding cartons of individually identified packets. Each item's link to the outer container depends on which containers held it at the time.

**Container QR**: A code identifying a **Tracked container** so a participant can look up its recorded contents.

**Mixing**: Combining goods so their original portions can no longer be distinguished. The resulting **Batch** has a shared history linked to all contributing sources.

**Transformation**: An activity that uses quantities from one or more batches to produce one or more new batches. Each output traces back to the inputs that contributed to it.

**Packaging run**: A distinct operation in which goods are packaged for sale.

**Finished batch**: The packaged goods of one **Product variant** from one **Packaging run**, traceable to the batches used to produce them.

**Consumer QR**: A code on a package that lets a customer view the **Public journey** of its **Finished batch** or, when individually identified, the **Individual unit**.

**QR scan**: A lookup that identifies goods, a container or a transfer. A scan alone neither grants a **User permission** nor establishes that a **Business activity** occurred.

**Quantity accountability**: The ability to reconcile goods received or produced with quantities transferred onward, sold to customers, consumed, lost and remaining. Any discrepancy requires an explanation or correction.

**Net weight**: The weight of the goods alone, excluding their packaging and containers.

**Declared net contents**: The quantity a package states it contains, distinct from a measurement of the goods in that particular package.

**Measurement tolerance**: A difference between comparable measurements that the parties agree to accept during reconciliation. The original measurements and their difference remain visible.

**Process loss**: Material lost through the nature of a process, such as moisture evaporated during drying.

**Waste**: Material discarded during an activity, such as spoiled ginger removed during sorting.

**By-product**: A usable secondary output of a **Transformation**, such as buttermilk from churning cream.

**Quantity discrepancy**: A difference between expected and observed quantities that remains unexplained after accounting for known outputs, losses and waste.

## Transfers and custody

**Transfer**: A distinct movement of a specified quantity of goods from a sender to a recipient. Sending portions of a **Batch** to different recipients creates separate transfers of the same batch.

**Transfer reference**: The unique identifier assigned to each **Transfer**, whether or not a **Transfer QR** is used.

**Transfer QR**: An optional scannable reference to a **Transfer**, which a sender can display on a phone. It identifies the expected delivery without establishing what physically arrived.

**Ownership**: Who owns the goods, independently of who handles them or where they are kept.

**Custody**: Physical possession of goods or responsibility for their handling. A carrier can take custody without acquiring **Ownership**.

**Location**: The physical place where goods are held at a particular time.

**Dispatch**: The sender's release of goods for a **Transfer**. The dispatched quantity is no longer available to the sender.

**Receipt**: The recipient's record of the quantity that physically arrived, including goods awaiting inspection or later rejected.

**Acceptance**: The recipient's decision to make a received quantity available for ordinary processing or onward distribution.

**Rejection**: The recipient's refusal to accept a received quantity. The goods remain in the recipient's **Custody** until returned, disposed of or otherwise accounted for.

**Transfer reconciliation**: Accounting for the quantities dispatched, received, accepted and rejected, including the resolution of any **Quantity discrepancy**.

**Retail sale**: A single transaction that identifies the **Retailer** and the goods sold while keeping the customer anonymous. One sale can include several items and reduces the retailer's available stock by the quantity sold.

**Customer return**: Goods coming back into a **Retailer**'s **Custody** after a **Retail sale**. Returned goods remain unavailable for resale until the retailer inspects and explicitly approves them.

## Traceability

**Traceability network**: The individuals and organizations that manage their own operations and share records of how goods move between them and change along the way.

**External participant**: An unregistered person or business identified by another participant in a transaction. Being named in the record does not mean the external participant confirmed it.

**Trading relationship**: A connection between two businesses established when both confirm their first transaction with each other.

**Physical origin**: Where and by whom the goods were originally produced, whether or not the producer participates in the **Traceability network**.

**Traceability starting point**: The first activity a participant records for the goods. This may be a harvest, a collection or a later **Receipt**.

**Declared origin**: What a participant reports about the **Physical origin** of goods. It may identify individual suppliers and their contributions or describe a group of suppliers and a source area.

**Name disclosure consent**: An individual farmer's permission to show their name on the public product journey. Naming the farmer in a **Declared origin** does not establish this permission.

**Recorded journey**: The known history of goods, including the businesses involved, where the goods came from and what happened to them.

**Draft**: An editable account of an activity that has not yet become part of the **Recorded journey**.

**Finalized record**: An activity a participant has committed to the **Recorded journey**. Finalizing one's own record does not imply **Confirmation** by another participant.

**Traceability correction**: An amendment to a **Finalized record** that preserves the original information alongside the corrected information, the reason, who made the change and when.

**Pending correction**: A proposed **Traceability correction** awaiting reconciliation because it conflicts with related activities or affects another business's confirmed records. It has not yet changed the original record's effective values.

**Public journey**: The portion of a **Recorded journey** customers can see. It preserves the links between contributing sources, the basis of each claim and known gaps while excluding private details.

**Batch-level traceability**: The ability to follow a **Batch** across all its recorded routes, even when the route taken by a particular item is unknown.

**Unit-level traceability**: The ability to follow an **Individual unit** through the parts of its **Recorded journey** that can be linked to that specific item.

**Partial traceability**: A **Recorded journey** with a known gap, such as an unidentified source before the first recorded supplier.

**Backward traceability**: The ability to follow goods back through the **Traceability network** to the suppliers and sources that contributed to them.

**Forward traceability**: The ability to follow goods through the **Traceability network** to identify potentially affected products and recipients, including after the goods are split or combined.

**Product recall**: A decision to withdraw specified goods from distribution or use. **Forward traceability** can identify goods for investigation without placing them under recall.

**Recall notice**: A public warning about a **Product recall** that identifies the goods concerned, the reason, the issue date and what customers should do.

## Claims and evidence

**Claim**: A specific statement about goods or their history. Evidence supporting one claim does not establish other claims about the same goods.

**Declaration**: A **Claim** attributed to the participant who made it.

**Confirmation**: Another participant's corroboration of a specific **Claim** based on what they observed. Confirming receipt of ginger does not confirm how it was grown.

**Certification**: An authorized body's attestation of a specific **Claim**. A certificate supports the claim only when its authenticity, validity period and coverage of the relevant goods or activity have been checked.
