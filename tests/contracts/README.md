# R06 contract review

[Owner scope](https://github.com/Azesp/azesp-governance/issues/88#issuecomment-7653742476) permits isolated fixtures. Following [#13](https://github.com/Azesp/data-access/pull/13), this revises the [original candidate](https://github.com/Azesp/azesp-governance/issues/88#issuecomment-7653698688). Both GetOne signatures return a SingleResult payload for value and reference types. This is a source break. No row returns HasRow false with default value. A single row sets HasRow true even when its mapped value is null or zero. Multiple rows must fail.

Run `bash tests/contracts/check.sh /path/to/dotnet-sdk-10.0.405-linux-x64.tar.gz` on Linux with the SDK 10.0.405 archive verified as in the [workflow](../../.github/workflows/contract-fixture.yml). CI tests the PR head. The compiler builds the candidate and consumer separately against framework references only. A fixture executable runs in-memory checks without drivers. Six negative calls must fail with the expected diagnostics and produce no library.

## Migration after #14

Use `SingleResult<T>.Absent` or `SingleResult<T>.Present(value)` instead of the positional constructor. The default struct is absent. Both properties are get-only. A nullable scalar mapping uses `GetOne<int?>` and checks HasRow before inspecting Value. Using int alone cannot represent a database null. Consumer.cs also demonstrates obtaining fresh inputs from IParameterCollectionFactory without a concrete provider dependency.

The [limited tooling scope](https://github.com/Azesp/azesp-governance/issues/90#issuecomment-7654255423) requires a fresh verified extraction and empty restore source. The check packs a disposable fixture, rejects unexpected assemblies and dependency entries, then compiles consumers against only the extracted lib/net10.0/Proposal.dll and framework references. This checks the packaged assembly surface. Package-feed resolution, old binary compatibility and provider adoption remain unverified. The temporary package is discarded.

| Consumer case | Compile coverage | Required provider evidence before adoption |
|---|---|---|
| SQL Server | Default routine, explicit borrowed connection and transaction | RPC, output timing, sizes, precision, NOCOUNT and transaction mismatch |
| PostgreSQL | Explicit text, positional input, mapped query, session rollback | CALL versus SELECT, ordered parameters, OUT rows, overloads, omitted versus null |
| Both | Named resolution, async disposal, cancellation, typed replacement and initializer | Profile isolation, reader and session lifetimes, cancellation during I/O, rollback, redaction and cardinality |

The candidate changes legacy overloads, factory naming and return types. Review migration adapters and packed consumers separately. The abstract collection supports initializer syntax on a concrete subtype. The test subtype supports replacement at zero and rejects duplicate names. Snapshot mutable byte arrays on input and at reader completion. Reject unsupported mutable inputs. A caller may mutate its own returned bytes without changing provider storage. Completion closes the reader once. Early disposal abandons output. A cancelled completion leaves disposal to the caller. The ownership double rejects a mismatched transaction owner before execution and keeps borrowed resources open after failure. These examples define expectations for review. They do not verify any real provider, DI registration or database implementation.
