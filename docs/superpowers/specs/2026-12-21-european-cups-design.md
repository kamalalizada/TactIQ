# Avropa kubokları: Çempionlar, Avropa və Konfrans liqaları

Tarix: 2026-12-21 · Qərarları verən: Kamal · Status: təsdiqlənib (2026-12-21)

## Məqsəd

Köhnə 16 klubluq, mövsümdən sonra oynanan "Champions League" kubokunun yerinə
UEFA-nın 2024-cü ildən bəri tətbiq etdiyi format gəlir. Üç turnir olur, üçü də
mövsüm ərzində, liqa turlarının arasında oynanılır. Beləliklə menecer
həftə ortası Avropa matçı ilə həftə sonu liqa matçı arasında heyəti bölmək
məcburiyyətində qalır.

## Kamalın qərarları

| Mövzu | Qərar |
|---|---|
| Format | Liqa mərhələsi: bütün klublar bir ümumi cədvəldə, hər klub fərqli rəqiblərlə oynayır. Sonra pley-off və iki oyunlu pley-off mərhələləri, final bir oyunluqdur |
| Klub sayı | Çempionlar Liqası (ÇL) 36, Avropa Liqası (AL) 24, Konfrans Liqası (KL) 16. Hər biri bir sabitdir; liqa sayı artanda 36 / 36 / 36-ya keçilir |
| Nə vaxt | Mövsüm ərzində. ÇL həftənin 2-ci və 3-cü günü, AL və KL isə 4-cü gün oynanılır. Liqa turu həftə sonudur |
| İlk mövsümdə kim gedir | Hər liqada klublar ilk 11-in orta reytinqinə (klubun gücünə) görə sıralanır |
| Sonrakı mövsümlər | Əvvəlki mövsümün final cədvəli |
| Yerlərin bölgüsü | İngiltərə, İspaniya, İtaliya, Almaniya: ÇL 1–5, AL 6–8, KL 9–10. Fransa, Portuqaliya, Niderland, Türkiyə: ÇL 1–4, AL 5–7, KL 8–9. Ölkə kuboku yoxdur |

## Turnirin quruluşu

**Liqa mərhələsi.** Klublar gücə görə 4 səbətə bölünür (ÇL üçün 4×9, AL üçün
4×6, KL üçün 4×4). Matç sayı belədir: ÇL və AL-da hər klub 8 oyun keçirir,
hər səbətdən 2 rəqiblə (biri evdə, biri səfərdə). KL-də hər klub 6 oyun
keçirir. Püşk aşağıdakı şərtlərə əməl edir:
- eyni ölkənin klubları bir-biri ilə oynamır;
- bir klubun eyni ölkədən ən çox 2 rəqibi olur;
- evdə və səfərdə oyunların sayı bərabərdir.

Püşk bütün matçları turlara bölür: hər turda hər klub bir dəfə oynayır.

**Cədvəl.** Qələbə 3, heç-heçə 1 xal verir. Xallar bərabər olanda
sıralama ardıcıllıqla qol fərqi, vurulan qollar və qələbələrin sayı ilə
müəyyən olunur. Bunlar da bərabərdirsə, klubun gücü həlledicidir.

**Pley-off mərhələləri.** Hər turnirin pley-off cədvəlinin ölçüsü var:
36 və 24 klubluq turnirlərdə 16, 16 klubluqda isə 8.

| | 36 və 24 klub | 16 klub (KL) |
|---|---|---|
| Birbaşa pley-off cədvəlinə | 1–8 (1/8 final) | 1–4 (1/4 final) |
| Pley-off (iki oyun) | 9–24: 9–16-cı yerlər 17–24-cülərlə | 5–12: 5–8-ci yerlər 9–12-cilərlə |
| Mübarizədən çıxır | 25–36 (24 klubluqda heç kim) | 13–16 |

Bundan sonra 1/8 final, 1/4 final və 1/2 final iki oyunludur, final bir
oyunluqdur. Bərabərlik olanda əlavə vaxt yoxdur, qalib penaltilərlə
müəyyən olunur; bunun üçün mövcud `TieOutcome` istifadə olunur.

## Təqvim

Bu, ən böyük dəyişiklikdir: oyuna **həftənin günləri** gəlir.

- Hər mövsüm həftəsində ardıcıllıq belədir: 2-ci gün ÇL (matçların yarısı),
  3-cü gün ÇL (qalan yarısı), 4-cü gün AL və KL, həftə sonu liqa turu.
- Avropa matçları təqvimdə sabit həftələrə düşür. Liqa mərhələsinin 8 turu
  mövsümün birinci yarısına yayılır. Pley-off, 1/8 final, 1/4 final və 1/2
  final ikinci yarıdadır. Final mövsümün son həftəsində oynanılır. 34 turluq
  liqalarda (18 klub) final həftəsi təqvimdə uyğun yerə çəkilir.
- **Yorğunluq günlük bərpa olunur.** İndi oyunçu həftədə 32 bal bərpa edir.
  Bu, iki matç arasındakı günlərin sayına görə hesablanan bərpa ilə əvəz
  olunur. Nəticədə 4-cü gün oynayıb həftə sonu yenə meydana çıxan klub
  daha yorğun olur, real futbolda olduğu kimi.
- "Həftəni oynat" düyməsi həmin həftənin bütün günlərini ardıcıllıqla
  oynadır. Menecerin klubunun Avropa matçı varsa, o matç da liqa matçı kimi
  canlı izlənilə bilir.

## Məlumat modeli

- `CompetitionKind`: `ChampionsLeague = 1` olduğu kimi qalır. Sona
  `EuropaLeague = 3` və `ConferenceLeague = 4` əlavə olunur. Enum-lar bazada
  rəqəm kimi saxlanılır, ona görə yeni dəyərlər yalnız sona yazılır.
- `CupRound`: sona `LeaguePhase` və `KnockoutPlayoff` əlavə olunur.
  `GroupStage` köhnə yaddaşlar (save-lər) üçün qalır.
- `Match`-ə `Day` (həftənin günü, 1–7) sahəsi əlavə olunur. Köhnə matçlar
  üçün dəyəri 6 olur (həftə sonu). Bunun üçün EF Core migrasiyası yazılır.
- Turnirin cədvəli matçlardan hesablanır, ayrıca cədvəl saxlanılmır.

## Hissələr

Hər hissə öz faylındadır və ayrıca test olunur:

1. `EuropeanAllocation`: hansı liqa hansı turnirə neçə klub göndərir və
   cədvəldən (və ya güc sıralamasından) qatılan klubları necə seçir.
2. `LeaguePhaseDraw`: səbətlər, rəqiblərin püşkü və matçların turlara
   bölünməsi.
3. `LeaguePhaseTable`: cədvəl və sıralama qaydaları.
4. `KnockoutBracket`: pley-off cütləri və mərhələdən-mərhələyə keçid.
5. `SeasonCalendar`: hansı həftənin hansı günü nəyin oynanıldığını
   müəyyən edir.
6. `EuropeService`: köhnə `CupService`-in yerinə gəlir və yuxarıdakı
   hissələri birləşdirir.
7. Mükafat pulu: hər mərhələ üçün ödəniş. Çempionlar Liqası ən çox ödəyir,
   AL onun təxminən 40%-ni, KL 20%-ni.
8. Frontend: kubok səhifəsi "Avropa" səhifəsinə çevrilir. Orada ÇL, AL və
   KL üçün ayrıca bölmələr olur, hər bölmədə:
   - 36 sətirlik cədvəl, keçid zonaları rənglə göstərilir;
   - tur-tur matçlar;
   - pley-off cədvəli.

   Bütün yazılar Azərbaycan dilindədir: "Çempionlar Liqası", "Avropa
   Liqası", "Konfrans Liqası", "Liqa mərhələsi", "Pley-off", "1/8 final",
   "1/4 final", "1/2 final", "Final".

## Köhnə yaddaşlar (save-lər)

Köhnə formatda başlamış kubok olduğu kimi oynanıb bitirilə bilər. Yeni
format həmin karyerada növbəti mövsümdən başlayır. Yeni mövsüm yaradanda
isə dərhal yeni format işləyir.

## Testlər

Aşağıdakılar üçün unit testlər yazılır:
- **Püşk:** hər klubun matç sayı düzgündür, ev və səfər oyunları bərabərdir,
  eyni ölkənin klubları qarşılaşmır, hər turda hər klub bir dəfə oynayır.
- **Bölgü:** ilk mövsümdə klublar gücə görə, sonra cədvələ görə seçilir;
  cəmi 36 / 24 / 16 klub olur.
- **Pley-off cütləri:** hər iki ölçüdə (16 və 8) düzgün qurulur.
- **Təqvim:** gün ardıcıllığı düzgündür.
- **Yorğunluq:** bərpa günlərin sayından asılıdır.

Bundan başqa bütöv bir mövsümün başdan-sona simulyasiyası yoxlanılır: üç
turnirin hər birinin bir qalibi olmalıdır.

## Bu işə daxil deyil

- Ölkə kubokları (FA Cup və s.).
- UEFA əmsalları. Yerlərin bölgüsü sabit cədvəldir.
- 36 / 36 / 36-ya keçid. Bu, yeni liqalar əlavə olunandan sonra bir sabitin
  dəyişdirilməsidir.
