# TactIQ genişlənmə: gedişat

Bu fayl fasiləsiz iş dövrünün qeydidir. Hər addımda nəyin edildiyi, testlərin nəticəsi və
commit mesajı burada yazılır. Commit-i Kamal edir.

## Növbə

1. [x] **Fransa, Niderland, Portuqaliya heyətləri.** `squads.json`-a yazıldı. Portuqaliya
   liqası Moreirense-yə görə gözləyir (aşağıdakı suala bax).
2. [ ] **Yeni liqalar (36 / 36 / 36 üçün).**
   - Şotlandiya: əlavə olundu.
   - Belçika: agent bitirir (Gent, Kortrijk, Westerlo).
   - Avstriya, İsveçrə, Danimarka: agent bitirir (Altach, Basel, Grasshoppers, Winterthur,
     FC Copenhagen, OB, Randers).
   - Polşa ESPN-də yoxdur, sonraya qaldı.

   Heyətlər yazılandan sonra hər liqa `SeasonService` və `PrizeMoney`-də qeydə alınacaq.
3. [x] **Avropa kubokları.** [Dizayn](specs/2026-12-21-european-cups-design.md) və
   [icra planı](plans/2026-12-21-european-cups.md). Planın 11 tapşırığının hamısı bitdi
   (aşağıdakı qeydə bax).
4. [ ] **Canlı yoxlama.** Brauzerdə yeni mövsüm yaradıb bir neçə həftə oynamaq: Avropa
   səhifəsi, idarə panelində Avropa matçı, canlı Avropa matçı.

## Kamal üçün suallar

- (yoxdur)

## Qeydlər

### 2026-12-21

**Liqaların qeydiyyatı.** Ligue 1, Eredivisie və Liga Portugal `SeasonService`-ə və
`PrizeMoney`-ə əlavə edildi. Heyətlər dolana qədər oyunda görünmürlər. Test: 268/268.

**Növbəti liqaların klub siyahıları** ESPN-dən götürüldü:

| Ölkə | Klub |
|---|---|
| Belçika | 18 |
| Şotlandiya | 12 |
| Avstriya | 12 |
| İsveçrə | 12 (ESPN hələ 2025 siyahısını verir, agent Wikipedia ilə yoxlayır) |
| Danimarka | 12 |

**Heyətlər `squads.json`-a yazıldı.** Mənbələr: Wikipedia (heyət), fut.gg (FC 27, yoxdursa
FC 26 reytinqi).

| Ölkə | Klub | Oyunçu | FC 26 reytinqli |
|---|---|---|---|
| Fransa | 18 | 453 | 35 |
| Niderland | 18 | 446 | 40 |
| Portuqaliya | 17 | 438 | 21 |

Portuqaliyanın 18-ci klubu Moreirense faylda oyunçusuz qeyd kimi durur. Faylda cəmi 150 klub
var.

**Heyətlərin necə qurulduğu:**
- Hər klubun formasiyası 8 formasiyadan ilk 11-i ən güclü olanıdır. İlk 11 hər mövqedə ən
  yüksək reytinqli oyunçudan ibarətdir.
- Klubun gücü ilk 11-in orta reytinqidir.
- Loqolar ESPN-dəndir.

**Bazar dəyərləri yazılmadı.** footballtransfers.com bütün agentlərə 403 qaytardı, bunu aşmağa
çalışmadıq. Dəyəri oyun formulası hesablayır.

**Ehtiyatda hər xəttin olması üçün** iki oyunçunun mövqeyi EA-nın alternativ mövqeyinə
dəyişdirildi:
- Sparta Rotterdam: Casper Terho, RM → RW
- Telstar: Nigel Ogidi Nwankwo, LB → LW

**Ölkə adları vahid formaya salındı.** EA adları faylda işlənən adlara çevrildi, məsələn
DR Congo → Congo DR, Türkiye → Turkey. Faylda eyni ölkənin iki adla yazıldığı hallar da
birləşdirildi:
- Ivory Coast → Cote d'Ivoire
- South Korea → Korea Republic
- Ireland → Republic of Ireland
- Cape Verde → Cape Verde Islands
- Netherlands Antilles → Curacao

**Yoxlanılan, amma dəyişdirilməyən:** PSG-nin Vitinha-sı ilə Genoa-nın Vitinha-sı fərqli
oyunçulardır. Heç kim başqa klubdan köçürülmədi.

**Testlər.** İki test yeniləndi:
- "Hazır liqa təklif olunur" testi indi hər ölkəni yoxlayır: liqa yalnız bütün klubları
  oynanıla bilən olanda təklif olunur.
- "Klub sayından çox komanda istənməsi" testi artıq sabit 99 rəqəmi əvəzinə klubların həqiqi
  sayından istifadə edir.

Nəticə: **268/268**.

**Commit mesajı:**

```
Add Ligue 1 and the Eredivisie, and Liga Portugal less one club

Fifty-three clubs from France, the Netherlands and Portugal join with
their 2026/27 first teams: squads and shirt numbers from Wikipedia, EA
FC 27 ratings or FC 26 where 27 has none, each club in the shape that
fields its strongest eleven. Moreirense is listed without players, so
Liga Portugal waits until its squad can be filled.

The three leagues are registered with the season and given prize
money. Nationalities now use one name each across the file, and two
tests read the club count instead of assuming it.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

### 2026-12-21 · Avropa kubokları

Köhnə, mövsümdən sonra oynanan 16 klubluq kubokun yerinə üç turnir gəldi: Çempionlar Liqası
(36), Avropa Liqası (24) və Konfrans Liqası (16). Üçü də mövsüm ərzində oynanılır.

**Necə işləyir:**
- Yeni mövsüm yaradılanda üç turnir dərhal püşkə atılır. İlk mövsümdə klublar ilk 11-in orta
  reytinqinə görə seçilir, sonrakı mövsümlərdə isə əvvəlki mövsümün cədvəlinə görə.
- Hər həftə "Həftəni oynat" düyməsi günləri ardıcıllıqla oynadır:
  - 2-ci və 3-cü gün: Çempionlar Liqası;
  - 4-cü gün: Avropa Liqası və Konfrans Liqası;
  - 6-cı gün: liqa turu.
- Liqa mərhələsinin turları 3, 5, ..., 17-ci həftələrdə oynanılır. Pley-off mərhələləri
  ikinci yarıdadır. Final mövsümün son həftəsində oynanılır: 38 turluq mövsümdə 38-ci,
  34 turluqda 34-cü həftədə.
- Püşkdə:
  - 4 səbət var;
  - eyni ölkənin klubları qarşılaşmır;
  - bir klubun eyni ölkədən ən çox 2 rəqibi olur;
  - hər turda hər klub bir dəfə oynayır.
- Bir liqa olmasa (indi Portuqaliya yoxdur), onun yerləri digər liqaların növbəti klublarına
  verilir. Paylama bu ardıcıllıqla gedir: İngiltərə, İspaniya, İtaliya, Almaniya və s.
  Nəticədə klub sayları yenə 36 / 24 / 16 olur.
- Yorğunluq günlük bərpa olunur. Həftəlik cəm təxminən əvvəlki kimidir (33 bal). Amma
  4-cü gün oynayıb 6-cı gün yenə oynayan klub cəmi 2 günlük bərpa alır.
- Mükafat pulu:
  - **Çempionlar Liqası:** köhnə kubokun rəqəmləri; liqa mərhələsi 15M, pley-off 5M.
  - **Avropa Liqası:** Çempionlar Liqası rəqəmlərinin 40%-i.
  - **Konfrans Liqası:** Çempionlar Liqası rəqəmlərinin 20%-i.
- Köhnə save-lərdə köhnə kubok olduğu kimi işləyir. Yeni format həmin karyerada növbəti
  mövsümdən başlayır.
- Canlı matç: həftənin daha erkən günündə oynanmamış matçın varsa, sonrakı matç canlı
  başlamır.

**Frontend:**
- Menyuda "Kubok" əvəzinə "Avropa" bölməsi var. Orada üç turnirin hər biri üçün:
  - cədvəl (keçid zonaları rənglə göstərilir);
  - turlar;
  - pley-off cədvəli.

  Köhnə save-də bu bölmə köhnə kubok səhifəsini açır.
- İdarə panelindəki "Matçını oyna" düyməsi indi həftənin ilk oynanmamış matçını göstərir, o
  cümlədən Avropa matçını.
- Köhnə kubok səhifəsində əvvəldən korlanmış yazılar düzəldildi (məsələn, "Kubok hÉ™lÉ™
  baÅŸlamayÄ±b"). İngilis dilində qalan yazılar da Azərbaycan dilinə çevrildi. Kubok
  mərhələlərinin adları da Azərbaycan dilindədir.

**Verilənlər bazası:** `Match.Day` sütunu üçün yeni migrasiya `AddMatchDay` yazıldı. Köhnə
matçlar üçün dəyəri 6-dır. API açılanda migrasiyanı özü tətbiq edir.

**Testlər.** 50 yeni test yazıldı. Bunlardan biri bütöv bir mövsümü başdan sona oynayır (təxminən
35 saniyə) və hər turnirdə bir qalib olduğunu yoxlayır. Nəticə: **318/318**.
`npx tsc -p tsconfig.app.json --noEmit` və `npm run build` xətasız keçir.

**Commit mesajı:**

```
Play three European competitions inside the season

The post-season sixteen-club cup gives way to the Champions League (36
clubs), the Europa League (24) and the Conference League (16), each a
single league-phase table followed by a play-off and two-legged
knockouts, with a one-off final in the season's last week.

They are drawn when a season starts, from each league's strongest
clubs, and at every rollover from the final tables. The draw seeds four
pots, keeps compatriots apart, allows no club more than two opponents
from one country, and splits the matches into rounds in which every
club plays once. A league missing from the save hands its places to the
next clubs in line, so the fields stay full.

Matches now carry a day of the week. The Champions League plays on days
2 and 3, the other two on day 4, the league on day 6, and condition
comes back by the day, so a club that plays midweek turns out tired at
the weekend. A live match waits until the manager's earlier match that
week is played. The Europa and Conference leagues pay 40% and 20% of
Champions League money.

A new Europe page shows each competition's table, matchdays and
bracket; older saves keep their cup, whose page had its garbled
Azerbaijani text repaired and its English labels translated.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

### 2026-12-21 · Kamalın cavabları: Moreirense, real UEFA yerləri, Şotlandiya

Kamal üç suala belə cavab verdi:
1. Moreirense-nin çatışmayan oyunçuları öz qaydamızla hesablansın.
2. Avropa yerləri real UEFA-dakı kimi olsun.
3. Yeni liqalar əlavə olunsun.

**Moreirense.** Üç oyunçu əlavə olundu:

| Oyunçu | Mövqe | Yaş | Reytinq |
|---|---|---|---|
| Aranha (Palmeiras-dan icarə) | GK | 21 | 67 |
| Kiko (Francisco Domingues) | LB | 24 | 67 |
| Leonardo Vonić | ST | 23 | 60 |

- **Qayda:** klubun həmin xətdəki oyunçularının orta reytinqi, çıx 4. 21–23 yaşlılar üçün əlavə
  1 xal, 21 yaşdan kiçiklər üçün 2 xal çıxılır. Göstəricilər (sürət, zərbə və s.) də eyni
  nisbətdə hesablanır.
- **Doğum tarixləri:** Aranha-nınkı soccerway-dən, Kiko və Vonić-inki Wikipedia-dan
  götürülüb.
- **Nəticə:** Moreirense-də 17 oyunçu və 2 qapıçı var. Liga Portugal artıq oyunda açılır.

**Avropa yerləri: real UEFA 2026/27 bölgüsü.** Mənbə 2026/27 Çempionlar, Avropa və Konfrans
liqalarının Wikipedia səhifələridir: 2025-ci ilin UEFA ölkə reytinqi və bölgü cədvəli.

| Ölkə (UEFA reytinqi) | ÇL | AL | KL |
|---|---|---|---|
| İngiltərə (1) | 5 | 2 | 1 |
| İtaliya (2) | 4 | 2 | 1 |
| İspaniya (3) | 5 | 2 | 1 |
| Almaniya (4) | 4 | 2 | 1 |
| Fransa (5) | 4 | 2 | 1 |
| Niderland (6) | 3 | 2 | 1 |
| Portuqaliya (7) | 2 | 2 | 1 |
| Belçika (8) | 2 | 2 | 1 |
| Türkiyə (10) | 2 | 2 | 1 |
| Avstriya (13) | 2 | 1 | 2 |
| Şotlandiya (14) | 2 | 1 | 2 |
| Danimarka (16) | 1 | 1 | 2 |
| İsveçrə (17) | 1 | 1 | 2 |

Cədvələ bir neçə uyğunlaşdırma etdim:
- **ÇL-də 5 yer.** İngiltərə və İspaniya 2026/27-də əlavə yer qazanıblar (UEFA bunu European
  Performance Spot adlandırır). Bu, ÇL-dəki 5-ci yerdir.
- **Kubok qalibləri yoxdur.** Oyunda ölkə kuboku olmadığı üçün kubok qalibinin yeri liqada
  növbəti yeri tutan kluba verilir.
- **Seçmə mərhələ yoxdur.** Seçmə mərhələyə düşən klub birbaşa liqa mərhələsinə keçir.
- **ÇL-də yer qalmayanda.** 13 liqa olanda ÇL-ə 37 klub düşür. Bu halda ən aşağı reytinqli
  ölkənin, İsveçrənin, çempionu Avropa Liqasına keçir, realda ÇL seçməsində uduzan klub kimi.
- **Klub sayı.** Oyunda 12 və ya daha çox liqa olanda AL və KL 36 kluba qalxır. Ondan az
  olanda 24 və 16 klub qalır.
- **Boş qalan yerlər.** Bunlar reytinq sırası ilə liqaların növbəti klublarına paylanır.
  Realda bu yerləri oyunda olmayan ölkələrin klubları tutur.

**Yeni liqaların qeydiyyatı:**
- Pro League (Belçika), Scottish Premiership, Austrian Bundesliga, Swiss Super League və
  Danish Superliga `SeasonService`-də qeydə alındı. Hər biri yalnız bütün klublarının heyəti
  hazır olanda açılır.
- Hər liqaya mükafat pulu təyin olundu. Qələbə üçün: Belçika €300K, Şotlandiya €250K, Avstriya
  və İsveçrə €200K, Danimarka €180K.

**Şotlandiya.** 12 klub əlavə olundu. Heyətlər Wikipedia-dan, reytinqlər FC 27-dən götürülüb,
FC 27-də olmayan oyunçular üçün FC 26-dan. "FYR Macedonia" adı faylda işlənən "North
Macedonia"-ya çevrildi.

**Testlər:** 321/321.

**Commit mesajı:**

```
Fill Moreirense, give Europe UEFA's real places, and add Scotland

Moreirense had too few rated players to field a side, which kept Liga
Portugal out of the game. Three of its squad now carry an estimated
rating: their line's club average less four, less one or two for
youth. Liga Portugal can be chosen for a season.

European places follow UEFA's 2026/27 access list from the 2025
association ranking, England and Spain with their extra Champions
League place. With no domestic cups a cup winner's place passes down
the table, and qualifiers go straight into the league phase. With
twelve leagues or more, the Europa and Conference leagues grow to
thirty-six clubs; places nobody in the save can fill go round the
leagues in ranking order.

Scotland's twelve clubs join with their 2026/27 squads, and Belgium,
Austria, Switzerland and Denmark are registered with prize money, to
open once their squads are in.

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```
