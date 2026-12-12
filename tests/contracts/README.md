# R06 contract review

[Owner scope](https://github.com/Azesp/azesp-governance/issues/88#issuecomment-7653742476) permits an isolated compile fixture. Proposal.cs preserves the [review candidate](https://github.com/Azesp/azesp-governance/issues/88#issuecomment-7653698688) verbatim. Its SHA-256 is `c66cdd41f1b500ea70b25a41875c171d8ce906ce803e4624d1328f2ac6191182`.

Run `bash tests/contracts/check.sh /path/to/verified-sdk-root` on Linux with the SDK 10.0.405 archive verified as in the [workflow](../../.github/workflows/contract-fixture.yml). CI tests the PR head. The compiler builds the candidate and consumer separately against framework references only. No assembly executes. Three negative calls must fail with the expected diagnostics and produce no library.

| Consumer case | Compile coverage | Required provider evidence before adoption |
|---|---|---|
| SQL Server | Default routine, explicit borrowed connection and transaction | RPC, output timing, sizes, precision, NOCOUNT and transaction mismatch |
| PostgreSQL | Explicit text, positional input, mapped query, session rollback | CALL versus SELECT, ordered parameters, OUT rows, overloads, omitted versus null |
| Both | Named resolution, async disposal, cancellation, typed replacement and initializer | Profile isolation, reader and session lifetimes, cancellation during I/O, rollback, redaction and cardinality |

The candidate changes legacy overloads, factory naming and return types. Review migration adapters and packed consumers separately. The abstract collection supports initializer syntax on a concrete subtype. No collection behavior, DI registration, driver, package or database implementation is supplied.
