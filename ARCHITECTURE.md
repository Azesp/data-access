# Architecture
Provider-neutral native ADO.NET access for SQL Server and PostgreSQL.
Detailed contracts require applicable architecture acceptance before implementation.

## Current design direction (not final approval)
Native ADO.NET; provider-neutral abstractions, provider-specific builders, named profiles, typed parameters and transaction ownership. Stored-procedure-first generated repositories follow M05.
Canonical [architecture discussion](https://github.com/Azesp/azesp-governance/issues/82) and [next scope](https://github.com/Azesp/azesp-governance/issues/88). [Architecture proposal](https://github.com/Azesp/azesp-governance/blob/main/planning/DATA-ACCESS-ARCHITECTURE.md). Read live acceptance and [milestones](https://github.com/Azesp/azesp-governance/blob/main/MILESTONES.md) before implementation.
