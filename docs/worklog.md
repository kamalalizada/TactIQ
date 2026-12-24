# TactIQ: görülən işlər və kodda harada olduqları

Bu sənəd hər böyük dəyişikliyin qeydidir: nə edildi, niyə edildi, hansı fayla və hansı
sinfə yazıldı. Ən yeni iş ən aşağıdadır. Fayl yolları repozitoriyanın kökündən başlayır.

Gündəlik gedişat (agentlər, suallar, commit mesajları) ayrıca
[superpowers/progress.md](superpowers/progress.md) faylındadır.

---

## 1. Heyətlər və liqalar (2026-12, 13 liqa)

**Nə var.** 13 liqada 216 klub və 5576 oyunçu:

| Ölkə | Liqa | Klub |
|---|---|---|
| England | Premier League | 20 |
| Spain | LaLiga | 20 |
| Italy | Serie A | 20 |
| Germany | Bundesliga | 18 |
| France | Ligue 1 | 18 |
| Netherlands | Eredivisie | 18 |
| Portugal | Liga Portugal | 18 |
| Belgium | Pro League | 18 |
| Turkey | Süper Lig | 18 |
| Scotland | Scottish Premiership | 12 |
| Austria | Austrian Bundesliga | 12 |
| Switzerland | Swiss Super League | 12 |
| Denmark | Danish Superliga | 12 |

**Harada.**
- Bütün heyətlər: `src/TactIQ.Application/Seeding/Data/squads.json`. Hər klubda `name`,
  `country`, `league`, `formation`, `players[]` var. Hər oyunçuda `role`, `position`,
  `overall`, altı göstərici, `age`, `nationality`, `shirtNumber`, `isStarter`,
  `lineupSlot`, `marketValue` (boş ola bilər).
- Liqaların siyahısı və adları: `src/TactIQ.Application/Seasons/SeasonService.cs`,
  `Leagues` massivi.
- Liqanın mövsümə təklif olunub-olunmaması: `SquadData.IsLeagueReady(country)`. Liqa
  yalnız bütün klubları oynanıla bilən olanda təklif olunur.
- Klubun oynanıla bilməsi: `SquadData.IsPlayable`, 16–32 oyunçu
  (`SquadLimits.MaximumSquad`).
- Liqa mükafat pulları: `src/TactIQ.Application/Finances/PrizeMoney.cs`.

**Məlumat qaydaları.**
- Heyət və nömrələr Wikipedia-dan, yaş doğum tarixindən hesablanır.
- Reytinq EA FC 27-dən (fut.gg). FC 27-də yoxdursa, FC 26 kartı götürülür. Hər ikisində
  yoxdursa, oyunçu heyətə düşmür.
- Klub buna görə oynanıla bilmirsə, **öz reytinq qaydası** tətbiq olunur. Qayda: klubun
  həmin xətdəki oyunçularının ortalaması − 4, 21–23 yaşda əlavə −1, 21-dən kiçikdə −2.
  Yalnız lazım olan minimum oyunçuya tətbiq olunur. İndiyə qədər yalnız Moreirense-də
  istifadə olunub: Aranha, Kiko, Vonić.
- Bazar dəyəri footballtransfers.com-dan. Orada olmayanlar üçün `marketValue` boşdur və
  oyun dəyəri `src/TactIQ.Application/Transfers/PlayerValuation.cs` ilə reytinq və yaşdan
  hesablayır.
- İlk 11: klubun formasiyasında hər yerə ən yüksək reytinqli oyunçu. Formasiya 8 forma
  arasından ən güclü ilk 11-i verən seçilir.
- Klub adları diakritiksiz yazılır, məsələn "Kasimpasa", "Standard Liege".

**Alətlər.** Heyətləri yığan və birləşdirən skriptlər (`merge.py`, `squadtool.py`)
repozitoriyada deyil, müvəqqəti qovluqdadır. Yeni liqa əlavə etmək lazım olsa, onları
`tools/` qovluğuna köçürmək məsləhətdir.

---

## 2. Avropa kubokları mövsüm ərzində (2026-12-21)

**Nə edir.** Köhnə 16 klubluq "mövsümdən sonrakı kubok" əvəzinə UEFA-nın indiki formatı:
- Çempionlar Liqası 36 klub.
- Avropa Liqası və Konfrans Liqası 36 klub, əgər oyunda 12 və ya daha çox liqa varsa.
  Az liqa olanda 24 və 16 klub.
- Hər turnir bir ümumi cədvəldir. Çempionlar və Avropa liqalarında hər klub 8 oyun,
  Konfrans Liqasında 6 oyun keçirir.
- Sonra pley-off, iki oyunlu 1/8, 1/4, 1/2 final, bir oyunluq final.

**Təqvim.** Hər matçın həftə içində günü var (`Match.Day`, 1–7):
- Çempionlar Liqası 2-ci və 3-cü gün.
- Avropa və Konfrans liqaları 4-cü gün.
- Liqa turu 6-cı gün.

Yorğunluq günlə bərpa olunur. Həftə ortası oynayan klub həftə sonu yorğun çıxır.

**Kim gedir.**
- İlk mövsüm: hər liqada klublar ilk 11-in orta reytinqinə görə sıralanır.
- Sonrakı mövsümlər: əvvəlki mövsümün final cədvəlinə görə.
- Yerlər UEFA 2026/27 siyahısındakı kimidir: İngiltərə və İspaniya Çempionlar Liqasına 5,
  İtaliya, Almaniya və Fransa 4, və s.
- Kubok qalibinin yeri liqanın növbəti klubuna keçir, çünki oyunda milli kubok yoxdur.
- Çempionlar Liqasına 36-dan çox iddiaçı olsa, ən aşağı reytinqli liqanın klubu Avropa
  Liqasına keçir. 13 liqa ilə bu, İsveçrə çempionudur.

**Kodda harada.** Hər qayda ayrıca faylda və öz testi ilə:

| Fayl (`src/TactIQ.Application/Europe/`) | Nə edir |
|---|---|
| `SeasonCalendar.cs` | Günlər (`LeagueDay` = 6, `EuropeDays`), hansı tur hansı həftədə (`LeaguePhaseWeek`, `KnockoutWeeks`), günlər arası istirahət (`RestDaysBefore`) |
| `ClubStrength.cs` | İlk 11-in orta reytinqi, ilk mövsüm sıralaması üçün |
| `EuropeanAllocation.cs` | `AccessList`: hər ölkənin yerləri. `Size(kind, leagueCount)`: turnirin ölçüsü. `Pick(...)`: hər turnirə kimin düşdüyü |
| `LeaguePhaseDraw.cs` | Püşk: 4 səbət, eyni ölkədən klub qarşılaşmır, bir ölkədən ən çox 2 rəqib |
| `LeaguePhaseTable.cs` | Ümumi cədvəl |
| `KnockoutBracket.cs` | Pley-off cütləri (9–24-cü yerlər), 1/8 final cədvəli, növbəti turlar |
| `EuropeService.cs` | Hamısını birləşdirir: `CreateCompetitions` (püşk), `PlayDayAsync` (günün matçları), `AdvanceAsync` (turun bitməsi, mükafat, növbəti tur), `GetOverviewAsync` (səhifə üçün) |

Digər dəyişikliklər:
- `src/TactIQ.Domain/Enums/CompetitionKind.cs`: `EuropaLeague = 3`, `ConferenceLeague = 4`.
- `src/TactIQ.Domain/Enums/CupRound.cs`: `LeaguePhase = 5`, `KnockoutPlayoff = 6`. Hər
  iki enum yalnız sona əlavə olunur, çünki dəyərlər bazada saxlanılır.
- `src/TactIQ.Domain/Entities/Match.cs`: `Day`. Migrasiya `20261220212347_AddMatchDay`.
- `src/TactIQ.Application/Seasons/SeasonService.cs`, `SimulateAllLeaguesAsync`: günləri
  sıra ilə oynadır, hər gündən əvvəl `SquadAftermath.RecoverDays` çağırır.
- `src/TactIQ.Application/Simulation/SquadAftermath.cs`: `RecoverDays`. Bərpa hər istirahət
  günü üçün 32/7 xaldır.
- `src/TactIQ.Application/Careers/SeasonRollover.cs`: yeni mövsümdə Avropa turnirlərini
  cədvələ görə yaradır.
- `src/TactIQ.Application/Finances/PrizeMoney.cs`, `ForEuropeRound`: Avropa Liqası
  Çempionlar Liqası məbləğlərinin 40%-ni, Konfrans Liqası 20%-ni ödəyir.
- `src/TactIQ.API/Live/LiveMatchService.cs`: menecer həftənin daha erkən matçını
  oynamamış sonrakını canlı başlada bilmir.
- `src/TactIQ.API/Controllers/EuropeController.cs`: `GET api/seasons/{id}/europe` və
  `.../europe/my-week`.
- Frontend: `frontend/src/pages/EuropePage.tsx`, yəni cədvəl, turlar və pley-off.
- Köhnə kubok (`src/TactIQ.Application/Cup/CupService.cs`) yeni formatlı mövsümdə işləmir.
  Köhnə save-lər onu saxlayır.

**Testlər.** `SeasonCalendarTests`, `EuropeanAllocationTests`, `LeaguePhaseDrawTests`,
`LeaguePhaseTableTests`, `KnockoutBracketTests`, `EuropeServiceTests` (bütün mövsüm),
`EuropeRolloverTests`, `DailyRecoveryTests`, `EnumStabilityTests`.

**Yoxlama.** PostgreSQL üzərində bütün mövsüm oynanıldı: 38 həftə, hər həftə 3–5 saniyə,
oynanmamış matç qalmadı, növbəti mövsümə keçid 1 saniyə çəkdi.

---

## 3. Matç mühərriki: zonalar, standart vəziyyətlər, süni intellekt menecer, statistika (2026-12-22)

Kamal dörd bənd seçdi: 1 (zonalar), 3 (süni intellekt menecerlər), 5 (standart vəziyyətlər),
7 (statistika və analiz). Şərt: həqiqətən işləməli, yalnız adı olmamalıdır. Hər bəndi
sübut edən test var (aşağıda).

### 3.1 Necə işləyir: bir dəqiqə

`src/TactIQ.Application/Simulation/MatchEngine.cs`, `PlayMinute`:

1. **Menecerlər qərar verir.** `ManagerActs` çağırılır: zədəlini əvəz etmək, taktika,
   planlı əvəzetmələr. Kompüterin idarə etdiyi hər komandanın öz `AiManager`-i var. Sənin
   komandanın meneceri yoxdur (`MatchSide.Manager = null`).
2. **Oyunçular yorulur və dəqiqə sayılır.** `MatchSide.TickMinute`.
3. **Top sahibliyi.** Hər komandanın `Possession` gücü üstlü
   (`EngineConstants.PossessionExponent` = 3.5) müqayisə olunur. Pay hər dəqiqə
   `TeamStatLine.Possession`-a yazılır.
4. **Hücum.** Hər dəqiqə iki dəfə hücum şansı yoxlanılır (bütün matçda təxminən 100 hücum).
   Hücum edən komandanı top sahibliyi payı müəyyən edir. Hücum
   `AttackResolver.Resolve`-a ötürülür.

### 3.2 Zonalar (bənd 1)

**Fayl:** `src/TactIQ.Application/Simulation/Lanes.cs`.

- `Lane`: `Left`, `Centre`, `Right`.
- `LaneShares.For(role)`: hər rolun hər zonaya hücumda (`Attack[]`) və müdafiədə
  (`Defence[]`) verdiyi pay, bir də top saxlamadakı payı (`Possession`). Məsələn:

  | Rol | Hücum (sol/mərkəz/sağ) | Müdafiə (sol/mərkəz/sağ) |
  |---|---|---|
  | ST | 0.10 / 1.00 / 0.10 | 0 / 0.10 / 0 |
  | LW | 1.00 / 0.25 / 0 | 0.15 / 0 / 0 |
  | CM | 0.10 / 0.50 / 0.10 | 0.15 / 0.70 / 0.15 |
  | CDM | 0 / 0.20 / 0 | 0.15 / 0.90 / 0.15 |
  | CB | 0 / 0.05 / 0 | 0.20 / 1.00 / 0.20 |
  | LB | 0.35 / 0 / 0 | 1.00 / 0.15 / 0 |
  | LWB | 0.60 / 0 / 0 | 0.75 / 0.10 / 0 |

  Sağ rollar sol rolların güzgü əksidir.
- `MatchSide.LaneAttack(lane)` və `LaneDefence(lane)`: zonanın gücü oyunçuların
  **cəmidir**, ortalaması deyil. Oyunçunun töhfəsi: pay × bacarıq.
  - Cinahda hücum: sürət, driblinq, ötürmə.
  - Mərkəzdə hücum: zərbə, driblinq, ötürmə.
  - Müdafiə: müdafiə 60%, fiziki güc 25%, sürət 15%.
- Nəticə: əlavə hücumçu hücumu artırır, çıxardığın müdafiəçi isə öz payını özü ilə aparır.
- `AttackResolver.Pressure(attacking, defending, lane)`: hücumun zonadan keçmə şansı.
  Komandalar üz-üzə dayandığı üçün hücum edənin sol zonası rəqibin **sağ** zonası ilə
  qarşılaşır (`Lane.Facing()`). Bu xətanı test tapdı və düzəldildi.
- Komanda hücumu harada güclüdürsə, oradan qurur (`PickLane`). Vingerləri olan komanda
  cinahlardan oynayır, sıx mərkəzi olan mərkəzdən.

### 3.3 Hücum, zərbə və xG

**Fayllar:** `AttackResolver.cs` (açıq oyun), `AttackResolver.Finishing.cs` (zərbələr),
`AttackResolver.SetPieces.cs` (standart vəziyyətlər).

- **Fol.** Hücumların 22%-i fol ilə kəsilir. Fol edən oyunçu həmin zonanı qoruyanlar
  arasından seçilir. Folun nəticəsi kart, zədə, cərimə zərbəsi və ya penalti ola bilər.
- **Müdafiə qalib gələndə** top almanı həmin zonanı ən yaxşı qoruyan oyunçu yazır.
  Top küncə də çıxa bilər: cinahda 16%, mərkəzdə 7%.
- **Hücum qalib gələndə** fürsət yaranır:
  - Cinahda: ya ötürmə (55%), ya da vinger içəri keçib özü vurur. Ötürməni havada ən güclü
    oyunçu baş zərbəsi ilə vurur (`LaneShares.AerialScore`, əsasən fiziki güc).
  - Mərkəzdə: zərbəni mərkəz oyunçuları vurur. Zərbəyə gətirən ötürmənin müəllifi
    "açar ötürmə" alır.
- **xG.** Zərbə vurulmamışdan əvvəl hesablanır və aşağıdakılardan asılıdır:
  - fürsətin keyfiyyəti: log-normal paylanma, yəni çoxu yarım fürsətdir, azı açıq fürsət;
  - zonadakı üstünlük;
  - vuranın bu növ zərbədəki bacarığı;
  - qapıçı.

  Sonra zər atılır. Yəni xG mühərrikin öz hesabıdır, sonradan üstünə qoyulmuş rəqəm deyil.
  Açıq oyundan zərbələrin 25%-nin qarşısı alınır, ona görə həmin zərbələrin xG-si bu riskə
  görə azaldılır.

### 3.4 Standart vəziyyətlər (bənd 5)

**Fayl:** `AttackResolver.SetPieces.cs`.

- **Zərbəni kim vurur:**
  - künc zərbəsini ən yaxşı ötürən (`CornerTaker`);
  - cərimə zərbəsini zərbəsi və ötürməsi ən yaxşı olan (`FreeKickTaker`);
  - penaltini zərbəsi ən yaxşı olan (`PenaltyTaker`).
- **Künc zərbəsi və ötürülən cərimə zərbəsi.** Hücum edənlərin havada ən güclü 4
  oyunçusu ilə müdafiə edənlərin ən güclü 4 oyunçusu müqayisə olunur, qapıçının topu
  tutması da nəzərə alınır (`DeadBallIntoTheBox`). Fiziki cəhətdən güclü komanda daha çox
  qol vurur.
- **Penalti.** Folların 1.3%-i cərimə meydançasında olur. Vurulma ehtimalı:
  77% ± (vuranın zərbəsi) ∓ (qapıçı).
- **Öz qapısına qol.** Ötürmə və künc zərbəsindən sonra kiçik ehtimalla olur. Qol
  qarşı komandaya yazılır, oyunçunun öz qolları siyahısına düşmür.
- Hər növ `TeamStatLine.SetPieceGoals`-a yazılır.

### 3.5 Süni intellekt menecer (bənd 3)

**Fayl:** `src/TactIQ.Application/Simulation/AiManager.cs`.

- **Matçdan əvvəl** (`PrepareMatch`):
  - **Rotasiya.** Kondisiyası 68-dən aşağı olan oyunçunu dincəldir, əgər eyni rolda
    kondisiyası 85-dən yuxarı və reytinqi ən çox 6 xal aşağı olan əvəzedici varsa
    (`Rotate`).
  - **Taktika.** Orta reytinqə görə seçilir, ev sahibi +1.5 alır. Fərq 4-dən çoxdursa,
    zəif komanda "Müdafiə", güclü komanda "Hücum" oynayır (`StyleFor`).
- **Matç zamanı** (`Act`):
  - Zədəlini dərhal eyni rolda oynayan oyunçu ilə əvəz edir. Qapıçı qovulsa, ehtiyat
    qapıçını meydana çıxarır.
  - **Hesaba görə taktika.** 60-cı dəqiqədən sonra uduzursa, hücuma keçir. 75-ci
    dəqiqədən sonra bir qol öndədirsə, müdafiəyə çəkilir. İki qol öndədirsə, hücumu
    dayandırır.
  - **Planlı əvəzetmələr** üç fasilədə olur: təxminən 58–66, 68–76 və 78–84-cü
    dəqiqələrdə. Yorulan oyunçu, yəni gücü 72-dən aşağı olan, əvəz olunur. Uduzan komanda
    65-ci dəqiqədən sonra dayaq yarımmüdafiəçini və ya müdafiəçini çıxarıb hücumçu salır,
    yəni sxemi həqiqətən dəyişir. Bir qol önə olan komanda 78-ci dəqiqədən sonra
    hücumçunu müdafiəçi ilə əvəz edir.
  - **Qaydalar.** Ən çox 5 əvəzetmə və 3 fasilə. Ən azı 3 müdafiəçi və 1 qapıçı qalmalıdır
    (`LineupRules.Problem`).
- **Canlı matçda** rəqibin skamyasını da kompüter idarə edir
  (`LiveMatchSession` → `engine.HandToComputer`).

### 3.6 Statistika və reytinq (bənd 7)

- `src/TactIQ.Application/Simulation/MatchStatistics.cs`:
  - `TeamStatLine`: top sahibliyi, zərbə, qapıya zərbə, qarşısı alınan zərbə, xG, künc
    zərbəsi, standart vəziyyətdən qol, cərimə zərbəsi, penalti, fol, kartlar, xilasetmə,
    hücumların zonalar üzrə bölgüsü, əvəzetmə.
  - `PlayerStatLine`: dəqiqə, ilk 11-də olub-olmaması, qol, ötürmə, zərbə, xG, açar ötürmə,
    top alma, blok, xilasetmə, buraxılan qol, fol, kartlar, öz qapısına qol, penaltilər,
    reytinq.
- `src/TactIQ.Application/Simulation/PlayerRating.cs`: reytinq 6.4-dən başlayır.
  - Artırır: qol, ötürmə, açar ötürmə, top alma, xilasetmə, quru oyun, qələbə.
  - Azaldır: kart, öz qapısına qol, vurulmayan penalti, buraxılan qol (qapıçı və
    müdafiəçi üçün).
  - Hədd 3.0–10.0-dir. 10 dəqiqədən az oynayana reytinq verilmir.
  - Matçın oyunçusu ən yüksək reytinqə görə seçilir. Bərabər olanda qalib komandanın
    oyunçusu seçilir.
- **Saxlanma.**
  - `Match.StatisticsJson` (migrasiya `20261222003858_AddMatchStatistics`).
  - Yazıb-oxuyan: `src/TactIQ.Application/Simulation/MatchStatisticsStore.cs`.
  - Ani oynanılan matçlarda `SeasonService.ApplyResult` yazır, canlı matçda
    `LiveMatchService.PersistAsync`.
  - Ani matçlar xilasetmə və yan keçən zərbə hadisələrini bazaya yazmır, çünki onlar
    statistikada artıq sayılıb. Hər matç üçün bu sətirlər bazanı doldururdu.
- **API.** `GET api/seasons/{seasonId}/matches/{matchId}`
  (`src/TactIQ.Application/Matches/MatchDetailService.cs`) matçı, hadisələri, hər iki
  komandanın statistikasını və oyunçu sətirlərini qaytarır.
- **Mövsüm statistikası** (`src/TactIQ.Application/Statistics/StatisticsCalculator.cs`):
  - Çıxışlar indi oyunçunun meydanda olduğu dəqiqələrə görə sayılır. Əvvəl yalnız
    hadisəsi olan oyunçu sayılırdı.
  - Yeni cədvəllər: `TopRated` (ən yüksək orta reytinq) və `TeamXg` (komandaların xG-si
    və buraxdığı xG).
- **Canlı matç** (`LiveStateDto`): `HomeStats`, `AwayStats` və `Lanes` hər dəqiqə yenilənir.
  `Lanes` hər zonada hər komandanın hücumunun keçmə şansını göstərir.

### 3.7 Azərbaycan dilində şərh

- `src/TactIQ.Application/Simulation/Commentary.cs`: bütün hadisə mətnləri, hər biri üçün
  bir neçə variant. Adlara şəkilçi artırılmır, çünki şəkilçi adın son saitinə uyğun
  olmalıdır. Cümlələr şəkilçi lazım olmayacaq şəkildə qurulub.
- Əvvəllər mətnlər ingiliscə idi ("scores for", "is booked") və oyunçuya göstərilirdi.
- Canlı əvəzetmədəki xəta mesajları da Azərbaycan dilinə çevrildi.
- Frontend-də canlı matç, taktika paneli və fikstur siyahısındakı ingiliscə yazılar
  dəyişdirildi ("Match Events", "Tactics", "PLAY", "Your match", "Loading…" və s.).
- Köhnə save-lərdə artıq bazada olan ingiliscə hadisə mətnləri olduğu kimi qalır.

### 3.8 Frontend

- `frontend/src/pages/MatchDetailPage.tsx`, ünvanı `/seasons/:seasonId/matches/:matchId`.
  Üç bölmə: Statistika, Oyunçular (reytinq cədvəli), Hadisələr. Səhifədə matçın oyunçusu və
  xG də göstərilir. Matç pəncərəsindəki (`MatchInspectModal`) linklə açılır.
- `frontend/src/components/MatchStatsPanel.tsx`:
  - `MatchStatsPanel`: statistika zolaqları və hücumların zonalar üzrə bölgüsü.
  - `LaneDuelPanel`: canlı matçda zonalarda kimin üstün olduğu.
- `frontend/src/pages/LiveMatchPage.tsx`: canlı statistika və zona panelləri.
- `frontend/src/pages/StatisticsPage.tsx`: "Reytinq" və "xG" bölmələri.
- `frontend/src/components/SubstitutionModal.tsx`: meydandan çıxan oyunçu bir daha meydana
  çıxa bilmir (`subbedOff`). Əvvəl bu mümkün idi.

### 3.9 Bütün rəqəmlər bir yerdə

`src/TactIQ.Application/Simulation/EngineConstants.cs`: hücum sayı, zona üstlüyü, xG
əsasları, künc zərbəsi və penalti ehtimalları, kartlar.

**Realizm testi** (`tests/TactIQ.Application.Tests/EngineRealismTests.cs`). Premier League
və LaLiga-nın real heyətləri tam mövsüm oynayır (760 matç). Nəticə top liqaların
ortalamaları ilə müqayisə olunur:

| Göstərici | Mühərrik | Top liqalar | Testin həddi |
|---|---|---|---|
| Qol / matç | 2.85 | 2.7–2.9 | 2.5–3.1 |
| Ev sahibinin qələbəsi / heç-heçə | 41% / 25% | 43–46% / 24–27% | 38–52% / 19–31% |
| Zərbə | 24 | 24–26 | 21–29 |
| Qapıya zərbə | 9.2 | 8.5–9.5 | 7–11 |
| Künc zərbəsi | 10.0 | 9.5–10.5 | 8–12.5 |
| Fol | 22 | 21–24 | 18–27 |
| Sarı / qırmızı vərəqə | 3.8 / 0.17 | ~4 / ~0.15 | 3–5.5 / 0.05–0.3 |
| Penalti | 0.26, 77% vurulur | ~0.28, 77% | 0.18–0.42, 65–88% |
| Standart vəziyyətdən qol | 26% | 25–30% | 15–40% |
| Əvəzetmə (iki komanda) | 9.9 | ~9 | 5–10 |
| Orta reytinq | 6.74 | 6.7–6.9 | 6.3–7.2 |

Güclü klublar (ilk 11-in reytinqi 85+) topu 56–62% saxlayır və 71–98 xal yığır. Zəif
klublar (75) 31–44 xal yığır.

**Xüsusiyyət testləri** (`tests/TactIQ.Application.Tests/EngineFeatureTests.cs`):

| Test | Nəyi sübut edir |
|---|---|
| `AnExtraForwardAddsThreatAndTakesCoverAway` | Müdafiəçinin yerinə hücumçu: mərkəzdə hücum +20%-dən çox, müdafiə −15%-dən çox |
| `WingersSendTheGameDownTheFlanks` | Vingerli komanda hücumlarının cinahlardan gələn payı 15 faiz bəndindən çox artır |
| `AQuickWingerTormentsASlowFullBack` | Sürətli vinger yavaş bekə qarşı daha çox keçir |
| `WingBacksCloseTheFlanksAndThinTheMiddle` | 5 müdafiəçili sxem fərqli zonaları gücləndirir |
| `AWeakSideSitsDeepAndAStrongOneGoesAtIt` | Matç öncəsi taktika rəqibin gücünə görə seçilir |
| `TheScoreChangesHowTheComputerPlays` | Hesab taktikanı dəyişir |
| `AnInjuredPlayerIsReplacedAtOnceByAManForHisJob` | Zədəli eyni rolda oynayan oyunçu ilə əvəz olunur |
| `ChasingTheGameBringsOnAForward` | Uduzanda hücumçu salınır və sxem qaydaya uyğun qalır |
| `ATiredStarterIsRestedWhenAFreshDeputyIsClose` | Rotasiya işləyir |
| `TheComputerKeepsToTheSubstitutionLaws` | 200 matçda heç vaxt 5 əvəzetmə və 3 fasilədən çox olmur |
| `StrengthInTheAirWinsSetPieces` | Fiziki güclü komanda standart vəziyyətlərdən 1.3 dəfədən çox qol vurur |
| `EachSidesBestManTakesItsSetPieces` | Zərbəni ən uyğun oyunçu vurur |
| `TheNumbersAddUp` | Qollar, zərbələr, dəqiqələr və top sahibliyi bir-biri ilə uyğundur |
| `TheFeedSpeaksAzerbaijani` | İngiliscə mətn qalmayıb |
| `ALiveMatchHasAComputerOpponentAndTheSameBooks` | Canlı matçda rəqib əvəzetmə edir, sənin komandan isə yox |

`MatchStatisticsStoreTests`: JSON-a yazılıb oxunma, köhnə matç və mövsüm cədvəlləri.

**Test komandaları.** `tests/TactIQ.Application.Tests/TestTeamFactory.cs`-də oyunçuların
artıq xəttinə uyğun profili var (`Shaped`). Əvvəl hər göstərici eyni idi: müdafiəçi
hücumçu kimi vururdu və zonalar modelində bu, qolları şişirdirdi.

**Yoxlama.** PostgreSQL üzərində API ilə yoxlandı:
- migrasiya tətbiq olundu;
- 4 həftə oynanıldı, PSG-nin 5 matçı canlı keçirildi;
- matç səhifəsi və mövsüm cədvəlləri doludur;
- hər həftə 6–8 saniyə çəkdi.

Testlər: 348/348.

---

## 4. Canlı meydança (2026-12-23)

Kamalın seçimi: 12-ci bənd (2D meydança). Əvvəl 1-ci variant, yəni mühərrikin həqiqətən
oynadığı göstərilir. Sonra onun üstünə hərəkət qatı (2a) gəlir. Meydança yalnız canlı matçda
görünür və heç nə bazada saxlanmır: Kamal matçları sonradan izləmək istəmədi.

### 4.1 Mühərrik hər hücumu "an" kimi yazır

- **Fayl:** `src/TactIQ.Application/Simulation/PlayMoment.cs`.
  - `PlayMoment(Minute, TeamId, Lane, Steps)`: bir hücum.
  - `PlayStep(Kind, PlayerId, PartnerId, OpponentId, Shot, Xg, Outcome)`: hücumun bir addımı.
  - `PlayStepKind`: Tackle, Foul, YellowCard, RedCard, Injury, Cross, Corner, FreeKick,
    Penalty, Shot, Cleared, OwnGoal.
  - `ShotOutcome`: Goal, Saved, Wide, Blocked.
- **`Move` sinfi** (`internal`). `AttackResolver`-in əvvəlki `List<AttackOutcome>`-unu əvəz
  edir: hadisələri və, izlənəndə, addımları toplayır. `Move.Step(...)` heç bir təsadüfi ədəd
  istifadə etmir. Ona görə izlənən matç izlənməyən matçla tam eyni oynanılır. Bunu
  `PlayMomentTests.WatchingAMatchDoesNotChangeIt` sübut edir.
- **Addımın yazıldığı yerlər:**
  - `AttackResolver.cs`: `Play` (top alma), `Chance` (ötürmə), `TryOwnGoal`, `Foul` (fol,
    kartlar, zədə);
  - `AttackResolver.Finishing.cs`: `Shoot` (zərbə və nəticəsi, xG ilə);
  - `AttackResolver.SetPieces.cs`: `Corner`, `FreeKick`, `DeadBallIntoTheBox` (`Cleared`),
    `Penalty`.
- **Çağırış.**
  - `AttackResolver.Resolve(attacking, defending, minute, moments)` və
    `MatchEngine.PlayMinute(home, away, minute, moments)` (həm də `IMatchEngine`). Siyahı
    `null` olanda heç nə yazılmır, ani matçlar belə oynanır.
  - `LiveMatchSession.Tick` hər dəqiqə üçün təzə siyahı verir.

### 4.2 Canlı matçın göndərdiyi məlumat

- `LiveStateDto`-ya üç sahə əlavə olundu:
  - `HomePitch` və `AwayPitch`: meydandakı 11 oyunçu (`PitchPlayerDto`: id, ad, nömrə, oynadığı
    rol);
  - `Moments`: son oynanılan dəqiqənin anları.
- **Yavaşlatma.** `LiveMatchSession.LastMinuteWasBig` dəqiqədə qol, öz qapısına qol, penalti
  və ya xG ≥ 0.3 (`BigChanceXg`) olan zərbə varsa doğrudur.
  `src/TactIQ.API/Live/LiveMatchService.cs` belə dəqiqədən sonra əlavə gözləyir
  (`BigMomentPauseMs` = 2500 ms, sürətə bölünür).

### 4.3 Ekran

- `frontend/src/lib/livePitch.ts`: mühərrikin anlarını kadrlara çevirir (`framesFor`).
  - Hər kadr mühərrikin bir addımından gəlir: zona, kim topu aldı, kim ötürdü, kim vurdu,
    nəticə və xG.
  - Yalnız hadisənin meydançanın harasında baş verdiyi zonadan və addımın növündən
    çəkilir, çünki mühərrik topun yerini izləmir.
- `frontend/src/components/LivePitch.tsx`: SVG meydança (105 × 68 m). Ev sahibi soldan sağa
  hücum edir.
  - Kadrlar növbə ilə oynanılır. Növbə uzananda, məsələn yüksək sürətdə, oxutma sürətlənir
    ki, matçdan geri qalmasın.
  - Hər kadrda top, ötürmə xətti (qırıq xətt), zərbə oxu, iştirak edən oyunçuların adı,
    xG yazısı və "QOL!" göstərilir.
  - Meydança canlı matç səhifəsinin yuxarısındadır (`frontend/src/pages/LiveMatchPage.tsx`).
- `frontend/src/lib/pitch.ts`: yeni `roleSpots`. Bu funksiya oyunçuları formasiyanın adına görə
  yox, oynadığı rola görə yerləşdirir, çünki əvəzetmə və ya qırmızı vərəqədən sonra sxem heç
  bir hazır formasiyaya uyğun gəlməyə bilər. `presetSpots` artıq ondan istifadə edir.
- `frontend/src/types.ts`: `PitchPlayer`, `PlayMoment`, `PlayStep`, `PlayStepKind`, `ShotKind`,
  `ShotOutcome` (backend enum-larının güzgüsü).

### 4.4 Hərəkət qatı (2a)

`livePitch.ts`, `positionOf`:

- **Komandanın blokunun yeri.** Hər komandanın sxemi meydançanın təxminən yarısını tutur
  (`SHAPE_SPAN` = 0.5). Blok topa görə irəli-geri gedir (`blockHeight`):
  - topa sahib olan komanda top irəlilədikcə yuxarı qalxır;
  - digər komanda öz qapısına çəkilir və daralır (`NARROW` = 0.85).
- **Yana sürüşmə.** Hər iki komanda topun olduğu tərəfə sürüşür.
- **Qapıçı** qapının ağzında qalır, yana yalnız bir az hərəkət edir.
- **Standart vəziyyət** (`setPiece`: künc zərbəsi, ötürülən cərimə zərbəsi). Hücum edən
  komandanın mərkəz müdafiəçiləri, hücumçuları və hücumçu yarımmüdafiəçisi cərimə
  meydançasına qalxır. Müdafiə edən komandanın arxa xətti öz meydançasına çəkilir.
- **Addımın iştirakçıları** topun yanına gəlir: ötürən ötürmə xəttinin başında, vuran
  zərbənin vurulduğu yerdə, qapıçı xilasetmə nöqtəsində.
- **Üst-üstə düşmə.** `separate` bir-birinin üstünə düşən nömrələri aralayır (minimum 4 m).
- **Uydurma olan** yalnız oyunçuların yollarıdır. Kimin topa sahib olduğu, hücumun hansı
  zonadan getdiyi və necə bitdiyi həmişə mühərrikdən gəlir.

### 4.5 Yoxlama

- `tests/TactIQ.Application.Tests/PlayMomentTests.cs`:
  - `WatchingAMatchDoesNotChangeIt`: eyni seed ilə yazılan və yazılmayan matç eynidir.
  - `WhatIsDrawnAddsUpToWhatIsCounted`: 40 matçda hücum, zərbə, blok, künc zərbəsi, qol,
    fol və sarı vərəqə sayı statistika ilə eynidir.
  - `ALiveMatchSendsTheMinutesMovesAndBothElevens`: canlı matçda anlar dəqiqəyə uyğun gəlir,
    hər iki komandanın 11 oyunçusu var, qol dəqiqəsində yavaşlatma işə düşür.
- Realizm testi dəyişmədi.
- **Testlər:** 351/351. `tsc` təmizdir, build uğurludur.
- **Real məlumatla yoxlama:**
  - PostgreSQL və API işə salındı, Manchester City – Coventry canlı oynanıldı (4x sürət).
    72 dəqiqədə an gəldi və hər addım növü göründü. JSON frontend tipləri ilə uyğundur.
  - Real anlar müvəqqəti səhifədə headless Edge ilə çəkildi: Kovačić-in qolu, Foden-in
    künc zərbəsi və Matheus Nunes-in baş zərbəsi düzgün göstərildi.
  - Müvəqqəti fayllar silindi.

---

## 5. Təhlükəsizlik və komanda tapşırıqları (2026-12-23)

Bu bölmədən etibarən qərarları özüm verirəm. Hər qərarın səbəbi
[docs/decisions.md](decisions.md) faylındadır (Q1 iş sırası, Q2 tapşırıqların dizaynı).

### 5.1 SignalR paketinin zəifliyi (NU1903)

- `src/TactIQ.API/TactIQ.API.csproj`-da `Microsoft.AspNetCore.SignalR.Common` 9.0.11 paketi
  ayrıca göstərilmişdi və onun yüksək dərəcəli zəifliyi var
  ([GHSA-334f-vvp4-7g6p](https://github.com/advisories/GHSA-334f-vvp4-7g6p)).
- Paket artıq idi, çünki SignalR ASP.NET framework-ünün içində gəlir. Onu sildim.
- `dotnet list package --vulnerable` artıq heç bir zəif paket göstərmir.
- Docker-də `aspnet:9.0` image-i framework-ün son patch versiyasını gətirir.

### 5.2 Beş tapşırıq

**Domain:**
- `src/TactIQ.Domain/Enums/InstructionLevel.cs`: `Low = 0`, `Normal = 1`, `High = 2`. Bazada
  saxlanılır, ona görə yeni dəyər yalnız sonuna əlavə olunur.
- `src/TactIQ.Domain/Entities/TeamInstructions.cs`: `Pressing`, `Tempo`, `Width`,
  `DefensiveLine`, `Directness`. Standart dəyər hamısı üçün `Normal`-dır.
- `Team.Instructions`.

**Baza:**
- `AppDbContext`: `OwnsOne(t => t.Instructions)`. Tapşırıqlar `Teams` cədvəlində beş sütun kimi
  saxlanılır.
- **Bazada standart dəyər yoxdur.** Səbəb: EF `Low`-u (enum-un sıfır dəyəri) "təyin
  olunmayıb" sayardı və onun yerinə standart dəyəri yazardı.
- Migrasiya `20261222231320_AddTeamInstructions` mövcud klubları `1` (Normal) ilə doldurur.
- Testlərin bazası: `tests/TactIQ.Application.Tests/TestDbContext.cs`-də eyni `OwnsOne`.

**Mühərrik:**
- `src/TactIQ.Application/Simulation/InstructionEffects.cs`: bütün təsirlər burada toplanıb.
  Göstərilən rəqəm Normal-dan bir pillə üçün dəyişiklikdir (Low = −, High = +):

  | Tapşırıq | Təsir |
  |---|---|
  | Presinq | Zonada müdafiə ±4%, topa sahiblik ±4%, yorulma ±15%, fol ±20% |
  | Temp | Hücum sayı ±15%, fürsətin keyfiyyəti ∓8%, yorulma ±8%, topa sahiblik ∓3% |
  | En | Cinah hücumlarının çəkisi ±30%, mərkəzinki ∓20%, ötürmə payı ±10 faiz bəndi |
  | Xətt | Yığcamlıq: hər pillə dərinə müdafiəyə +3%, topa sahiblik ±2%. Rəqibin fürsəti ±10% × sürət fərqi |
  | Ötürmə | Hücum ±4%, topa sahiblik ∓6%, fürsətin keyfiyyəti ∓5% |

- **Xəttin "sürət fərqi"** (`MatchSide.LineExposureTo`):
  `1 + (vuranın sürəti − müdafiəçilərin orta sürəti) / 15`, 0.3–2 arasında. Yüksək xətt sürətli
  hücumçuya qarşı açıqdır, dərin xətt isə bu riski azaldır.
- **Qoşulduğu yerlər:**
  - `MatchSide`: `LaneAttack`, `LaneDefence`, `Possession`, `TickMinute` (yorulma),
    `AttackRate`, `ChanceQualityFactor`, `FoulFactor`, `LaneWeight`, `CrossShift`;
  - `MatchEngine.PlayMinute`: tempo hücum sayını və hücumun kimə düşəcəyini dəyişir;
  - `AttackResolver`: fol ehtimalı, zonanın seçilməsi, ötürmə payı;
  - `AttackResolver.Finishing.Shoot`: fürsətin keyfiyyəti.
- **Normal heç nəyi dəyişmir.** Bütün tapşırıqlar Normal olanda bütün əmsallar 1-dir və
  təsadüfi ədədlərin sayı da eyni qalır.

**Kompüter menecer** (`AiManager.InstructionsFor` və `InstructionsForTheScore`):
- güclü komanda (fərq ≥ 4) yüksək presinq oynayır;
- zəif komanda xətti geri çəkir;
- rəqibin hücumçuları müdafiədən 8 xal və daha çox sürətlidirsə, xətt geri çəkilir;
- 2 və daha çox cinah oyunçusu varsa, oyun geniş olur, heç biri yoxdursa, dar;
- 70-ci dəqiqədən sonra uduzursa, temp, presinq və xətt yüksəlir;
- 80-ci dəqiqədən sonra bir qol öndədirsə, temp yavaşlayır və xətt geri çəkilir.

**İlk cəhddə tapılan balans problemi.** İlk modeldə dərin xətt zonada müdafiəni −5%
zəiflədirdi, zəif komanda isə üstəlik presinqi də azaldırdı. Nəticədə güclü klub mövsümdə
106 xal, zəif klub 27 xal yığırdı. Düzəliş:
- dərin xətt yığcamlıq verir (+3%);
- zəif komanda presinqi azaltmır, yalnız xətti geri çəkir.

İndiki bölgü: güclü klublar 59–99, zəif klublar 31–44 xal.

**API:**
- `TeamDto.Instructions` (`TeamInstructionsDto`). `TeamInstructionsDto.ApplyTo` yanlış
  səviyyəni rədd edir: "Tapşırığın səviyyəsi yanlışdır."
- `PATCH api/seasons/{seasonId}/instructions` → `SeasonService.SetInstructionsAsync`.
- **Canlı matç:**
  - `TacticsUpdateRequest.Instructions` → `LiveMatchSession.ApplyInstructions`;
  - `LiveStateDto.UserInstructions`;
  - canlı matçdakı dəyişiklik yalnız həmin matça aiddir, klubun daimi tapşırıqları dəyişmir.

**Frontend:**
- `frontend/src/types.ts`: `InstructionLevel`, `TeamInstructions`, `INSTRUCTIONS` (adlar,
  səviyyələr, izahlar), `Team.instructions`, `LiveState.userInstructions`.
- `frontend/src/components/InstructionsPanel.tsx`: beş sıra, hər sırada üç düymə.
- `frontend/src/pages/SquadPage.tsx`: "Komanda tapşırıqları" bölməsi. Hər klik dərhal
  saxlanılır.
- `frontend/src/components/TacticsPanel.tsx`: canlı matçda açılan "Komanda tapşırıqları"
  bölməsi. "remaining" sözü də "qalıb" kimi tərcümə olundu.

### 5.3 Yoxlama

- `tests/TactIQ.Application.Tests/InstructionTests.cs`. Hər test 300 matç oynayır, kompüter
  menecer qoşulmur:
  - `HighPressingWinsTheBallBackButTiresTheLegsAndFouls`;
  - `AHighTempoAttacksMoreButMakesWorseChances`;
  - `WidthDecidesWhereTheAttacksGo`;
  - `AHighLineIsCaughtOutByPaceAndADeepOneIsNot`;
  - `GoingDirectGivesTheBallAway`;
  - `TheClubsInstructionsAreTheOnesPlayed`;
  - `TheComputerSetsItsTeamUpForTheOpponent`;
  - `InstructionStorageTests.TheManagersInstructionsAreKeptOnTheClub`.
- Realizm testi hələ də hədlərin içindədir: 2.79 qol, 25.2 zərbə, 10.5 künc zərbəsi, 23.2 fol.
- **Testlər:** 359/359. `tsc` təmizdir, build uğurludur.
- **API ilə yoxlama.** Ayrıca `tactiq_check` bazasında aparıldı, Kamalın bazasına toxunulmadı;
  baza sonra silindi.
  - Tapşırıqlar saxlanılır və yenidən yüklənəndə yerindədir.
  - Yanlış səviyyə 400 qaytarır.
  - Canlı matç klubun tapşırıqları ilə başlayır.
  - `PATCH .../tactics` ilə canlı matçda dəyişmək olur, klubun daimi tapşırıqları dəyişmir.

---

## 6. Oyunçu formu və əhval-ruhiyyəsi (2026-12-23)

Dizayn qərarı: [decisions.md, Q3](decisions.md).

### Nə edildi

Hər oyunçunun iki yeni göstəricisi var: **form** (1–10, son matç reytinqlərinin çəkili
ortalaması) və **əhval-ruhiyyə** (0–100, normal səviyyə 65). Hər ikisi mühərrikdə oyunçunun
bütün göstəricilərini ±5% həddində dəyişir.

### Kodda harada

| Fayl | Nə var |
|---|---|
| `src/TactIQ.Domain/Entities/Player.cs` | `Form` (double, 6.5) və `Morale` (int, 65) xassələri |
| `src/TactIQ.Application/Simulation/PlayerSpirit.cs` | Bütün rəqəmlər və qaydalar: `Factor`, `NextForm`, `MoraleAfterPlaying`, `MoraleAfterSittingOut`, `MoraleAfterWeek`, `NewSeason` |
| `Simulation/MatchPlayer.cs` | `Spirit` əmsalı; `Degraded` hər göstəricini ona vurur (qapıçılıq da daxil) |
| `Simulation/MatchSimulationResult.cs` | `PlayerAftermath`-a `Minutes` və `Rating` əlavə olundu |
| `Simulation/MatchEngine.cs` | `Aftermath` oyunçunun dəqiqələrini və reytinqini ötürür |
| `Simulation/SquadAftermath.cs` | Yeni `Apply(Match, aftermath)`: köhnə işi görür, sonra `Lift` hər iki heyətin formunu və əhvalını yeniləyir. `PeckingOrder` oyunçunun heyətdəki yerini hesablayır (ən yaxşı qapıçı + 10 ən yaxşı oyunçu "əsas", sonrakı 7 "rotasiya"). `TickWeek` əhvalı hər həftə 10% normala qaytarır |
| `Seasons/SeasonService.ApplyResult`, `API/Live/LiveMatchService` | İkisi də yeni `SquadAftermath.Apply(match, …)` çağırır, yəni ani, Avropa, kubok və canlı matçların hamısı formu dəyişir |
| `Careers/SeasonRollover.cs` | Yeni mövsümdə form 6.5-ə qayıdır, əhval yarı yolla 65-ə yaxınlaşır |
| `Simulation/AiManager.Rotate` | Formu 5.9-dan aşağı olan əsas oyunçunu, eyni mövqedə formu 7.0+ olan, kondisiyası 68+ olan və reytinqi 6 xaldan çox aşağı olmayan ehtiyatla əvəz edir |
| `Seasons/SeasonDtos.cs`, `DtoMappings.cs`, `Live/LiveDtos.cs`, `LiveMatchSession.cs` | `PlayerDto` və `LivePlayerDto`-ya `Form`, `Morale` əlavə olundu |
| Migrasiya `20261222233036_AddPlayerFormAndMorale` | İki sütun, mövcud oyunçular üçün 6.5 və 65 |
| `frontend/src/lib/spirit.ts` | Etiketlər və rənglər (Formda / Normal / Formdan düşüb; Çox pis / Pis / Normal / Yaxşı / Əla) |
| `frontend/src/pages/SquadPage.tsx` | Oyunçu kartında kondisiyanın altında `SpiritRows`: form və əhval |
| `frontend/src/components/SubstitutionModal.tsx` | Əvəzetmə siyahısında hər oyunçunun formu |

### Əhval necə dəyişir

- Oynayan oyunçu: qələbə +3, məğlubiyyət −3; üstəgəl `(reytinq − 6.5) × 4`.
- Sağlam, amma oynamayan: əsas heyətdən −4, rotasiyadan −1, qalanları 0.
- Zədəli və ya cəzalı oyunçunun əhvalı dəyişmir.

### Testlər

`tests/TactIQ.Application.Tests/PlayerSpiritTests.cs`:
- `FormIsAWeightedMeanOfRecentRatings`
- `AMatchMovesTheFormAndMoraleOfEveryoneInTheSquad` — qol vuran, uduzan, ehtiyatda qalan ulduz, zədəli, ikinci qapıçı
- `MoraleSettlesBackEachWeekAndHalfwayEachSeason`
- `TheEffectIsSmallAndNothingAtTheNeutralMark`
- `ASideInFormAndHappyBeatsTheSameSideOutOfIt` — 400 matç: eyni reytinqli iki komanda, biri formda və xoşbəxt, digəri əksinə; nəticə 224 qələbə, 97 heç-heçə, 79 məğlubiyyət
- `TheComputerDropsAStarterOutOfFormForADeputyInIt`

`tests/TactIQ.Application.Tests/SpiritSeasonTests.cs`: real Premier League heyətləri ilə tam
mövsüm (380 matç), form və əhval daşınaraq. Çempion 97 xal (onlarsız 91), sonuncu 31 (onlarsız
32); orta əhval 67.5, orta form 6.70. Dövrə balansı pozmur.

### Yoxlama

- 366/366 test keçir; tsc və build təmizdir.
- API ayrıca `tactiq_check` bazasında: migrasiya tətbiq olundu, 3 həftədən sonra 509 oyunçudan
  388-nin formu dəyişdi (5.64–8.17), əhval 47–96, ən yaxşı formda Haaland (8.17, əhval 96).
  Baza sonra silindi.

---

## 7. Ölkə kubokları (2026-12-23)

Dizayn qərarı: [decisions.md, Q4](decisions.md).

### Nə edildi

13 liqanın hər birinin öz kuboku var. Turlar tək oyunla keçirilir, heç-heçədə penaltilər
vurulur. Matçlar həftə ortasında (3-cü gün), Avropa matçı olmayan həftələrdə oynanılır. Qalib
növbəti mövsüm Avropa Liqasına gedir.

### Kodda harada

| Fayl | Nə var |
|---|---|
| `src/TactIQ.Domain/Enums/CupRound.cs` | Sonuna `FirstRound = 7` əlavə olundu (append-only qaydası) |
| `src/TactIQ.Domain/Enums/CompetitionKind.cs` | Mövcud `DomesticCup = 2` indi istifadə olunur; şərhi yeniləndi |
| `src/TactIQ.Application/DomesticCups/DomesticCupFormat.cs` | Kubok adları, `MainField`, `FirstRoundTies`, `Rounds`, `After`, `Week` (qısa mövsümdə turlar bərabər paylanır), `Day = 3` |
| `DomesticCups/DomesticCupService.cs` | `Create` / `CreateAll` (püşk və birinci tur), `PlayDayAsync` (günün matçları), `AdvanceAsync` (penaltilər, mübarizədən çıxanlar, mükafat, növbəti turun püşkü), `GetCupsAsync` (səhifə üçün) |
| `DomesticCups/DomesticCupDtos.cs`, `IDomesticCupService.cs` | DTO-lar və interfeys |
| `Seasons/SeasonService.cs` | `CreateAsync` kubokları yaradır; `SimulateAllLeaguesAsync` hər Avropa günündən sonra kubok matçlarını da oynadır |
| `Careers/SeasonRollover.cs` | Kubok qaliblərini oxuyur, `EuropeService.CreateCompetitions`-a ötürür, sonra yeni kubokları cədvələ görə yaradır |
| `Europe/EuropeanAllocation.cs` | `Pick(..., cupWinners)`: kubok qalibi Avropa Liqasının birinci yerini alır, Çempionlar Liqasına düşübsə bu yer cədvəldə növbəti kluba keçir |
| `Europe/EuropeService.cs` | `CreateCompetitions` `cupWinners` qəbul edir; `GetUserWeekAsync` menecerin həftəsinə kubok matçını da daxil edir |
| `Finances/PrizeMoney.cs`, `SeasonPayout.cs` | `ForDomesticCupRound`: liqa çempionluğu mükafatının hissəsi |
| `TactIQ.Infrastructure/DependencyInjection.cs` | `IDomesticCupService` qeydə alındı |
| `TactIQ.API/Controllers/CupsController.cs` | `GET /api/seasons/{id}/cups` |
| `frontend/src/pages/DomesticCupsPage.tsx` | Kubok səhifəsi: kubok seçimi (menecerin kuboku birinci), qalib, indiki mərhələ, klubun vəziyyəti, hər turun matçları |
| `frontend/src/pages/EuropePage.tsx` | `TieCard`, `tiesOf` export olundu ki, kubok səhifəsi də istifadə etsin |
| `frontend/src/components/Sidebar.tsx`, `App.tsx`, `api/endpoints.ts`, `types.ts` | Menyuda "Kubok", marşrut, `domesticCupApi`, `DomesticCup` tipləri, `FirstRound` adı "Birinci tur" |

Verilənlər bazasında dəyişiklik yoxdur, migrasiya lazım olmadı.

### Testlər

`tests/TactIQ.Application.Tests/DomesticCupTests.cs`:
- `TheWeakestClubsOpenTheCupUntilTheFieldIsAPowerOfTwo` (20, 18, 16, 12 klub)
- `TheRoundsFollowFromTheField`
- `NoCupRoundFallsInAEuropeanWeek`
- `TheOpeningRoundIsPlayedByTheWeakestClubsOnly`
- `ACupWinnerTakesTheFirstEuropaLeaguePlaceUnlessTheLeagueSentHimFurther`
- `ACupRunPaysMoreEachRoundAndMostWhereTheLeagueIsSmall`
- `ANewSeasonDrawsACupForEveryLeagueAndTheWinnerGoesToEuropeNextYear` — Şotlandiyanın sonuncu klubu kuboku qazanır və növbəti mövsüm Avropa Liqasında oynayır

`EuropeServiceTests.cs` faylında yeni `DomesticCupSeasonTests`: tam mövsüm oynanır, hər kubokun
qalibi var, matç sayı klub sayından bir azdır, hamısı 3-cü gündədir, heç-heçələr penaltilərlə
həll olunur.

Dəyişən köhnə testlər: Avropa testləri "liqa olmayan yarış" əvəzinə yalnız Avropa turnirlərinə
baxır; `SeasonRolloverTests.PlayOutAsync` kubokun da qalibini təyin edir.

### Yoxlama

- 378/378 test keçir; tsc və build təmizdir.
- API ayrıca `tactiq_check` bazasında: 13 kubok yaradıldı. Hull City ilə 4-cü həftədə əvvəl FA
  Cup matçı (3-cü gün), sonra liqa matçı (6-cı gün) göründü. Liqa matçını kubokdan əvvəl
  başlatmaq rədd edildi (409). Kubok matçı canlı oynanıldı, nəticə yazıldı, birinci tur bitdi,
  1/8 finalın püşkü (8 matç, 8-ci həftə) atıldı. Heç-heçə olan matç penaltilərlə həll olundu
  (Ipswich 0–0 Leeds, 4–5). Mövsüm sonadək oynanıldı, 13 kubokun hamısının qalibi var. Baza sonra
  silindi.
- Bir dəfə canlı kubok matçı başlayandan dərhal sonra vəziyyət sorğusu 404 qaytardı. Eyni
  ardıcıllığı təkrarladım, problem çıxmadı.

---

## 8. Kompüter klublarının transferləri (2026-12-23)

Dizayn qərarı: [decisions.md, Q5](decisions.md).

### Kodda harada

| Fayl | Nə dəyişdi |
|---|---|
| `src/TactIQ.Application/Transfers/TransferMarketRunner.cs` | `DoBusinessBetweenClubsAsync`: klub başına keçidlər (yay 3 × 60%, qış 1 × 30%), pəncərədə 3 alış həddi, ehtiyac, qısa siyahıdan təsadüfi seçim, ulduz və "aşağı düşmə" qaydaları, yenidən satış qadağası, ilk yay qaydası, transferdən sonra `ElevenPicker` |
| `Transfers/AiTransferPolicy.cs` | `Need`, `NeedOf` (zəif xətt → yaşlı oyunçuya varis → ilk 11-in ən zəif yeri), `IsKeyPlayer`, `WouldJoin`, `ElevenStrength`, sabitlər `AgeingStarter`, `SuccessorAge`, `OldestSigning`, `UpgradeMargin`, `StepDown` |
| `Simulation/ElevenPicker.cs` (yeni) | Kompüter klubunun formasiyasına görə ən güclü ilk 11: oyunçu və yer cütləri dəyərinə görə sıralanır, ən yaxşıları əvvəl yerləşdirilir |
| `Seasons/SeasonService.AdvanceSeasonWeekAsync`, `Transfers/TransferService.LeagueLengthAsync` | Pəncərə ən uzun liqaya görə hesablanır |
| `frontend/src/pages/TransferOffersPage.tsx` | Transfer siyahısında axtarış (oyunçu və ya klub), ümumi say, yay transferləri üçün "Yay pəncərəsi" yazısı |

### Testlər

- `TransferMarketRunnerTests.cs`: test liqasındakı klubların indi 4-4-2 düzülüşündə əsl ilk
  11-i var; "keçmiş mövsüm" qeydi əlavə olundu. Yeni testlər:
  `AClubCoversAThinLineBeforeAnythingElse`, `WithNothingThinAClubUpgradesItsWeakestStarter`,
  `AnAgeingStarterIsSometimesGivenAYoungerSuccessor`, `AFullSquadNeedsNothing`,
  `ASigningGoodEnoughForTheSideGoesStraightIntoIt`, `ANewSavesFirstSummerLeavesTheRealSquadsAlone`,
  `NoClubSignsMoreThanThreeInAWindow`.
- Pul testi indi klubun aldığı və ödədiyi pulun cəmini yoxlayır, çünki bir klub eyni
  pəncərədə həm alıb, həm sata bilər.
- Silinən testlər:
  - "alan klub mövqedə ən yaxşısından yaxşısını alır" — qayda dəyişdi;
  - "alınan oyunçu ilk 11-ə düşmür" — xəta idi, indi əksi yoxlanılır.
- `TransferMarketRealSquadsTests.cs` (yeni): 216 real klubla yay və qış pəncərəsi. Yoxlanılır:
  - transferlərin sayı;
  - heç kim bir pəncərədə iki dəfə keçmir;
  - heç bir transfer 200 mln avrodan baha deyil;
  - heyət hədləri və xətt minimumları qorunur (başlanğıcda minimumdan az olan 12 klubun
    heyəti yalnız böyüyə bilər);
  - hər klubun ilk 11-i var və büdcəsi mənfi deyil;
  - alan klublar güclənir;
  - yay pəncərəsi 20 saniyədən tez hesablanır.

### Yoxlama

- 384/384 test keçir; tsc və build təmizdir.
- API `tactiq_check` bazasında: yeni save-in ilk yayında transfer olmadı. Qış pəncərəsi 19-cu
  həftədə açıldı, 19–20-ci həftələrdə 129 transfer oldu. Dörd böyük liqanın bütün klublarında ilk
  11 tamdır. Baza silindi.

### Qeyd: məlumat

12 klubun başlanğıc heyətində cəmi 2 hücumçu var, minimum isə 3-dür: Bologna, Bayern Munich,
Lyon, Maritimo, Vitoria de Guimaraes, Fortuna Sittard, NEC Nijmegen, PEC Zwolle, Sparta
Rotterdam, Telstar, Moreirense, Silkeborg. Bu klublar heç bir hücumçusunu sata bilmir, bazar
isə onlara hücumçu axtarır.

---

## 9. Sürət: bir həftənin simulyasiyası (2026-12-23)

Q4-də yazmışdım ki, 13 liqa, Avropa və kuboklarla bir həftə təxminən 13 saniyə çəkir.
Ölçdüm, səbəbi tapıb düzəltdim. Oyunun qaydalarında heç nə dəyişmədi.

### Necə ölçdüm

`SeasonService.SimulateAllLeaguesAsync`-in hər hissəsinə müvəqqəti taymer qoyub API-ni
`tactiq_check` bazasında işlətdim. Ölçmədən sonra taymerlər silindi.

| Hissə (bir həftədə) | Əvvəl | Sonra |
|---|---|---|
| Kuboklar, hər gün (2, 3, 4) | 1.2–4.3 s | 0–0.8 s (yalnız matç olan gün) |
| Avropa, hər gün | 0.2–1.8 s | ~0.23 s |
| Bir liqanın turu | 175–440 ms | 22–37 ms |
| `SaveChanges` | ~0.4 s | ~0.37 s |
| **Bütün həftə** | **9–16 s, getdikcə artırdı** | **1.7–2.5 s, sabit** |
| **Tam mövsüm (38 həftə)** | **490 s** | **63 s** |

### İki səbəb

1. **Kartezian partlayışı.** Matç həm iki komandanın oyunçuları, həm də hadisələri ilə tək
   sorğuda yüklənirdi. PostgreSQL bunu ~25 × 25 × hadisə sayı qədər sətirlə qaytarırdı. Mövsüm
   irəlilədikcə hadisə çoxaldığına görə həftə də yavaşlayırdı.
   **Düzəliş:** `src/TactIQ.Infrastructure/DependencyInjection.cs` — `UseNpgsql(...,
   npgsql => npgsql.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))`. Hər
   kolleksiya ayrıca sorğu ilə bir dəfə gəlir. Bu, bütün tətbiqə aiddir.
2. **Boş kubok günləri.** `DomesticCupService.PlayDayAsync` hər gün 13 kubokun hər biri üçün
   ağır sorğu, `AdvanceAsync` və iki `SaveChanges` işlədirdi, hətta o gün heç bir kubok matçı
   olmasa belə. İzlənən ~9000 obyektlə bu, kubok başına ~100 ms idi.
   **Düzəliş:** gün əvvəlcə bütün kubokların oynanmamış matçlarına bir yüngül sorğu ilə baxır
   (`CompetitionId, Round, WeekNumber, Day`). Bu gün matçı olmayan və cari turu hələ açıq olan
   kubok ötürülür. Tur başqa yerdə bitibsə (məsələn, menecer son matçı canlı oynayıb), kubok
   əvvəlki kimi növbəti tura keçirilir.

### Yoxlama

- Testlər: 384/384 (testlər InMemory bazasındadır, split query orada təsirsizdir).
- API ilə tam mövsüm: 38 həftə 62.6 saniyədə, 13 kubokun hamısının qalibi var. Mövsüm keçidi
  2.2 saniyə (Avropa bitməsəydi, keçid rədd edilərdi). Yeni mövsümün ilk 3 həftəsi 5.5 saniyə,
  13 kubok yenidən yaradılıb.
- Yoxlama bazası silindi, API dayandırıldı.

## 10. Maaşlar, müqavilələr və idarə heyəti (2026-12-23)

Qərarların özü `docs/decisions.md`-də Q6-dadır. Burada kodun harada olduğu və necə yoxlandığı yazılıb.

### Maaş və gəlir

- `src/TactIQ.Application/Finances/Wages.cs`
  - `WeeklyFor(overall, age, country)`: illik baza 4M × e^(7·(ovr−75)/100) × liqa əmsalı ÷ 52,
    €500-ə yuvarlaqlaşdırılır, ən azı €1000. 21 yaşdan kiçiklər 60% alır.
  - Liqa əmsalları: İngiltərə 1.0, İspaniya 0.75, Almaniya və İtaliya 0.7, Fransa 0.6, Türkiyə 0.5,
    Portuqaliya və Niderland 0.35, Belçika 0.3, Şotlandiya, Avstriya və İsveçrə 0.25, Danimarka 0.2.
  - `StartingIncome`: maaş fondunun 110%-i. `IncomeAfter`: mövsüm sonu gəlir gözlənilən yerlə
    bitirilən yerin fərqinə görə ən çoxu ±5% dəyişir.
  - `ExpectedFinishes`: ilk 11-in orta reytinqinə görə sıralama.
- `Finances/ClubAccounts.PayWeekAsync`: hər həftə `Budget += WeeklyIncome − maaş fondu`.
  `SeasonService.AdvanceSeasonWeekAsync` həftənin sonunda çağırır.
- `Seeding/TeamFactory.cs` hər oyunçuya maaş və müqavilə, kluba gəlir verir.
  `Careers/YouthAcademy.Promote` akademiya oyunçusuna maaş və 3 illik müqavilə verir.

### Müqavilələr

- `Finances/Contracts.cs`
  - `InitialYears`: ≤23 yaş 3–5 il, ≤29 2–4, ≤32 1–2, sonra 1 il. Oyunçunun adından sabit hash ilə
    paylanır ki, hər yeni save eyni olsun.
  - `NewYears`, `MaxYears` (34+ yaş yalnız 1 il), `Sign` (yeni klubda maaş və müddət),
    `WillTalk` (əhval ≥35), `Demand` (əhval <50 olanda +15%), `AiKeeps` (əsas oyunçu və ya ≤29 yaş).
- `Finances/ContractExpiry.Destination`: müqaviləsi bitən oyunçunun pulsuz keçdiyi klub.
  Səviyyəsi ±6 reytinq olan, menecerin klubu olmayan, heyətində yeri olan klublardan
  həmin mövqedə ən çox ehtiyacı olanı seçilir.
- `Careers/SeasonRollover.SettleContracts`: bütün müqavilələr bir il azalır. Sıfıra düşəndə:
  - kompüter klubu oyunçunu saxlamaq istəyirsə və ya xətt minimumuna görə sata bilmirsə, yeniləyir;
  - menecerin klubunda xətt minimumdan aşağı düşəcəksə, əvvəl akademiyadan əvəzçi gəlir;
  - oyunçu yeni kluba pulsuz keçir (`Transfer` məbləği 0), yer yoxdursa futboldan gedir.
- `SeasonRollover.Join` köməkçisi oyunçunu siyahıya iki dəfə əlavə etmir. Bu, akademiya
  oyunçularının siyahıda təkrarlanmasını da düzəldir.

### İdarə heyəti

- `Careers/Board.cs`
  - `GoalFor`: gözlənilən 1-ci yer → çempionluq; ≤4 → ilk dördlük; ≤ yarı → yuxarı yarı;
    qalanları → son üç yerdən yuxarı.
  - Etimad 60-dan başlayır. 8-ci həftədən etibarən hər həftə: hədəfdə və ya yuxarıda +1,
    aşağıda ən çoxu −3, büdcə mənfidirsə əlavə −2.
  - Mövsüm sonu hədəfə çatanda +15, çatmayanda −20. 0-a düşəndə və ya mövsüm sonu 20-dən
    aşağıda olanda menecer işdən çıxarılır (`Season.SackedBy`).
- `SeasonService.JudgeManagerAsync` həftəlik qərarı verir. `SetUserTeamAsync` işdən çıxarılmış
  menecerə mövsüm ortasında yeni klub seçməyə icazə verir, amma onu çıxaran klubu yox.
- Yeni enum: `Domain/Enums/BoardGoal.cs` (bazada int kimi saxlanılır, yalnız sona əlavə olunur).

### Klub səhifəsi və API

- `Careers/ClubOfficeService.cs`, `API/Controllers/ClubController.cs`:
  - `GET /api/seasons/{id}/club`: büdcə, gəlir, maaş fondu, idarə heyəti, müqavilələr.
  - `POST /api/seasons/{id}/club/contracts/{playerId}/renew {years}`: yeniləmə. Səhv müddət,
    narazı oyunçu və ya qısa müqavilə Azərbaycan dilində 409 qaytarır.
- `frontend/src/pages/ClubPage.tsx`: maliyyə, idarə heyəti (etimad xətti), müqavilələr cədvəli.
  Menyuda "Klub". Heyət səhifəsində oyunçunun maaşı və müqaviləsi, transfer bazarında
  "sizin klubda maaşı", mövsüm keçidində idarə heyətinin qərarı və gedən oyunçular.

### Yan düzəliş

- `Transfer.Year` əlavə olundu. Transfer pəncərəsinin limiti əvvəl keçmiş yayların
  transferlərini də sayırdı, ona görə 3 oyunçu almış klub sonrakı illərdə heç kimi ala bilmirdi.
  İndi yalnız cari ilin transferləri sayılır (`TransferMarketRunner`).

### Migrasiya

- `20261223012521_AddWagesContractsAndBoard`. Köhnə save-lər üçün maaşları, müqavilələri,
  gəlirləri, gözlənilən yerləri və idarə heyətinin hədəflərini SQL ilə doldurur. Bu SQL-i
  tranzaksiyada işlədib geri qaytardım: 16 728 oyunçunun maaşı C# formulası ilə eyni çıxdı.

### Yoxlama

- Testlər: 431/431 (`WagesContractsBoardTests.cs`-də yeni testlər və transfer pəncərəsi testi).
- API ilə: Spurs-da gəlir €5.16M, maaş fondu €4.69M, həftəlik +€0.47M. 10 həftədən sonra
  17-ci yerdə, etimad 51.
- Brentford ilə tam mövsüm və keçid: hədəf 17-ci yer, 16-cı bitirdi, etimad 90. Callum Wilson-un
  müqaviləsi bitdi və Real Betis-ə pulsuz keçdi. Dünyada 282 pulsuz keçid, 2-ci ilin yayında
  239 pullu transfer. Heç bir klubun büdcəsi mənfiyə düşmədi.
- Klub və Heyət səhifələrinin ekran şəkilləri headless Edge ilə çəkildi, düzgün görünür.

## 11. Xəbər lenti və yoxlamada tapılan düzəlişlər (2026-12-23)

Qərar `docs/decisions.md`-də Q7-dədir.

### Xəbər lenti

- **Verilənlər.** `Domain/Entities/NewsItem.cs` (il, həftə, növ, başlıq, mətn, klub, oxunub)
  və `Domain/Enums/NewsKind.cs` (yalnız sona əlavə olunur). Migrasiya
  `20261223014614_AddNewsFeed` yalnız yeni cədvəl yaradır.
- **`News/Newsroom.cs`** xəbərləri yazır. Sistemlər ona xəbər göndərmir: o, həftənin
  nəticəsinə özü baxır.
  - `WriteWeekAsync`: `SeasonService.AdvanceSeasonWeekAsync`-in sonunda, maaşlar, idarə
    heyəti və transfer bazarından sonra çağırılır. Bunları yazır:
    - menecerin matçlarındakı zədələr və qırmızı vərəqələr (əvvəl həftənin matçları
      tapılır, sonra onların hadisələri oxunur);
    - onun oyunçularına bu həftə gələn təkliflər;
    - onun alışları və satışları, dünyada €40M və daha baha transferlər;
    - yay pəncərəsinin bağlanması, qış pəncərəsinin açılması (müqaviləsi bitən oyunçuların
      sayı ilə birlikdə) və bağlanması;
    - idarə heyətinin etimadı 40-dan və 20-dən aşağı düşəndə, 75-ə qalxanda; işdən çıxarılma;
    - liqanın son həftəsində çempion (cədvəldən), finalı bu həftə oynanılan kubokların qalibi.
  - `WriteSummerAsync`: `CareerService.AdvanceAsync`-də mövsüm keçidindən sonra: idarə
    heyətinin qərarı və yeni hədəf, müqaviləsi bitib gedənlər, futbolu bitirənlər.
  - Bir həftənin xəbərləri 1 millisaniyə aralıqla yazılır ki, PostgreSQL-də də yazıldığı
    sırada qalsın (100 nanosaniyəlik fərq mikrosaniyə dəqiqliyində itirdi).
  - Save başına ən çoxu 300 xəbər qalır, köhnələri silinir.
- **`News/NewsService.cs`, `API/Controllers/NewsController.cs`:**
  - `GET /api/seasons/{id}/news?take=` ən yeni həftə birinci, həftənin içində isə yazıldığı
    sıra ilə qaytarır, bir də oxunmamış xəbərlərin sayını;
  - `POST /api/seasons/{id}/news/read` hamısını oxunmuş edir. Başqasının save-i 404 qaytarır.
- **Frontend:**
  - `pages/NewsPage.tsx`: həftələrə bölünmüş lent, "Hamısı / Klubum / Futbol dünyası" filtri;
  - `components/NewsRow.tsx`: hər xəbərdən uyğun səhifəyə keçid (zədə → Heyət, təklif →
    Transfer, idarə heyəti → Klub);
  - `components/dashboard/NewsCard.tsx`: idarə panelində son 5 xəbər;
  - menyuda "Xəbərlər" və oxunmamışların sayı (`Sidebar.tsx`); `lib/news.ts`.

### Yoxlamada tapılıb düzəldilənlər

1. **Kubok qazanan menecer işdən çıxarılırdı.** Spurs Avropa Liqasını qazandığı həftə idarə
   heyəti etimadı sıfıra endirdi. `Careers/Board.TrophyBonus` və `TrophiesWonAsync`: finalı bu
   həftə oynanılan kubok etimadı cədvəldən əvvəl artırır (Çempionlar Liqası +30, Avropa
   Liqası +25, Konfrans Liqası +20, ölkə kuboku +15). Klub səhifəsindəki izah yeniləndi.
2. **Yay fasiləsi yox idi.** Mövsüm keçidində kondisiya, sarı vərəqələr və zədələr yeni
   mövsümə keçirdi, komanda 40 kondisiyalı oyunçularla başlayırdı.
   `SeasonRollover.AgeEveryone` indi kondisiyanı 100 edir, sarı vərəqələri silir, zədələri
   sağaldır. Qırmızı vərəqə cəzası realdakı kimi qalır.
3. **Server tərəfində ingiliscə xəta mesajları qalmışdı.** Canlı matç, heyət, liqa, köhnə kubok,
   qeydiyyat və qonaq hesabı mesajları, `ApiExceptionHandler`-in başlıqları Azərbaycan dilinə
   çevrildi. Identity-nin özünün ingiliscə mesajları artıq istifadəçiyə çatmır.
4. **Frontend-də ingiliscə yazılar.** "League Table", "Match Hub Preview", "Club Hub",
   "Player / Ban / Inj / Condition", yeni mövsüm səhifəsinin hamısı ("Create New League",
   "God Mode", "Season Name" və s.), "All Teams", "Your team", "Starting XI", "Bench", "Pos",
   cədvəl başlıqları "P W D L GF GA GD PTS" → "O Q H M VQ BQ F X" (üstünə gələndə tam söz
   görünür). Yeni mövsüm səhifəsindəki "komanda təsadüfi veriləcək" qeydi də səhv idi:
   klubu növbəti addımda menecer özü seçir.
5. **Səhifənin dili `en` idi.** Ona görə böyük hərfə çevrilən başlıqlarda "i" → "I" olurdu
   ("ILIN YAYI", "SIZIN MATÇINIZ"). `frontend/index.html`-də `lang="az"`: indi "İLİN YAYI".

### Yoxlama

- Testlər: 447/447. Yeni testlər `NewsroomTests.cs`-dədir: xəbər növləri, köhnələrin silinməsi,
  sıra, oxunmuş etmə, başqasının lenti, kubok bonusu, yay fasiləsi.
- API ilə (`tactiq_check`): Spurs ilə tam mövsüm 68–71 saniyə (xəbərlərdən əvvəl ~63),
  60–68 xəbər. Mövsüm keçidindən sonra yay xəbərləri düzgün sırada, 470 oyunçunun hamısının
  kondisiyası 100. Oxunmuş etmədən sonra oxunmamış 0. Başqa istifadəçi 404 alır.
- Xəbərlər səhifəsinin və idarə panelinin ekran şəkilləri headless Edge ilə çəkildi.
- Yoxlama bazası silindi, API və Vite dayandırıldı.

## 12. Zədələrin növü və yorğunluqdan asılı risk (2026-12-23)

Qərar `docs/decisions.md`-də Q8-dədir (sonundakı "zədə tezliyi" əlavəsi ilə).

- **Verilənlər.** `Domain/Enums/InjuryKind.cs`: None 0, Knock 1, Muscle 2, Ligament 3,
  Fracture 4 (yalnız sona əlavə olunur). `Player.Injury` sahəsi. Migrasiya
  `20261223021357_AddInjuryKind` sütunu 0 ilə əlavə edir və artıq zədəli olan oyunçuları
  `Knock` (zərbə) sayır, çünki köhnə save-də növ yazılmayıb.
- **`Simulation/InjuryRules.cs`** bütün qaydaları bir yerdə saxlayır:
  - `ContactKind`: foldan gələn zədə — zərbə 55%, əzələ 15%, bağ 20%, sınıq 10%;
  - `StrainKind`: yorğunluqdan — əzələ 75%, bağ 15%, zərbə 10%;
  - `WeeksOut`: zərbə 1–2, əzələ 2–5, bağ 5–12, sınıq 8–16 həftə;
  - `StrainChance(stamina)`: kondisiya 70-dən aşağı düşdükcə risk artır, sıfıra yaxın
    kondisiyada 4 qatına çatır;
  - `ReturnFormCap` 6.0, `SummerWeeks` 8; `Describe` ekranda göstərilən adı verir.
- **Mühərrik.**
  - `AttackResolver`: fol zamanı zədələnən oyunçu `ContactKind` ilə növ alır.
  - `MatchEngine.Strains`: hər dəqiqə meydançadakı hər oyunçu öz kondisiyasına görə
    yoxlanılır; zədələnən oyunçu üçün `Commentary.Strain` mətni yazılır.
  - Növ `PlayerAftermath.InjuryKind` ilə matçdan çıxır.
- **`Seasons/SquadAftermath.cs`:**
  - `Apply`: həftələr növdən asılıdır. Yeni zədə köhnəsindən uzun deyilsə, köhnəni əvəz
    etmir.
  - `TickWeek`: zədə bitəndə növ silinir, form 6.0-dan yuxarı olmur.
- **Yay.** `SeasonRollover.AgeEveryone` zədədən 8 həftə çıxır: uzun zədə yeni mövsümə qalır.
- **Xəbər.** `Newsroom` zədə xəbərinə növü və həftəni yazır: "Bağ zədəsi: 5 həftə oynaya
  bilməyəcək."
- **Frontend.** `lib/injury.ts` ("Əzələ zədəsi · 3 həftə"); `ClubHub`, `SquadPage`,
  `NotificationBell`. Əvvəlki "N matç" yazısı səhv idi: zədə həftə ilə sayılır.
- **Tezlik.** `EngineConstants.InjuryChancePerFoul` 0.012, `InjuryRules.StrainChancePerMinute`
  0.00005.
- **Testlər.** `InjuryTests.cs` (risk əyrisi, hər növün həftə aralığı, paylanma, qayıdış formu,
  yay, 600 matçda dincəlmiş və yorğun komanda). Dəyişən testlər:
  - `EngineBalanceTests.InjuriesAreUncommon`: matçların 15–45%-ində zədə;
  - `InstructionTests.AHighTempoAttacksMoreButMakesWorseChances`: yüksək temp zərbəni 5% yox,
    3% artırmalıdır. Bu testdə menecer yoxdur, zədələnən oyunçu əvəz olunmur və tempin
    gətirdiyi yorğunluq zədələri komandanı bəzən 10 nəfərlə qoyur;
  - `LiveMatchSessionTests.GoalsAlwaysMatchTheRecordedGoalEvents`: öz qapısına qolu da sayır
    (əlavə təsadüfi atışlar belə bir qol yaratdı və test onu saymırdı).
- **Real bazada yoxlama** (13 liqa, 5576 oyunçu, tam mövsüm): istənilən anda 3.3–3.9% zədəli;
  bağ və əzələ zədələri çoxluqdadır; orta qalan müddət 3.7 həftə, ən uzun 15. Mövsüm 72
  saniyə. Realizm testi: matç başına 2.80 qol, 0.33 zədə.

## 13. İcarə (2026-12-23)

Qərar `docs/decisions.md`-də Q9-dadır.

- **Verilənlər.** `Player.LoanedFromTeamId` (sahibi olan klub, icarədə deyilsə null),
  `Player.SeasonAppearances` (mövsümdə oynadığı matçlar), `Team.PlayersOnLoan`, `Transfer.IsLoan`,
  `NewsKind.Loan = 13`. Migrasiya `20261223023856_AddLoans` yalnız bu dörd sütunu əlavə edir.
- **`Transfers/Loans.cs`** bütün qaydalar:
  - `WhyOwnerRefuses`: artıq icarədə, 23 yaşdan böyük, ehtiyat deyil (`AiTransferPolicy.IsReserve`)
    və ya klubun minimum hədləri;
  - `WouldStart`: reytinqi klubun həmin xəttindəki ən zəif əsas oyunçudan aşağı deyil;
  - `Host`: oyunçunun əsas heyətdə oynayacağı, sahibindən zəif olan ən güclü kompüter klubu;
  - `Lend` / `Return` oyunçunu köçürür və `PlayersOnLoan`-u sayır; `Record` tarixçə yazısı.
- **Heyət həddi.** `SquadLimits.WhyCannotBuy` indi `Players.Count + PlayersOnLoan` sayır.
- **`Transfers/LoanService.cs`, `API/Controllers/LoansController.cs`:**
  - `GET /api/seasons/{id}/loans` — verilənlər və götürülənlər, oynadıqları matçlarla;
  - `POST .../loans/borrow` — klub dərhal cavab verir (`LoanResultDto`: razılaşdı/mesaj);
  - `POST .../loans/lend` — oyun klub tapır; tapmasa, "klub tapılmadı" cavabı.
  Pəncərə bağlıdırsa və ya heyət həddi dolubsa 409.
- **Bazar.** İcarədə olan oyunçunu almaq olmur. `MarketPlayerDto.LoanBlock` "İcarəyə götür"
  düyməsinin niyə olmadığını deyir: yaş, əsas heyət (komandanın ən yaxşı və orta reytinqindən
  hesablanır), satan klubun minimum hədləri, alıcının dolu heyəti.
- **Kompüter klubları.** `TransferMarketRunner.LendYoungsters`: yay pəncərəsində hər klub 35%
  ehtimalla ən çoxu bir gənc ehtiyatını (21 yaşa qədər, 60+) verir. Yeni save-in ilk yayı
  toxunulmur. İcarədə olan oyunçular alınmır və menecerə təklif göndərilmir.
- **Mövsüm keçidi.** `SeasonRollover.ReturnLoans` müqavilələrdən və inkişafdan əvvəl hamını
  evə qaytarır, `Summary.Returned` menecerin qayıdanlarını verir. Yay istirahətində
  `SeasonAppearances` sıfırlanır.
- **İnkişaf.** `SquadAftermath.Lift` hər oynanan matçı sayır. `PlayerDevelopment.PlayingTime`:
  23 yaşa qədər 20+ matç +1 (reytinq 84-dən aşağıdırsa), 5-dən az matç −1; gəncin reytinqi azalmır.
- **Xəbər.** "X icarəyə gəldi/getdi", yayda "X icarədən qayıtdı" (oynadığı matçlarla).
  `Newsroom.WriteTransfersAsync` indi menecerin həftələr arasındakı sövdələşmələrini də götürür.
- **Frontend.** `components/transfers/LoanPanel.tsx` (`LendPlayer`, `LoansList`, `LoanOutcome`);
  bazarda "İcarəyə götür"; heyətdə "icarəyə ver", "İcarələr" paneli, "bu mövsüm N matç",
  "İcarə ilə oynayır"; tarixçədə "İcarə"; xəbərlərdə ⇆.
- **Testlər.** `LoanTests.cs` (qaydalar, həddin sayılması, oynamağın inkişafa təsiri, menecerin
  götürməsi və verməsi, bağlı pəncərə, icarədəkini almaq olmaz, yayda qayıdış, kompüter
  icarələri); `NewsroomTests` həftələr arasındakı sövdələşmələr. `PlayerDevelopmentTests` yaş
  əyrisini neytral oyun vaxtı ilə ölçür.
- **Real bazada yoxlama** (Spurs, tam mövsüm və keçid):
  - siyahının başındakı ulduzlar (Yamal, Güler) əvvəlcə "İcarəyə götür" göstərirdi və hamısı rədd
    edirdi; bazar indi əsas heyəti və satan klubun həddini əvvəlcədən yoxlayır;
  - əvvəlcə Liverpool gəncini Real Madridə verirdi; indi klub yalnız özündən zəifə verir;
  - Huijsen Real Madriddən gəldi, 30 matç oynadı; Kinský Napoliyə getdi, 26 matç oynadı və
    80-dən 82-yə qalxıb əsas qapıçı oldu; ikinci yayda kompüter klubları 53 icarə etdi.

## 14. Skautinq (2026-12-23)

Qərar `docs/decisions.md`-də Q10-dadır.

- **Verilənlər.** `Domain/Entities/ScoutReport.cs` (oyunçu, hazır olduğu il və həftə),
  `NewsKind.Scouting = 14`. Migrasiya `20261223030031_AddScoutReports` yalnız `ScoutReports` cədvəlini yaradır
  (save + oyunçu üzrə unikal).
- **`Scouting/Scouting.cs`:** təxmin. Reytinq ±4, göstəricilər ±6; xəta oyunçunun id-sindən öz
  hash-imizlə hesablanır, yəni hər ekranda və hər dəfə eynidir. Qiymət €100K, eyni anda 3 hesabat.
- **`Scouting/ScoutingLens.cs`:** menecerin gördüyü. Öz klubu, öz ölkəsinin klubları, icarəyə
  verdiyi oyunçular və hesabatı gələnlər dəqiq; qalanlar `Show` ilə təxmini (`IsEstimate`).
  Tanrı rejimində `Clear`.
- **Harada tətbiq olunur:** `SeasonService.GetTeamsAsync` (komanda siyahıları və komanda
  səhifəsi), axtarış (`PlayerHitDto`), `TransferService.SearchMarketAsync` (bazarın sırası və
  "min reytinq" filtri göstərilən reytinqlə), `GetOffersAsync`. Canlı matç, mühərrik və kompüter
  klubları dəqiq reytinqlə işləyir.
- **`Scouting/ScoutingService.cs`, `API/Controllers/ScoutingController.cs`:**
  `GET /api/seasons/{id}/scouting`, `POST /api/seasons/{id}/scouting {playerId}`. Hesabat
  növbəti həftə oynanılandan sonra hazırdır (`ReadyWeek = CurrentWeek + 1`), save boyu qalır.
- **Xəbər.** `Newsroom.WriteScoutReportsAsync`: həmin həftə hazır olan hesabatlar, dəqiq reytinq
  və bazar dəyəri ilə.
- **Frontend.** `lib/scouting.ts` ("≈78"), `components/transfers/ScoutingPanel.tsx`; bazarda
  "Skaut göndər" və "Skaut yoldadır"; `PlayerCard`, axtarış və təklif pəncərəsində "≈".
- **Testlər.** `ScoutingTests.cs`: təxminin həddi və sabitliyi, xətaların paylanması, kim tanınır,
  Tanrı rejimi, hesabatın vaxtı və qiyməti, 3 hesabat həddi, bazar, xəbər.
- **Real bazada yoxlama** (Spurs): İngiltərənin 509 oyunçusu dəqiq, İspaniyanın 497-si təxmini.
  Yamal bazarda ≈87 göründü, skaut göndərildi, birinci həftədən sonra dəqiq 88 göstərildi və
  xəbər yazıldı: "FC Barcelona, 18 yaş. Reytinqi 88, bazar dəyəri €209.4M."

## 15. Tarix və kuboklar (2026-12-23)

Qərar `docs/decisions.md`-də Q11 (1)-dədir.

- **Verilənlər.** `SeasonRecord`-a `Kind` (`CompetitionKind`, köhnə sətirlər üçün `League`),
  `TopScorerName`, `TopScorerTeamName`, `TopScorerGoals` əlavə olundu. Migrasiya
  `20261223031253_AddHistoryDetails` yalnız bu dörd sütunu əlavə edir.
- **`Careers/SeasonRollover.WriteHistoryAsync`:** hər liqanın sətrinə bombardir yazılır. Qalibi
  olan hər kubok (ölkə kuboku, Çempionlar, Avropa, Konfrans) üçün öz `Kind`-i ilə ayrıca sətir
  yazılır. Kubok sətirləri qaytarılan siyahıya düşmür, yəni idarə heyətinin hökmü
  (`JudgeSeason`) və rollover xülasəsi əvvəlki kimi yalnız liqaları görür.
- **`TopScorerAsync`:** həmin turnirin oynanılmış matçlarındakı `Goal` hadisələri (öz qapısına
  qol sayılmır). Bərabərlikdə daha çox məhsuldar ötürməsi olan, sonra ad (ordinal).
- **`Careers/CareerService`:**
  - `GetAsync`: `History` yalnız liqa illəri, `TitlesWon` liqa çempionluqları; yeni
    `Honours` menecerin klubunun qazandığı hər şey (liqa və kuboklar).
  - `GetHistoryAsync`: turnirlərə görə qruplaşdırılmış tarix; sıra liqalar, ölkə kubokları,
    Çempionlar, Avropa, Konfrans; hər turnirdə illər yenidən köhnəyə.
  - `GET /api/seasons/{id}/career/history` (`CareerController.History`).
- **Yay xəbəri.** `Newsroom.WriteSummerAsync(..., league)`: menecerin liqasının bombardiri
  (`NewsKind.Trophy`), məsələn "Premier League: mövsümün bombardiri Jean-Philippe Mateta".
- **Frontend.**
  - `pages/HistoryPage.tsx` (menyuda "Tarix"): solda turnirlər, sağda illər üzrə çempion,
    bombardir və qol. Menecerin klubunun qələbələri yaşıl rənglə vurğulanır. Səhifə menecerin
    öz liqası ilə açılır.
  - `lib/history.ts`: kubok ikonları, `scorerLine`, `shelves`.
  - `CareerPage`: "Kubok" göstəricisi, "Kubok vitrini" (hər turnir üçün bir rəf, neçə dəfə və
    hansı illər), hər ilin sətrində bombardir.
  - Əvvəldən qalan problem də düzəldi: hər ilin kartında menecerin liqası birinci gəlir və büdcə
    yalnız orada göstərilir. Əvvəllər eyni büdcə 13 liqanın hamısında təkrarlanırdı.
- **Testlər.** `HistoryTests.cs` (7 test): liqanın bombardiri; öz qapısına qolların sayılmaması
  və bərabərlikdə ötürmələr; qolsuz mövsüm; kubok qələbəsi `Honours`-da var, liqa
  tarixində və `TitlesWon`-da yoxdur; tarixin sırası; başqa menecerin tarixi bağlıdır; yay
  xəbəri.
- **Real bazada yoxlama** (Man City, tam mövsüm və keçid): tarixdə 29 turnir yarandı (13 liqa,
  13 ölkə kuboku, 3 Avropa turniri), hamısının çempionu və bombardiri var. Məsələn: Serie A
  Inter, Lautaro Martínez 25 qol; Çempionlar Liqası Arsenal, Havertz 11 qol. Tarix və karyera
  səhifələrinin ekran şəkilləri çəkildi.

## 16. Mövsüm mükafatları (2026-12-23)

Qərar `docs/decisions.md`-də Q11 (2)-dədir.

- **Verilənlər.** `SeasonRecord`-a mövsümün oyunçusu və ən yaxşı gənc üçün ad, klub və orta
  reytinq sahələri əlavə olundu (6 sütun). Migrasiya `20261223032103_AddSeasonAwards`.
- **`Careers/SeasonAwards.cs`:** `Pick(matches, clubs, rounds)` liqa matçlarının saxlanmış
  statistikasından (`MatchStatisticsStore`) hər oyunçunun orta matç reytinqini hesablayır.
  Namizəd olmaq üçün turların ən azı yarısında reytinq almaq lazımdır (`ShareOfRounds = 0.5`).
  Bərabərlikdə daha çox matç, sonra ad. Ən yaxşı gənc: mövsümün sonunda `YoungMaxAge = 21` və ya
  kiçik. Statistikası olmayan köhnə matçlar sayılmır.
- **`SeasonRollover.WriteHistoryAsync`:** hər liqanın sətrinə mükafatları yazır. Bu, oyunçular
  yaşlanmazdan əvvəl baş verir, yəni yaş mövsümün sonundakı yaşdır.
- **API.** `SeasonRecordDto` bu altı sahəni daşıyır (karyera, tarix, rollover xülasəsi).
- **Yay xəbəri.** `Newsroom.WriteSummerAsync`: menecerin liqasının mövsümün oyunçusu və ən
  yaxşı gənci (`NewsKind.Trophy`), məsələn "Juventus, orta reytinq 7.84." Qalib menecerin
  öz oyunçusudursa, "Sizin oyunçunuzdur." əlavə olunur.
- **Frontend.** "Tarix" səhifəsində liqalar üçün "Mövsümün oyunçusu" və "Ən yaxşı gənc"
  sütunları; karyera səhifəsində menecerin liqasının sətrində mövsümün oyunçusu;
  `lib/history.ts`-də `awardLine`.
- **Testlər.** `SeasonAwardsTests.cs` (5 test): ən yüksək ortalama və gənc mükafatı; turların
  yarısından az oynayan namizəd deyil; reytinqsiz çıxışlar və statistikasız matçlar sayılmır;
  reytinq yoxdursa mükafat da yoxdur; mövsüm keçidi mükafatları yazır, yay xəbəri elan edir,
  karyera göstərir.
- **Real bazada yoxlama** (tam mövsüm və keçid): 13 liqanın hamısında hər iki mükafat verildi.
  Məsələn: Serie A, Locatelli 7.84 və Yıldız 7.53; Eredivisie, Perišić 8.24; Ligue 1, Doué hər
  iki mükafatı aldı (7.86). Premier League-də mövsümün oyunçusu Leeds-in qapıçısı Trafford oldu
  (7.45): zəif klubun qapıçısı çox xilasetmə edir və yüksək reytinq toplayır. Bu, real futbolda
  da baş verən mənzərədir, ona görə toxunmadım. Yoxlamadakı menecer 33-cü həftədə işdən
  çıxarıldığından, klubu olmayan menecerə yay xəbəri yazılmadı. Bu, gözlənilən davranışdır.

## 17. İkinci liqalar, yüksəlmə və düşmə (2026-12-23)

Qərar `docs/decisions.md`-də Q11 (3)-dədir.

- **Verilənlər.** 5 ikinci liqada 102 klub əlavə olundu, oyunda indi 18 liqada 318 klub və 8060
  oyunçu var: Championship (24), 2. Bundesliga (18), Segunda Division (22), Serie B (20), Ligue 2
  (18). Heyətlər 2026/27 Wikipedia səhifələrindən, reytinqlər fut.gg-dən götürüldü (FC 27,
  yoxdursa FC 26). Hər klubun formasiyası ən güclü ilk 11-i verən sxemdir. `squads.json`-da bu
  klubların `"division": 2` sahəsi var, B komandalarında isə `"reserveTeam": true` (Celta
  Fortuna, Real Sociedad B).
  - Oynanıla bilməyən 9 klubda (Celta Fortuna, Sabadell, Eldense, Real Sociedad B, Tenerife,
    Ascoli, Benevento, Sampdoria, Südtirol) öz reytinq qaydamız 18 oyunçuya tətbiq olundu.
    Doğum tarixi olmayan 3 qapıçının tarixi Soccerway və FotMob-dan götürüldü.
  - Portsmouth-un Wikipedia səhifəsi `{{football squad player}}` şablonundan istifadə edir. Heyəti
    oxuyan alət yalnız `{{fs player}}` adını tanıyırdı, buna görə əvvəlcə boş qalmışdı.
  - Tim Oermann Leverkusen-dən çıxarıldı: o, Wolfsburg-da icarədədir.
  - Bazar dəyərlərini formula hesablayır, çünki footballtransfers.com sorğuları bloklayır.
- **Domen.** `Team.Division`, `Team.IsReserveTeam`, `Competition.Division`, `LeagueKey`
  (`Domain/Entities/Leagues.cs`: "England" və ya "England 2"). Yeni enum dəyərləri:
  `CupRound.RoundOf32 = 8`, `BoardGoal.Promotion = 5`, `NewsKind.Promotion = 15`. Migrasiya
  `AddDivisions`: köhnə save-lərdə bütün klublar və liqalar 1-ci divizion sayılır.
- **İqtisadiyyat.** `Wages.FactorFor` və `PrizeMoney.PurseFor` liqa açarı ilə işləyir. İkinci
  liqada maaş əmsalı 30%, mükafat pulu 15%-dir. Maaş, müqavilə və mükafat hesablanan bütün
  yerlər `LeagueKey`-ə keçdi.
- **Mövsüm.** `SeasonService.Leagues` 5 ikinci liqanı da yaradır (heyətlər tam olanda). Mövsüm
  ən uzun liqa qədərdir: 46 həftə. Avropa üçün sıralama yalnız 1-ci divizion klublarından
  götürülür, ölkə kuboku isə hər iki divizionu əhatə edir. Kubokda 32 və ya daha çox klub
  olanda `DomesticCupFormat` 1/16 final turunu əlavə edir (6-cı həftə).
- **Mövsüm keçidi.** `Careers/Promotion.cs`: `Pick(top, lower, mayGoUp)` birinci liqanın son 3
  klubunu və ikinci liqanın ilk 3 klubunu seçir. B komandası buraxılır və yerini növbəti klub
  tutur. `Apply` klubların liqa qeydlərini dəyişir və `Division`-u yeniləyir. Bundan sonra yeni
  təqvim qurulur. `FinishingOrder` ölkə üzrə 1-ci divizionun cədvəlini 2-cinin cədvəli ilə
  birləşdirir, gəlirlər buna görə tənzimlənir.
- **İdarə heyəti.** İkinci liqada gözlənilən yeri ilk 3 olan kluba `BoardGoal.Promotion` hədəfi
  verilir (3-cü yer və ya yuxarı).
- **Xəbərlər.** Menecerin klubu üçün "{klub} {liqa}-ə yüksəldi!" və ya "{klub} {liqa}-dən
  düşdü", hər ölkə üçün isə "{liqa}: yüksələnlər və düşənlər" xəbəri.
- **Cədvəlin zonaları.** `CompetitionSummaryDto.Zones` (`LeagueZonesDto`): Avropa yerləri
  (`EuropeanAllocation.Slots`), yüksəlmə və düşmə. Hamısını `SeasonService.ZonesFor` hesablayır,
  frontend isə `lib/leagues.ts` (`zoneFor`, `zonesShown`) vasitəsilə göstərir. Cədvəlin altındakı
  açar yalnız həmin liqada olan zonaları göstərir. Əvvəllər zonalar sabit idi (ilk 2, son 2).
  Liqalar indi ölkə və divizion sırası ilə gəlir.
- **Frontend.** `lib/leagues.ts` `isClubLeague` (ölkə və divizion). Bu funksiya statistika, cədvəl,
  idarə paneli və klub seçimi səhifələrində istifadə olunur. Klub seçimində liqa düymələri indi
  liqa adı ilə göstərilir. Kubok səhifəsində 1/16 final sütunu, idarə heyəti hədəfi
  "Yüksəlmək: ilk üçlükdə bitirmək", yeni xəbər növü ⇅.
- **Xəta düzəlişi.** "Liqa" səhifəsi klublar yüklənməmiş liqa seçirdi və siyahıdakı birinci
  liqada (Avstriya) qalırdı. İndi klublar yüklənəndən sonra menecerin liqasını seçir.
- **Testlər.** `PromotionTests.cs` (9 test): seçim, B komandası, yüksələ bilən klub azdırsa,
  mövsüm keçidi, yay xəbəri, idarə heyəti hədəfi, maaş və mükafat payı, 44 klublu kubok, cədvəl
  zonaları. Üç köhnə test ikinci liqalara uyğunlaşdırıldı: kubok indi ölkə üzrədir, FA Cup-da
  44 klub var, Avropa yerləri yalnız 1-ci divizionun cədvəlindən verilir. Cəmi 506/506.
- **Real bazada yoxlama** (West Ham ilə tam mövsüm və mövsüm keçidi):
  - 18 liqa yarandı, mövsüm 46 həftə çəkdi (105 saniyə). FA Cup və Copa del Rey-də 1/16 final var.
  - İdarə heyəti West Ham-a yüksəlmə hədəfi verdi, klub 3-cü olub yüksəldi.
  - Premier League-dən Hull, Leeds və Everton düşdü. Wolves, Southampton və West Ham yüksəldi.
  - 5 ölkənin hamısında yüksələnlər və düşənlər xəbəri yazıldı.
  - Ekran şəkillərində cədvəlin zonalarını (5/2/1 və 3) və kubokun 6 turunu yoxladım.

## 18. Liqa turlarını mövsümə yaymaq (2026-12-23)

Qərar `docs/decisions.md`-də Q12 (1)-dədir.

- **Problem.** İkinci liqalar mövsümü 46 həftəyə uzatdı, birinci liqalar isə ilk 34–38 həftədə
  bitirdi. Avropa pley-off-ları mövsümün uzunluğuna görə qurulduğu üçün liqa bitəndən sonraya
  düşürdü.
- **`Scheduling/LeagueCalendar.cs`:**
  - `WeekOf(round, rounds, seasonLength)` turları bərabər yayır: birinci tur 1-ci həftədə,
    sonuncu son həftədə, ardıcıl ən çox iki boş həftə.
  - `Spread(matches, …)` təzə qurulmuş təqvimi həftələrə köçürür.
  - `WeekOfRound(fixtureWeeks, round)` turun həftəsini liqanın öz matçlarından tapır. Ona görə
    köhnə save-də də işləyir: orada tur və həftə eynidir.
- **Mövsümün yaradılması və keçid.** `SeasonService.SpreadRounds` və `SeasonRollover`
  təqvimi qurandan sonra turları yayır.
- **Həftənin oynanması.** `PlayWeekAsync` mövsüm həftəsini alır. Liqanın həmin həftə matçı yoxdursa
  heç nə qaytarmır və liqa dincəlir. Turu (`CurrentWeek`) yalnız oynanmış tur irəlilədir. Tək
  liqanı oynadan köhnə yol turun həftəsini təqvimdən oxuyur.
- **Tura görə axtarış.** `GetFixturesAsync` liqa üçün `week` parametrini tur kimi qəbul edir və onu
  həftəyə çevirir, ona görə frontend əvvəlki kimi turla soruşur. Canlı matç bitəndə liqanın turu
  da eyni yolla tapılır (`LiveMatchService`).
- **Həftə ilə tur arasındakı bağlılıqlar.** Bu yerlər liqanın tur sayını onun son həftəsi kimi
  qəbul edirdi:
  - liqa çempionu xəbəri (`Newsroom.WriteTrophiesAsync`);
  - idarə heyətinin həftəlik qiyməti (`JudgeManagerAsync`).

  İndi hər ikisi liqanın son matçının həftəsinə baxır. Liqa matçının `WeekNumber`-i indi bütün
  yarışlarda olduğu kimi mövsüm həftəsidir. Buna görə menecerin həftəsi, canlı matçın "əvvəlcə
  erkən matç" yoxlaması və statistikanın sıralaması öz-özünə düzgün işləyir.
- **Frontend.** Liqanın sayğacı "Həftə X / 38" əvəzinə "Tur X / 38" yazılır (idarə paneli, cədvəl).
  Saxlanmış oyunlar səhifəsində təsadüfi bir liqanın turu əvəzinə "mövsümün N%-i oynanılıb"
  göstərilir.
- **Testlər.** `LeagueCalendarTests.cs` (6 test):
  - ən uzun liqa hər həftə oynayır;
  - qısa liqalar 1-ci həftədə başlayıb son həftədə bitir, ardıcıl ən çox iki boş həftə olur;
  - turun həftəsi liqanın matçlarından oxunur;
  - real heyətlərlə mövsüm: bütün liqalar 1–46-cı həftələrdədir, Premier League 4-cü həftədə
    dincəlir, Championship oynayır, 4-cü tur 5-ci həftədə tapılır.

  Xəbər lentinin bir testi liqanı əl ilə bitmiş vəziyyətə gətirir. Cəmi 512/512.
- **Real bazada yoxlama** (Man City ilə tam mövsüm):
  - Premier League 8 həftə dincəldi (4, 9, 15, 21, 26, 32, 38, 43) və 46-cı həftədə bitdi.
  - Çempionlar Liqasının 1/8 finalı 34–35-ci həftələrdə, liqa davam edərkən oynanıldı.
  - Çempion xəbəri 46-cı həftədə yazıldı.
  - Mövsüm 113 saniyə çəkdi.

## 19. Yüksəlmə pley-off-u (2026-12-23)

Qərar `docs/decisions.md`-də Q12 (2)-dədir.

- **Təqvim.** `Europe/SeasonCalendar.cs`:
  - `LeagueWeeks(leagues)` ən uzun liqanın tur sayıdır. Turlar bu həftələrə yayılır.
  - `Length(leagues)` mövsümün uzunluğudur: ikinci liqa varsa, üstünə `PlayoffWeeks` (2) gəlir.

  Avropanın, ölkə kubokunun və idarə heyətinin həftələri `Length`-ə baxır. Ona görə Avropa
  finalı 48-ci həftəyə keçir. İkinci liqası olmayan save-in uzunluğu dəyişmir.
- **`Playoffs/PromotionPlayoff.cs`** (qaydalar, verilənlər bazası yoxdur):
  - `Seeds` 3–6-cı yerləri seçir, B komandasını keçir.
  - `Create` yarımfinalları qurur: 3-cü 6-cı ilə, 4-cü 5-ci ilə, yüksək yerdəki klubun meydanında,
    47-ci həftədə. 4 klub yoxdursa, pley-off qurulmur.
  - `Final` finalı yüksək yerdəki qalibin meydanında, son həftədə qurur.
  - Hər matçın öz `TieId`-si var: tək oyunluq qarşılaşmadır. Heç-heçə olanda penaltini
    `CupRules.SettleLevelTies` vurdurur.
- **`Playoffs/PlayoffService.cs`:**
  - `DrawAsync` bitmiş ikinci liqanın cədvəlindən pley-off-u püşkə atır, hər liqa üçün bir dəfə.
  - `PlayDayAsync` günün matçlarını oynayır; menecerin matçı canlı oynanıla bilər.
  - `AdvanceAsync` yarımfinallar bitəndə finalı qurur, final bitəndə qalibi yazır.

  `SeasonService.SimulateAllLeaguesAsync` liqalardan sonra pley-off gününü oynayır və yeni
  pley-off-ları püşkə atır. Yarış növü: `CompetitionKind.PromotionPlayoff = 5`.
- **Yüksəlmə.** `Promotion.Pick(..., playoffWinner)`: ilk 2 klub və pley-off qalibi yüksəlir.
  `SeasonRollover.JudgeSeason` pley-off qalibinin `Promotion` hədəfini yerinə yetirilmiş sayır.
- **Tapılan xəta.** Mövsüm keçidində Avropa püşkü bütün liqaların bitmə sırasını alırdı, ona görə
  ikinci liqa klubları da sıraya düşə bilərdi. İndi Avropa yalnız birinci liqaların sırasını alır
  (`topFlightOrder`), ölkə kuboku isə hər iki liqanı.
- **Cədvəl və xəbər.** `ZonesFor` ikinci liqada `Promotion = 2`, `Playoff = 4` qaytarır. Qalib xəbər
  lentində `NewsKind.Promotion` kimi elan olunur.
- **Frontend.** Cədvəlin altında `components/PlayoffCard.tsx`: yarımfinallar, final, qalib. Cədvəldə
  "Pley-off" zonası, tarixdə "Pley-off" kuboku (⇅).
- **Testlər.** `PlayoffTests.cs` (4 test): seçim, yarımfinal və final qurulması, qalibin yüksəlməsi,
  püşkdən qalibə qədər tam axın. İki tam mövsüm testi əvvəlcə dayanırdı: pley-off matçlarında
  `TieId` yox idi və heç-heçə matç penaltisiz qalırdı. Düzəldildi. Cəmi 516/516.
- **Real bazada yoxlama** (Middlesbrough ilə tam mövsüm):
  - Mövsüm 48 həftə çəkdi (118 s). 46-cı həftədən sonra 5 pley-off püşkə atıldı.
  - Yarımfinallar 47-ci, finallar 48-ci həftədə, 6-cı gün oynanıldı. Heç-heçələr penaltiylə bitdi,
    biri 13–12.
  - Keçiddə 5 qalibin hamısı (Stoke City, Reims, VfL Bochum, Pisa, Burgos) birinci liqaya keçdi.
    Xəbər lentində 5 elan yazıldı.
  - Ekran şəklində cədvəldə yüksəlmə və pley-off zonaları, altında pley-off kartı göründü.

## 20. Mövsümün sürəti (2026-12-23)

Qərar `docs/decisions.md`-də Q12 (3)-dədir.

- **Ölçmə.** `SimulateAllLeaguesAsync`-in hər addımına müvəqqəti taymer qoyub real bazada tam mövsüm
  oynatdım (taymerlər sonra silindi). 115 saniyənin bölgüsü:
  - Avropa günləri 47 s. Bunun 28 s-i matçsız gecələrdəki `SaveChanges` idi: həmin gecənin bərpası
    8000 oyunçuya yazılırdı.
  - Liqa matçları 22 s, onların yazılması 22 s.
  - Həftənin sonu (maaşlar, bazar, xəbərlər) 7 s, oyunçuların yüklənməsi 6 s, kubok 6 s.
- **`SeasonService.SimulateAllLeaguesAsync`.** `MidweekTeamsAsync` həftə ortası matçı (Avropa, kubok,
  pley-off, ya da əvvəlki həftədən qalan matç) olan klubları tapır. Onların oyunçuları gündən-günə
  bərpa olunur. Qalanlar 2, 3, 4 və 6-cı günlərin bərpasını liqa günündən əvvəl bir dəfəyə alır.
  `ConditionForDays` hər gün üçün ayrıca yuvarlaqlaşdırılır, ona görə eyni çağırışlar eyni
  ardıcıllıqla edilir.
- **`EuropeService.AdvanceAsync`** indi `bool` qaytarır: yarışı irəlilədibmi. Matçsız gecədə yalnız
  irəliləmə olubsa yadda saxlanılır.
- **Test.** `EuropeServiceTests.AClubWithNoMatchInAWeekGetsEveryDaysRest`: real heyətlərlə tam
  mövsümdə, həmin həftə heç matçı olmayan klubların hər oyunçusunun kondisiyası
  `min(100, əvvəlki + həftənin bütün bərpası)` olur. Cəmi 517/517.
- **Nəticə.** Real bazada eyni mövsüm 83 saniyə çəkdi (−28%). Yaradılma (3.6 s) və keçid (3.6 s)
  dəyişmədi.

## 21. Məşq (2026-12-23)

Qərar `docs/decisions.md`-də Q13 (1)-dədir.

- **Domen.** `Team.Training` (`InstructionLevel`, standart `Normal`), `HeavyTrainingWeeks`,
  `LightTrainingWeeks`. Migrasiya `AddTraining`: EF `Training` üçün standart dəyəri 0 (Yüngül)
  yazmışdı, əl ilə 1-ə (Normal) dəyişdim ki, mövcud klublar əvvəlki kimi məşq etsin.
- **`Careers/Training.cs`:**
  - `ApplyWeek(team, squad)` kondisiyanı ±4 dəyişir və həftəni sayır.
  - `Regime(heavy, light, weeks)` ilin rejimini verir: yarıdan çox həftə.
  - `Adjust(regime, age, overall, delta)` yayın dəyişməsinə ±1 əlavə edir.
- **Həftə.** `SeasonService.SimulateAllLeaguesAsync` bərpadan sonra, liqadan əvvəl normal olmayan
  məşqi olan klublara `ApplyWeek` tətbiq edir. Bu klublar ayrıca sorğu ilə tapılır, adətən yalnız
  menecerin klubu olur.
- **Yay.** `SeasonRollover.AgeEveryone` klubun rejimini oxuyur, sayğacları sıfırlayır və onu
  `PlayerDevelopment.Advance(player, random, regime)`-ə ötürür.
- **API.** `PATCH /api/seasons/{id}/training` `{ level }` qəbul edir. Yanlış səviyyəyə
  "Məşqin səviyyəsi yanlışdır." qaytarır. `TeamDto.Training` əlavə olundu.
- **Frontend.** Heyət səhifəsində tapşırıqların altında "Məşq" bölməsi var
  (`components/TrainingPicker.tsx`): üç düymə və seçilmiş səviyyənin izahı.
- **Testlər.** `TrainingTests.cs` (5 test): həftənin təsiri və sayılması, rejim həddi, yayın
  dəyişməsi, ağır məşqdən sonra gəncin +1 alması, real heyətlərlə bir həftə (menecerin klubunda
  ən yüksək kondisiya 96, başqa klubda 100).
- **Real bazada yoxlama.** Arsenal-a ağır məşq verib 3 həftə oynatdım. Arsenal-ın ən yüksək
  kondisiyası 96, Chelsea-nınkı 100 idi. Bazada `HeavyTrainingWeeks = 3`. Yanlış səviyyə 400
  qaytardı. Ekran şəklində "Məşq" bölməsi düzgün görünür.

## 22. Menecerin reputasiyası və iş təklifləri (2026-12-23)

Qərar `docs/decisions.md`-də Q13 (2)-dədir.

- **Domen.** `Season.ManagerReputation` (int) və `Season.JobOffers` (`List<Guid>`, PostgreSQL-də
  `uuid[]`). `NewsKind.JobOffer = 16` sona əlavə olundu. Migrasiya `AddJobOffers`: EF `JobOffers`-ı
  NOT NULL, standart dəyərsiz yazmışdı, bu halda mövcud save-lərdə migrasiya xəta verərdi. Əl ilə
  `'{}'::uuid[]` standartını əlavə etdim.
- **`Careers/JobMarket.cs`:**
  - `Initial(strength)` reputasiyanın başlanğıcıdır.
  - `AfterSeason(rep, goalMet, won)`: hədəf ±2, liqa +2, hər kubok +1, 50–95 arası.
  - `Offers(rep, clubs, exclude, above)` ən çoxu 3 klub verir: gücü `rep + 1`-dən çox olmayan
    klublar, reputasiyaya ən yaxın olanlar önə keçir. `above` verilibsə, yalnız ondan güclülər.
    İşdən çıxarılan menecerin əlçatanında klub yoxdursa, ona ən yaxın 3 klub təklif verir ki,
    save dayanmasın.
  - `ClubsAsync` hər klubun gücünü bir sorğu ilə hesablayır (B komandaları istisnadır).
  - `DismissAsync` işdən çıxarır, reputasiyadan 3 xal çıxır və təklifləri verir.
- **Bağlantılar:**
  - `Board.Appoint` təklifləri silir; ilk klubda reputasiyanı klubun gücündən başladır.
  - `SeasonService.JudgeManagerAsync` (mövsüm içi işdən çıxarılma) `JobMarket.DismissAsync`-ə keçdi.
  - `SeasonRollover.JudgeSeason` reputasiyanı ilin nəticəsinə görə dəyişir.
  - `OfferJobs` yaydan sonra təklifləri verir: işdən çıxarılana əlçatan klublar, hədəfi yerinə
    yetirənə ondan güclü klublar, qalanlara heç kim.
  - `SetUserTeamAsync`: 1-ci mövsümdə ilk matçdan əvvəl seçim sərbəstdir. Sonra yalnız təklif
    olunan klub qəbul olunur, əks halda "Bu klub sizə iş təklif etməyib." qaytarılır.
- **Xəbərlər.** İşdən çıxarılanda və yayda təkliflər bir xəbər kimi yazılır ("Sizə iş təklif edən
  klublar var", "Başqa klublar sizi istəyir").
- **API və frontend.** `CareerDto.Reputation` və `JobOffers` (`JobOfferDto`). Karyera səhifəsində
  "Reputasiya" göstəricisi və `components/career/JobOffers.tsx` ("Qəbul et") var. "Komandanı seç"
  səhifəsi işdən çıxarılandan sonra və 2-ci mövsümdən etibarən yalnız təklifləri göstərir.
- **Testlər.** `JobMarketTests.cs` (5 test): əlçatan və sıralama, güclü klublar, işdən
  çıxarılanın ehtiyat təklifləri, reputasiyanın dəyişməsi, yaydan sonra təklif və qəbul. İşdən
  çıxarılma testləri təkliflərə görə yeniləndi.
- **Real bazada yoxlama:**
  - Köhnə sxemli bazaya (AddTraining-ə qədər) bir save yazdım. API migrasiyanı tətbiq etdi, save-in
    `JobOffers` dəyəri `{}` oldu.
  - Coventry ilə etimadı 1-ə endirdim. Menecer 8-ci həftədə işdən çıxarıldı, reputasiya 77-dən
    74-ə düşdü, 3 təklif gəldi: Cagliari, AZ Alkmaar, Konyaspor (hər birinin gücü 73.9).
  - Real Madrid rədd etdi. Cagliari qəbul olundu, təkliflər siyahısı boşaldı, növbəti həftə oynanıldı.
  - Xəbər lentində işdən çıxarılma və təkliflər yazıldı. Ekran şəklində "Yeni klub" səhifəsi
    düzgün görünür.

## 23. Telefonda istifadə (2026-12-23)

**Necə yoxlandı.** Edge headless pəncərəni ~500 px-dən dar açmır, ona görə səhifə 390 px enində iframe içində çəkildi (müvəqqəti `frontend/public/zz-frame.html`, sonra silindi). Yoxlama bazası `tactiq_check`, Arsenal ilə 3 həftə oynanmış mövsüm.

**Kök səbəb.** `className="grid gap-4 lg:grid-cols-2"` kimi gridlərdə dar ekranda sütun şablonu yoxdur; gizli sütun `auto` ölçülür və içindəki elementin min-content enini (cədvəlin tam eni) götürür. Cədvəlin `overflow-x-auto` qabı bunu saxlamır, çünki qab gridin birbaşa uşağı deyil.

**Dəyişikliklər (yalnız frontend):**
- 25 grid: baza sütun `grid-cols-1` (`repeat(1,minmax(0,1fr))`) — `JobOffers`, `RolloverModal`, `LeadersCard`, `PlayoffCard`, `SubstitutionModal`, `CareerPage` (2), `ClubPage`, `CupPage` (2), `DashboardPage`, `EuropePage`, `HistoryPage`, `LiveMatchPage` (2), `MatchDetailPage`, `NewLeaguePage`, `PickTeamPage`, `SquadPage`, `StatisticsPage`, `TeamDetailPage`, `TeamsPage`, `TransferMarketPage`, `TransferOffersPage`.
- `CareerPage` göstəriciləri və `StatisticsPage` xülasəsi: baza `grid-cols-2`.
- `DashboardHeader`: düymə sırası `shrink-0` əvəzinə `flex-wrap`.
- `PitchView`: soyad `text-[0.75rem] max-w-[3.75rem]`, `sm:`-dən yuxarı əvvəlki `1.2rem / 8rem`.

**Yoxlama.** Dörd səhifə yenidən çəkildi: idarə paneli, statistika, Avropa, heyət — səhifə 390 px-ə sığır, cədvəllər kartın içində sürüşür. `tsc -p tsconfig.app.json` və `npm run build` xətasız. Backend-ə toxunulmadı.

## 24. Standart vəziyyətləri vuranlar (2026-12-23)

**Domain.** `Team.CornerTakerId`, `FreeKickTakerId`, `PenaltyTakerId` (`Guid?`, xarici açar yoxdur). Migrasiya `AddSetPieceTakers`: üç boş buraxıla bilən `uuid` sütunu.

**Mühərrik** (`Simulation/AttackResolver.SetPieces.cs`). `CornerTaker`, `FreeKickTaker`, `PenaltyTaker` əvvəlcə `Named(side, id)`-ə baxır: həmin oyunçu `side.OnPitch`-dədir və qapıçı deyilsə, o vurur; yoxsa əvvəlki qayda. Həm ani, həm canlı matç bu metodlardan keçir, əvəzetmə və qırmızı vərəqə öz-özünə nəzərə alınır.

**Servis və API.** `SeasonService.SetSetPieceTakersAsync` — yalnız idarə olunan klub; oyunçu klubda olmalıdır ("Seçilən oyunçu klubunuzda deyil."), qapıçı olmaz ("Qapıçı standart vəziyyətləri vura bilməz."). Üçü birlikdə yoxlanır, biri rədd olunsa heç biri dəyişmir. `PATCH /api/seasons/{id}/set-pieces {cornerTakerId, freeKickTakerId, penaltyTakerId}`. `TeamDto` üç sahə alır; klubdan gedən oyunçu `null` kimi göstərilir (`DtoMappings.InSquad`).

**Frontend.** `components/SetPiecePicker.tsx`: üç seçim, "Avtomatik (ad)" mühərrikin indiki ilk 11-dən seçəcəyi oyunçunu göstərir (qayda backend ilə eyni). `SquadPage` → "Standart vəziyyətlər" bölməsi, Məşqin altında.

**Testlər.** `SetPieceTakerTests` (3): seçilən oyunçu ən yaxşını qabaqlayır; ehtiyatdakı və ya qapıçı seçimi ən yaxşıya qayıdır; servis seçimi saxlayır, başqa klubun oyunçusunu və qapıçını rədd edir, rədd olunan sorğu heç nəyi dəyişmir.

**Real bazada.** Migrasiya tətbiq olundu; Arsenal üçün Saliba seçildi, cavab üç sahəni düz qaytardı; qapıçı 400 və Azərbaycan dilində mesaj aldı; 8 həftə xətasız oynandı.

## 25. Rəqib haqqında hesabat (2026-12-23)

**Mühərrik.** `MatchEngine.PreviewSide(team, isHome)`: matç günü formu olmadan, zədəli və cəzalılar kick-off-dakı kimi əvəz olunmuş tərəf.

**`Opponents/OpponentReport.cs`** (saf məntiq):
- `Plan(opponent, opponentIsHome, own)`: iki `PreviewSide`, sonra `new AiManager(...).PrepareMatch(theirs, ours)` — kompüterin real kick-off planı (rotasiya, `StyleFor`, `InstructionsFor`). Matç günü formu `MatchPlayer.Overall`-a təsir etmir, ona görə plan matçdakı ilə eynidir (test bunu sübut edir).
- `RestDays(currentWeek, week, day)`: oyun slotlarının (2, 3, 4, 6) `RestDaysBefore` cəmi + aradakı hər tam həftə üçün 7; oynanmış həftədən qalan matç üçün 0.
- `Notes(plan, theirEleven, ourEleven)`: tərz; presinq (`PressingStamina`, `PressingFouls`); dərin xətt (`LineCompactness`); en (`Width`); sürət (`PaceWarning = AiManager.PaceThreatGap`); hava (`Lanes.AerialScore` çəkiləri, dörd ən yaxşı, fərq ≥ 4); yorğunluq (ilk 11-in orta kondisiyası < 85).

**`Opponents/OpponentReportService.cs`** (`IOpponentReportService`, DI-da qeydiyyatlı): növbəti oynanmamış matç (həftə, gün sırası); iki klub `AsNoTracking` yüklənir, kondisiyaya `SquadAftermath.RecoverDays(..., RestDays)` tətbiq olunur (yazılmır); rəqibin bizdən əvvəlki oynanmamış matçı varsa əlavə qeyd; ilk 11 `ScoutingLens.Show` ilə; oynamayanlar (`!IsAvailable`); son 5 nəticə; mövsümün 3 bombardiri (`MatchEventType.Goal`); bu mövsüm qarşılıqlı nəticələr (menecerin tərəfindən). `GET /api/seasons/{id}/opponent` (`OpponentController`), matç yoxdursa 204.

**Frontend.** `types.ts`: `OpponentReport`, `OpponentPlayer`, `RecentResult`. `endpoints.ts`: `opponentApi.next`. Yeni `pages/OpponentPage.tsx` (plan çipləri, qeydlər, ilk 11 cədvəli ≈ təxmini reytinqlə, oynamayanlar, son nəticələr, bombardirlər, qarşılıqlı nəticələr; `refetchOnMount: 'always'`). `App.tsx` route, `MatchHubPreview`-də "Rəqib haqqında hesabat" düyməsi.

**Testlər.** `OpponentReportTests` (10): plan üç güc nisbətində (güclü, zəif, bərabər; bir yorğun oyunçu ilə) mühərrikin kick-off planı ilə eynidir; istirahət günləri (4 hal); güclü rəqib üçün hücum və presinq qeydləri faizlərlə; sürətli hücumçu qeydi; servis növbəti matçı tapır, zədəlini "oynamayanlar"a qoyur və ilk 11-ə salmır, idarə olunan klub yoxdursa boş qaytarır.

**Real bazada.** Arsenal, 3 həftə. Növbəti matç: Fenerbahce, Çempionlar Liqası, 5-ci həftə 2-ci gün. Plan: 4-2-3-1, Müdafiə, dərin xətt, geniş; iki zədəli; son nəticələr və bombardirlər düz. İlk versiyada kondisiya bu günkü idi ("yorğundur, 68" və iki oyunçu rotasiya ilə kənarda) — matç gününə proyeksiya əlavə olundu, sonra rəqibin arada Super Lig matçı olduğu qeyd edildi. Masaüstü və 390 px ekran şəkilləri yoxlandı.

## 26. Stadion gəliri və təqvimdə ev/səfər (2026-12-23)

**`Finances/Gate.cs`.** `Share 0.25`, `ExpectedFill 0.85`, `LowestFill 0.55`, `FillPerPoint 0.10`, `AveragePointsPerGame 1.35`, `BigVisitorGap 3`, `BigVisitorFill 0.08`. `Weekly(income)` = 75%. `FullHouse(income, leagueTeams, seasonWeeks)` = income × 0.25 × seasonWeeks / (leagueTeams − 1) / 0.85. `Fill(ppg, home, away)`. `Pricing(kind)`: ÇL 1.25, AL 1.1, pley-off 1.1, qalanı 1.0. `Receipts` minliyə yuvarlaqlaşdırılır.

**`Finances/ClubAccounts.cs`.** `PayWeekAsync`: hər klub `Gate.Weekly(WeeklyIncome) − maaşlar`; sonra `TakeGatesAsync`: mövsümdə oynanmış və `GateReceipts == null` olan hər matç üçün ev klubunun liqa ölçüsü (`Competition.Country/Division/TeamCount`), mövsümün uzunluğu (`SeasonCalendar.Length`), ev klubunun liqa xalı/oyun və iki ilk 11-in orta reytinqi ilə bilet gəliri; matçda saxlanır və ev klubunun büdcəsinə əlavə olunur. Menecerin həftə hesablandıqdan sonra canlı oynanan matçı növbəti həftə ödənir; ictimai `TakeGatesAsync(seasonId)` mövsüm keçidinin əvvəlində çağırılır (`SeasonRollover.AdvanceAsync`), ki, son həftənin canlı matçı itməsin.

**Domain/DB.** `Match.GateReceipts` (`decimal?`, 18,2). Migrasiya `AddGateReceipts`: sütun + `UPDATE "Matches" SET "GateReceipts" = 0 WHERE "IsPlayed"`.

**Klub səhifəsi.** `ClubFinancesDto`: `WeeklyIncome` indi həftəlik hissədir (75%), `WeeklyNet` ondan; yeni `GateThisSeason`, `HomeMatchesPaid`, `LastGate`, `LastGateOpponent`. `ClubPage` "Bilet gəliri (N ev oyunu)" və "Son ev oyunu: X" sətirləri, izah mətni yeniləndi.

**Təqvim.** `RoundRobinScheduleGenerator`: `aAtHome = i == 0 ? round % 2 == 0 : i % 2 == 1`. Test `NoClubPlaysMoreThanThreeInARowAtHomeOrAway` (12, 18, 20, 24 klub).

**Testlər.** `GateTests` (6): mövsüm bərabərliyi (20/46, 18/48, 24/48), stadionun dolması, Avropa qiyməti, ev klubu bir dəfə ödənir, sonradan oynanan matç da ödənir. Köhnə iki test yeni həftəlik paya uyğunlaşdırıldı (`ClubMoneyTests`, `TheOfficeShowsTheBooks...`).

**Real bazada.** Arsenal ilə tam mövsüm (48 həftə, 107 s): 28 ev oyunu ödəndi, €157M (×1.5 Avropa qiyməti ilə). Bütün klublar: liqa €3,226M (köhnə pay €3,099M), Avropa €903M, kubok €201M, pley-off €3M; ödənməmiş oynanmış matç 0. Bu yoxlamada təqvim xətası tapıldı (yuxarıda). Klub səhifəsinin ekran şəkli yoxlandı.

## 27. Transfer istəyi (2026-12-23)

**`Transfers/TransferRequests.cs`** (yeni). `UnhappyMorale = Contracts.RefusesBelowMorale` (35), `WeeksBeforeRequest = 4`, `ContentMorale = 55`, `PriceCut = 0.85`, `SuitorReach = 3`. `Week(player, expectsToPlay)` `Change.None/Requested/Withdrawn` qaytarır: istəyi varsa və əhval ≥ 55, geri götürür; yoxdursa köhnə klubdakı istəyi silir, əhval ≥ 35 sayğacı sıfırlayır, aşağıdırsa `WeeksUnhappy++` və 4-cü həftədə (oynamağı gözləyirsə, icarədə deyilsə) `TransferRequestClubId = TeamId`. `Week(Team)` `SquadAftermath.PeckingOrder` ilə (indi public) `rank < PlayerSpirit.RotationPlayers` (18) olanları "oynamağı gözləyən" sayır. `Tempts(player, buyer)`: alıcının həmin mövqedəki ən yaxşısından ən çoxu 3 xal zəif.

**Domain/DB.** `Player.WeeksUnhappy` (int), `Player.TransferRequestClubId` (Guid?), `HasRequestedTransfer => TransferRequestClubId == TeamId` (saxlanmır). Migrasiya `AddTransferRequests`: iki sütun, defolt 0/null. `NewsKind.TransferRequest = 17` sonda.

**Həftə.** `SeasonService.AdvanceSeasonWeekAsync`: `Newsroom.Take(season, RequestsAtAsync(...))` istəkləri əvvəlcədən götürür, sonra idarə heyətindən sonra və bazardan əvvəl `WeighTransferRequestsAsync` menecerin klubunu yoxlayır, ki, bu həftə yaranan istək bu həftə təklif alsın.

**Bazar.** `AiTransferPolicy.AskingPrice`: istək varsa premium × 0.85. `TransferMarketRunner.ApproachTheManagerAsync`: adi iki təklifdən əvvəl hər getmək istəyən oyunçu üçün (açıq təklifi yoxdursa, satıla bilirsə) `Tempts` və büdcəsi çatan ilk təsadüfi klubdan təklif; təklif yaratmaq `Offer(...)` köməkçisinə çıxarıldı.

**Müqavilə.** `Contracts.WillTalk`: əhval ≥ 35 **və** istək yoxdur. `ClubOfficeService.RenewAsync` istək halında öz mesajı: "X klubdan getmək istəyir və yeni müqavilə imzalamır." `ContractDto.TransferRequested`.

**Xəbər.** `Newsroom.Before` istəklərin siyahısını daşıyır (`Take(season, requests = null)`, köhnə çağırışlar dəyişmir). `WriteTransferRequestsAsync`: yeni istək — "X klubdan getmək istəyir" (neçə həftə, əhval, nəticələr); geri götürmə — "X getmək istəyini geri götürdü". Satılan oyunçu üçün geri götürmə yazılmır.

**Frontend.** `PlayerDto.TransferRequested` → `Player.transferRequested`; heyət səhifəsində oyunçu kartında qırmızı sətir və ehtiyat siyahısında adın yanında ↗. Klub səhifəsinin müqavilə cədvəlində "Getmək istəyir". `NewsKind`-ə `JobOffer: 16` (əvvəldən əskik idi, iş təklifi xəbərinin ikonu yox idi) və `TransferRequest: 17`, ikonları və keçidləri (`news.ts`).

**Testlər.** `TransferRequestTests` (12): 4-cü həftədə istək, yaxşı həftə sayğacı sıfırlayır, gənc və icarədəki istəmir, 55-də geri götürür (54-də yox), başqa kluba gedəndə istək düşür, `Week(Team)` yalnız ilk 18-i, qiymət 15% aşağı və müqavilə rədd, `Tempts` vs `Wants`, bazarda adi təkliflərin keçdiyi yeddinci müdafiəçiyə təklif gəlir (istək olmadan gəlmir), xəbər lentində istək və geri götürmə.

**Real bazada.** Arsenal, Ødegaard-ın əhvalı 20, sayğac 3: bir həftə sonra "Martin Ødegaard klubdan getmək istəyir" (əhval 28, 4 həftə), həmin həftə AS Roma-dan €116.8M təklif; heyət və müqavilə cavablarında bayraq, yeniləmə 409 ilə Azərbaycan dilində rədd. Əhvalı 70 edib bir həftə oynatdım: "geri götürdü" xəbəri (68), bayraq düşdü.

## 28. Stadionun genişləndirilməsi (2026-12-23)

**`Finances/Stadium.cs`** (yeni). `StandSize 0.10`, `MaxStands 3`, `WorksWeeks 12`, `PaybackSeasons 5`, `DearerPerStand 0.5`. `Capacity(stands)` = 1 + 0.10·stands. `SeasonGain(income, seasonWeeks)` = 0.10 × `Gate.Share` × income × həftələr (adi tamaşaçı ilə bir mövsümün ev liqa oyunlarına tribunanın əlavəsi, minliyə yuvarlaq). `Cost(income, weeks, stands)` = gain × 5 × (1 + 0.5·stands), 100 minə yuvarlaq. `WhyNot(stands, weeksLeft, budget, cost)` Azərbaycan dilində səbəb və ya null.

**Domain/DB.** `Team.Stands`, `Team.StandWeeksLeft` (int). Migrasiya `AddStadiumStands`: iki sütun, defolt 0. `NewsKind.Stadium = 18`.

**Gəlir.** `ClubAccounts.TakeGatesAsync`: dolu stadion × `Stadium.Capacity(home.Stands)`. Yeni `BuildWeekAsync(seasonId)`: `StandWeeksLeft > 0` olan hər klubda bir azaldır, 0 olanda `Stands++`. `SeasonService.AdvanceSeasonWeekAsync` onu həftənin biletləri ödənəndən və `Newsroom.Take` götürüləndən sonra çağırır, ki, tribuna növbəti ev oyunu üçün açılsın.

**Xəbər.** `Newsroom.Before.StandWeeksLeft` (`Take(..., standWeeksLeft)`, `StandWeeksLeftAsync`). `WriteStadiumAsync`: əvvəl > 0, indi 0 — "{Klub}: yeni tribuna açıldı".

**Ofis və API.** `ClubFinancesDto.Stadium` → `StadiumDto(Stands, MaxStands, ExtraCapacityPercent, WeeksLeft, NextCost, SeasonGain, Blocked)`. `IClubOfficeService.BuildStandAsync`: `WhyNot` varsa `InvalidOperationException` (409), yoxdursa pulu çıxır, `StandWeeksLeft = 12`, ofisin yeni halını qaytarır. `POST /api/seasons/{id}/club/stadium`.

**Frontend.** `types.ts` `Stadium`, `ClubFinances.stadium`, `NewsKind.Stadium`; `clubApi.buildStand`; klub səhifəsində "Stadion" kartı (tribunalar, tutum, tikinti həftələri, növbəti qiymət, mövsümə əlavə, özünü ödəmə müddəti, "Tribuna tik" düyməsi və səbəb); `news.ts` ikon və keçid (klub səhifəsi).

**Testlər.** `StadiumTests` (6): qiymət və tutum düsturları, `WhyNot`-un üç səbəbi, tribuna vaxtında açılır və növbəti bilet gəliri ~10% böyükdür, menecer pulu ödəyir və ikincisini başlada bilmir, pulu çatmayan klub rədd olunur (büdcə dəyişmir), açılış xəbəri.

**Real bazada.** Arsenal: tribuna €42.1M (mövsümə +€8.4M), büdcə €354M → €311.9M; ikinci cəhd 409 "Tribuna hələ tikilir: 12 həftə qalıb."; 12-ci həftədə açıldı, xəbər yazıldı; növbəti tribuna €63.2M. Klub səhifəsinin ekran şəkli yoxlandı.

## 29. İdarə heyətindən transfer büdcəsi (2026-12-23)

**`Careers/BoardBudget.cs`** (yeni). `MinConfidence 60`, `GenerousFrom 80`, `GenerousWeeks 10`, `ModestWeeks 5`, `GrantedCost 2`, `RefusedCost 5`. `HalfOf(year, week, totalWeeks)` = year·2 + (qış pəncərəsindən əvvəl 0, sonra 1). `WhyNot(season, totalWeeks)`: klub yoxdur, və ya bu yarıda artıq istənib. `Decide(confidence, budget, income)` → `Answer(Granted, Amount, ConfidenceChange, Message)`: mənfi büdcə — 0 dəyişiklik; etimad < 60 — −5; əks halda gəlir × 5 və ya × 10 (100 minə yuvarlaq), −2.

**Domain/DB.** `Season.BudgetAskedHalf` (int, 0 = heç vaxt). Migrasiya `AddBudgetRequests`.

**Ofis və API.** `BoardDto.BudgetAskBlocked` (menecer rejimi deyilsə öz mesajı). `IClubOfficeService.AskForBudgetAsync`: səbəb varsa 409; yoxdursa büdcəyə məbləğ, etimad dəyişir, `BudgetAskedHalf` yazılır; `BudgetAnswerDto(Granted, Amount, ConfidenceChange, Message, Office)`. `POST /api/seasons/{id}/club/budget-request`.

**Frontend.** `BoardState.budgetAskBlocked`, `BudgetAnswer`, `clubApi.askForBudget`; idarə heyəti kartında "Transfer büdcəsi istə" düyməsi, cavab (məbləğ, etimad dəyişikliyi) və qaydanın izahı.

**Testlər.** `BoardBudgetTests` (6): səxavətli və təvazökar məbləğ, etimad azdırsa rədd və −5, borclu klub heç nə almır, yarılar, pul bir dəfə gəlir və ikinci istək növbəti yarıya qədər bağlıdır (qışda yenidən açılır), rədd edilən istək də haqqı aparır.

**Real bazada.** Brighton, etimad 60, büdcə €187M: €14.7M (5 həftəlik gəlir) verildi, etimad 58; ikinci istək 409 "Mövsümün bu yarısında artıq büdcə istəmisiniz." Liverpool ilə klub səhifəsinin ekran şəkli yoxlandı.

## 30. Oyunçu ilə söhbət (2026-12-23)

**`Simulation/Promises.cs`** (yeni). `Lift 8`, `Kept 4`, `Broken −12`. `WhyNot(player)`: sözü pozulub, artıq söz alıb, oynaya bilməz, razıdır (`Morale >= PlayerSpirit.NeutralMorale`). `Make(player)`. `Settle(player, played, week)`: oynayıbsa +4 və bayraq düşür; oynamayıb amma hazırdırsa −12, `PromiseBrokenWeek = week`; hazır deyilsə 0 və söz gözləyir. `NewSeason(player)`.

**Matçdan sonra.** `SquadAftermath.Lift` indi matçın həftəsini alır və hər iki qolda (oynadı / hazır idi, oynamadı) dəyişikliyə `Promises.Settle`-i əlavə edir. Canlı matç da eyni yoldan keçir (`LiveMatchService` → `SquadAftermath.Apply(match, ...)`). Mövsüm keçidində `SeasonRollover` `Promises.NewSeason` çağırır.

**Domain/DB.** `Player.PlayingTimePromised` (bool), `Player.PromiseBrokenWeek` (int). Migrasiya `AddPlayingTimePromises`. `NewsKind.Promise = 19`.

**Ofis və API.** `IClubOfficeService.PromiseAsync` (`WhyNot` varsa 409), `PlayerDto` qaytarır; `POST /api/seasons/{id}/club/players/{playerId}/promise`. `PlayerDto.PlayingTimePromised`, `PromiseBroken`.

**Xəbər.** `Newsroom.WriteBrokenPromisesAsync`: menecerin klubunda `PromiseBrokenWeek == week` olanlar — "X sözünüzü tutmadığınız üçün narazıdır".

**Frontend.** Yeni `components/PromisePanel.tsx` (heyət səhifəsində seçilmiş oyunçunun altında; vəziyyət və ya "Oynayacağına söz ver" düyməsi, rəqəmlər `Promises.cs`-in güzgüsü). Oyunçu kartında "Növbəti matçda oynayacağına söz verilib". `clubApi.promise`, `NewsKind.Promise`, `news.ts`.

**Testlər.** `PromiseTests` (6): söz dərhal qaldırır, rədd səbəbləri, tutulan/pozulan/gözləyən söz, matçın özü hər iki növü həll edir (`SquadAftermath.Apply`), yeni mövsüm, ofisdən söz və pozulan sözün xəbəri.

**Real bazada.** Chelsea, ehtiyatdakı Malo Gusto, əhval 40: söz — 48 və bayraq; ikinci söz 409 "artıq söz alıb"; həftə oynandı, Gusto ehtiyatdan çıxdı — söz tutuldu, əhval 57, bayraq düşdü. Pozulan söz yolu testlərlə yoxlanıb (kompüter əvəzetməni idarə edir, real bazada onu zorla oturtmaq olmadı). Panel ekranda görülməyib: oyunçunu seçmək üçün klik lazımdır.

## 31. Kompüter klublarının tribunası (2026-12-23)

**`Finances/Stadium.cs`.** `AiSpareMoney = 3`. `AiBuilds(club, finish, tableSize, seasonWeeks)`: tikilmir, < 3 tribuna, `finish <= max(1, tableSize / 3)`, büdcə ≥ 3 × qiymət. `Start(club, seasonWeeks)`: pulu çıxır, `StandWeeksLeft = 12`.

**`Careers/SeasonRollover.cs`.** `AdjustIncomes`-dən sonra `BuildStands(season, clubs, tables, SeasonCalendar.Length(competitions))`: hər liqa cədvəlində menecerin klubundan başqa hər klub üçün `AiBuilds` → `Start`. Yalnız liqa cədvəlləri sayılır (`WriteHistoryAsync` yalnız `CompetitionKind.League`-ə cədvəl yazır).

**Testlər.** `StadiumTests.AComputerClubBuildsWhenItFinishedHighAndHasMoneyToSpare`: 20 klubda 6-cı yer bəli, 7-ci yox; qiymətin 3 qatından 1 avro az — yox; tikinti gedərkən və 3 tribunada — yox; `Start` pulu çıxır.

**Real bazada.** Brentford ilə tam mövsüm (48 həftə, 105 s) və keçid: 107 klub tikməyə başladı. İngiltərənin yuxarı liqasında 9 (ilk 6 + Championship-in ilk üçdə birindən yüksələn 3), Championship-də 5 (ilk 8-dən yüksələn 3 çıxdıqdan sonra) — qayda ilə tam uyğun.

## 32. Mövsümün maliyyə hesabatı (2026-12-23)

**`Domain/Entities/ClubLedger.cs`.** `Income`, `Gate`, `Prizes`, `Sales`, `BoardGrants`, `Wages`, `Purchases`, `Building`, `Scouting`; hesablanan `TotalIn`, `TotalOut`, `Balance`. `Team.Ledger` (bu mövsüm) və `Team.LastLedger` (keçən mövsüm).

**`AppDbContext`.** Hər ikisi `OwnsOne` ilə klubun sətrində sütunlardır (`Ledger*`, `LastLedger*`, `decimal(18,2)`), hesablananlar `Ignore`. Migrasiya `AddClubLedgers`: 18 sütun, default 0. `TestDbContext` da eyni sahibliyi qurur.

**Yazan yerlər.** `ClubAccounts.PayWeekAsync` (gəlir, maaş), `TakeGatesAsync` (bilet), `SeasonPayout` və `SeasonService.PayResult` (mükafat), `TransferMarketRunner.Move` və `TransferService.CompleteAsync` (satış, alış), `ScoutingService` (skaut), `Stadium.Start` (tikinti), `ClubOfficeService.AskForBudgetAsync` (idarə heyəti).

**`Finances/ClubBooks.Close(club)`.** `Ledger`-i `LastLedger`-ə köçürür və yenisini açır. `SeasonRollover.AdvanceAsync` klublar yüklənəndən və son matçların bileti alınandan dərhal sonra çağırır; keçidin özündə yazılan (kompüter klublarının tribunası, yay transferləri) yeni hesaba düşür.

**API.** `LedgerDto` və `ClubFinancesDto.ThisSeason` / `LastSeason` (`LastSeason` hesab boşdursa null). `GET /api/seasons/{id}/club`.

**Frontend.** `types.ts`: `Ledger`. `ClubPage.tsx`: `LedgerCard` "Mövsümün hesabı": gələn və gedən sətirlər, cəmlər, balans; iki sütun (bu mövsüm, keçən mövsüm), keçən mövsüm yoxdursa "—".

**Testlər.** `ClubLedgerTests` (3): bir həftənin gəliri, maaşı və bileti yazılır və balans büdcənin dəyişməsinə bərabərdir; tribuna və idarə heyətinin pulu ofisdə görünür; `Close` köçürür və sıfırlayır.

**Real bazada.** Arsenal ilə tam mövsüm (48 həftə, 116 s) və bir tribuna: gələn €491.3M (gəlir 252.7, bilet 137.5, mükafat 101.1), gedən €348.4M (maaş 306.3, tikinti 42.1), balans +€142.9M, büdcənin dəyişməsi ilə fərq 0. Keçiddən sonra bu mövsüm sıfır, keçən mövsüm həmin rəqəmlər. Klub səhifəsinin ekran şəkli çəkildi: kart Stadion kartının yanında.

## 33. Gənclərin inkişafı görünür (2026-12-23)

**`Player.LastSeasonOverall`** (0 = hələ yay olmayıb). `SeasonRollover.AgeEveryone` `PlayerDevelopment.Advance`-dan sonra `change.Before`-u yazır. Migrasiya `AddLastSeasonOverall`.

**`PlayerDto.RatingChange`** (`int?`): `LastSeasonOverall > 0` olanda `Overall − LastSeasonOverall`, yoxsa null (`DtoMappings`).

**Xəbər.** `NewsKind.Development = 20`. `Newsroom.Risers(improved, clubName)`: klubun, `Age <= 23` (`YoungRiserAge`), `After − Before >= 2` (`RiserPoints`), irəliləyişə görə sıralanmış ən çoxu 4 oyunçusu. `WriteSummerAsync` yeni `improved` parametri ilə bir xəbər yazır; `CareerService.AdvanceAsync` `summary.Improved`-u ötürür.

**Frontend.** `types.ts`: `Player.ratingChange`, `NewsKind.Development`. `lib/news.ts`: ▲ ikon, "İnkişaf", heyət səhifəsinə keçid. `SquadPage.tsx`: kartda OVR-un altında dəyişiklik.

**Testlər.** `SummerProgressTests` (3): keçid hər oyunçunun əvvəlki reytinqini saxlayır və DTO dəyişikliyi düzgündür; `Risers` yaş, xal, klub və 4 həddini tətbiq edir; xəbərin başlığı və mətni.

**Real bazada.** Chelsea (GodMode) tam mövsüm və keçid: 22 oyunçunun hamısında dəyişiklik (Hato +5, Palestra +4). Bayern (menecer rejimi): "Gənclər yay ərzində irəlilədi — Tom Bischof (22): 79 → 83, Lennart Karl (19): 77 → 81, David Santos Daiber (20): 59 → 62."

## 34. İdarə heyəti: hədəfdən bir yer aşağı (2026-12-23)

**`Careers/Board.cs`.** `Tolerance = 1`. `WeeklyChange`: `rank <= target` → +1; `rank <= target + 1` → 0; yoxsa `−min(3, rank − target − 1)`; borcda əlavə −2. `SeasonEndChange` dəyişmədi.

**Testlər.** `WagesContractsBoardTests.FallingShortCostsMoreTheFurtherBelow` yeni rəqəmlərlə; yeni `SecondInATitleRaceCostsNothingWeekByWeek`.

**Frontend.** `ClubPage.tsx` idarə heyəti kartının izahı.

**Real bazada.** Düzəlişdən əvvəl: Bayern 2–3-cü yerdə, 38-ci həftədə etimad 1 → işdən çıxarıldı.

## 35. Klub rekordları (2026-12-23)

**`Domain/Entities/ClubRecords.cs`.** Klubun sətrində (`Team.Records`, `OwnsOne`, sütunlar `Record*`): ən böyük qələbə (qol, qol, rəqib, il), ən ağır məğlubiyyət, mövsümün bombardiri (ad, qol, il). İl 0 = rekord yoxdur. Migrasiya `AddClubRecords` (11 sütun).

**`Careers/ClubRecordBook.cs`.** `IsWider`/`IsHeavier` (fərq, sonra qol), `Extremes(clubId, matches, year)`, `BetterWin`/`WorseDefeat`/`BetterScorer`, `Note(records, win, defeat, scorer)`, `PlayedAsync`, `TopScorersAsync` (`MatchEventType.Goal`, klubun `TeamId`-si ilə), `CloseSeasonAsync`.

**`SeasonRollover.AdvanceAsync`.** `ClubBooks.Close`-dan sonra, matçlar silinməzdən əvvəl `ClubRecordBook.CloseSeasonAsync`.

**API.** `ClubOfficeService.RecordsAsync`: saxlanılan rekordlar + cari mövsümün matçları və qolları; rekord alış və satış `db.Transfers`-dən (`!IsLoan`, `Amount > 0`). `GET /api/seasons/{id}/club/records` → `ClubRecordsDto(BiggestWin, HeaviestDefeat, TopScorer, RecordSigning, RecordSale)`.

**Frontend.** `types.ts`: `ClubRecords`, `MatchRecord`, `ScorerRecord`, `TransferRecord`; `clubApi.records`; `ClubPage.tsx`: `RecordsCard`.

**Testlər.** `ClubRecordTests` (4): qələbə və məğlubiyyətin seçilməsi (heç-heçə sayılmır); rekord yalnız onu qıran nəticə ilə dəyişir; keçid bağlanan mövsümün rekordlarını yazır; ofis cari mövsümü rekordla müqayisə edir və haqları oxuyur (icarə sayılmır).

**Real bazada (bölmə 34–35).** Düzəlişdən sonra iki Bayern mövsümü: hər ikisi 2-ci yerdə bitdi, heç biri mövsüm ərzində işdən çıxarılmadı (etimad 84 və 21). Arsenal tam mövsüm: ən böyük qələbə 8–1 Leeds, ən ağır məğlubiyyət 1–5 Real Madrid, bombardir Gyökeres 19 qol; keçiddən sonra eyni rekordlar saxlanılan sütunlardan gəlir. Klub səhifəsinin ekran şəkli çəkildi.

## 36. Oyunçu müqayisəsi (2026-12-23)

**`frontend/src/components/transfers/CompareModal.tsx`.** `CompareModal({ seasonId, target, onClose })`: heyəti `seasonApi.teams` + `season.userTeamId`-dən oxuyur (heyət səhifəsi ilə eyni sorğu açarları, keşdən gəlir). Eyni `position`, əvvəl eyni `role`, sonra `overall`-a görə sıralanır; `select` ilə dəyişmək olur. Sətirlər: reytinq (`shownRating`), yaş, qapıçı deyilsə altı göstərici, maaş (`wageAtYourClub` / `wage`); `lowerIsBetter` yaş və maaş üçün.

**`TransferMarketPage.tsx`.** `MarketCard`-a `onCompare`; kartda "Heyətimlə müqayisə et" linki; `comparing` vəziyyəti.

**Yoxlama.** `tsc -p tsconfig.app.json`, `npm run build`. Serverdə dəyişiklik yoxdur. Pəncərə düyməyə basanda açıldığı üçün headless ekran şəkli ilə görülmədi.

## 37. Mövsümün 11-i (2026-12-23)

**`Careers/SeasonAwards.cs`.** `Result` üçüncü sahə `Eleven` (`Selected(Winner, Position)`) aldı. `Shape` = GK 1, DEF 4, MID 3, FWD 3; hər xətt namizədlərin sırasından (`Rating`, sonra matç sayı, sonra ad) öz mövqeyinə görə götürülür. Oyunçunun klubu artıq `PlayerStatLine.TeamId`-lərdən ən çox rast gələnidir (`playedFor`), indiki klubu deyil.

**`Careers/TeamOfSeason.cs`.** `Write(eleven)` → qısa JSON (`N`, `T`, `P`, `R`), boşdursa null; `Read(json)` → `TeamOfSeasonPlayerDto` siyahısı, səhv JSON-da null.

**`SeasonRecord.TeamOfSeasonJson`.** Migrasiya `AddTeamOfSeason`. `SeasonRollover.WriteHistoryAsync` yazır; `SeasonRecordDto.TeamOfSeason` (`CareerService.ToDto`).

**Xəbər.** `Newsroom.WriteSummerAsync`: menecerin liqasının 11-i (`NewsKind.Trophy`, "{Liqa}: mövsümün 11-i"), onun oyunçuları ayrıca adlanır.

**Frontend.** `types.ts`: `SeasonRecord.teamOfSeason`, `TeamOfSeasonPlayer`. `HistoryPage.tsx`: `TeamOfSeasonCard` liqa kartının altında, ən son il.

**Testlər.** `TeamOfSeasonTests` (4): xətlər və natamam xətt; satılan oyunçu oynadığı klubla; JSON; keçid 11-i saxlayır, xəbər menecerin oyunçusunu adlandırır və tarix DTO-su onu verir.

**Real bazada.** Arsenal (GodMode) tam mövsüm və keçid: Premier League 11-i Gvardiol, Kerkez, Matheus Nunes, Calafiori; Bruno Fernandes, Palmer, Foden; Haaland, Mateta, Semenyo; LaLiga 11-i Alexander-Arnold, Pedri, Lamine Yamal, Vinicius və b. Qapıçı Tzolakis "Valencia CF" çıxdı, bu, yuxarıdakı düzəlişə səbəb oldu.

## 38. Menecerin karyera statistikası (2026-12-23)

**`Careers/ManagerCareer.cs`.** `Spell` (klub, `FromYear`/`FromWeek`, `ToYear`/`ToWeek`, O/Q/H/M, qollar) `Season.ManagerSpellsJson`-da JSON siyahısı. `Start(season, club)`: açıq dövrü bağlayır, yenisini `CurrentWeek + 1`-dən açır; `End(season)`: açıq dövrü `CurrentWeek`-də bağlayır. `Covers(spell, year, week)`, `Count(spell, year, results)`. `CloseYearAsync`: keçiddə ilin matçlarını həmin ili əhatə edən dövrlərə əlavə edir; `ToDateAsync`: saxlanılanlar + cari il canlı (heç nə yazılmır). Dövr yoxdursa (köhnə save) indiki klub bu ilin 1-ci həftəsindən sayılır.

**Bağlantılar.** `Board.Appoint` → `ManagerCareer.Start`; `Board.Dismiss` → `ManagerCareer.End`; `SeasonRollover.AdvanceAsync` → `CloseYearAsync` (`ClubRecordBook.CloseSeasonAsync`-dən sonra, matçlar silinməzdən əvvəl). Migrasiya `AddManagerSpells`.

**API.** `CareerDto.Spells` (`ManagerSpellDto`).

**Frontend.** `types.ts`: `Career.spells`, `ManagerSpell`. `CareerPage.tsx`: `ManagerRecord` cədvəli.

**Testlər.** `ManagerCareerTests` (3): işdən çıxarılma və yeni klub arasında həftələrin bölünməsi; açıq dövr sonrakı illərə davam edir; keçid ilin nəticələrini saxlayır və dövrü olmayan save-ə dövr verir.

**Real bazada (bölmə 38).** Chelsea (menecer rejimi) tam mövsüm: 48 oyun, 16–16–16, qollar 56–55; keçiddən sonra eyni rəqəmlər saxlanılan sütundan gəlir. İlk yoxlamada mövsüm yaradılanda avtomatik verilən klub ("Celta Fortuna") 0 oyunluq dövr kimi qalırdı; `ManagerCareer.Close` artıq heç bir həftəni əhatə etməyən dövrü silir (test `AClubLeftBeforeAWeekWasPlayedLeavesNoSpell`). Düzəlişdən sonra yalnız Chelsea qalır; karyera səhifəsinin ekran şəkli çəkildi.

## 39. Mətbuat konfransı (2026-12-23)

- **Qaydalar:** `src/TactIQ.Application/Careers/PressConference.cs`.
  - `PressAnswer` (Praise=0, Criticise=1, BlameReferee=2) bazada saxlanmır, API-də ədəd kimi gedir.
  - `OutcomeOf(goalsFor, goalsAgainst)`, `Options(outcome)` (qələbədən sonra hakim variantı yoxdur), `Label`, `Hint`.
  - `Answer(answer, outcome, margin, played)` → `Effect(Morale: oyunçu → dəyişiklik, Confidence, Message)`. Sabitlər: `PoorRating = 6.5`, `GoodRating = 7.0`, `HeavyDefeat = 3`.
  - `PlayedFor(statistics, teamId)`: matçın statistikasından həmin klubun meydana çıxan oyunçuları və reytinqləri.
- **Saxlanan:** `Season.PressMatchId` — menecerin danışdığı son matç. Migrasiya `AddPressConference`.
- **Servis:** `ClubOfficeService.PressAsync` (son oynanmış matç, artıq cavab verilibmi) və `AnswerPressAsync` (əhvalı 0–100 arasında dəyişir, etimadı yalnız `ManagerMode`-da, `PressMatchId`-ni yazır; ikinci cavab xəta verir). Son matç: həftə, sonra gün üzrə ən sonuncu `IsPlayed` matç, istənilən turnirdə.
- **API:** `GET /api/seasons/{id}/club/press` → `PressConferenceDto` (`Available`, `Reason`, rəqib, hesab, turnir, `Options`), `POST` eyni ünvan `{ answer }` → `PressResultDto` (mesaj, əhvalı qalxan/düşən oyunçu sayı, etimad dəyişikliyi).
- **Frontend:** `frontend/src/components/dashboard/PressCard.tsx`, idarə panelinin üçüncü sütununda, xəbərlərdən yuxarıda. Cavabdan sonra nəticəni göstərir. Həftə oynananda `['press', seasonId]` yenilənir (`useDashboard.ts`).
- **Testlər:** `PressConferenceTests` (6): qaydalar və servis axını (son matç seçilir, oynanmamış matç sayılmır, əhval yalnız oynayanlarda dəyişir, ikinci cavab rədd olunur).

- **Real bazada yoxlama:** Man City ilə üç mövsüm. Coventry-yə 2–3 məğlubiyyətdən sonra tərif: əhval dəyişmədi, etimad 60 → 58. 2–0 qələbədən sonra tənqid: meydana çıxan 16 oyunçunun əhvalı −2, etimad dəyişmədi. İkinci cavab 409 verdi; növbəti həftə konfrans yenidən açıldı. İdarə panelinin ekran şəklində kart qələbədən sonra iki variantla göründü.

## 40. Oyunçunun mövsüm səhifəsi (2026-12-23)

- **Servis:** `src/TactIQ.Application/Matches/PlayerSeasonService.cs`. `GetAsync(userId, seasonId, playerId)`: oyunçunun bu il oynadığı klublar (`Transfers` cədvəlindən `FromTeamId`/`ToTeamId` + indiki klub), o klubların oynanmış və statistikası olan matçları, hər matçdan oyunçunun `PlayerStatLine`-ı (`Minutes > 0`). `Totals(rows, position)` statikdir; `CleanSheetMinutes = 60`.
- **DTO-lar:** `PlayerSeasonDto`, `PlayerSeasonTotalsDto`, `PlayerSeasonMatchDto` (eyni faylda). DI: `src/TactIQ.Infrastructure/DependencyInjection.cs`.
- **API:** `GET /api/seasons/{id}/players/{playerId}` (`SeasonsController.Player`). Başqasının mövsümü və ya tapılmayan oyunçu 404.
- **Frontend:** `frontend/src/pages/PlayerSeasonPage.tsx` (marşrut `/seasons/:seasonId/players/:playerId`), `frontend/src/components/PlayerLink.tsx` (mövsüm səhifələrində ad keçid olur). Keçidlər: `PlayerCard`, `MatchDetailPage`, `StatisticsPage`. Tiplər `types.ts`-də, `seasonApi.playerSeason`.
- **Testlər:** `PlayerSeasonTests` (3): klub dəyişən oyunçunun köhnə klubdakı matçı qalır, ehtiyatda qalıb oynamadığı və köhnə klubun ondan sonrakı matçı sayılmır, cəmlər; quru oyun qaydası; başqasının mövsümü 404.
- **Real bazada:** Man City ilə 8 həftə. Liderlər cədvəlinin birincisi Javi Martón (Eibar, 9 qol): səhifədə 9 oyun, 9 qol, 2 assist, orta 7.67; matçların qolları cəmi liderlər cədvəli ilə eynidir. Ekran şəkli yoxlandı.
- **Müşahidə:** həmin yoxlamada Sabadell (ilk 11 orta 65.6, 17 oyunçu) Eibar-a (69.7) kubokda 8–0, liqada 10–0 uduzdu. Balans məsələsi kimi araşdırılacaq.

## 41. Cədvəldə forma sütunu (2026-12-23)

- **Backend:** `src/TactIQ.Application/Standings/StandingsForm.cs`: `Of(teamId, matches, length = 5)` → "WDL..." sətri, ən köhnədən sonuncuya. `StandingsRowDto.Form` (defolt ""), `DtoMappings.ToDto(row, logoUrl, form)`, `SeasonService.GetStandingsAsync` doldurur. Başqa yerlərdə yaradılan `StandingsRowDto`-lar dəyişmədi (defolt boş).
- **Frontend:** `StandingsRow.form` (`types.ts`), `StandingsTable.tsx`-də `FormCell` (W/D/L → Q/H/M), yalnız `scroll = false` olanda (tam cədvəl səhifəsi).
- **Testlər:** `StandingsFormTests` (2): son 5 oynanmış matç, sıra, oynanmamış matç sayılmır, rəqibin tərəfindən oxunuş.

## 42. Sabadell 10–0: balans araşdırması (2026-12-23)

- **Sual:** 40-cı bölmədəki yoxlamada Sabadell (ilk 11 orta 65.6) Eibar-a (69.7) 8–0 və 10–0 uduzdu.
- **Təzə heyətlə:** Eibar evdə Sabadell-ə qarşı 400 matç: 53% qələbə, 26% heç-heçə, orta 1.85–0.97, xG 1.86–0.99. 5+ fərq 3.5%.
- **20 həftəlik ardıcıllıq** (yorğunluq, zədə, kart, həftəlik bərpa): 220 matçda 5+ fərq 8 dəfə; Sabadell bunların dördündə. Kondisiya çökmür (ilk 11 orta 72–80).
- **Qol fərqinin paylanması**, hər cütlük üç dəfə: Premier League 0: 27.9%, 1: 38.8%, 2: 19.3%, 3: 8.5%, 4: 3.7%, 5+: 1.8%, 7+: 0.09% — real top liqalara (5+ təxminən 2%) uyğundur. Segunda 5+: 3.3%, 7+: 0.29%: zəif klubları çox olan liqada bir az genişdir, amma mövsümdə 1 matç 7+ fərqlə bitir.
- **Nəticə:** xəta yoxdur. Sabadell zəif (iki mərkəz müdafiəçisi 62–63) və dar (17 oyunçu) heyətdir; 10–0 təsadüfün ucudur. Mühərrikə dəyişiklik edilmədi. Müvəqqəti yoxlama testi silindi.

## 43. Oyunçunun keçmiş mövsümləri (2026-12-23)

- **Entity:** `src/TactIQ.Domain/Entities/PlayerSeasonLine.cs` (SeasonId, PlayerId, Year, TeamId, TeamName, cəmlər). `AppDbContext`: `PlayerSeasonLines`, indeks `(SeasonId, PlayerId)`, Season silinəndə kaskad. Migrasiya `AddPlayerSeasonLines`.
- **Yazılma:** `src/TactIQ.Application/Careers/PlayerHistory.cs`. `CloseYearAsync` mövsüm keçidində `ManagerCareer.CloseYearAsync`-dan sonra çağırılır (`SeasonRollover`). `Lines(season, matches, clubs)`: hər matçın statistikasından `PlayerSeasonService.Row`, `(PlayerId, TeamId)` üzrə qruplaşdırma, `PlayerSeasonService.Totals`. Save-də olmayan oyunçular yazılmır.
- **Oxunma:** `PlayerSeasonService.GetAsync` → `PlayerSeasonDto.History` (`PlayerPastSeasonDto`), il üzrə azalan, eyni ildə çox dəqiqəli klub əvvəl. Sətir qurucusu `Row(...)` statik metoda çıxarıldı ki, hər iki yer eyni hesablasın.
- **Frontend:** `PlayerSeasonPage.tsx`-də `HistoryTable`, `types.ts`-də `PlayerPastSeason`.
- **Testlər:** `PlayerHistoryTests` (1): il ərzində klub dəyişən oyunçu üçün iki sətir, quru oyun, save-dən çıxmış oyunçu yazılmır, oynanmamış matç sayılmır, növbəti il səhifədə tarixçə görünür.
- **Real bazada:** Man City ilə tam mövsüm (82 s) və mövsüm keçidi (4.6 s). 7 434 sətir yazıldı, 7 248 oyunçu; ən çox qol Raúl Jiménez (Wolves, 47 oyun, 31 qol, orta 7.37). Mövsüm ərzində klub dəyişən oyunçunun iki sətri var (Real Betis 20 oyun, Karlsruher SC 16 oyun).

## 44. Güclü klublar niyə bəzən çökür: balans araşdırması (2026-12-23)

- **Sual:** 43-cü bölmənin yoxlamasında Man City meneceri 27-ci həftədə işdən çıxarıldı (hədəf 4-cü yer). Eyni save-in kompüter mövsümündə Liverpool (ilk 11 orta 85.7, ikinci ən güclü) 16-cı, Arsenal (ən güclü) 7-ci oldu.
- **Tam oyun, 4 mövsüm (GodMode, real baza):** heyət gücü ilə xal arasında korrelyasiya — İngiltərə 0.33 / 0.64 / 0.58 / 0.71, Almaniya 0.86 / 0.63 / 0.79 / 0.76, İspaniya 0.76 / 0.86 / 0.86 / 0.89, İtaliya 0.69 / 0.67 / 0.68 / 0.77. 52 liqa-mövsümdə ən güclü üç heyətdən 75%-i ilk dördlüyə düşür, 6%-i 8+ yer aşağı düşür; ən güclü heyət orta hesabla 2.94-cü olur.
- **Ölçmə xətası deyil:** 4-cü mövsümdə mövsümün əvvəlindəki güclə ölçüldü — eyni nəticə (İngiltərə 0.71 hər iki halda).
- **Həftə ortası yorğunluq:** Çempionlar Liqası klubları həftə ortası matçdan sonra liqada 1.73, boş həftədən sonra 1.87 xal/oyun toplayır. Var, amma əsas səbəb deyil.
- **Yalnız mühərrik, 8 mövsüm hər liqa:** İngiltərə 0.75 (ən az 0.44), İspaniya 0.88, Almaniya 0.81; ən güclü üç heyət İngiltərədə 24 haldan 17-də, İspaniyada 24-də ilk dördlükdədir. `FormSwing` 4.0 → 2.5 sınandı: İngiltərə yenə 0.75, ilk dördlük 18/24, qol və heç-heçə praktik dəyişmir — təsiri yoxdur, geri qaytarıldı.
- **Nəticə:** mühərrik düzgündür. İngiltərənin məlumatında 6–7 klubun ilk 11-i 82–86 arasındadır və onlar dörd yer uğrunda mübarizə aparır; bu sıxlıqda 75% real görünür. Dəyişiklik edilmədi. Böyük klubun meneceri hədəfdən uzaq düşəndə işdən çıxarıla bilər — bu, oyunun riskidir.

## 45. Klub səhifəsində bu mövsümün matçları (2026-12-23)

- **Server:** `ISeasonService.GetTeamMatchesAsync(seasonId, teamId, userId)` (`Seasons/SeasonService.cs`). Save sahibini `EnsureSeasonAsync` yoxlayır; komanda bu save-də deyilsə 404 "Komanda tapılmadı.". Bütün turnirlərin matçları `WeekNumber`, sonra `Day` sırası ilə, hadisələrsiz. Yol: `GET api/seasons/{seasonId}/teams/{teamId}/matches` (`SeasonsController`).
- **Frontend:** `components/TeamMatches.tsx` — "Nəticələr" və "Qarşıdakı matçlar" kartları; `TeamDetailPage.tsx` onu "İlk 11"-in üstündə göstərir. `seasonApi.teamMatches` (`api/endpoints.ts`).
- **Test:** `TeamMatchesTests` (1): bütün turnirlər gəlir, sıra düzgündür, başqa komandanın matçı yoxdur.
- **Real baza:** Arsenal üçün 47 matç (PL 38, Çempionlar Liqası 8, FA Cup 1), 13-ü oynanmış; mövcud olmayan komanda → 404. Ekran şəkli yoxlandı.

## 46. Rotasiya və gündəlik bərpa (2026-12-23)

- **Rotasiya:** `Simulation/AiManager.cs` → `Rotate` birinci dövrə. Kondisiyası 100-dən az olan əsas oyunçular, ən yorğunu birinci. Hər biri üçün ən yaxşı ehtiyat axtarılır. Ehtiyat meydanda olmamalı, əvəzlənib çıxmamış və oynaya bilən olmalı, əsas oyunçudan yüksək kondisiyada olmalı və eyni xətdə oynamalıdır (`RoleFitness.LineOf`). Sıralama `ReadinessFor(role)` ilə gedir. Dəyişiklik `RotationMargin = 1.0` xal üstünlükdə olur. `FreshDeputyCondition` silindi. `RotateBelowCondition = 68` və `DeputyMaxDrop = 6` form dövrəsi üçün qalır.
- **Hazırlıq:** `Simulation/MatchPlayer.cs` → `Freshness(condition) = 0.75 + 0.25 × condition/100` (artıq `Degraded` də bunu işlədir) və `ReadinessFor(role) = Overall × RoleFitness.For(NaturalRole, role) × Freshness(Condition)`.
- **Bərpa:** `Simulation/EngineConstants.cs` → `ConditionRecoveryPerWeek = 32` yerinə `ConditionRecoveryPerDay = 0.18`. `Simulation/SquadAftermath.cs` → `Recovered(condition, days) = 100 − floor((100 − condition) × 0.82^days)`. `RecoverDays` və `RecoverWeek` (7 gün) bunu işlədir. `ConditionForDays` silindi.
- **Testlər:**
  - `EngineFeatureTests`: `AStarWornDownGivesWayToAFresherDeputyWhoWouldPlayBetterToday`, `ATiredKeeperIsRestedOnlyForAnotherKeeper`.
  - `SquadAftermathTests`: `AWeekRestoresThreeQuartersOfWhatIsMissing` (40→86, 60→91, 90→98), `AnUnrotatedElevenStaysPlayableOnceAWeekButNotTwice` (həftədə bir: 84–92; iki: 60–72).
  - `DailyRecoveryTests` və `EuropeServiceTests` yeni qaydaya uyğunlaşdırıldı.
- **Real baza:** cədvəl `decisions.md` Q20 Qərar — rotasiya və bərpa bölməsindədir.

## 47. Həftənin komandası (2026-12-23)

- **Seçim:** `News/TeamOfTheWeek.cs` → `Of(matches, players)`. Matçların `StatisticsJson`-undakı sətirlərdən reytinqi olan və ən azı `MinimumMinutes = 60` dəqiqə oynayanlar götürülür. Sıralama: reytinq, qol + assist, dəqiqə, ad. Xətlər `SeasonAwards.Shape` (1-4-3-3) üzrə doldurulur. `Lineup(eleven)` "Q; M, M, M, M; Y, Y, Y; H, H, H." mətnini qurur.
- **Xəbər:** `News/Newsroom.cs` → `WriteTeamOfTheWeekAsync`, `WriteWeekAsync`-in sonunda, menecerin klubu varsa çağırılır. Klubun liqası `CompetitionEntries`-dən tapılır. Həmin həftə oynanmış liqa matçları götürülür; tur nömrəsi = bu həftəyə qədər matçı olan fərqli həftələrin sayı. `NewsKind.TeamOfTheWeek = 21` (`Domain/Enums/NewsKind.cs`).
- **Frontend:** `types.ts` NewsKind 21; `lib/news.ts` ikon ★, ad "Həftənin komandası", keçid statistika səhifəsinə.
- **Testlər:** `NewsroomTests.TheRoundsBestElevenIsNewsAndNamesHisPlayers`, `AWeekWithoutALeagueRoundHasNoTeamOfTheWeek`.
- **Real baza:** Arsenal ilə 15 həftə: 12 xəbər (3 boş həftə), 9-unda menecerin oyunçuları var. Məsələn: "Həftənin komandası: Premier League, 11. tur | Marco Bizot; Gabriel Magalhães, … Ən yüksək reytinq: Bruno Guimarães (Arsenal), 9.9. Sizin oyunçularınız: Gabriel Magalhães, Bruno Guimarães, Declan Rice, Viktor Gyökeres, Bukayo Saka."

## 48. Fasilədə komanda söhbəti (2026-12-23)

- **Qayda:** `Simulation/HalfTimeTalk.cs` → `TalkTone` (Calm/Encourage/Demand, bazada saxlanmır), `Standing` (Ahead/Level/Behind), `Percent(tone, standing)` cədvəli, `Best(standing)` (kompüterin seçimi), `Give(side, tone, own, their)` — tərəfin bütün oyunçularına `MatchPlayer.Talk = 1 + faiz/100` yazır. `Label`/`Hint` Azərbaycan dilində.
- **Mühərrik:** `MatchPlayer.Talk` (default 1.0) `Degraded`-də vurulur. `MatchEngine.ManagerActs` 46-cı dəqiqədə kompüter menecerinin söhbətini verir (təsadüfi ədəd çəkmir).
- **Canlı sessiya:** `Live/LiveMatchSession.cs`:
  - `Tick` 45-ci dəqiqədən sonra `LiveMatchStatus.HalfTime = 3` qoyur.
  - `TryTalk(tone, out error)` yalnız fasilədə işləyir.
  - `ResumeAfterHalfTimeIfDue(now)` `HalfTimeWait = 15 s / sürət` keçəndə matçı davam etdirir.
  - `FastForward` fasiləni keçir.
  - Snapshot-da `TalkOptions`, `HalfTimeTalk`, `HalfTimeTalkPercent` var (`LiveDtos.cs`).
- **API:** `ILiveMatchService.TalkAtHalfTime`; `LiveMatchService` dövrəsi fasilədə gözləyir və vaxt keçəndə `StatusChanged` yayımlayır. Yol: `POST api/matches/{matchId}/talk` `{ tone }`. Vaxtında olmayan sorğu 409 qaytarır: "Komanda ilə yalnız fasilədə danışmaq olar."
- **Frontend:** `types.ts` (`LiveMatchStatus.HalfTime`, `TalkTone`, `TalkOption`, LiveState sahələri); `matchApi.talk`; `LiveMatchPage.tsx` — `HalfTimeRoom` kartı, xal tablosunda "birinci hissə bitdi", söhbətdən sonra "Fasilədəki söhbət: … (+2% ikinci hissədə)".
- **Testlər:** `HalfTimeTalkTests` (9): cədvəl, kompüterin seçimi, dayanma və davam etmə, yalnız öz tərəfə təsir, vaxtından əvvəl rədd, sürətə görə gözləmə, "sona keç". Mövcud canlı testlər `TickOn()` köməkçisinə keçdi (`LiveSessionTestExtensions.cs`), çünki `Tick()` fasilədə gözləyir.
- **Real baza:** Arsenal 1–0 öndə ikən "Daha çox tələb et" → −2%, matç davam etdi. İkinci matçda heç nə seçilmədi, 4x sürətdə 3.9 s sonra özü başladı. Vaxtından əvvəl söhbət → 409. Ekran şəkli yoxlandı.

## 49. Klubun texniki heyəti (2026-12-23)

- **Qaydalar:** `Finances/ClubStaff.cs` → `StaffRole` (Fitness/Medical/Youth, bazada saxlanmır), `WeeklyCost(club, level)` (həftəlik gəlirin 0 / 1.5% / 4%-i), `WeeklyBill`, `RecoveryPerDay(level)` (0.18 + 0.02 × (səviyyə − 1)), `InjuryWeeks(weeks, level)` (15% hər səviyyə, ən az 1), `YouthBoostChance` (0 / 0.35 / 0.7), `SetForComputer(club, rank, size)`, Azərbaycanca `Title`/`LevelName`/`Effect`.
- **Domen:** `Team.FitnessStaff`, `MedicalStaff`, `YouthStaff` (default 1, bazada `HasDefaultValue(1)`); `ClubLedger.Staff` (`TotalOut`-a daxildir). Migrasiya `AddClubStaff`.
- **Təsirlər:**
  - `ClubAccounts.PayWeekAsync` hər həftə xərci büdcədən çıxır və `Ledger.Staff`-a yazır.
  - `SquadAftermath.Recovered(condition, days, fitnessLevel)`. `RecoverDays` və `RecoverWeek` klub üzrə səviyyəni `Func<Guid,int>` ilə alır; `SeasonService` həftənin əvvəlində klubların səviyyələrini bir sorğu ilə yükləyir.
  - `SquadAftermath.Apply(..., physioOf)` zədə həftələrini qısaldır; matç variantı ev sahibi və qonaq klubun fizioterapevtini ötürür.
  - `PlayerDevelopment.Advance(..., youthStaff)`: 21 yaşadək oyunçu şansla +1 xal alır.
- **Kompüter:** `SeasonService` (yaradılış) və `SeasonRollover.SetExpectedFinishes` (menecerin klubu xaric) `SetForComputer` çağırır.
- **Ofis:** `ClubFinancesDto.Staff` (`StaffPostDto`/`StaffLevelDto`) və `StaffBill`; `WeeklyNet` heyəti də çıxır; `LedgerDto.Staff`. `ClubOfficeService.SetStaffAsync`; yol `POST api/seasons/{id}/club/staff` `{ role, level }`. Səviyyə 1–3 xaricində olanda: "Heyətin səviyyəsi 1 ilə 3 arasında olmalıdır." Büdcə mənfi olanda bahalaşdırmaq: "Büdcə mənfi olanda daha bahalı heyət tutmaq olmaz."
- **Tapılan xəta:** `ClubBooks.Close` başlıqları bir-bir köçürür və yeni `Staff` başlığını unudurdu, ona görə keçən mövsümün hesabında heyət xərci 0 görünürdü. Düzəldildi. `ClosingTheBooksCarriesEveryHeading` testi indi bütün başlıqları refleksiya ilə yoxlayır ki, gələcəkdə yeni başlıq da unudulmasın. CLAUDE.md-yə qeyd əlavə olundu.
- **Frontend:** `types.ts` (`StaffRole`, `StaffPost`, `StaffLevel`, `Ledger.staff`); `clubApi.setStaff`; `ClubPage.tsx` → `StaffCard` (hər vəzifə üçün Adi/Yaxşı/Əla düymələri, təsir və həftəlik xərc), hesabda "Texniki heyət" sətri.
- **Testlər:** `ClubStaffTests` (8), `ClubLedgerTests`: `BetterStaffAreAWeeklyCostInTheBooks`, `ADearerHireNeedsMoneyButLettingStaffGoDoesNot`, `ClosingTheBooksCarriesEveryHeading`.
- **Real baza:** Brentford ilə fitnes və fizioterapevt "Əla": həftəlik €232 880, 4 həftədə hesabda €931 520. GodMode mövsümü + keçid: 108 klub "Yaxşı", 210 klub "Adi"; "Yaxşı" klublar gəlirin 1.9%-ni xərcləyib, mənfi büdcə yoxdur. Klub səhifəsinin ekran şəkli yoxlandı.
- **Test düzəlişi:** `EuropeServiceTests.AClubWithNoMatchInAWeekGetsEveryDaysRest` hər klubu adi sürətlə bərpa olunan sayırdı. İndi hər klubu öz fitnes məşqçisinin sürəti ilə yoxlayır. Testlər 642/642.

## 50. Kubok və Avropa statistikası (2026-12-23)

**Nə edildi:** statistika səhifəsində liqalardan əlavə ölkə kubokları və Avropa turnirləri də seçilir.

- **Backend:** `SeasonService.GetStatisticsAsync` artıq istənilən turnirin `competitionId`-sini qəbul edirdi, çünki kubok və Avropa turnirləri də `CompetitionEntries` yazır. Dəyişiklik yalnız `Statistics/StatisticsCalculator.cs`-dədir:
  - `BuildForm` matçı olmayan klubları buraxır (`.Where(f => f.Form.Count > 0)`). Kubokda boş keçən klublar boş sətir olmur.
  - Son nəticələr `WeekNumber`, sonra `Day` ilə sıralanır: eyni həftədəki Avropa və liqa matçları düzgün ardıcıllıqdadır.
- **Frontend:** `pages/StatisticsPage.tsx`-də `GROUPS` sabiti seçimi `<optgroup>` ilə üç qrupa bölür. `describe()` başlığın altındakı sətri yazır: liqa və kubok üçün ölkə, Avropa üçün "Avropa". Yüksəlmə pley-off-u siyahıda yoxdur.
- **Testlər:** `StatisticsCalculatorTests` — `FormLeavesOutClubsThatHaveNotPlayed`, `FormReadsTheDayWithinAWeek`. Cəmi 644/644.
- **Real baza:** 12 həftə oynanıldı. Çempionlar, Avropa və Konfrans liqalarının hər biri 90 matç, ~3.1 qol/matç. Avstriya kubokunda formda 12 klubdan 8-i var: 4 klub boş keçib.

## 51. Sponsor müqaviləsi (2026-12-23)

**Nə edildi:** hər klub hər mövsüm üç sponsor təklifindən birini imzalayır. Qaydalar: `docs/decisions.md`, "Q22 Qərar (1)".

- **Domain:**
  - `Enums/SponsorDeal.cs` (None/Fixed/PerWin/Finish; saxlanılır, yalnız sona əlavə olunur).
  - `Team.SponsorDeal`.
  - `ClubLedger.Sponsor` (`TotalIn`-ə daxildir).
- **Qaydalar — `Finances/Sponsorship.cs`:**
  - `Deadline = 3`, `WeeksOfIncome = 6`, `WeeklyShare = 0.13`.
  - `Worth`, `SigningFee`, `WinBonus(club, leagueSize)`, `FinishBonus(club, finish, expected)`.
  - `Sign`, `Pay` (büdcə və `Ledger.Sponsor`), `IsOpen`.
  - Mətnlər: `Title`, `Describe`.
- **Pulun hərəkəti:**
  - `Gate.Weekly` indi gəlirin 62%-ni verir (75% əvəzinə); sponsorun payı müqavilədən gəlir.
  - `ClubAccounts.PayWeekAsync` mövsüm həftəsini `Season.CurrentWeek`-dən oxuyur. 3-cü həftədən sonra müqaviləsiz klublar `Fixed` imzalayır.
  - `ClubAccounts.PayWinBonuses` qapı gəliri ilə eyni dövrdə işləyir, ona görə hər liqa qələbəsi bir dəfə ödənir, canlı matç da daxil.
  - `SeasonPayout.PayLeagueAsync` yer bonusunu liqanın mükafat pulu ilə birlikdə ödəyir.
  - `SeasonRollover` kitabları bağlayanda bütün müqavilələri `None` edir.
  - `ClubBooks.Close` `Sponsor` başlığını köçürür.
- **API:**
  - `ClubFinancesDto.Sponsor` (`SponsorDto`, `SponsorOfferDto`), `LedgerDto.Sponsor`.
  - `IClubOfficeService.SignSponsorAsync`, `POST api/seasons/{id}/club/sponsor`.
  - Xətalar: "Bu mövsümün sponsor müqaviləsi artıq imzalanıb.", "Sponsor təkliflərini yalnız mövsümün ilk 3 həftəsində seçmək olar.", "Belə sponsor təklifi yoxdur."
- **Migrasiya:** `AddSponsorDeals` (`SponsorDeal`, `LedgerSponsor`, `LastLedgerSponsor`).
- **Frontend:**
  - `types.ts`: `SponsorDeal`, `Sponsor`, `SponsorOffer`, `Ledger.sponsor`.
  - `clubApi.signSponsor`.
  - `ClubPage.tsx`: `SponsorCard` (açıq təkliflər və ya imzalanmış müqavilə).
  - Hesabda yeni "Sponsor" sətri. Əvvəlki "Sponsor və televiziya" sətri indi "Televiziya"dır.
- **Testlər:**
  - `SponsorshipTests` (11).
  - `GateTests`, `ClubMoneyTests`, `ContractRenewalTests`-də həftəlik pay 75%-dən 62%-ə yeniləndi.
  - Cəmi 655/655.
- **Real baza:**
  - Arsenal "Qələbə bonusu"nu imzaladı: €21.06M. 6 həftədə 5 liqa qələbəsi × €1.33M ilə €27.71M oldu.
  - İkinci imza 409 qaytardı.
  - 317 kompüter klubu 3-cü həftədən sonra sabit məbləği imzaladı (hər biri 6.00 həftəlik gəlir).
  - Klub səhifəsinin ekran şəklinə baxıldı.

## 52. Kapitan (2026-12-23)

**Nə edildi:** menecer kapitan təyin edir. Meydanda olan kapitan pis seçilmiş fasilə söhbətinin və məğlubiyyətin zərərini azaldır. Qaydalar: `docs/decisions.md`, "Q22 Qərar (2)".

- **Domain:** `Team.CaptainId` (Guid?). Migrasiya: `AddCaptain`.
- **Qaydalar — `Simulation/Captaincy.cs`:**
  - `Of(squad, named)`: təyin olunan oyunçu, o yoxdursa `Leader` (reytinq + 0.5 × (yaş − 24)).
  - `Steadied(percent)`: mənfi təsir yarıya enir.
  - `OnPitch(side)`.
  - Sabitlər: `LossCushion = 2`, `NamedMorale = 5`, `StrippedMorale = −8`.
- **Təsir:**
  - `HalfTimeTalk.Give` kapitan meydandadırsa faizi `Steadied` ilə azaldır. Bu, həm menecerə, həm kompüterə aiddir.
  - `SquadAftermath.Lift` artıq klubun `CaptainId`-sini alır. Məğlubiyyətdə kapitan oynayıbsa, oynayan hər kəsə +2 əhval verir.
- **API:**
  - `ISeasonService.SetCaptainAsync`, `PATCH api/seasons/{id}/captain` (`SetCaptainRequest(PlayerId)`).
  - `TeamDto.CaptainId` faktiki kapitanı göstərir (təbii lider də daxil).
  - Xətalar: "Kapitanı yalnız idarə etdiyiniz klub üçün təyin etmək olar.", "Seçilən oyunçu klubunuzda deyil."
- **Frontend:**
  - `Team.captainId`, `seasonApi.setCaptain`.
  - `SquadPage.tsx`: `CaptainPanel` (seçilən oyunçu üçün "Kapitan təyin et" düyməsi, indiki kapitanın adı, təsirin izahı).
- **Testlər:**
  - `CaptaincyTests` (8).
  - `PlayerSpiritTests`: qonaq klubun kapitanı oynamayan oyunçu edildi ki, test əsas qaydanı yoxlasın.
  - `HalfTimeTalkTests`: canlı söhbət `Steadied` faizi gözləyir.
  - Cəmi 663/663.
- **Real baza:**
  - Liverpool-un təbii lideri van Dijk-dir (87, 34 yaş).
  - Isak təyin olunanda: Isak-ın əhvalı 65 → 70, van Dijk-in əhvalı 65 → 57.
  - Başqa klubun oyunçusunu təyin etməyə cəhd 400 qaytardı.
  - 3 həftə oynanıldı, heyət səhifəsinin ekran şəklinə baxıldı.

## 53. Menecerin nailiyyətləri (2026-12-23)

**Nə edildi:** 13 nailiyyət. Hər biri qazanıldığı həftə xəbər lentinə düşür və karyera səhifəsində görünür. Qaydalar: `docs/decisions.md`, "Q22 Qərar (3)".

- **Qaydalar — `Careers/Achievements.cs`:**
  - `AchievementKind` enum-u adla saxlanılır.
  - `Facts` qeydi; `Of(facts)` saf qaydadır.
  - `FactsAsync` faktları bunlardan yığır:
    - `ManagerCareer.SpellsToDateAsync` — menecerin klubları;
    - keçən illərin `SeasonRecord`-ları — kubok o il menecerin klubunun olubsa sayılır (`ManagerCareer.Covers`);
    - bu ilin qalibi bəlli olan turnirləri (`Competition.WinnerTeamId`).
  - `AwardAsync`: yeni nailiyyətləri qaytarır və saxlayır. Köhnə save-də (JSON null) səssizdir.
  - Mətnlər: `Title`, `Description`.
- **`ManagerCareer`:** `ToDateAsync` artıq `SpellsToDateAsync` üzərində qurulub. O, klub id-ləri ilə birlikdə dövrləri qaytarır.
- **Domain:**
  - `Season.AchievementsJson`. Yeni save `"[]"` ilə yaranır (`SeasonService.CreateAsync`).
  - `NewsKind.Achievement = 22`.
  - Migrasiya: `AddAchievements`.
- **Xəbər lenti:**
  - `Newsroom.WriteAchievementsAsync` həftənin sonunda işləyir. Mövsüm keçidində də işləyir, yüksəlmə `Promotion.Move`-dan götürülür.
  - Başlıq: "Yeni nailiyyət: …".
- **API:** `CareerDto.Achievements` (`AchievementDto(Kind, Title, Description, Year)`).
- **Frontend:**
  - `types.ts`: `Achievement`, `NewsKind.Achievement`.
  - `lib/news.ts`: ◆ "Nailiyyət", karyera səhifəsinə keçid.
  - `CareerPage.tsx`: `Achievements` kartı.
- **Testlər:**
  - `AchievementsTests` (6): saf qaydalar, dubl, klub dəyişəndə kubokun kimə sayılması.
  - `NewsroomTests`: nailiyyət bir dəfə xəbər olur; köhnə save-də səssizdir.
  - Cəmi 671/671.
- **Real baza:**
  - Arsenal ilə tam mövsüm (49 həftə, 90 saniyə) və mövsüm keçidi oynanıldı.
  - Qazanılanlar: İlk qələbə (1-ci həftə), 50 matç (44), Liqa çempionu (46), Kubok qalibi və Dubl (47). Hər biri lentdə bir dəfə göründü.
  - Karyera səhifəsinin ekran şəklinə baxıldı: 5/13.

## 54. Akademiyadan gələn gənclər (2026-12-23)

**Nə edildi:** hər yay menecerin klubuna gənclər məşqçisinin səviyyəsi qədər (1–3) 16–17 yaşlı gənc gəlir. Menecer klub səhifəsində onları heyətə götürür və ya buraxır. Qaydalar: `docs/decisions.md`, "Q23 Qərar (1)".

- **Qaydalar — `Careers/AcademyIntake.cs`:**
  - `Draw(club, random)`: gəncləri yaradır. Xətti `Balanced` cədvəlindən ən böyük çatışmazlığa görə seçir, atributları `YouthAcademy.GiveAttributes` ilə verir (indi `internal`).
  - `Sign(club, boy)`: `Player` yaradır (nömrə `FreeShirt`, maaş `Wages.WeeklyFor`, `ContractYears = 3`).
  - `Read`/`Write`: `Season.AcademyJson` (JSON siyahısı, `Prospect` qeydi).
- **Mövsüm keçidi — `SeasonRollover`:** `OfferJobs`-dan sonra siyahı yenilənir. Menecer işdən çıxarılıbsa, siyahı boş olur.
- **Xidmət — `ClubOfficeService`:**
  - `GetAsync` `ClubOfficeDto.Academy`-ni doldurur (`ProspectDto`, maaşla birlikdə).
  - `DecideProspectAsync(userId, seasonId, prospectId, sign)`: götürür və ya buraxır. Xətalar: "Klubunuz yoxdur.", "Bu gənc artıq akademiyada deyil." (404), "Heyət doludur…".
- **API — `ClubController`:** `POST seasons/{id}/club/academy/{prospectId}/sign` və `.../release`.
- **Xəbər — `Newsroom.WriteSummerAsync`:** `NewsKind.Academy = 23` (append-only).
- **Migrasiya:** `AddAcademyIntake` (`Seasons.AcademyJson`).
- **Frontend:**
  - `types.ts`: `Prospect`, `ClubOffice.academy`, `NewsKind.Academy`.
  - `api/endpoints.ts`: `clubApi.signProspect`, `releaseProspect`.
  - `pages/ClubPage.tsx`: `AcademyCard` — "Heyətə götür" / "Burax".
  - `lib/news.ts`: "Akademiya" etiketi, klub səhifəsinə keçid.
- **Testlər — `AcademyIntakeTests` (12):** gənc sayı məşqçiyə görə; yaş və reytinq aralığı; reytinqlərin müxtəlifliyi; zəif klubda alt hədd; ən zəif xətt birinci; nömrə və müqavilə; götürmək, buraxmaq, dolu heyət; mövsüm keçidində gənclərin gəlməsi.
- **Yoxlama:** ayrıca bazada Arsenal ilə gənclər məşqçisi "Əla" seçilib tam mövsüm (49 həftə, 88 s) oynandı. Mövsüm keçidindən sonra 3 gənc gəldi (GK, DEF, MID — 16–17 yaş, reytinq 74, heyətin ortası 82.6). Xəbər lentinə "Akademiyadan 3 gənc gəldi" düşdü. Heyətə götürülən gənc 31 nömrə, 3 illik müqavilə və €40K maaşla ehtiyatda başladı (heyət 24 → 25). Buraxılan gənc siyahıdan çıxdı, ikinci cəhd 404 qaytardı. Klub səhifəsinin ekran şəklində kart düzgün görünür. Testlər 683/683.

## 55. Skautun tövsiyəsi (2026-12-23)

**Nə edildi:** skaut menecerin növbəti matçını mühərrikdə indiki taktika ilə və hər göstərişi dəyişərək oynadır, nəticəni aydın yaxşılaşdıran dəyişikliyi təklif edir; menecer onu bir düymə ilə tətbiq edir. Qaydalar: `docs/decisions.md`, "Q23 Qərar (2)".

- **Qaydalar — `Opponents/ScoutAdvice.cs`:**
  - `Advise(own, opponent, userIsHome, seed, trials = 150)`: indiki ayarı və 5 göstərişin hər birinin digər 2 səviyyəsini oynadır (11 ayar). `PointsEdge = 0.10`, `MaxAdvice = 2`.
  - `Play`: hər sınaqda `MatchEngine.CreateSide`, rəqibə `HandToComputer`, 90 dəqiqə `PlayMinute`. Hər ayar yeni `MatchEngine(new Random(seed))` ilə başlayır.
  - `ScoutAdviceDto(Text, Instruction, Level, GoalsFor, GoalsAgainst, Points, CurrentGoalsFor, CurrentGoalsAgainst, CurrentPoints)`.
- **Xidmət — `OpponentReportService`:**
  - `LoadAsync` (yeni, ortaq): növbəti matç və matç günündəki kondisiya ilə hər iki heyət.
  - `AdviseAsync` → `ScoutAdviceReportDto(MatchId, Advice)`; seed `next.Id.GetHashCode()`.
  - `OpponentReportDto` sonuna `OwnInstructions` əlavə olundu.
- **API — `OpponentController`:** `GET api/seasons/{id}/opponent/advice` (matç yoxdursa 204).
- **Frontend:**
  - `types.ts`: `ScoutAdvice`, `ScoutAdviceReport`, `OpponentReport.ownInstructions`.
  - `api/endpoints.ts`: `opponentApi.advice`.
  - `pages/OpponentPage.tsx`: `AdviceCard` öz sorğusu ilə (açar taktikanı da daxil edir, ona görə taktika dəyişəndə yenidən hesablanır). "Tətbiq et" `seasonApi.setInstructions` ilə yalnız bir göstərişi dəyişir.
- **Testlər — `ScoutAdviceTests` (4):** zəif mərkəzə qarşı "Geniş" oynayan komandaya "Dar" təklif olunur; hər tövsiyə xalı ən azı 0.10 artırır və göstərişlər təkrarlanmır; eyni matç eyni tövsiyəni alır; sınaq heyətləri dəyişmir. Sürət testi silindi: paralel test yükü altında vaxt etibarlı ölçülmür; sürət real bazada ölçüldü. Testlər 687/687.
- **Yoxlama:** ayrıca bazada 30 real klubun ilk matçı. 24-də tövsiyə çıxdı, 6-da yox. Tövsiyələr müxtəlifdir: ötürmə "Qısa" 14, presinq "Yüksək" 10, en "Geniş" 5 və "Dar" 2, temp və müdafiə xətti də var. Arsenal–Ipswich: "Qısa ötürmə" və "Yüksək presinq", hər biri 1.84-dən 2.13 xala. Hesabat 188 ms, tövsiyə 2.5 s. Səhifənin ekran şəklində kart düzgün görünür.
- **Tapıntı:** 3000 matçlıq sınaqda "Dar" en hər halda ən yaxşı nəticəni verdi (zəif mərkəzə qarşı 1.92 xal "Dar", 1.75 "Geniş"; zəif cinaha qarşı da "Dar" 1.68, "Geniş" 1.63). Bu, mühərrikin balans məsələsidir.

## 56. Mövsümün xülasəsi (2026-12-23)

**Nə edildi:** mövsüm keçidi pəncərəsinə menecerin ilinin xülasəsi əlavə olundu. Qaydalar: `docs/decisions.md`, "Q23 Qərar (3)".

- **Qaydalar — `Careers/YearReview.cs`:**
  - `ResultsAsync(db, seasonId, clubId)` → `Summarise(matches, clubId)`: qeyd, `BestWin`, `WorstDefeat` (`YearResultDto`).
  - `Stars(lines, names, clubMatches)`: `RegularShare = 0.4`, `MinimumAppearances = 5`; ilin oyunçusu və bombardir (`YearStarDto`).
  - `Earned(season, closedYear)`: bağlanan ilin nailiyyətləri və keçiddə (yeni ilin 0-cı həftəsində) verilənlər.
- **Xidmət — `CareerService.AdvanceAsync`:** keçiddən əvvəl nəticələri və heyətin adlarını oxuyur, sonra `ReviewAsync` ilə `SeasonRolloverDto.Review`-u doldurur. İl ərzində klubdan gedən oyunçunun adı bazadan əlavə oxunur.
- **Frontend:** `types.ts` (`YearReview`, `YearResult`, `YearStar`, `SeasonRollover.review`); `components/career/RolloverModal.tsx` `YearReviewCard`.
- **Testlər — `YearReviewTests` (8):** qeydin hesablanması (səfərdə klubun qolları); ən yaxşı qələbə və ən ağır məğlubiyyət; bərabər qələbələrdə səfər qələbəsi; qələbəsiz və məğlubiyyətsiz il; ilin oyunçusu üçün daimi oyunçu şərti; qısa ildə 5 matç şərti; keçiddə verilən nailiyyətlər; mövsüm keçidi xülasəni gətirir.

- **Yoxlama:** ayrıca bazada Aston Villa ilə tam mövsüm (49 həftə, 89 s), sonra keçid. Xülasə: 58 matç, 22–17–19, qollar 73–72; ən yaxşı qələbə Atalanta-ya qarşı səfərdə 4–0 (Avropa Liqası, 41. həftə); ən ağır məğlubiyyət Fulham-a səfərdə 1–5; ilin oyunçusu Marco Bizot (25 matç, 7.35); bombardir Leon Goretzka (14 qol, 8 ötürmə); nailiyyətlər "İlk qələbə" və "50 matç". Pəncərənin özünü ekranda görmədim: o, düyməyə basandan sonra açılır və headless ekran şəkli onu aça bilmir. Testlər 695/695.

## 57. Enin balansı (2026-12-23)

**Nə edildi:** fürsətin keyfiyyəti hücumun getdiyi kanaldan asılı oldu, ona görə "Geniş" zəif cinaha qarşı, "Dar" zəif mərkəzə qarşı sərfəlidir. Qaydalar: `docs/decisions.md`, "Q24 Qərar (1)".

- **Mühərrik:**
  - `Simulation/EngineConstants.cs`: `CentreChanceQuality = 0.68`, `FlankChanceQuality = 1.20`.
  - `Simulation/AttackResolver.cs` `Chance`: açıq oyun zərbəsi kanala görə əmsal alır; cinah ötürməsindən baş zərbəsi `FlankChanceQuality` alır.
  - `Simulation/AttackResolver.Finishing.cs` `Shoot`: yeni parametr `laneQuality` (standart 1.0; künc, cərimə və penalti dəyişmir); keyfiyyət sətri `quality *= ChanceQualityFactor * LineExposureTo(shooter) * laneQuality`.
- **Sınaqlar (atılan probe-lar):**

  | Əmsal (mərkəz/cinah) | Real heyətlərdə qol/matç | Qeyd |
  |---|---|---|
  | 0.79 / 1.58 | 3.42 | çox qol, realizm testi düşdü |
  | 0.66 / 1.32 | 3.06 | çox qol |
  | 0.61 / 1.22 | 2.71 | zəif mərkəzə qarşı "Dar" üstünlüyü itdi |
  | 0.64 / 1.28 | 2.91 | zəif mərkəz fərqi kiçik |
  | **0.68 / 1.20** | **2.81** | seçildi |

  Seçilən əmsalla real heyətlər: 2.81 qol, 25.3 zərbə, 10.1 çərçivəyə, xG 2.70, 10.6 künc, standart vəziyyət qolları 26.6%, ev sahibi qələbəsi 42.2%, heç-heçə 24.3%.
- **Testlər:**
  - yeni `WidthBalanceTests` (3, hər biri 4000 matç, 4-4-2, səviyyə 75): bərabər tərəflər arasında "Dar" ilə "Geniş" fərqi 0.10 qoldan az; zəif mərkəzə qarşı "Dar" 0.04-dən çox yaxşı; zəif cinaha qarşı "Geniş" 0.02-dən çox yaxşı;
  - `InstructionTests.AHighTempoAttacksMoreButMakesWorseChances`: hücum sayı +5%, zərbə artır (əvvəl zərbə +3%);
  - `ScoutAdviceTests.AgainstAWeakCentreAWideSideIsToldToPlayNarrow`: rəqibin mərkəzi daha zəif (müdafiə −25, fizika və sürət −15).
- **Yoxlama:** realizm və balans testləri keçir; tam test dəsti aşağıda.

## 58. Mövsümün ortasında xülasə (2026-12-23)

**Nə edildi:** klubun liqası mövsümün yarısını oynayanda xəbər lentinə ilk yarının xülasəsi yazılır. Qaydalar: `docs/decisions.md`, "Q24 Qərar (2)".

- **Qaydalar — `News/MidSeason.cs`:** `HalfRound(rounds)` (tur sayının yarısı); `Write(league, row, leader, clubs, targetRank, player, scorer)` başlıq və mətni qurur.
- **Yazıçı — `News/Newsroom.cs` `WriteMidSeasonAsync`:** klubun liqasını tapır; `LeagueCalendar.WeekOfRound` ilə yarı turun həftəsini oxuyur; o həftəyə qədər oynanmamış matç varsa yazmır; cədvəl `IStandingsCalculator` ilə; oyunçu göstəriciləri klubun ilin matçlarından `PlayerHistory.Lines` və `YearReview.Stars` ilə (mövsüm xülasəsi ilə eyni qayda). `WriteWeekAsync` onu həftənin komandasından sonra çağırır.
- **Enum:** `NewsKind.MidSeason = 24` (sona əlavə).
- **Frontend:** `types.ts` `NewsKind.MidSeason`; `lib/news.ts` üslub (◐, "Mövsümün yarısı") və cədvəl səhifəsinə keçid.
- **Testlər — `NewsroomTests` (3):** yarı turun həftəsində xəbər (yer, rekord, lider, bombardir, hədəf; bir matç ən yaxşı oyunçu üçün azdır); başqa həftələrdə yoxdur; liderdən və hədəfdən geridə olanda mətn dəqiq.

## 59. Kompüter klublarının texniki heyəti büdcəyə görə (2026-12-23)

**Nə edildi:** kompüter klubunun texniki heyəti indi həm gözlənilən yerdən, həm də pulundan asılıdır. Qaydalar: `docs/decisions.md`, "Q24 Qərar (3)".

- **`Finances/ClubStaff.cs` `SetForComputer`:** `TightWeeks = 20`, `RichWeeks = 50`; həftə = `Budget / WeeklyIncome` (gəliri olmayan klub üçün 0). Çağırışlar dəyişmədi: mövsüm yaradılanda (`SeasonService`) və hər keçiddə (`SeasonRollover.SetExpectedFinishes`), menecerin klubu xaric.
- **Ölçü (atılan probe):** başlanğıc büdcələri İngiltərədə 35–72 həftə, İspaniyada 13–63, İtaliyada 22–67, Niderlandda 26–40, Şotlandiyada 33–58, Championship-də 32–43 həftəlik gəlirdir.
- **Testlər — `ClubStaffTests`:** köhnə "yalnız ilk üçdə bir" testinin yerinə 6 halda qayda (ilk üçdə bir 30 və 50 həftə; aşağıda 49 və 60 həftə; borclu və pulu az klub) və gəliri olmayan klub.

## 60. Ayın oyunçusu (2026-12-23)

**Nə edildi:** hər 4 həftədən bir menecerin liqasının ən yaxşı oyunçusu xəbər lentinə düşür. Qaydalar: `docs/decisions.md`, "Q25 Qərar (1)".

- **Qaydalar — `News/PlayerOfTheMonth.cs`:** `WeeksPerMonth = 4`, `MoraleLift = 6`; `IsAwardWeek(week)`, `MonthOf(week)`; `Pick(matches)` statistikası olan liqa matçlarından orta reytinqə görə seçir (turlardan biri xaric hamısında, ən azı 2 matç).
- **Yazıçı — `News/Newsroom.cs` `WritePlayerOfTheMonthAsync`:** son 4 həftənin liqa matçlarını oxuyur; qalib menecerin oyunçusudursa əhvalını qaldırır (`PlayerSpirit.ClampMorale`) və xəbəri kluba bağlayır.
- **Enum:** `NewsKind.PlayerOfTheMonth = 25`. **Frontend:** `types.ts`, `lib/news.ts` (★, "Ayın oyunçusu", statistika səhifəsi).
- **Testlər — `NewsroomTests` (3):** ayın sonunda bizim oyunçu: başlıq, mətn, əhval +6; ayın ortasında xəbər yoxdur; üç turdan birində oynayan qalib ola bilməz. Testlər 710/710.

## 61. Matçdan əvvəl mətbuat konfransı (2026-12-23)

**Nə edildi:** menecer klubun növbəti matçından əvvəl bir ton seçir; ton heyətin əhvalını dəyişir. Qaydalar: `docs/decisions.md`, "Q25 Qərar (2)". Matçdan sonrakı mövcud konfrans (`Careers/PressConference.cs`) dəyişmədi.

- **Domain:** yeni append-only enum `Enums/PressTone.cs` (Praise, Demand, Calm); `Season.PreMatchPressMatchId`, `Season.PreMatchPressTone`. Migrasiya `AddPreMatchPress` (iki boş sütun).
- **Qaydalar — `Press/PreMatchPress.cs`:** `PraiseMorale = 4`, `ComplacentPraiseMorale = 1`, `DemandInFormMorale = 3`, `DemandOutOfFormMorale = -4`, `CalmShare = 0.3`, `BigMatchFactor = 1.5`, `FavouriteMargin = 3.0`, `BigOpponentFinish = 4`; `IsBigMatch`, `Change`, `Label`, `Description`.
- **Xidmət — `Press/PreMatchPressService.cs`:** `GetAsync` növbəti matçı, favorit olub-olmamağı (`AiTransferPolicy.ElevenStrength`), böyük matçı və hər tonun nəticəsini (neçə oyunçu qalxır/enir, orta dəyişiklik) qaytarır; `HoldAsync` tonu tətbiq edir, eyni matça ikinci dəfə 409 verir.
- **API:** `PreMatchPressController`, `GET/POST /api/seasons/{id}/pre-match-press`. DI: `Infrastructure/DependencyInjection.cs`.
- **Frontend:** `types.ts` (`PressTone`, `PreMatchPress`, `PreMatchPressOption`); `api/endpoints.ts` `preMatchPressApi`; `pages/OpponentPage.tsx` `PreMatchPressCard` (rəqib hesabatında, skautun tövsiyəsindən sonra).
- **Testlər — `PreMatchPressTests` (6):** tərif, tələb və sakitlik qaydaları; böyük matçın tərifi; ton bir matça bir dəfə; növbəti matçın öz konfransı var.

## 62. Qışda uzun zədəli əsas oyunçunun yeri (2026-12-23)

**Nə edildi:** kompüter klubu qış pəncərəsində uzun müddət zədəli əsas oyunçusunun yerinə mütləq oyunçu axtarır. Qaydalar: `docs/decisions.md`, "Q25 Qərar (3)".

- **`Transfers/AiTransferPolicy.cs` `UrgentNeed`:** `LongInjury = 8` matç, `CoverMargin = 4`, `ReplacementMargin = 3`; ən yaxşı 11-dən uzun zədəli və əvəzedicisi olmayan oyunçu üçün `Need`.
- **`Transfers/TransferMarketRunner.cs`:** qışda təcili ehtiyacı olan klub iştah yoxlamasını keçir və adi ehtiyac əvəzinə təcili ehtiyacla alış edir; təsadüfi ardıcıllıq başqa klublar üçün dəyişmir.
- **Testlər:** `AiTransferPolicyTests` (4: təcili ehtiyac; qısa zədə gözləyə bilər; yaxın əvəzedici kifayətdir; ehtiyat oyunçunun zədəsi təcili deyil); `TransferMarketRunnerTests` (5 təsadüfi başlanğıcda qışda müdafiəçi alınır).

## 63. Kompüter menecerinin taktika dəyişikliyi lentdə (2026-12-23)

**Nə edildi:** kompüter meneceri matç ərzində yanaşmasını dəyişəndə hadisələrə qeyd yazılır. Qaydalar: `docs/decisions.md`, "Q26 Qərar (2)".

- **Enum:** `MatchEventType.TacticChange = 10` (sona əlavə).
- **`Simulation/TacticNote.cs`:** `Describe(team, styleBefore, styleAfter, before, after)` sabit mətn qurur (hər göstəriş üçün öz feli: "presinqi artırdı", "müdafiə xəttini geri çəkdi" və s.); dəyişiklik yoxdursa null.
- **`Simulation/MatchEngine.cs` `ManagerActs`:** `Act`-dan əvvəl tərzi və göstərişləri yadda saxlayır, sonra fərq varsa (1-ci dəqiqədən sonra) `TacticChange` hadisəsi əlavə edir. Təsadüfi ədəd istifadə olunmur.
- **Frontend:** `types.ts` `MatchEventType.TacticChange`; `components/EventFeed.tsx` ♟ işarəsi.
- **Testlər — `TacticNoteTests` (4):** hücuma keçid mətni; hesabı qoruma mətni; dəyişiklik yoxdursa mətn yoxdur; 40 ani matçda qeydlər yaranır, oyunçusuzdur və 1-ci dəqiqədən sonradır.

## 64. Matç gününün xatırladıcısı (2026-12-23)

- **`components/dashboard/MatchHubPreview.tsx`:** `preMatchPressApi.get` sorğusu (rəqib hesabatı ilə eyni açar, ona görə ton seçiləndə kart da yenilənir); konfrans keçirilməyibsə hesabata aparan qeyd, keçirilibsə seçilən ton. Qaydalar: "Q26 Qərar (1)".

## 65. Büdcə qrafiki (2026-12-23)

**Nə edildi:** klub səhifəsində menecerin klubunun həftəlik büdcə qrafiki. Qaydalar: "Q26 Qərar (3)".

- **Domain:** `Season.BudgetHistoryJson`; migrasiya `AddBudgetHistory` (bir boş sütun).
- **`Finances/BudgetHistory.cs`:** `Read`, `Of(season, teamId)`, `Record(season, club, week)` (eyni həftə ikinci dəfə yazılsa sonuncu qalır), `Clear`.
- **Yazılma:** `SeasonService` həftəni bağlayanda, transfer bazarından sonra və xəbər lentindən əvvəl; **təmizlənmə:** `SeasonRollover` il artanda.
- **DTO:** `ClubFinancesDto.BudgetHistory` (`BudgetPointDto(Week, Budget)`), `ClubOfficeService`.
- **Frontend:** `types.ts` `BudgetPoint`, `ClubFinances.budgetHistory`; `pages/ClubPage.tsx` `BudgetChartCard` (bir xətt, üzərinə gələndə həftə və rəqəm, borc olanda sıfır xətti, ekran oxuyucuları üçün gizli cədvəl).
- **Testlər — `BudgetHistoryTests` (3):** həftələr sıra ilə və təkrar həftə sonuncunu saxlayır; klub dəyişəndə yalnız yeni klubun həftələri; yeni il təmizləyir, pozulmuş JSON boş oxunur.

## 66. Matçdan əvvəl mətbuat konfransı silindi (2026-12-23)

Kamalın qərarı ilə 61-ci və 64-cü bölmələrdəki işlər geri alındı: `Press/` qovluğu, `PreMatchPressController`, `Enums/PressTone.cs`, `Season.PreMatchPressMatchId`/`PreMatchPressTone`, `PreMatchPressTests`, frontend-də `preMatchPressApi`, tiplər, rəqib hesabatındakı kart və idarə panelindəki xatırladıcı. Migrasiya `AddPreMatchPress` yerində qalır (Kamalın bazasında artıq tətbiq olunmuş ola bilər); yeni `RemovePreMatchPress` o iki sütunu silir.

## 67. Saytın yeni dizaynı (2026-12-23)

Kamal köhnə görünüşü "admin panel" kimi tapdı və istinad şəkilləri ilə tünd, premium, futbol oyunu üslubu istədi. Funksionallıq, API çağırışları, marşrutlar və real məlumat dəyişmədi; yalnız görünüş.

- **Rənglər və şriftlər — `frontend/src/index.css`, `frontend/index.html`:** tünd göy-qara fon (`bg #090c12`, `panel #10151f`, yeni `raised #161d2a`), mavi vurğu (`accent #4f8cff`, `violet #6b7dff`), başlıqlar üçün yeni `title` rəngi. Şrift: mətn Inter, başlıq və rəqəmlər Barlow Condensed (`font-pitch`, Azərbaycan "Ə"-ni də çəkir). Yeni utilitlər: `tile`, `page-title`, `kicker`, `card-title`; `card`/`glass-card`, düymələr, sahələr və `gradient-btn` yeni üslubda, köhnə adlarla (səhifələr dəyişmədən yeni görünüşü alır). Kart girişində yumşaq `rise` animasiyası; `prefers-reduced-motion` onu söndürür.
- **İkonlar — yeni `components/ui/Icon.tsx`:** 24-lük şəbəkədə nazik xətli SVG dəsti (menyu, kubok, top, trend, zibil qutusu, göz və s.). Interfeysdəki rəngli emoji-lər (🏆 ⚽ 🛡 👁 🗑 ✚, statistika kartlarındakı 🏆⚡⚽📈) bununla əvəz olundu.
- **Yan menyu — `components/Sidebar.tsx`:** qruplar (Oyun, Klub, Yarışlar, Karyera), hər bölmədə ikon, aktiv bölmədə sol zolaq və vurğulu fon, xəbərlərin oxunmamış sayı, aşağıda istifadəçi kartı. Marşrutlar və qonaq üçün gizlənən çıxış eynidir.
- **Üst zolaq — `Shell.tsx`, `SearchBox.tsx`, `NotificationBell.tsx`:** bulanıq fonlu zolaq, ikonlu axtarış və zəng; telefonda menyu soldan açılır.
- **Başlıqlar:** bütün səhifə başlıqları `page-title`, kart başlıqları `card-title` (63 yer).
- **Oyunçu avatarı — yeni `components/ui/PlayerAvatar.tsx`:** şəkil yoxdur, baş hərflər mövqe rəngində dairədə (GK sarı, DEF mavi, MID yaşıl, FWD qırmızı). Transfer kartları, statistika siyahıları, heyətdə oyunçu kartı, `PlayerCard`, müqavilələr cədvəli və oyunçu profili.
- **İdarə paneli:** statistika kartları ikonlu, rəqəmlər Barlow ilə; başlıqdakı düymələr eyni ölçü və formada ("Matçını oyna" ikonlu); "Növbəti matç" kartında "Matçı oyna" düyməsi və altında izah ayrıca.
- **Giriş səhifəsi — `LoginPage.tsx`:** sol tərəfdə zəif çəkilmiş meydança xətləri, yeni loqo, böyük başlıq; formalar `card` üslubunda.
- **Azərbaycan dili düzəlişləri:** mövsümlər səhifəsində "Open" → "Aç", "Create your first league" → "İlk mövsümü yarat", tarix `az-Latn-AZ`; statistikadakı forma W/D/L → Q/H/M, "pts" → "xal"; ölkə adları yeni `lib/countries.ts` ilə (İngiltərə, Almaniya, …) Avropa cədvəlində, liqa cədvəlində, statistikada, tarixdə, axtarışda, klub seçimində və iş təkliflərində. Ölkə yalnız göstərilərkən çevrilir, sorğular ingiliscə açarla qalır.
- **Yoxlama:** ayrıca yoxlama bazasında (`tactiq_check`, sonra silindi) API və Vite işə salınıb, headless Edge ilə idarə paneli, heyət, klub, liqa, transfer, statistika, Avropa, xəbərlər, karyera, rəqib hesabatı, giriş, yeni mövsüm, klub seçimi və 390 px telefon eni çəkilib baxıldı. `tsc -p tsconfig.app.json` və `npm run build` təmiz. Canlı matçın oyun gedişi ekranda çəkilmədi (başlatmaq üçün klik lazımdır); o, ümumi rəng və kart üslubunu alır.

## 68. Kod yoxlamasındakı 13 səhvin düzəlişi (2026-12-23)

1. **Ani simulyasiya menecerin planını oynayır.** `MatchEngine.SimulateInstant(home, away, managedTeamId)`: menecerin klubu `HandToComputer` əvəzinə `AiManager.Assistant` alır (`KeepsPlan`). Köməkçi `PrepareMatch` etmir və `Act` zamanı tərz və tapşırıqları dəyişmir. Bütün çağırışlar (`SeasonService`, `CupService`, `DomesticCupService`, `EuropeService`, `PlayoffService`) menecerin klubunu ötürür. Testlər: `ManagedSideTests`.
2. **"Mövsümü simulyasiya et" sona qədər gedir.** `frontend/src/hooks/useSimulateSeason.ts`: dövr həftə boş qalanda və ya oynanan bütün turnirlər bitəndə `seasonApi.get` ilə mövsümün `isFinished` sahəsini yoxlayır. Kubok finalları, pley-off və Avropa finalları da oynanır.
3. **Klubsuz menecerə yayda təklif.** `SeasonRollover.OfferJobs`: `judged` boşdursa, amma `SackedBy` dolu və `UserTeamId` boşdursa, təkliflər `JobMarket.Offers` ilə yenidən hesablanır. Test: `JobMarketTests.AManagerDismissedDuringTheYearWhoTookNoJobIsOfferedOneAtTheSummer`.
4. **Bir mövsüm uzunluğu.** Yeni `SeasonCalendar.LengthAsync(db, seasonId, ct)` funksiyası pley-off həftələrini də sayır. Onu `TransferService`, `LoanService`, `ClubOfficeService` və `SeasonService.AdvanceSeasonWeekAsync` işlədir. Əvvəl transfer və icarə 46 həftə, bazar isə 48 həftə sayırdı. Test: `SeasonLengthWindowTests`.
5. **İkinci divizionun kubok qalibi Avropaya gedir.** `EuropeanAllocation.Pick`-dən `rankingByCountry[country].Contains(winner)` yoxlaması çıxarıldı. Rezerv komandalar `SeasonRollover`-də kubok qaliblərindən süzülür. Test: `DomesticCupTests.ASecondDivisionCupWinnerGoesToTheEuropaLeague`.
6. **İcarədəki oyunçu satılmır.** `TransferService.CompleteAsync` icarədəki və ya artıq başqa klubda olan oyunçunun satışını rədd edir. `LoanService.LendAsync` oyunçu icarəyə gedəndə ona gəlmiş təklifləri "Withdrawn" edir. `TransferMarketRunner` transfer istəyən oyunçulardan icarədəkiləri çıxarır. Testlər: `LoanSaleTests`.
7. **Boş həftədə zədə sağalır.** `SquadAftermath.TickWeek(squad, servesBans)`. `SimulateAllLeaguesAsync` turu olmayan və bitmiş liqaların klublarına `servesBans: false` ilə həftə saydırır. Test: `FreeWeekTests`.
8. **İdarə heyəti yalnız tur həftəsində.** `SeasonService.JudgeManagerAsync` liqanın bu həftə matçı yoxdursa, etimadı dəyişmir. Kuboklar üçün bonus əvvəlki kimi qalır.
9. **İcarədəki oyunçunun müqaviləsi.** `ClubOfficeService.GetAsync` klubun öz oyunçularını göstərir: icarəyə verilənlər var, götürülənlər yox. `RenewAsync` də eyni qaydaya uyur, maaşı isə sahib klubun liqası ilə hesablayır. Test: `ContractRenewalTests.APlayerAwayOnLoanIsRenewedByHisClubAndABorrowedOneIsNot`.
10. **Divizion dəyişəndə pul.** `Wages.ChangeDivision(club, division)`, `Promotion.Apply` tərəfindən çağırılır. Test: `PromotionTests.AClubGoingUpEarnsAtTheNewLevelAndOneGoingDownCutsItsWagesWithItsIncome`.
11. **Tərk edilən klub.** `Board.HandBack(club)` `Dismiss`-də və `SetUserTeamAsync`-də köhnə klub üçün çağırılır. Test: `HandBackTests`.
12. **Gənclər məşqçisinin keçən həftələri.** `ClubStaff.BackPay` (test: `ClubLedgerTests.ABetterYouthCoachPaysForTheWeeksOfTheYearAlreadyGone`); `ClubOfficeService.SetStaffAsync` məbləği büdcədən çıxır və `Ledger.Staff`-a yazır. `StaffLevelDto.UpFront` və `ClubPage.tsx` bu məbləği səviyyə düyməsinin izahında göstərir.
13. **Canlı matç yalnız sahibinin.** `LiveMatchService` hər sessiyanın sahibini (`Owners`) saxlayır. `RequireSession(matchId, userId)` və `GetState(userId, matchId)` başqasına "oynanılmır" cavabını verir. `MatchHub.JoinMatch` matçın menecerin öz save-ində olub-olmadığını bazadan yoxlayır.

Yoxlanılmayan: brauzerdə canlı matça qoşulmanı və klub səhifəsindəki yeni izahı ekranda görmədim. Bunları API səviyyəsində yazılmış testlər də əhatə etmir.

Yoxlama: `dotnet test` 733/733 keçdi; frontend `tsc -p tsconfig.app.json` və `npm run build` xətasızdır.

## 69. İdarə panelinin yeni quruluşu, FM portalı kimi (2026-12-24)

Kamal: "görünüş eyni qalıb". 67-ci bölmədəki iş yalnız rəngləri və ikonları dəyişmişdi, quruluş köhnə qalmışdı. Bu dəfə referans şəkillərə (FM portalı) görə quruluşun özü dəyişdi. Məlumatların hamısı realdır, uydurma rəqəm yoxdur.

- **Tema** (`frontend/src/index.css`): indigo-bənövşəyi fon (#0a0920), panellər #15143a, vurğu bənövşəyidən (#7a6cff) maqentaya (#c94ee8) keçid, reytinq üçün laym çip (`rating-chip`), dairəvi ikon (`icon-disc`), panel plitəsi (`portal-tile`). Kartlardakı `backdrop-blur` götürüldü (şüşə effekti olmasın).
- **Panelin quruluşu** (`pages/DashboardPage.tsx`, yeni `components/portal/`): solda məktublar, ortada klub, sağda cədvəl. 1280 pikseldən dar ekranda orta hissə birinci gəlir.
  - `InboxPanel`: xəbər lenti həftələrə görə qruplaşdırılır, "Hamısı / Oxunmamış" süzgəci var. Xəbərlər səhifəsi ilə eyni sorğunu (`['news', seasonId]`) oxuyur.
  - `NextMatchHero`: növbəti matç böyük gerblərlə; yarış, həftə, gün, ev/səfər; "Matçı oyna", "Rəqib hesabatı", "Heyəti qur". Yanında formada olan oyunçu (oynamış və sağlam olanlardan ən yüksək form).
  - `ClubCard` (oyunçu sayı, orta yaş, ən yüksək reytinqli 3), `FixtureSchedule` (`seasonApi.teamMatches`: son 2 oynanmış və növbəti 5 matç, nəticə rəngli nöqtə ilə), `TeamStatTile`, `PlayerStatTile` (klubun bombardiri, olmasa ən yüksək orta reytinq), `TacticsTile` (kiçik meydançada sxem, presinq/temp/en), `MedicalTile` (zədəlilər, cəzalılar, kondisiyası 70%-dən aşağı əsas oyunçular), `DataHubTile` (ilk 11-in sahə oyunçularının 6 göstəricisi liqanın qalan klublarının ortalaması ilə radar üzərində), `BoardTile` (idarə heyətinin etimadı yarımdairəvi göstəricidə, hədəf, indiki yer; `clubApi.get`, `['club', seasonId]`).
  - `StandingsPanel`: cədvəl bir sütunda, zona zolaqları ilə.
  - `DashboardHeader` portal zolağına çevrildi: gerb, ad, liqa seçimi, tur, yer və xal, "Mövsümü simulyasiya et" və "Həftəni oynat". "Matçını oyna" düyməsi indi yalnız matç kartındadır, iki dəfə görünmür. Turun irəliləyişi zolağın altındadır.
  - İstifadəsiz qalanlar silindi: `ClubHub`, `LeagueTableCard`, `MatchHubPreview`, `NewsCard`, `QuickStatsRow`, `WeekProgressBar`, `SimulateButton` (sonuncunun ingiliscə yazısı vardı).
- **Yan menyu** (`components/Sidebar.tsx`): yuxarıda klubun gerbi, adı və büdcəsi (klub səhifəsinə aparır). Aktiv bölmə bənövşəyi keçidli fonla seçilir.
- **Klub səhifəsi**: yuxarıda beş əsas rəqəm (`components/ui/StatStrip.tsx`): büdcə, həftəlik balans, bilet gəliri, etimad, liqada yer.
- **Heyət səhifəsi**: ehtiyat siyahısı avatar, ad, rol, kondisiya zolağı və reytinq çipi ilə.
- `TeamCrest`-ə `xl` ölçüsü əlavə olundu.

**Yoxlama**: `tsc -p tsconfig.app.json` və `npm run build` xətasız. Ayrıca yoxlama bazasında (`tactiq_check`, sonra silindi) API və Vite işə salındı, Arsenal ilə 3 həftə oynanıldı; panelin 1440, 1920 və 390 piksel endə, heyət, klub, cədvəl, transfer, statistika və xəbərlər səhifələrinin ekran şəkilləri çəkilib baxıldı. Backend dəyişmədi, ona görə `dotnet test` yenidən işlədilmədi. Canlı matç səhifəsi ekranda yoxlanmadı.

## 70. Sadə fon, geniş səhifələr, heyətdə sürükləmə səhvi (2026-12-24)

Kamal: geniş ekranda səhifələrin yanı boş qalır, dizayn "AI kimi" görünməsin, heyətdə yer dəyişməni yoxla.

- **Fon və vurğular** (`index.css`, `Sidebar.tsx`, `Shell.tsx`, `portal/Tile.tsx`): fondakı üç işıq ləkəsi və meydança xətləri götürüldü, yerinə başlığın altında zəif bir zolaq qaldı. Düymələrdə, irəliləyiş zolağında, yan menyuda və taktika plitəsində rəng keçidləri bir rəngə endirildi. Panellərdəki parıltı və `backdrop-blur` da götürüldü.
- **En**: adi səhifələr `max-w-6xl` (72rem) idi, indi `max-w-[96rem]`; geniş səhifələr 110rem əvəzinə 120rem.
- **Heyətdə sürükləmə səhvi** (`pages/SquadPage.tsx`, `landing`): oyunçunu boş yerə sürükləyəndə başlanğıc nöqtə `active.rect.current.initial`-dan oxunurdu, o isə yan menyunun eni qədər (240 px) sağa sürüşmüş gəlirdi. Ona görə sağ cinahdakı oyunçu "meydançadan kənarda" sayılıb yerindən tərpənmirdi. Ortadakı oyunçu isə səhv mövqeyə düşürdü: Saliba-nı 70 px irəli çəkəndə "Yalnız bir RB ola bilər" çıxırdı. İndi başlanğıc oyunçunun öz yerindən (`placed[playerId]`) və meydançanın ölçüsündən hesablanır.
- **Yoxlama**: headless Edge DevTools protokolu ilə idarə olundu (skript scratchpad-da, `swaptest.mjs`). Arsenal-ın heyətində 9 addım yoxlandı, hamısı keçdi:
  - iki oyunçuya basmaqla yer dəyişmə;
  - sürükləməklə yer dəyişmə;
  - ehtiyatdan basmaqla və sürükləməklə əvəzetmə;
  - Ben White-ı boş yerə (RM) sürükləmə;
  - Saliba-nı qısa sürükləmə (CB qalır);
  - yadda saxlayıb səhifəni yenidən açma (11 yer eyni);
  - API-dəki ilk 11.

  Düzəlişdən əvvəl boş yerə sürükləmə uğursuz olurdu. `tsc` və `npm run build` xətasızdır.

## 71. Saytın yeni vizual kimliyi (2026-12-24)

Qərar: `docs/decisions.md` Q28. Backend, API, marşrutlar və məlumat dəyişmədi.

- **Tokenlər** (`frontend/src/index.css`): yeni palitra, `--font-mono`, `--color-chalk`, `--color-turf`. Köhnə `violet`/`magenta` adları vurğuya bağlandı ki, bütün səhifələr birdən dəyişsin. Utility-lər yenidən yazıldı: `card`, `glass-card`, `portal-tile`, `tile`, `btn-*`, `gradient-btn` (indi təbaşir-ağ), `kicker`, `label`, `page-title`, `card-title`, `rating-chip`, `user-row`. Yeni: `section-head` (başlıq + xətt), `turf`, `row-link`. Cədvəl başlıqları mono şriftlə. Fona zəif dən əlavə olundu.
- **Şriftlər** (`frontend/index.html`): Archivo (en oxu ilə) və IBM Plex Mono.
- **Yan menyu** (`Sidebar.tsx`): yeni loqo (`Mark`: yuxarıdan görünən meydança), klub bloku xətlər arasında, aktiv bölmə 2 px vurğu zolağı ilə.
- **İdarə paneli**: başlıq (`DashboardHeader.tsx`) qutusuz klub başlığına çevrildi: böyük ad, yer/xal/tur rəqəmləri, turlar üzrə seqmentli irəliləyiş xətti. `NextMatchHero.tsx` matç günü qrafikası və ayrıca "Formada olan" oyunçu kartı oldu. `Tile.tsx` qutu yox, açıq bölmədir. Kompozisiya (`DashboardPage.tsx`): sol tərəfdə matç, təqvim + məktublar, taktika/tibb/məlumat, klub rəqəmləri; sağda tək cədvəl relsi.
- **Komponentlər**: `PlayerAvatar.tsx` (siluet portreti, `photoUrl`), `TeamCrest.tsx` (qalxan fallback), `lib/competitionTone.ts` (yarış rəngləri), `PitchView.tsx` və `LivePitch.tsx` (tünd çəmən).
- **Səhifələr boyu**: vurğu fonu + ağ yazılı 26 düymə və seçici təbaşir-ağ əsas düymə üslubuna keçirildi (`ClubPage`, `SquadPage`, `TacticsPanel`, `InstructionsPanel`, `TrainingPicker` və s.). Böyük rəqəmlər dar başlıq şriftinə keçdi. Giriş səhifəsi yeni loqo və zolaqlı çəmən paneli aldı, arxadakı işıq ləkəsi silindi.
- **Tərcümə**: qol bildirişindəki ingiliscə "GOAL!" "QOL!" oldu.
- **Yoxlama**: `tsc -p tsconfig.app.json` və `npm run build` xətasız. Ayrıca bazada (`tactiq_check`, sonra silindi) API və Vite qaldırılıb headless Edge ilə ekran şəkilləri çəkildi: idarə paneli (1440, 1920, telefon), heyət, klub, cədvəl, transfer, statistika, Avropa, giriş, canlı matçın başlanğıcı. Tapılan iki problem düzəldildi: 1440 px-də klub adları gerbin yanında hərf-hərf bölünürdü (indi 2xl-dən aşağı adlar gerbin altındadır), statistikada rəqəmlər geniş şriftlə çıxırdı. Canlı matçın gedişi ekranda görülmədi.
