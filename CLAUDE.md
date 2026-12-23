# TactIQ

A football management simulation. A manager picks a club, sets a line-up, plays
matches minute by minute, buys and sells, and carries one save across seasons.

**All user-facing text is Azerbaijani.** Error messages, labels and buttons
included. Write it as plain UTF-8.

## Layout

This is one repository holding both halves:

```
src/TactIQ.Domain/         entities and enums
src/TactIQ.Application/    game logic: match engine, transfers, seasons, careers
src/TactIQ.Infrastructure/ EF Core, PostgreSQL, Identity, migrations
src/TactIQ.API/            controllers, SignalR hubs, JWT
tests/                     733 tests, all passing
frontend/                  React 19 + TypeScript + Vite
```

The frontend moved here from a separate `TactIQ-Frontend` repository on
2026-11-01, so that one Docker image can carry the API and the pages it serves.
That old folder and its GitHub repo are an archive: edits made there reach
nothing. If a path like `TactIQ-Frontend\src\...` comes up, it means
`frontend\src\...` here.

## Running it

```sh
docker compose up -d                 # PostgreSQL
cd src/TactIQ.API && dotnet run      # API on :5199, migrates on boot
cd frontend && npm run dev           # Vite on :5173, proxies /api and /hubs
```

`src/TactIQ.API/appsettings.Development.json` holds the connection string and
JWT key. It is gitignored; copy the `.example` beside it. The frontend's `.env`
is likewise local — see `frontend/.env.example`.

## Verifying

```sh
dotnet test                                  # from the root
cd frontend && npx tsc -p tsconfig.app.json --noEmit
cd frontend && npm run build
```

**`npx tsc --noEmit` on its own checks nothing here.** The root `tsconfig.json`
is a solution file with `"files": []`, so the bare command exits 0 having read
no source. Always pass `-p tsconfig.app.json`. This has hidden real errors
before.

## Things worth knowing before changing code

**A starter plays the role of the slot he stands in, at full rating.** If the
squad data puts a winger in a left-midfield slot, he is a left-midfielder and
is not marked down for it. The seed importer derives a starter's role from the
formation's shape, and a guard test fails if any seeded starter is rated down
for his own shirt.

**The frontend mirrors several backend tables and must stay in step with them:**

| Backend | Frontend |
|---|---|
| `Simulation/FormationShape.cs` | `src/lib/formations.ts` |
| `Simulation/RoleFitness.cs` | `src/lib/formations.ts` |
| `Simulation/PitchZones.cs` | `src/lib/pitch.ts` |
| `Domain/Enums/PlayerRole.cs` | `src/types.ts` |
| `Domain/Enums/InstructionLevel.cs` | `src/types.ts` |

If they drift, the side drawn on the pitch is not the side the engine fields.
The frontend copies exist to show the manager the consequence of a choice
before he makes it; the backend still decides.

**Europe is played inside the season week.** A match has a `Day` (1–7): the
Champions League plays on days 2 and 3, the Europa and Conference leagues on
day 4, the league round on day 6. `SeasonService.SimulateAllLeaguesAsync` plays
the days in order and condition recovers by the day. The three competitions
are drawn at season creation and at rollover (`Europe/EuropeService.cs`); a
season with a Europa League competition is in this format, and the old
post-season cup (`CupService`) refuses to run in it. The rules live in
`Europe/` as separate units, each with its own tests.

**Every league has a domestic cup** (`DomesticCups/`), drawn with Europe at
season creation and at rollover: single-match ties on day 3, in weeks with no
European night, the weakest clubs opening it while the strongest have a bye.
The winner takes the country's first Europa League place
(`EuropeanAllocation.Pick`'s `cupWinners`). A test that finishes a season by
hand must name a winner for the cups too, or the year will not close.

**Five countries have a second division** (England, Germany, Spain, Italy,
France): `Team.Division` and `Competition.Division` are 2, and a league's
wages and prize money go by `LeagueKey` ("England 2"), which pays 30% and 15%
of the top flight. At rollover three go down and three come up
(`Careers/Promotion.cs`): the top two outright, the third through a play-off
of places 3–6 (`Playoffs/`, single matches in the two weeks after the leagues
end, so such a season is 48 weeks); a reserve team (`Team.IsReserveTeam`)
never goes up. Europe goes by the top flight alone, at creation and at
rollover; the country's cup takes both tiers, with a round of 32 when it has
32 clubs or more. Every league's rounds are spread across the weeks of the
longest league (the Championship's 46, `Scheduling/LeagueCalendar.cs`), so all
finish together and a shorter league has free weeks on the way. A match's `WeekNumber` is
the season week for every competition; a league's `CurrentWeek` and
`TotalWeeks` count its rounds, and `LeagueCalendar.WeekOfRound` reads a
round's week from its fixtures. A query for "the league of England" must now
name the division too.

**Money moves every week.** A player has a weekly `Wage` (`Finances/Wages.cs`:
rating, age and a league factor) and `ContractYears`; a club has a
`WeeklyIncome` set at 110% of its starting wage bill. `ClubAccounts.PayWeekAsync`
runs after each week: it pays 62% of the income, 13% comes through the shirt
sponsor (`Finances/Sponsorship.cs`: `Team.SponsorDeal`, chosen by the end of
season week 3 — a sure sum, a bonus per league win or a bonus for the finish,
each worth six weeks of income), and the rest comes at the gate of each home match played (`Finances/Gate.cs`, stored in
`Match.GateReceipts`), sized so an ordinary crowd over a league season makes
up the difference; cup and European gates come on top. The manager can build up to three
stands (`Finances/Stadium.cs`: `Team.Stands`, `Team.StandWeeksLeft`), each
paid at once, open after twelve weeks and adding a tenth to the gate;
at rollover a computer club in the top third of its league with three
times the price in the bank starts one too. Whatever moves a budget also
writes it in the club's books (`Team.Ledger`, `Domain/Entities/ClubLedger.cs`)
under its heading, so the books add up to the budget's change; a new way of
spending or earning must write there too. `ClubBooks.Close` makes them
`Team.LastLedger` at rollover, heading by heading: a new heading goes there
as well (a test checks every one). A club's backroom (`Finances/ClubStaff.cs`:
fitness coach, physio, youth coach, each 1–3) costs a share of its weekly
income under `Ledger.Staff`; condition recovery, injury length and summer
growth read it.
Contracts count down at rollover
(`SeasonRollover.SettleContracts`): computer clubs renew whom they need, the
rest leave free (`ContractExpiry.Destination`). In manager mode the board
(`Careers/Board.cs`) sets a goal from the expected finish and can dismiss the
manager; `Season.SackedBy` then names the club, and he picks another from the
clubs that offer him a job (`Careers/JobMarket.cs`: `Season.ManagerReputation`
is on the clubs' scale, an eleven's average rating, and `Season.JobOffers`
holds the offers). Only the first summer of a save is a free choice of club. Once in each
half of a season he may ask the board for transfer money
(`Careers/BoardBudget.cs`, `Season.BudgetAskedHalf`); it costs confidence
whether granted or not.

**The news feed is written after the week, not by the systems in it.**
`News/Newsroom.cs` reads what a week left behind (match events, transfers,
offers, the board's confidence before and after, finals played) once
`AdvanceSeasonWeekAsync` has run the market, and again at rollover. A new
kind of news goes there; the engine and the market know nothing of it.

**`PlayerRole` is append-only**, and so are `CupRound`, `CompetitionKind`, `InstructionLevel`, `BoardGoal`, `NewsKind`, `InjuryKind` and `SponsorDeal`. The values are stored in the database, so a new
role goes at the end of the enum. Inserting one in the middle renumbers the
roles after it and corrupts every stored value.

**Seed data lives in `src/TactIQ.Application/Seeding/Data/squads.json`.** All
318 clubs in the eighteen leagues have squads; a second-division club carries
`"division": 2`. A new league's clubs are listed first,
with no players, and are not offered to a season until every one is filled. A
club is playable at 16–32 players; the ceiling is `SquadLimits.MaximumSquad`.

## Working agreement

Kamal runs the git commands. Finish and verify the work, then give him the
commit message to copy — do not run `git commit` or `git push`.
