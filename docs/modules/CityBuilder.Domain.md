# CityBuilder.Domain

**Path:** `server/src/CityBuilder.Domain/` · **Kind:** .NET class library (`net10.0`) ·
**References:** `CityBuilder.Simulation` ·
**Referenced by:** `CityBuilder.Application`, `CityBuilder.Infrastructure`, `CityBuilder.Domain.Tests`

> The player, the ledger entry and the command receipt exist (M0-20), the player event since CR-0009-T1; the M2 concepts (market, guilds) follow *(planned, M2)*. The
> settlement record is Application's `Cities/Settlement` (M0-23), not a Domain type. Their database rows are Infrastructure's row classes (M0-19), mapped explicitly (M0-20).

## Purpose
Server-only concepts that the shared engine doesn't have: player, ledger entry, command receipt, settlement record
(later: market order, mailbox delivery), as listed in `core-instructions/03-architecture.md`. Pure rules, no I/O.
Game rules that the client also runs belong in `CityBuilder.Simulation`, not here.

## Key types
| Type | Responsibility |
|---|---|
| `Players/Player` | A player of the M0 dev login: `Id` (not empty) and `DevName` (not blank). Real accounts come in M1 |
| `Ledger/LedgerEntry` | One change of one item: `Item`, `Delta` (never 0), `BalanceAfter` (the quantities after and before are never below 0), `Reason`, and an optional reference (`RefType` and `RefId` both set or both null). The city and the wall time are added when it is stored |
| `Ledger/LedgerReason` | The ledger reasons of `06` (`StartingGrant` … `CostResearch`, `CostRoad` from CR-0008-T1 part D, `SettlementDelivered` and `SettlementRefunded` from part E, `RewardGoal` from M1-04: a Chronicle reward's coins, `OrderGoods` and `OrderPayment` from M1-05: a fulfilled order's goods and price; `RefundDemolish`, `DemolishGoodsLost` and `RefundResearch` from M1-06); Infrastructure stores each as its text (`STARTING_GRANT`, `COST_ROAD`) |
| `Metrics/PlayerEvent` | One thing a player did or reached, for the player metrics (CR-0009-T1): `PlayerId` (not empty), `EventType` (1 to 64 of `a-z 0-9 . - _`, `IsEventTypeName`), optional `Detail` and `Outcome` (not blank, at most 64), optional `Value`, `CityClock` (≥ 0), `OccurredAt`. Holds content ids only, never a name, token, address or request text (`07`) |
| `Metrics/PlayerEventTypes` | The event type names (`research.completed`, `building.completed`, `session.start`, `player.created`), `ForCommand(type)` = `command.<type>`, and the outcome `accepted`. The report's checkpoints match these names (CR-0009-T2) |
| `Commands/CommandReceipt` | The stored answer to one successful command: `RequestId` (not empty), `CommandType`, `PayloadHash` (exactly 32 bytes, SHA-256, copied), `ResponseJson`. The player and the wall time are added when it is stored |

## Rules and invariants
- May reference only `CityBuilder.Simulation` and the BCL, never ASP.NET Core or EF Core (`03` dependency table).
  `CityBuilder.Domain.Tests` checks the assembly's references.
- Every type and member, private ones included, has an XML doc comment that states its contract (`core-instructions/14-coding-standards.md` → Documentation
  in code): a missing one on a public member fails the build (CS1591), and `CityBuilder.Repository.Tests` checks the rest.
- Warnings are errors (`server/Directory.Build.props`, `src/` projects).

## How to extend
Add one public type per file, named after it, with XML docs (`14`). Its database mapping goes to
`CityBuilder.Infrastructure`, never here (recipe "Database change" in `core-instructions/19-change-recipes.md`).

## Tests
`server/tests/CityBuilder.Domain.Tests` (xUnit v3, milliseconds): the dependency rule and the constructor rules of each type.
Run: `dotnet test server/CityBuilder.slnx --filter "Category!=Integration"`.

## Known limitations
- The settlement record lives in Application (`Cities/Settlement`, M0-23), because only the settle use case builds and reads it.

- `Players/RefreshToken.cs` (M1-12): immutable refresh token entity (`FamilyId`, SHA-256 `TokenHash`, `ExpiresAt`, `RevokedAt`, `ReplacedById`); `Player` extended with nullable `DevName`, `InstallSecretHash`, recovery code fields, and deletion timestamps.
- `Operations/ClientErrorReport.cs` (M1-13): bounded, personal-data-free client diagnostic report record and field length constants.

Restarting a town records its net discarded or granted stock as two dedicated ledger reasons.

`LedgerReason.SettlementUpkeepConsumed` records whole goods opened for city upkeep during settlement.

Last updated: CR-0042-T8
