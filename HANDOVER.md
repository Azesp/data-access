# Handover
Read [governance milestones](https://github.com/Azesp/azesp-governance/blob/main/MILESTONES.md), verify repository state and applicable acceptance gates before selecting work.

## Next executable work
Read [Data Access architecture](https://github.com/Azesp/azesp-governance/blob/main/planning/DATA-ACCESS-ARCHITECTURE.md), [architecture issue #82](https://github.com/Azesp/azesp-governance/issues/82) and [first slice #88](https://github.com/Azesp/azesp-governance/issues/88). Verify M02 and applicable architecture acceptance before product implementation. M03 first slice: native SQL Server/PostgreSQL connectivity, named profiles, typed parameters, transactions, cancellation and positive/negative integration tests. Verify exact dependency suitability before choosing pins. No mandatory Dapper or EF. Generated stored-procedure repositories follow M05; do not assume final API signatures or implementation completion.

## Contract review before implementation

Run the [contract fixture](tests/contracts/README.md) and compare its migration and provider matrix with governance #88. Check the local-only PackageReference graph, then review SingleResult factories, nullable scalar mapping, parameter creation and ownership doubles before API acceptance. Coordinate with Kiro under #90. Preserve the provider and production gates. No published package or database access is needed for this review.

## Solution rollout (#11)
Codex interactive, owner-directed via Azesp/azesp-governance#184 and #90 comment 7666668245. Run the synthetic contract, semantics and consumer assertions from the solution and keep the isolated packed consumer and six compiler rejections. Provider selection, #88 API and Kiro scope remain gated. Verify exact-head CI, both formats and configuration parity before independent acceptance. IDE verification remains pending. No publication or production pin change.
