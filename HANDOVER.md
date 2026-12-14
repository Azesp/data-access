# Handover

## Development slice

Read deployed relational data through a loopback catalog API. See README.md. Local .NET 10.0.405 Release builds and assertions passed on both solution formats. The standalone catalog smoke exercises real HTTP without a provider. The earlier four-tool trial used unpublished local prototypes, not Kiro PRs. Independent review pending. No live SQL, licensing or publication acceptance.

Read [governance milestones](https://github.com/Azesp/azesp-governance/blob/main/MILESTONES.md), verify repository state and applicable acceptance gates before selecting work.

## Next executable work
Read [Data Access architecture](https://github.com/Azesp/azesp-governance/blob/main/planning/DATA-ACCESS-ARCHITECTURE.md), [architecture issue #82](https://github.com/Azesp/azesp-governance/issues/82) and [first slice #88](https://github.com/Azesp/azesp-governance/issues/88). Verify M02 and applicable architecture acceptance before product implementation. M03 first slice: native SQL Server/PostgreSQL connectivity, named profiles, typed parameters, transactions, cancellation and positive/negative integration tests. Verify exact dependency suitability before choosing pins. No mandatory Dapper or EF. Generated stored-procedure repositories follow M05; do not assume final API signatures or implementation completion.

## Contract review before implementation

Run the [contract fixture](tests/contracts/README.md) and compare its migration and provider matrix with governance #88. Check the local-only PackageReference graph, then review SingleResult factories, nullable scalar mapping, parameter creation and ownership doubles before API acceptance. Coordinate with Kiro under #90. Preserve the provider and production gates. No published package or database access is needed for this review.

## Solution rollout (#11)
Codex interactive, owner-directed via Azesp/azesp-governance#184 and #90 comment 7666668245. Run the synthetic contract, semantics and consumer assertions from the solution and keep the isolated packed consumer and six compiler rejections. Provider selection, #88 API and Kiro scope remain gated. Verify exact-head CI, both formats and configuration parity before independent acceptance. IDE verification remains pending. No publication or production pin change.

## Independent review follow-up (SOL-03)

Inventory every C#, F# and VB project below the solution root, including generated source trees. Only .git, bin and obj directories are ignored. A nested project missing from both files must fail validation. Symlinks are unsupported.

Public same-repository PRs and main pushes only. Fork, unavailable head, private source, incomplete tree, submodule and mismatched archive inputs fail closed. The contents-read token is used only to request the immutable Git tree. The job checks each public archive file against its Git blob ID before running repository code. No privileged target event or fallback to a different revision. The isolated SDK still uses empty or local package sources and retains the independent fixtures.

## SOL-05/06/07 review corrections

Codex interactive, issue #11. Reject unsupported SLNX attributes, nested projects, folder nesting and configuration overrides. Retain explicit Debug and Release Any CPU mappings in SLN and SDK defaults in SLNX. Validate tar inventory, Git object IDs, entry types and executable flags before executing any repository code. Reject unexpected or missing paths and compare the materialized tree. Canonical sources live in Azesp/azesp-governance under scripts/library-solutions. Run python3 scripts/check-solution-copies.py /path/to/sibling-checkouts from governance to detect drift.
