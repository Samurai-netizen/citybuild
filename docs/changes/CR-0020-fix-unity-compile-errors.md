# CR-0020 — Fix Unity EditMode test compiler errors from M1-12

- **Status:** Done
- **Type:** Bug
- **Requested by:** owner · **Date:** 2026-12-21
- **Milestone / era:** M1 / Era I
- **Conflicts with pillars (`22`) or the era rule (`25`):** none

## Problem / goal
`main` (since M1-12 PR #128) does not compile in Unity (`CityBuilder.Client.Tests.EditMode.dll` fails with four `CS1729` errors). Both `AccountModelTests.cs` and `GuestAuthServiceTests.cs` call `new ApiTransportResponse(...)` with four arguments, but `ApiTransportResponse`'s constructor is `private` and callers must construct HTTP responses through the static factory `ApiTransportResponse.Http(statusCode, body, retryAfterHeader)`. Because this breaks the Unity Editor and test build (P0 bug per `15-change-control.md`), it is fixed immediately.

## Proposal
Replace the four `new ApiTransportResponse(...)` calls in `AccountModelTests.cs` and `GuestAuthServiceTests.cs` with `ApiTransportResponse.Http(statusCode, body, null)` and verify headless Unity compilation and the affected EditMode test fixtures.

## Acceptance criteria
- [x] `AccountModelTests.cs` and `GuestAuthServiceTests.cs` construct responses via `ApiTransportResponse.Http(...)`.
- [x] Unity compiles all assemblies cleanly with zero `CS` errors.
- [x] `AccountModelTests` (2 tests) and `GuestAuthServiceTests` (3 tests) pass in Unity EditMode.

## Out of scope
- Any changes to production client code, server code, or unrelated Unity compiler warnings.

## Impact analysis
| Area | Impact | Files / docs |
|---|---|---|
| Engine (`04`) | none | — |
| Content (`23`, JSON) | none | — |
| API (`05`) | none | — |
| Data / migration (`06`) | none | — |
| Security (`07`) | none | — |
| Client (`09`) | Test-only fix in `CityBuilder.Client.Tests.EditMode` | `AccountModelTests.cs`, `GuestAuthServiceTests.cs` |
| Docs (recipes in `19`) | P0 bug CR, build log, progress, changelog | `docs/changes/CR-0020-fix-unity-compile-errors.md`, `docs/changes/README.md`, `docs/build-log/`, `13-progress.md`, `CHANGELOG.md` |
| Tests (`08`) | Restores compilation and execution of M1-12 client EditMode tests | `AccountModelTests`, `GuestAuthServiceTests` |

## Risks and alternatives
- Alternative: make the 4-argument `ApiTransportResponse` constructor `public`. Rejected: the factory methods `Http` and `NetworkFailure` enforce the response invariant (an HTTP response cannot simultaneously carry a network failure message), and every other test in the client already uses `ApiTransportResponse.Http(...)`.

## Tasks (filled in after approval)
| ID | Title | Model | Status |
|---|---|---|---|
| CR-0020-T1 | Fix Unity EditMode test `ApiTransportResponse` calls | O | Done |

## Owner approval
- Approved on: 2026-12-21 — P0 build-broken bug requested directly by the owner: "Resolve compiler errors in unity".
