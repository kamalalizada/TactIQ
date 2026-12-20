# European Cups Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the post-season 16-club cup with three in-season European competitions (Champions League 36, Europa League 24, Conference League 16) in the 2024+ UEFA league-phase format.

**Architecture:** Pure, separately tested rule units (`EuropeanAllocation`, `LeaguePhaseDraw`, `LeaguePhaseTable`, `KnockoutBracket`, `SeasonCalendar`) live in `src/TactIQ.Application/Europe/`. A single `EuropeService` creates the three competitions when a season is created or rolled over, and plays one day of a week. `SeasonService.SimulateAllLeaguesAsync` calls it for days 2, 3 and 4 before the league round on day 6. Matches gain a `Day` column. Condition recovers per day instead of per week.

**Tech Stack:** .NET 9, EF Core (PostgreSQL; in-memory in tests), xUnit, React 19 + TypeScript + Vite.

**Spec:** `docs/superpowers/specs/2026-12-21-european-cups-design.md`

## Global Constraints

- Sizes are constants: Champions League 36, Europa League 24, Conference League 16.
- Slots: England, Spain, Italy, Germany get UCL 1–5, UEL 6–8, UECL 9–10. France, Portugal, Netherlands, Turkey get UCL 1–4, UEL 5–7, UECL 8–9. There are no domestic cups.
- The first season ranks clubs by the average Overall of their starting XI. Later seasons use the previous final table.
- UCL plays on days 2 and 3 (half the matches each). UEL and UECL play on day 4. The league round is on day 6.
- Wins earn 3 points, draws 1. Ties break on goal difference, then goals for, then wins, then club strength.
- Knockout brackets:
  - 36 and 24 clubs: a bracket of 16. Places 1–8 go to the round of 16, 9–24 play the play-off (9–16 against 17–24), 25+ are out.
  - 16 clubs: a bracket of 8. Places 1–4 go to the quarter-finals, 5–12 play the play-off (5–8 against 9–12), 13–16 are out.
  - Every round is two legs except the final. There is no extra time; penalties decide.
- Enums are append-only: `CompetitionKind` gets `EuropaLeague = 3` and `ConferenceLeague = 4`; `CupRound` gets `LeaguePhase = 5` and `KnockoutPlayoff = 6`.
- `Match.Day` defaults to 6 for old rows.
- All user-facing text is Azerbaijani: "Çempionlar Liqası", "Avropa Liqası", "Konfrans Liqası", "Liqa mərhələsi", "Pley-off", "1/8 final", "1/4 final", "1/2 final", "Final".
- Old saves finish their old-format cup. A season created after this ships uses the new format, and so does any career at its next rollover.
- Kamal runs git. No step commits; each task ends with a commit message to hand over.
- Verify with `dotnet test` from the root. When the frontend changes, also run `cd frontend && npx tsc -p tsconfig.app.json --noEmit && npm run build`.

## File Structure

| File | Responsibility |
|---|---|
| `src/TactIQ.Domain/Enums/CompetitionKind.cs` | + `EuropaLeague`, `ConferenceLeague` |
| `src/TactIQ.Domain/Enums/CupRound.cs` | + `LeaguePhase`, `KnockoutPlayoff` |
| `src/TactIQ.Domain/Entities/Match.cs` | + `Day` |
| `src/TactIQ.Infrastructure/Persistence/Migrations/*_AddMatchDay.cs` | column with default 6 |
| `src/TactIQ.Application/Europe/SeasonCalendar.cs` | which week and day each European round falls on; rest days |
| `src/TactIQ.Application/Europe/EuropeanAllocation.cs` | slots per country; picking entrants from a ranking |
| `src/TactIQ.Application/Europe/ClubStrength.cs` | average Overall of a club's starting XI |
| `src/TactIQ.Application/Europe/LeaguePhaseDraw.cs` | pots, opponents, rounds |
| `src/TactIQ.Application/Europe/LeaguePhaseTable.cs` | the single table |
| `src/TactIQ.Application/Europe/KnockoutBracket.cs` | play-off pairs and the fixed bracket |
| `src/TactIQ.Application/Europe/EuropeService.cs` | creates competitions and plays a day |
| `src/TactIQ.Application/Europe/EuropeDtos.cs` | DTOs for the API |
| `src/TactIQ.Application/Simulation/SquadAftermath.cs` | split into `RecoverDays` and `TickWeek` |
| `src/TactIQ.Application/Finances/PrizeMoney.cs` | `ForEuropeRound(kind, round, won)`; fix `ForCupRun` ordering |
| `src/TactIQ.Application/Seasons/SeasonService.cs` | create Europe on season creation; play days 2–4 |
| `src/TactIQ.Application/Careers/SeasonRollover.cs` | qualify by table and create Europe |
| `src/TactIQ.API/Live/LiveMatchService.cs` | day-order guard |
| `src/TactIQ.API/Controllers/EuropeController.cs` | `api/seasons/{id}/europe` |
| `frontend/src/types.ts`, `frontend/src/api/endpoints.ts` | mirror enums, `day`, Europe DTOs |
| `frontend/src/pages/EuropePage.tsx` | three tabs: table, matchdays, bracket |
| `frontend/src/hooks/useDashboard.ts` | the user's next match this week across competitions |

---

### Task 1: Enums, `Match.Day`, migration

**Files:**
- Modify: `src/TactIQ.Domain/Enums/CompetitionKind.cs`, `src/TactIQ.Domain/Enums/CupRound.cs`, `src/TactIQ.Domain/Entities/Match.cs`
- Create: the migration via `dotnet ef migrations add AddMatchDay`
- Test: `tests/TactIQ.Application.Tests/EnumStabilityTests.cs`

**Interfaces:**
- Produces: `CompetitionKind.EuropaLeague = 3`, `CompetitionKind.ConferenceLeague = 4`, `CupRound.LeaguePhase = 5`, `CupRound.KnockoutPlayoff = 6`, `Match.Day` (int, default 6).

- [x] Write the test, which pins the stored integers:

```csharp
public class EnumStabilityTests
{
    [Fact]
    public void StoredEnumValuesNeverMove()
    {
        Assert.Equal(1, (int)CompetitionKind.ChampionsLeague);
        Assert.Equal(3, (int)CompetitionKind.EuropaLeague);
        Assert.Equal(4, (int)CompetitionKind.ConferenceLeague);
        Assert.Equal(0, (int)CupRound.GroupStage);
        Assert.Equal(4, (int)CupRound.Final);
        Assert.Equal(5, (int)CupRound.LeaguePhase);
        Assert.Equal(6, (int)CupRound.KnockoutPlayoff);
        Assert.Equal(6, new Match().Day);
    }
}
```

- [x] Run `dotnet test --filter EnumStabilityTests`. Expected: build fails, because the members don't exist yet.
- [x] Append the enum members. Add `public int Day { get; set; } = 6;` to `Match`, with the doc comment "Day of the season week, 1–7. European nights are 2–4; the league round is 6."
- [x] Run `dotnet ef migrations add AddMatchDay -p src/TactIQ.Infrastructure -s src/TactIQ.API`. Check that the generated `AddColumn` has `defaultValue: 6`; if EF wrote 0, set it to 6 by hand.
- [x] Run `dotnet test`. Expected: all pass.

Commit message: `Give matches a day of the week, and name the two new European competitions`

### Task 2: `SeasonCalendar` and daily recovery

**Files:**
- Create: `src/TactIQ.Application/Europe/SeasonCalendar.cs`
- Modify: `src/TactIQ.Application/Simulation/SquadAftermath.cs`, `src/TactIQ.Application/Simulation/EngineConstants.cs`
- Test: `tests/TactIQ.Application.Tests/SeasonCalendarTests.cs`, `tests/TactIQ.Application.Tests/SquadAftermathTests.cs` (extend the existing file if there is one)

**Interfaces:**
- Produces:
  - `SeasonCalendar.LeagueDay = 6` and `SeasonCalendar.EuropeDays = [2, 3, 4]`.
  - `SeasonCalendar.DaysOf(CompetitionKind)`: `ChampionsLeague → [2, 3]`, others → `[4]`.
  - `SeasonCalendar.RestDaysBefore(int day)`: days elapsed since the previous playing slot, where the slots are 2, 3, 4, 6 and next week's 2 → `{2:3, 3:1, 4:1, 6:2}`.
  - `SeasonCalendar.LeaguePhaseWeek(int matchday) = 2 * matchday + 1`.
  - `SeasonCalendar.KnockoutWeeks(CupRound round, int seasonLength)` → `(int FirstLeg, int? SecondLeg)`: play-off `(L-16, L-15)`, round of 16 `(L-12, L-11)`, quarter-final `(L-8, L-7)`, semi-final `(L-4, L-3)`, final `(L, null)`.
  - `SquadAftermath.RecoverDays(IEnumerable<Player>, int days)` restores condition only, `EngineConstants.ConditionRecoveryPerDay = 5` per day, capped at 100.
  - `SquadAftermath.TickWeek(IEnumerable<Player>)` ticks bans and injuries only. `RecoverWeek` remains as `TickWeek` plus `RecoverDays(7)`, so existing callers keep working until Task 7.

- [x] Write the tests:
  - `RestDaysBefore` over one week sums to 7.
  - `KnockoutWeeks(Final, 38) == (38, null)` and `KnockoutWeeks(KnockoutPlayoff, 34) == (18, 19)`.
  - `LeaguePhaseWeek(8) == 17`, which is before `KnockoutWeeks(KnockoutPlayoff, 34).FirstLeg`.
  - `RecoverDays(players, 1)` takes condition 60 to 65 and leaves bans alone.
  - `TickWeek` lowers a ban without touching condition.
- [x] Run them. Expected: compile failure.
- [x] Implement: a static class with a switch for `KnockoutWeeks`, and the two methods split out of `RecoverWeek`.
- [x] Run `dotnet test`. Expected: all pass.

Commit message: `Lay out the European nights in the season week, and recover condition by the day`

### Task 3: `ClubStrength` and `EuropeanAllocation`

**Files:**
- Create: `src/TactIQ.Application/Europe/ClubStrength.cs`, `src/TactIQ.Application/Europe/EuropeanAllocation.cs`
- Test: `tests/TactIQ.Application.Tests/EuropeanAllocationTests.cs`

**Interfaces:**
- Produces:
  - `ClubStrength.Of(Team team)`: the average `Overall` of `IsStarter` players. Players must be loaded. Returns 0 for a club with no starters.
  - `EuropeanAllocation.Size(CompetitionKind)`: 36, 24 or 16.
  - `EuropeanAllocation.Slots(string country)`: `(int Ucl, int Uel, int Uecl)`. The big four get (5, 3, 2); France, Portugal, Netherlands and Turkey get (4, 3, 2); anything else gets (0, 0, 0).
  - `EuropeanAllocation.Pick(IReadOnlyDictionary<string, IReadOnlyList<Guid>> rankingByCountry)`: `IReadOnlyDictionary<CompetitionKind, IReadOnlyList<Guid>>`. Each country's ranking is in finishing order, best first. Slots are taken in order: UCL first, then UEL from the next places, then UECL.
    - When a competition comes out short (a league is missing or unplayable), the shortfall is filled with the best remaining clubs. Fill-ins come round-robin over countries in a fixed order (England, Spain, Italy, Germany, France, Portugal, Netherlands, Turkey, then the rest alphabetically), taking each country's next club that is not already in Europe.
    - A competition is never larger than `Size`.

- [x] Write the tests:
  - With all 8 countries ranked, there are exactly 36/24/16 entrants with no duplicates, and England's 1–5 are in the UCL, 6–8 in the UEL and 9–10 in the UECL.
  - With Portugal missing, the sizes are still 36/24/16.
  - `ClubStrength.Of` averages starters only.
- [x] Run them. Expected: compile failure.
- [x] Implement.
- [x] Run `dotnet test`. Expected: pass.

Commit message: `Decide who goes to Europe from each league`

### Task 4: `LeaguePhaseDraw`

**Files:**
- Create: `src/TactIQ.Application/Europe/LeaguePhaseDraw.cs`
- Test: `tests/TactIQ.Application.Tests/LeaguePhaseDrawTests.cs`

**Interfaces:**
- Consumes: `EuropeanAllocation.Size`.
- Produces:
  - `record DrawEntrant(Guid TeamId, string Country, double Strength)`.
  - `record DrawnMatch(int Round, Guid HomeTeamId, Guid AwayTeamId)`.
  - `LeaguePhaseDraw.Draw(IReadOnlyList<DrawEntrant> entrants, bool includeOwnPot, Random random)`: `IReadOnlyList<DrawnMatch>`.

Rules:
- Pots: sort by `Strength` descending and cut into 4 equal pots. Size must be divisible by 4.
- `includeOwnPot: true` (UCL, UEL): 2 opponents from each of the 4 pots, one home and one away, for 8 matches.
- `includeOwnPot: false` (UECL): 2 from each of the three other pots, for 6 matches.
- Never the same country. At most 2 opponents from any one country. Every pair meets at most once.
- Every club has equal home and away counts.
- Rounds: the matches split into `matchCount` rounds, and every club plays exactly once per round.

Algorithm:
1. For each pot pair (P, Q), with P ≠ Q, draw two bijections: P-home→Q and Q-home→P.
2. For P = Q, draw a derangement σ of the pot with no 2-cycles: i hosts σ(i).
3. Use randomized backtracking that checks the country rules incrementally, with up to 500 restarts.
4. Split into rounds by repeatedly finding a random perfect matching in the remaining graph (backtracking, most-constrained vertex first). If decomposition fails 50 times, redraw from step 1.
5. Throw `InvalidOperationException` only after 20 full redraws.

- [x] Write the tests, run over seeds 1..30 for the shapes 36/true, 24/true and 16/false. Countries are dealt so that the realistic distribution holds: 8 countries with counts like the allocation.
  - Each club has exactly 8 matches (6 for the UECL), half at home.
  - No same-country pairing, and no club has more than 2 opponents from one country.
  - No repeated pair.
  - Every round has every club exactly once, and the number of rounds is 8 (6 for the UECL).
  - The draw is deterministic for a given seed.
- [x] Run them. Expected: compile failure.
- [x] Implement.
- [x] Run the tests. Expected: pass, and the 90 draws together take under 5 s.

Commit message: `Draw the league phase: four pots, no compatriots, one match a round`

### Task 5: `LeaguePhaseTable` and `KnockoutBracket`

**Files:**
- Create: `src/TactIQ.Application/Europe/LeaguePhaseTable.cs`, `src/TactIQ.Application/Europe/KnockoutBracket.cs`
- Test: `tests/TactIQ.Application.Tests/LeaguePhaseTableTests.cs`, `tests/TactIQ.Application.Tests/KnockoutBracketTests.cs`

**Interfaces:**
- Produces:
  - `record PhaseRow(int Rank, Guid TeamId, int Played, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst, int Points)`, with `GoalDifference` computed.
  - `LeaguePhaseTable.Build(IReadOnlyList<Guid> entrants, IEnumerable<Match> playedLeaguePhaseMatches, IReadOnlyDictionary<Guid, double> strength)`: `IReadOnlyList<PhaseRow>`.
  - `KnockoutBracket.BracketSize(int entrants)`: 16 for 24 or more, otherwise 8.
  - `KnockoutBracket.Playoffs(IReadOnlyList<Guid> ranked)`: `IReadOnlyList<(Guid Seed, Guid Other)>`.
    - Bracket of 16: pair k (1..8) is rank 8+k against rank 25−k.
    - Bracket of 8: pair k (1..4) is rank 4+k against rank 13−k.
    - `Seed` is the better-ranked club and hosts the second leg.
  - `KnockoutBracket.FirstRound(IReadOnlyList<Guid> ranked, IReadOnlyList<Guid> playoffWinners)`: `IReadOnlyList<(Guid Seed, Guid Other)>`. Seed i meets the winner of play-off pair (B/2 + 1 − i), where B is the bracket size. So seed 1 meets the winner of 16 v 17 in a 16-bracket, or of 8 v 9 in an 8-bracket. `playoffWinners[k-1]` is the winner of pair k. The result is ordered by seed i.
  - `KnockoutBracket.NextRound(IReadOnlyList<Guid> winnersInBracketOrder)`: pairs adjacent winners.
  - `KnockoutBracket.BracketOrder(int size)`: the order the first round is listed in so that adjacent pairs meet next. For 8 ties: seeds 1, 8, 4, 5, 2, 7, 3, 6. For 4 ties: seeds 1, 4, 2, 3.
  - `KnockoutBracket.FirstKnockoutRound(int entrants)`: `RoundOf16` for a 16-bracket, `QuarterFinal` for an 8-bracket.

- [x] Write the tests:
  - Table order: points, then goal difference, then goals for, then wins, then strength. A hand-built five-match case covers each tiebreak.
  - Play-off pairs for 36 entrants: `(9, 24)`, ..., `(16, 17)`. Ranks 25 and up appear nowhere.
  - For 16 entrants: `(5, 12)`, ..., `(8, 9)`.
  - In the first round, seed 1 meets the winner of the last pair.
  - `BracketOrder(8)` matches the list above.
- [x] Run them. Expected: compile failure.
- [x] Implement.
- [x] Run `dotnet test`. Expected: pass.

Commit message: `Rank the league phase and build the knockout bracket from it`

### Task 6: Prize money for Europe

**Files:**
- Modify: `src/TactIQ.Application/Finances/PrizeMoney.cs`, `src/TactIQ.Application/Finances/SeasonPayout.cs`
- Test: `tests/TactIQ.Application.Tests/PrizeMoneyTests.cs` (extend the existing file)

**Interfaces:**
- Produces:
  - `PrizeMoney.ForEuropeRound(CompetitionKind kind, CupRound round, bool won = false)`. The Champions League base uses the existing `ForCupRound` figures, with `LeaguePhase` at 15M (the old group-stage figure) and `KnockoutPlayoff` at 5M. The Europa League pays ×0.4 and the Conference League ×0.2, rounded with the existing `Round`.
  - `SeasonPayout.PayCupRoundAsync` calls `ForEuropeRound(cup.Kind, …)` for every kind except `League`. For `ChampionsLeague` this gives the same figures as before for the old rounds.
  - `ForCupRun` walks an explicit order: `GroupStage, LeaguePhase, KnockoutPlayoff, RoundOf16, QuarterFinal, SemiFinal, Final`. Enum order would be wrong once the appended values exist.

- [x] Write the tests:
  - The Europa League final winner gets 40% of the UCL figure, rounded.
  - `ForCupRun(QuarterFinal, false)` still equals 15M + 10M + 12M for the old format.
- [x] Run them. Expected: fail.
- [x] Implement.
- [x] Run `dotnet test`. Expected: pass.

Commit message: `Pay European rounds, the Europa and Conference leagues at 40% and 20%`

### Task 7: `EuropeService`: create and play

**Files:**
- Create: `src/TactIQ.Application/Europe/EuropeService.cs`, `src/TactIQ.Application/Europe/IEuropeService.cs`
- Modify:
  - `src/TactIQ.Application/Seasons/SeasonService.cs`: `CreateAsync`, `SimulateAllLeaguesAsync`, `SimulateWeekAsync`, `RecoverSquadsAsync`, `PayResult` unchanged.
  - `src/TactIQ.Infrastructure/DependencyInjection.cs`: register `IEuropeService`.
- Test: `tests/TactIQ.Application.Tests/EuropeServiceTests.cs`

**Interfaces:**
- Consumes: Tasks 1–6.
- Produces:
  - `EuropeService(IAppDbContext db, IMatchEngine matchEngine, IStandingsCalculator standings)`.
  - `void CreateCompetitions(Season season, IReadOnlyDictionary<string, IReadOnlyList<Guid>> rankingByCountry, IReadOnlyDictionary<Guid, (string Country, double Strength)> clubs, int seasonLength, Random random)`. This adds three competitions to `season.Competitions`:
    - Names "Champions League", "Europa League" and "Conference League" (stored names; the frontend shows Azerbaijani labels by `Kind`).
    - `Country = null`, `CurrentRound = LeaguePhase`, entries, and the league-phase matches. Each match gets `Round = LeaguePhase`, `WeekNumber = SeasonCalendar.LeaguePhaseWeek(round)`, `Day` from `DaysOf(kind)`, alternating 2/3 by match index for the UCL, and `GroupName = null`.
  - `Task<bool> HasNewFormatAsync(Guid seasonId, CancellationToken ct)`: true when the season has a competition of kind `EuropaLeague`. The three competitions are always created together, and the old format never had a Europa League, so this one check separates old saves from new ones. Every "is this the new format?" check goes through this method.
  - `Task<IReadOnlyList<MatchDto>> PlayDayAsync(Season season, int week, int day, bool includeUserMatch, CancellationToken ct)`:
    1. Plays every unplayed European match of this season with `WeekNumber < week` (overdue user matches), instantly.
    2. Plays every unplayed European match with `WeekNumber == week && Day == day`, skipping the user's own match when `!includeUserMatch`.
    3. Applies results with `SeasonService.ApplyResult`.
    4. Settles level deciding legs with `CupRules.TakePenalties`. To do this, move `SettleLevelTies` from `CupService` to `CupRules.SettleLevelTies(IEnumerable<Match> roundMatches, Random random)`, and have `CupService` call it.
    5. Calls `AdvanceAsync` for each European competition.
  - `AdvanceAsync(Competition c, int seasonLength)` (private):
    - When every `LeaguePhase` match is played and `CurrentRound == LeaguePhase`:
      1. Build the table.
      2. Mark clubs ranked below 24 (or below 12 for the UECL) `Eliminated`.
      3. Pay `LeaguePhase` to all entrants.
      4. Create the `KnockoutPlayoff` ties at `KnockoutWeeks`. The seed hosts leg 2.
      5. Set `CurrentRound = KnockoutPlayoff`.
    - When every match of `CurrentRound` is played:
      1. Resolve ties with `CupRules.Resolve` and eliminate the losers.
      2. Pay the round to the survivors. For the final, pay both finalists, as `CupService.PayRoundAsync` does.
      3. Create the next round. After the play-off, use `FirstRound` with ranks from the stored table, which is rebuilt from the matches. After that, use `NextRound` over winners kept in bracket order. Order ties by `TieId` creation order: store the bracket position in `Match.GroupName` as `"K1"`…`"K8"`, which the frontend can also use.
      4. Set `WinnerTeamId` after the final.
- `SeasonService` changes:
  - `CreateAsync`: after the leagues, build `rankingByCountry` from `ClubStrength.Of`, highest first, with ties broken by name. Call `CreateCompetitions` with `seasonLength = max league TotalWeeks`.
  - `SimulateAllLeaguesAsync`: `week = season.CurrentWeek + 1`.
    1. For each day in `SeasonCalendar.EuropeDays`: `RecoverDays(allSeasonPlayers, RestDaysBefore(day))`, then `europe.PlayDayAsync`.
    2. Then `RecoverDays(…, RestDaysBefore(6))`, then the league round as before.
    3. `RecoverSquadsAsync` becomes `TickWeek` for each league's clubs (bans and injuries). Condition is now handled by the day steps above.
    4. European results are added to the returned list as one more `SimulateWeekResult` per European competition that played that week.
  - `SimulateWeekAsync` (single league): throw `InvalidOperationException("Bu mövsümdə həftə bütün liqalar üçün birlikdə oynanılır.")` when the season has new-format European competitions.

- [x] Write the tests. Use `TestDbContext.Create()`, seed teams with `TeamFactory` for all playable countries, and use `SeasonService` with a real `MatchEngine`:
  - Creating a season gives three European competitions with 36/24/16 entries and 144/96/48 league-phase matches. Every match is on a calendar week 3..17 and its kind's day.
  - Simulating weeks until `IsFinished` on every competition gives each European competition a winner. The UCL has exactly one final, in week L.
  - No club's condition ever goes below 0 or above 100.
  - The single-league simulate endpoint throws for a new-format season.
- [x] Run them. Expected: fail.
- [x] Implement.
- [x] Run `dotnet test`. Expected: pass, and the full-season test runs in under 60 s.

Commit message: `Play the three European competitions inside the season`

### Task 8: Rollover, old saves and live matches

**Files:**
- Modify: `src/TactIQ.Application/Careers/SeasonRollover.cs`, `src/TactIQ.Application/Careers/CareerService.cs`, `src/TactIQ.Application/Cup/CupService.cs`, `src/TactIQ.API/Live/LiveMatchService.cs`
- Test: `tests/TactIQ.Application.Tests/SeasonRolloverTests.cs` (extend the existing file)

**Interfaces:**
- `SeasonRollover` changes:
  1. Before `RedrawFixturesAsync`, build `rankingByCountry` from each league's final standings, which are already computed in `WriteHistoryAsync`. Return them from there, or compute them once with `standings`.
  2. After the redraw, call `new EuropeService(db, matchEngine, standings).CreateCompetitions(...)` with `seasonLength` = max league length.
  3. The rollover needs `IMatchEngine`, so add it to the constructor and pass it from `CareerService`.
- `CupService.StartAsync`: throw `InvalidOperationException("Bu mövsümdə Avropa kubokları artıq mövsüm ərzində oynanılır.")` when the season has new-format European competitions.
- `LiveMatchService.StartAsync`: refuse with `"Əvvəlcə bu həftənin daha erkən matçını oynayın."` when the user's club has an unplayed match in the same season week with a smaller `Day`.
  - For a league match the week is `WeekNumber`. For a European match the week is also `WeekNumber`, since both share the season calendar.
  - `PersistAsync` must not touch `CurrentWeek` for European kinds. Check this: today it already advances only for `League` or `GroupStage`.

- [x] Write the tests:
  - After rolling a finished season, there are three European competitions whose UCL entrants are each league's top 5 or top 4 by the final table.
  - Starting the old cup on a new-format season throws.
- [x] Run them. Expected: fail.
- [x] Implement.
- [x] Run `dotnet test`. Expected: pass.

Commit message: `Qualify for Europe from last season's table, and keep old saves on the old cup`

### Task 9: API

**Files:**
- Create: `src/TactIQ.Application/Europe/EuropeDtos.cs`, `src/TactIQ.API/Controllers/EuropeController.cs`
- Modify: `src/TactIQ.Application/Seasons/SeasonDtos.cs` (`MatchDto` + `Day`), `src/TactIQ.Application/Seasons/DtoMappings.cs`
- Test: `tests/TactIQ.Application.Tests/EuropeServiceTests.cs` (overview shape)

**Interfaces:**
- Produces:
  - `EuropeOverviewDto(Guid CompetitionId, CompetitionKind Kind, string Name, CupRound? CurrentRound, Guid? WinnerTeamId, string? WinnerName, IReadOnlyList<EuropeTableRowDto> Table, IReadOnlyList<MatchDto> Matches)`.
  - `EuropeTableRowDto(int Rank, Guid TeamId, string TeamName, string? LogoUrl, string Country, int Played, int Won, int Drawn, int Lost, int GoalsFor, int GoalsAgainst, int Points, bool Eliminated)`.
  - `Task<IReadOnlyList<EuropeOverviewDto>> GetOverviewAsync(string userId, Guid seasonId, CancellationToken ct)`.
  - `Task<IReadOnlyList<MatchDto>> GetUserWeekAsync(string userId, Guid seasonId, CancellationToken ct)`: the user's matches in week `season.CurrentWeek + 1` across all competitions, ordered by `Day`.
  - Routes: `GET api/seasons/{seasonId}/europe` and `GET api/seasons/{seasonId}/europe/my-week`.
  - `MatchDto` gets `int Day` as its last positional parameter.

- [x] Write the test: the overview returns three items in kind order, each table has its entrant count, and the matches carry `Day`.
- [x] Run it. Expected: fail.
- [x] Implement.
- [x] Run `dotnet test`. Expected: pass.

Commit message: `Serve the European tables and the manager's week`

### Task 10: Frontend

**Files:**
- Modify:
  - `frontend/src/types.ts`: `CupRound` + `LeaguePhase = 5`, `KnockoutPlayoff = 6`; `CompetitionKind` + 3, 4; `MatchDto.day`; `CUP_ROUND_LABELS` in Azerbaijani; `COMPETITION_LABELS`.
  - `frontend/src/api/endpoints.ts`: `europeApi.overview`, `europeApi.myWeek`.
  - `frontend/src/App.tsx`: route `/seasons/:seasonId/europe`.
  - `frontend/src/hooks/useDashboard.ts`: `pendingUserMatch` = the first unplayed match from `myWeek`, falling back to the league fixture.
  - Navigation: the link label "Avropa".
- Create: `frontend/src/pages/EuropePage.tsx`
- Keep: `CupPage.tsx` for old saves. The dashboard shows the cup link only when no new-format competition exists.

`EuropePage` has three tabs: "Çempionlar Liqası", "Avropa Liqası" and "Konfrans Liqası". Each tab has:
1. The table, with zones coloured:
   - green for 1–8 (1–4 in the UECL)
   - amber for the play-off places
   - grey for those out
2. "Turlar": matches grouped by `weekNumber` during the league phase.
3. "Pley-off": ties per round, with labels "Pley-off", "1/8 final", "1/4 final", "1/2 final" and "Final". It shows aggregates and penalties the way `CupPage`'s `TieCard` does; reuse it by exporting `TieCard` from `CupPage.tsx` or moving it to `components/`.

- [x] Write the page and the types.
- [x] Run `cd frontend && npx tsc -p tsconfig.app.json --noEmit && npm run build`. Expected: 0 errors.
- [x] Run `dotnet test`. Expected: pass.

Commit message: `Show the three European competitions on their own page`

### Task 11: Docs

- [x] In `CLAUDE.md`: update the test count, and note that `Match.Day` exists and that Europe is played within the week.
- [x] Mark progress in `docs/superpowers/progress.md`.

Commit message: folded into Task 10's message.
