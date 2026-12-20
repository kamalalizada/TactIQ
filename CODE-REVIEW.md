# TactIQ — Kod Review

**Tarix:** 2026-11-09
**Əhatə:** `src/` (Domain, Application, Infrastructure, API), `frontend/src/`, `tests/`, Docker və konfiqurasiya.
**Yoxlama:** `dotnet build` — 0 xəta, 4 xəbərdarlıq; `dotnet test` — 267/267 keçdi; `npx tsc -p tsconfig.app.json --noEmit` — təmiz; `npx eslint .` — təmiz.

Tapıntılar ciddiliyə görə sıralanıb. Hər birinin yanında fayl və sətir, nə baş verdiyi və necə düzəltmək lazım olduğu yazılıb.

---

## Ümumi təəssürat

Layihə yaxşı qurulub. Qatlar (Domain → Application → Infrastructure → API) düzgün ayrılıb, oyun qaydaları (`CupRules`, `GuestRules`, `TransferWindowRules`, `PlayerValuation`) bazadan asılı olmayan saf funksiyalardır və test olunur. Şərhlər *nə* yox, *niyə* sualına cavab verir — bu, əksər layihələrdə olmayan bir şeydir. Konfiqurasiya xətaları startda aydın mesajla dayanır, Docker image çoxmərhələlidir və qeyri-root istifadəçi ilə işləyir. `CLAUDE.md`-dəki "frontend backend cədvəllərini təkrarlayır" kimi qeydlər komanda üçün çox dəyərlidir.

Əsas zəif yerlər üç mövzuda toplanır:
1. **Canlı matçda icazə yoxlaması yoxdur** — bu, ən ciddi problemdir.
2. **Paralel sorğulara qarşı qoruma yoxdur** (tranzaksiya və optimistic concurrency yoxdur) — iki dəfə klik pul və oyunçu itirə bilər.
3. **Testlər əsasən saf qaydaları əhatə edir**; servislər, API və frontend demək olar ki, test olunmur.

---

## 🔴 Kritik

### K1. Canlı matçı istənilən istifadəçi idarə edə bilər (IDOR)
**Fayllar:** `src/TactIQ.API/Live/LiveMatchService.cs:77-147`, `src/TactIQ.API/Live/MatchHub.cs:11-12`, `src/TactIQ.API/Controllers/MatchesController.cs:21-25`

`UpdateTacticsAsync`, `SetPaused`, `SetSpeed`, `FinishNowAsync` `userId` parametrini qəbul edir, amma **heç vaxt istifadə etmir**. `RequireSession(matchId)` yalnız sessiyanın mövcudluğunu yoxlayır. `GetState` və hub-dakı `JoinMatch` da sahibi yoxlamır.

**Ssenari:** Hər hansı daxil olmuş istifadəçi (o cümlədən 1 kliklə açılan qonaq) başqasının `matchId`-sini bilsə, onun matçında əvəzləmə edə, matçı dayandıra və ya `finish` ilə dərhal bitirə bilər. GUID-i təxmin etmək çətindir, amma ID-lər log-larda, URL-lərdə və brauzer tarixçəsində görünür — bu, qoruma deyil.

**Düzəliş:**
- `LiveMatchSession`-a `OwnerUserId` əlavə edin (`StartAsync`-də `season.UserId`-dən).
- `RequireSession(userId, matchId)` sahib uyğun gəlmirsə `KeyNotFoundException` atsın (404 — mövcudluğu da gizlətmək üçün).
- `GetState`-ə `userId` ötürün.
- `MatchHub.JoinMatch`-da `Context.UserIdentifier` ilə sessiyanın sahibini müqayisə edin.

### K2. Canlı matç ikinci dəfə yazıla bilər — qollar, kartlar və pul ikiqat düşür
**Fayl:** `src/TactIQ.API/Live/LiveMatchService.cs:204-263`

`PersistAsync` matçı yükləyir və `match.IsPlayed` olub-olmadığını **yoxlamadan** nəticəni üstünə yazır, hadisələri əlavə edir və `PayResult` çağırır.

**Ssenari A:** Menecer canlı matçı başladır, sonra Dashboard-da "həftəni simulyasiya et (öz matçım da daxil)" (`includeUserMatch=true`) basır. `PlayWeekAsync` matçı oynayır və pulu ödəyir. Canlı sessiya bitəndə `PersistAsync` eyni matçı yenidən yazır: hesab dəyişir, hadisələr iki dəfə olur, hər iki klub mükafat pulunu iki dəfə alır, oyunçular iki dəfə yorulur/zədələnir.

**Ssenari B (race):** Döngə 90-cı dəqiqədə `PersistAsync`-ə girdiyi anda istifadəçi "Bitir" basır. `FinishNowAsync` `Loops`-dan tokeni götürür (döngənin `finally`-si hələ işləməyib), `FastForward()` boş qaytarır və `PersistAsync`-i ikinci dəfə çağırır.

**Düzəliş:**
- `PersistAsync`-in əvvəlində: `if (match.IsPlayed) return;`
- `SeasonService.PlayWeekAsync` canlı sessiyası açıq olan matçı keçsin (ya `ILiveMatchService.IsRunning(matchId)`, ya da DB-də "live" bayrağı).
- Persist-i sessiya başına bir dəfə icra edən qoruyucu: `Interlocked.CompareExchange(ref _persisted, 1, 0)`.

### K3. Qonaq limiti başqalarının karyerasını silmək üçün istifadə oluna bilər
**Fayllar:** `src/TactIQ.Application/Guests/GuestRules.cs:22-29`, `src/TactIQ.Infrastructure/Identity/GuestService.cs:59-75`, `src/TactIQ.API/Program.cs:92`

Rate limiter açarı `X-Forwarded-For` başlığının **ilk** dəyəridir. Bu dəyəri müştəri özü yazır. Şərhdə deyilir ki, "zərəri qonaq limiti məhdudlaşdırır", amma əslində limit dolanda **ən çoxdan gəlməyən qonaq silinir**.

**Ssenari:** Hücumçu hər sorğuda fərqli `X-Forwarded-For: 1.2.3.N` göndərərək dəqiqədə 50 qonaq açır. Hər yeni qonaq bir köhnə qonağı silir. Nəticədə bütün real qonaqların sezonları silinir və tokenləri 401 qaytarır.

**Düzəliş:**
- `app.UseForwardedHeaders()` + `ForwardedHeadersOptions.KnownProxies/KnownNetworks` (Render-in proxy aralığı) ilə yalnız etibarlı proxy-nin əlavə etdiyi **son** ünvanı götürün; başlığı əllə oxumayın.
- Qonaq açma üçün qlobal limit əlavə edin (məs. bütün IP-lər üzrə saatda 30).
- Son N dəqiqədə aktiv olmuş qonağı evict etməyin; limit doludursa 429 qaytarın.

---

## 🟠 Yüksək

### Y1. Paralel sorğulara qarşı heç bir qoruma yoxdur
**Fayllar:** `src/TactIQ.Application/Transfers/TransferService.cs:136-208, 281-329`, `src/TactIQ.Application/Seasons/SeasonService.cs:311-335`, `src/TactIQ.Application/Cup/CupService.cs:23-90`

Layihədə nə `IsConcurrencyToken`/`xmin`, nə də `BeginTransaction` var. Bir əməliyyat bir neçə `SaveChangesAsync` çağırır (`SeasonService` — 7, `CupService` — 4).

**Ssenarilər:**
- "Təklif et" düyməsinə iki dəfə tez klik: hər iki sorğu büdcəni yoxlayır, ikisi də keçir → iki `Transfer` qeydi yaranır, büdcə "last write wins" ilə səhv hesablanır.
- "Həftəni simulyasiya et" iki dəfə: eyni həftə iki dəfə oynana bilər.
- `CupService.StartAsync` iki dəfə: hər iki sorğu "kubok yoxdur" görür → sezonda iki Çempionlar Liqası yaranır.
- `CupService.StartAsync`-də ilk `SaveChanges` (sətir 55) keçir, ikincisi (sətir 87) xəta verirsə, iştirakçısız və matçsız kubok qalır və bir daha yaradıla bilməz (sətir 30 "artıq var" deyir).

**Düzəliş:**
- `Season`, `Team`, `Player`, `Competition` üçün PostgreSQL `xmin` concurrency token: `e.Property<uint>("xmin").IsRowVersion();` — `DbUpdateConcurrencyException`-ı handler-də 409-a çevirin.
- Çox addımlı əməliyyatları bir tranzaksiyaya salın: `await using var tx = await db.Database.BeginTransactionAsync(ct);` (bunun üçün `IAppDbContext`-ə `DatabaseFacade` və ya `IUnitOfWork` lazımdır).
- `Competitions` üzərində `(SeasonId, Kind)` indeksini Champions League üçün unique edin (partial index).
- Frontend-də mutasiya gedərkən düymələri `disabled` edin (bəzi yerlərdə var, hamısında yoxlayın).

### Y2. `InvalidOperationException` → 409 xəritələməsi daxili xətaları istifadəçiyə göstərir
**Fayl:** `src/TactIQ.API/ApiExceptionHandler.cs:13-17`

Biznes xətaları üçün `InvalidOperationException` istifadə olunur, amma bu tip .NET-in və EF Core-un özünün də atdığı ən geniş yayılmış istisnadır ("Sequence contains no elements", "A second operation was started on this context", "Nullable object must have a value"…). Bunların hamısı 409 kimi, **mətni ilə birlikdə** müştəriyə gedir.

`FirstAsync` çağırışları (`TransferService.cs:241, 284-285`, `LiveMatchService.cs:243`) tapılmadıqda məhz `InvalidOperationException` atır — real 500 xətası "konflikt" kimi görünür və log-a düşmür.

**Düzəliş:** Öz istisna tipinizi yaradın:
```csharp
public class GameRuleException(string message) : Exception(message);
public class NotFoundException(string message) : Exception(message);
```
Handler yalnız bunları xəritələsin; qalan hər şey 500 + log + ümumi Azərbaycanca mesaj olsun.

### Y3. `SquadAftermath`-da thread-safe olmayan statik `Random`
**Fayl:** `src/TactIQ.Application/Simulation/SquadAftermath.cs:9`

`private static readonly Random Random = new();` bütün sorğular və canlı matç döngələri arasında paylaşılır. `System.Random` thread-safe deyil; paralel istifadədə daxili vəziyyət pozulur və həmişə `0` qaytarmağa başlaya bilər (bu, məlum .NET davranışıdır). Nəticədə zədə müddəti həmişə eyni olur.

**Düzəliş:** `Random.Shared` istifadə edin (`MatchEngine` artıq belə edir) və ya `Random`-u parametr kimi ötürün — test üçün də daha yaxşıdır.

### Y4. Login səhv parol olanda səhifə yenidən yüklənir və xəta mesajı görünmür
**Fayl:** `frontend/src/api/client.ts:22-27`

`request()` **hər** 401 cavabında tokeni silir və `window.location.reload()` edir. `POST /api/auth/login` səhv parolda `401 Unauthorized` qaytarır (`AuthController.cs:37`). Nəticə: istifadəçi səhv parol yazır → səhifə yenilənir → "E-poçt və ya parol səhvdir." mesajı heç vaxt görünmür, yazdığı e-poçt itir.

**Düzəliş:** 401-i yalnız token göndərilmiş sorğularda "sessiya bitib" kimi qəbul edin:
```ts
if (response.status === 401 && token) { auth.clear(); window.location.reload(); ... }
```
Alternativ olaraq backend səhv parolda 400 qaytarsın. Həmçinin `'Session expired.'` (sətir 26) Azərbaycanca olmalıdır.

### Y5. SignalR yenidən qoşulanda qrupa təkrar qoşulmur — canlı matç donur
**Fayl:** `frontend/src/lib/useLiveMatch.ts:42-65`

`withAutomaticReconnect()` var, amma `onreconnected` handler-i yoxdur. SignalR-da yenidən qoşulma yeni `ConnectionId` yaradır və qrup üzvlüyü itir. Mobil şəbəkədə qısa kəsilmədən sonra əlaqə "bərpa olunur", amma heç bir `Tick` gəlmir — ekran donur, xəta da göstərilmir.

**Düzəliş:**
```ts
connection.onreconnected(async () => {
  await connection.invoke('JoinMatch', matchId)
  matchApi.state(matchId).then(accept).catch(() => {})
})
connection.onclose(() => !cancelled && setConnected(false))
```

### Y6. Həssaslığı olan paket: `Microsoft.AspNetCore.SignalR.Common 9.0.11`
**Fayl:** `src/TactIQ.API/TactIQ.API.csproj:12`

Build `NU1903` (high severity, GHSA-334f-vvp4-7g6p) xəbərdarlığı verir. Bu paket ASP.NET Core shared framework-ün içində artıq var — açıq `PackageReference` lazım deyil və köhnə versiyanı məcburi edir.

**Düzəliş:** Bu sətiri silin. Ümumiyyətlə paket versiyaları qarışıqdır (EF Core 9.0.11, Identity 9.0.20, InMemory 9.0.4, OpenApi 9.0.18) — `Directory.Packages.props` ilə Central Package Management-ə keçin və CI-da `dotnet list package --vulnerable` işlədin.

### Y7. Login/Register üçün brute-force qoruması yoxdur
**Fayllar:** `src/TactIQ.Infrastructure/Identity/AuthService.cs:38-45`, `src/TactIQ.API/Program.cs:87-112`

Rate limit yalnız qonaq endpoint-indədir. `CheckPasswordAsync` lockout saymır. Parol minimumu 6 simvoldur. Swagger açıq olduğu üçün endpoint hamıya görünür.

**Düzəliş:** `/api/auth/login` və `/register`-ə IP + e-poçt üzrə rate limit; `SignInManager.CheckPasswordSignInAsync(user, pwd, lockoutOnFailure: true)` istifadə edin.

---

## 🟡 Orta

### O1. Sezon həftəsi və transfer pəncərəsi səhv liqaya görə hesablanır
**Fayllar:** `src/TactIQ.Application/Seasons/SeasonService.cs:356-359`, `src/TactIQ.Application/Transfers/TransferService.cs:346-355`

Hər ikisi `Competitions.Where(League).Select(TeamCount).FirstOrDefaultAsync()` edir — `OrderBy` olmadan. Liqaların ölçüsü fərqlidir: İngiltərə və İspaniya 20 klub (38 həftə), Türkiyə 18 klub (34 həftə). PostgreSQL sıranı zəmanət vermir, ona görə pəncərənin açılıb-bağlanma həftəsi bəzən 34-ə, bəzən 38-ə görə hesablana bilər. Eyni məntiq iki yerdə təkrarlanır.

**Düzəliş:** Bir yerdə saxlayın (məs. `SeasonCalendar.LeagueLengthAsync`) və qaydanı açıq yazın — ən uzun liqa (`MaxAsync`) və ya menecerin öz liqası.

### O2. `simulate-week` həftə tamamlanmasa da sezonun həftəsini artırır
**Fayl:** `src/TactIQ.Application/Seasons/SeasonService.cs:285-335, 352-365`

`AdvanceSeasonWeekAsync` həmişə çağırılır, hətta:
- menecerin matçı gözləyirsə və onun liqası irəliləməyibsə;
- bütün liqalar artıq bitibsə.

Hər çağırışda `season.CurrentWeek++` olur və `TransferMarketRunner` AI transferlərini işlədir. Düyməni bir neçə dəfə basmaq transfer pəncərəsini və AI bazarını menecerin liqasından qabağa aparır. Tək liqa versiyası (`SimulateWeekAsync`) da hər liqa üçün ayrıca artırır — üç liqanı ayrı-ayrı oynamaq həftəni 3 dəfə artırır.

**Düzəliş:** Sezon həftəsini yalnız heç olmasa bir liqa həftəsi real tamamlananda artırın; ya da onu `max(competition.CurrentWeek)`-dən hesablayın.

### O3. Canlı matçda formasiya yoxlanmır — matç nəticəsi itə bilər
**Fayllar:** `src/TactIQ.API/Live/LiveMatchService.cs:87-88`, `src/TactIQ.Infrastructure/Persistence/AppDbContext.cs:207`

`ApplyFormation(request.Formation)` istənilən sətiri qəbul edir. `TeamTactics.Formation` sütunu `HasMaxLength(20)`-dir. 21+ simvollu dəyər göndərilsə, matç sonunda `PersistAsync` `DbUpdateException` atır; bu, fon döngəsində baş verir, yalnız log-a düşür və **matçın nəticəsi bazaya yazılmır**. Eyni şey `StartLiveRequest.Formation` üçün də keçərlidir.

**Düzəliş:** `FormationRules.IsKnown(formation)` yoxlaması həm `StartAsync`, həm `UpdateTacticsAsync`-də. Həmçinin qeyd: `ApplyFormation` yalnız mətni saxlayır, mühərrikin `MatchSide`-ına təsir etmir — bu qəsdəndirsə, UI bunu menecerə aydın göstərməlidir.

### O4. Sorğu DTO-larında validasiya yoxdur
**Fayllar:** `src/TactIQ.Application/Seasons/SeasonDtos.cs:5`, `src/TactIQ.Application/Transfers/TransferDtos.cs:73`, `src/TactIQ.Application/Live/LiveDtos.cs:12-15`

`CreateSeasonRequest.Name` boş, `null` və ya 120 simvoldan uzun ola bilər → `DbUpdateException` → 500. `GameMode`-a istənilən rəqəm (`99`) keçir. Heç bir DTO-da `[Required]`, `[StringLength]`, `[Range]` yoxdur.

**Düzəliş:** DataAnnotations və ya FluentValidation; enum-lar üçün `Enum.IsDefined` yoxlaması. `[ApiController]` atributu annotasiyaları avtomatik 400-ə çevirir.

### O5. 40 yerdə ingiliscə istifadəçi mətni
`CLAUDE.md` deyir: "All user-facing text is Azerbaijani". Amma:
- `SeasonService.cs:131, 143, 161, 164, 174, 186, 191, 294, 297` — "Only a Manager Mode season has a club to pick." və s.
- `LiveMatchService.cs:47, 50, 53, 278`, `LiveMatchSession.cs:132-160` (əvəzləmə xətaları), `CupService.cs:35, 145, 148, 186`.
- Bütün `KeyNotFoundException($"Season {seasonId} was not found.")` mesajları.
- **Matç hadisələri:** `AttackResolver.cs:53-116` ("scores for", "is booked", "goes down injured") və `LiveMatchSession.cs:176` ("replaces") — `EventFeed.tsx:63` və `GoalToast.tsx:35` bunları birbaşa ekrana çıxarır.
- `AuthService.cs:63` — `Describe`-ın default qolu Identity-nin ingiliscə mətnini qaytarır. `RequireDigit` və `RequireLowercase` default olaraq `true`-dur (`DependencyInjection.cs:31-37`-də söndürülməyib), ona görə "abcdef" parolu "Passwords must have at least one digit ('0'-'9')." mesajı verir.
- `ApiExceptionHandler`-dəki `Title`-lar ("Not found", "Invalid operation").

**Düzəliş:** Bütün mesajları bir yerə toplayın (`Messages.cs` və ya `.resx`). Hadisələr üçün daha yaxşısı: backend `Description` əvəzinə strukturlaşdırılmış məlumat (`EventType`, `PlayerName`, `AssistName`) göndərsin, mətni frontend qursun.

### O6. Testlər əsas riskli yerləri əhatə etmir
**Fayl:** `tests/TactIQ.Application.Tests/`

267 test əsasən saf qaydalar və hesablamalardır (bu, yaxşıdır). Amma:
- `SeasonService`, `CupService`, `CareerService`, `LiveMatchService`, `GuestService` üçün servis səviyyəsində test yoxdur.
- Testlər EF **InMemory** provider-i istifadə edir. InMemory `ExecuteUpdate`/`ExecuteDelete` dəstəkləmir (`GuestService` məhz bunlardan istifadə edir), FK, cascade, tranzaksiya və concurrency yoxlamır. Yəni bu testlər yuxarıdakı Y1 kimi problemləri heç vaxt tuta bilməz.
- API səviyyəsində test yoxdur — K1 kimi icazə xətaları bir `WebApplicationFactory` testi ilə dərhal tutulardı.
- Frontend-də heç bir test yoxdur. `CLAUDE.md`-də qeyd olunan "frontend cədvəlləri backend ilə eyni olmalıdır" qaydası heç nə ilə yoxlanmır.

**Düzəliş:**
- `Testcontainers.PostgreSql` ilə inteqrasiya testləri (Docker artıq var).
- `WebApplicationFactory<Program>` ilə API testləri: "B istifadəçisi A-nın sezonuna/matçına daxil ola bilməz" hər endpoint üçün.
- Mirror cədvəllər üçün: backend testi `FormationShape`/`RoleFitness`/`PitchZones`-u JSON-a yazsın, frontend (Vitest) testi `formations.ts`/`pitch.ts`-i həmin JSON ilə müqayisə etsin. Daha yaxşısı — frontend həmin JSON-u build zamanı generasiya etsin.

### O7. Performans: hər sorğuda bütün sezon yaddaşa yüklənir
**Fayl:** `src/TactIQ.Application/Seasons/SeasonService.cs`
- `GetStatisticsAsync` (413-440): bütün klubları + bütün oyunçuları + bütün oynanmış matçları + bütün hadisələri yükləyir. Mövsümün sonunda bu, minlərlə sətirdir və hər Statistika səhifəsi açılışında təkrarlanır.
- `GetHeadToHeadAsync` (456-461): iki klubun qarşılaşması üçün sezonun **bütün** matçlarını yükləyir. `Where(m => (m.HomeTeamId == a && m.AwayTeamId == b) || ...)` bazada filtrlənməlidir.
- `SearchAsync` (381-399): `Name.ToLower().Contains()` indeks istifadə edə bilmir; klublar üçün `Include(Players)` yalnız `TeamOverall` üçündür.
- `ListAsync` (105-107): hər sezon üçün ayrıca sorğu (N+1).

**Düzəliş:** Projeksiyalar (`Select` ilə DTO), DB tərəfində aqreqasiya; axtarış üçün `EF.Functions.ILike` + `pg_trgm` GIN indeksi. Pulsuz host-da CPU və yaddaş az olduğu üçün bu, istifadəçi artdıqca birinci problem olacaq.

### O8. JWT açarının uzunluğu startda yoxlanmır
**Fayl:** `src/TactIQ.API/Program.cs:33-39`

Yalnız boş olub-olmadığı yoxlanır. HMAC-SHA256 ən azı 32 bayt tələb edir; qısa açarla server başlayır, amma ilk login-də `IDX10720` ilə 500 verir. Yoxlamaya `Encoding.UTF8.GetByteCount(jwt.Key) < 32` əlavə edin — mövcud aydın xəta mesajı yanaşmasına uyğun olar.

---

## 🔵 Aşağı / Kod keyfiyyəti

| # | Yer | Qeyd |
|---|---|---|
| A1 | 6 controller-də `UserId` property | Eyni 2 sətir 6 dəfə təkrarlanır. `ClaimsPrincipalExtensions.RequireUserId()` və ya baza `ApiControllerBase`. |
| A2 | `SeasonsController.cs:24-28` | "Qonağın bir karyerası" qaydası controller-dədir və race-ə açıqdır (iki paralel `POST`). Servisə köçürün; DB səviyyəsində məhdudiyyət daha etibarlıdır. |
| A3 | `LiveMatchService.cs:20-21, 29` | Singleton servisdə `static` lüğətlər — `static`-ə ehtiyac yoxdur, testlərdə vəziyyət sızmasına səbəb olur. |
| A4 | `LiveMatchService.cs:97, 111, 121` | `_ = BroadcastAsync(...)` — xəta olsa heç yerdə görünmür. Ən azı `ContinueWith` ilə log edin. |
| A5 | `LiveMatchService` | Server restart olanda bütün canlı matçlar səssizcə itir. Sənədləşdirilib, amma frontend-də "matç tapılmadı, yenidən başla" vəziyyəti aydın göstərilməlidir. |
| A6 | `CupService.cs:157-187` | `PlayAllAsync` digər kodun stilindən fərqlənir (`== null`, trailing whitespace, ingiliscə mesaj), `CS8600` xəbərdarlığı verir (sətir 163), və `while (true)` döngəsində "irəliləyiş olmadısa dayan" qoruyucusu yoxdur — bir bug sonsuz döngə və 100% CPU deməkdir. `maxIterations` əlavə edin. |
| A7 | `TransferService.cs:62-77` | Eyni şərh iki dəfə bir az fərqli sözlərlə yazılıb. Birini silin. |
| A8 | `TransferService.cs:238-246` | AI-nın təklifini qəbul edəndə alıcı klubun **hazırkı** büdcəsi və heyət limiti (`WhyCannotBuy`) yenidən yoxlanmır — təklif həftələr əvvəl verilibsə AI klubun büdcəsi mənfiyə düşə bilər. |
| A9 | `MatchPlayer.cs:48` | `CS9124` xəbərdarlığı: primary constructor parametri həm sahəyə yazılır, həm də capture olunur — iki ayrı nüsxə yaranır. |
| A10 | `ApiExceptionHandler` | `ProblemDetails`-ə `traceId` əlavə edin ki, istifadəçi xətası log ilə əlaqələndirilsin. |
| A11 | `GuestOptions.TokenDays = 90` + `localStorage` | Qonaq tokeni 90 gün yaşayır və `localStorage`-dadır (XSS ilə oğurlana bilər). Hər sorğuda hesab yoxlandığı üçün risk məhduddur, amma registered istifadəçilər üçün refresh token + qısa access token daha düzgündür. |
| A12 | `frontend/src/pages/SquadPage.tsx:88-613` | Bir komponent 525 sətirdir. Drag-and-drop məntiqini `useLineupDrag` hook-una, sahə/ehtiyat/detal panellərini ayrı komponentlərə çıxarın. |
| A13 | `frontend/src/api/client.ts:15` | `Content-Type: application/json` GET və DELETE-də də göndərilir — zərərsizdir, amma lazımsızdır. |
| A14 | `web/` qovluğu | Vite şablonundan qalmış, heç yerdə istifadə olunmayan layihə. `frontend/` ilə qarışıqlıq yaradır — silin. |
| A15 | Kök qovluq | `test-season.ps1`, `PLAN.md`, `API.md` — hansının aktual olduğunu README-də göstərin və ya `docs/`-a köçürün. |
| A16 | Swagger production-da açıqdır | Qəsdən edildiyi şərhdə yazılıb. Bu halda heç olmasa Y7 (login rate limit) vacibləşir. |
| A17 | Git tarixçəsi | `fc21b87 "ackage the API…"`, `38cca92 "ring the frontend…"` — commit mesajlarının ilk hərfi itib (yəqin shell-də kopyalama zamanı). |
| A18 | CI yoxdur | `.github/workflows` yoxdur. `dotnet test`, `tsc -p tsconfig.app.json`, `eslint`, `npm run build` və `dotnet list package --vulnerable` hər push-da işləməlidir — `CLAUDE.md`-dəki "bare `tsc` heç nə yoxlamır" tələsini də avtomatik bağlayar. |

---

## Güclü tərəflər (saxlanmalı olanlar)

- **Təmiz arxitektura:** Application qatı Infrastructure-dan asılı deyil; `IAppDbContext` abstraksiyası testləri mümkün edir.
- **Saf qayda sinifləri:** `GuestRules`, `CupRules`, `TransferWindowRules`, `PlayerValuation`, `SquadLimits` — bazasız test olunur, oxumaq asandır.
- **Sahiblik yoxlaması REST-də ardıcıldır:** `EnsureSeasonAsync`/`OwnedSeasonAsync` hər servisdə `s.UserId == userId` şərti ilə işləyir (K1 yalnız canlı matça aiddir).
- **Şərhlər:** Demək olar ki, hər qeyri-aşkar qərarın səbəbi yazılıb (`PrizesPaid` niyə var, niyə `Id` EF-ə buraxılır, niyə RESTRICT FK və s.).
- **Konfiqurasiya:** Gizli dəyərlər repoda yoxdur, startda aydın xəta verilir, `.example` faylı var.
- **Docker:** Çoxmərhələli build, restore keşi, qeyri-root istifadəçi, `DOTNET_gcServer=0` kimi kiçik host üçün düşünülmüş seçimlər.
- **Canlı matç dizaynı:** `LiveMatchSession` daxili `Lock` ilə qorunur, eyni anda canlı matç sayı limitlənir, tərk edilmiş sessiyalar avtomatik bağlanır.
- **Frontend:** TanStack Query, `@/` alias, köhnə tick-lərin yeni vəziyyəti əzməməsi (`useLiveMatch.ts:25-30`), xəta mesajlarının Azərbaycanca xəritələnməsi.

---

## Tövsiyə olunan iş sırası

1. **Bu həftə (təhlükəsizlik və məlumat itkisi):** K1, K2, K3, Y4, Y6 — hər biri kiçik dəyişiklikdir, ən böyük riski bağlayır.
2. **Növbəti:** Y2 (öz istisna tipləri), Y3, Y5, Y7, O3, O4.
3. **Sonra:** Y1 (`xmin` + tranzaksiyalar) — daha geniş dəyişiklikdir, əvvəlcə Testcontainers ilə inteqrasiya testləri qurmaq məsləhətdir (O6), ki, dəyişikliyin heç nəyi sındırmadığı görünsün.
4. **Davamlı:** O5 (mətnlərin tərcüməsi), O7 (performans), A-cədvəli, CI (A18).
