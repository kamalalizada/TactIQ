# Qərarlar jurnalı

Kamal 2026-12-23-də qərarları mənə həvalə etdi: "menden soruşmaq yerine özün qərar ver ...
sadece onu ayrı md de saxla men baxaram sonra lazım olsa deyərəm".

Bu faylda verdiyim hər ciddi məhsul və dizayn qərarı yazılır: nə qərar verildi, hansı
variantlar var idi, niyə bu seçildi və necə geri qaytarmaq olar. Bir qərarı dəyişmək
istəsən, nömrəsini de, məsələn "Q3-ü dəyiş".

Dəyişməyən qaydalar:
- git əmrlərini sən işlədirsən, commit və push etmirəm, deploy da etmirəm;
- Cloudflare-i yan keçmirəm, Transfermarkt-dan istifadə etmirəm;
- enum-lara yalnız sonuna dəyər əlavə olunur;
- istifadəçiyə görünən bütün mətn Azərbaycan dilindədir.

---

## Q1 — İşlərin sırası (2026-12-23)

**Qərar.** Bu ardıcıllıqla gedirəm:
1. **SignalR paketinin təhlükəsizlik xəbərdarlığı (NU1903).** Kiçik işdir, amma təhlükəsizlik
   məsələsidir, ona görə birinci gəlir.
2. **Ətraflı taktika:** presinq, temp, oyunun eni, müdafiə xəttinin hündürlüyü, ötürmə tərzi.
3. **Oyunçu formu və əhval-ruhiyyəsi.**
4. **Ölkə kubokları.**
5. **Kompüter klublarının transferləri.**
6. **Maaşlar, müqavilələr və idarə heyətinin hədəfləri.**

**Niyə.**
- 2 və 3 indicə qurulan mühərrikin (zonalar, reytinqlər) üstündə işləyir və hər matçda hiss
  olunur.
- 4-də kubok qalibi realdakı kimi Avropa Liqasına yer qazanacaq. İndi bu yer cədvəldə
  növbəti kluba verilir.
- 5 uzun karyeranı canlı saxlayır: liqalar hər il dəyişir.
- 6 ən böyük işdir və iqtisadiyyatı dəyişir. Sən "bunları sonra edərik" demişdin, ona görə
  sona saxladım.

**Geri qaytarmaq.** Sıranı dəyişmək istəsən, de. Hələ başlanmamış işlər sadəcə yer dəyişir.

---

## Q2 — Komanda tapşırıqları: dizayn (2026-12-23)

**Qərar.** Formasiya və oyun tərzindən əlavə beş tapşırıq olur. Hər birinin üç səviyyəsi var,
standart səviyyə ortadakıdır:

| Tapşırıq | Səviyyələr | Mühərrikə təsiri |
|---|---|---|
| Presinq | Aşağı / Orta / Yüksək | Yüksək presinq müdafiəni gücləndirir və topu tez geri qaytarır, amma oyunçular tez yorulur və fol çox olur |
| Temp | Yavaş / Normal / Sürətli | Sürətli tempdə hücum çox olur, amma fürsətlər pis olur, oyunçular yorulur, top daha tez itirilir |
| Oyunun eni | Dar / Normal / Geniş | Geniş oyunda hücumlar cinahlardan gedir, ötürmə çox olur. Dar oyunda hücumlar mərkəzdən gedir |
| Müdafiə xətti | Dərin / Normal / Yüksək | Yüksək xətt məsafəni sıxır, amma sürətli hücumçuya qarşı yaxşı fürsətlər verir. Dərin xətt fürsətləri pisləşdirir, amma rəqib topu çox saxlayır |
| Ötürmə | Qısa / Qarışıq / Birbaşa | Birbaşa oyunda topa sahiblik az olur, hücum güclü olur, amma fürsətlər natəmiz olur. Qısa oyunda əksinədir |

- **Standart tapşırıqlar heç nəyi dəyişmir.** Bütün səviyyələr ortada olanda mühərrik əvvəlki
  kimi işləyir, real futbola uyğunlaşdırılmış balans pozulmur.
- **Kompüter menecerləri də tapşırıq verir:**
  - güclü komanda yüksək presinq oynayır;
  - zəif komanda dərin xətt və aşağı presinq oynayır;
  - vingerləri olan komanda geniş, vingersiz komanda dar oynayır;
  - uduzanda tempi və presinqi artırır, öndə olanda tempi salıb xətti geri çəkir.
- **Saxlanma.** Tapşırıqlar klubda saxlanılır (ani oynanılan matçlarda da işləyir) və canlı
  matçda dəyişdirilə bilər.

**Variantlar.**
- Hər tapşırığa 5 səviyyə vermək. Daha incə olardı, amma oyunçu üçün fərq hiss olunmazdı.
- Yalnız canlı matçda tapşırıq vermək. Bu halda ani oynanılan matçlarda heç bir təsiri olmazdı.

**Niyə.** Hər tapşırığın həm qazancı, həm də bədəli var, ona görə doğru cavab rəqibdən və öz
heyətindən asılıdır. Məsələn, yüksək xətt yavaş hücumçulara qarşı yaxşıdır, sürətli
hücumçulara qarşı isə təhlükəlidir. Menecer oyununu maraqlı edən də budur.

**Geri qaytarmaq.** Təsirlərin gücü bir faylda, `Simulation/InstructionEffects.cs`-dədir.
Hamısını sıfırlamaq bir dəyişiklikdir.

---

## Q3 — Oyunçu formu və əhval-ruhiyyəsi: dizayn (2026-12-23)

**Qərar.** Hər oyunçunun iki yeni göstəricisi olur.

- **Form (1–10).** Son matç reytinqlərinin çəkili ortalamasıdır: hər yeni reytinq 30% çəki ilə
  əlavə olunur, yəni təxminən son 5 matçın izi qalır. Başlanğıc dəyər 6.5-dir. 10 dəqiqədən az
  oynayan oyunçunun reytinqi olmur və formu dəyişmir.
- **Əhval-ruhiyyə (0–100).** Başlanğıc dəyər 65-dir ("Normal"). Hər matçdan sonra dəyişir:
  - oynayan oyunçu: qələbə +3, məğlubiyyət −3, heç-heçə 0;
  - reytinqə görə: (reytinq − 6.5) × 4, məsələn 8.0 reytinq +6, 5.5 reytinq −4;
  - oynamayan, amma sağlam oyunçu: əsas heyətə layiq olan (klubun ən yaxşı 11-i, qapıçılarda
    ən yaxşısı) −4, rotasiya oyunçusu (12–18-ci) −1, qalanları 0;
  - hər həftə əhval-ruhiyyə 10% normal səviyyəyə (65) doğru qayıdır;
  - yeni mövsümdə form 6.5-ə sıfırlanır, əhval-ruhiyyə yarı yolla 65-ə yaxınlaşır.
- **Mühərrikə təsiri.** Oyunçunun bütün göstəriciləri (qapıçılıq da daxil) bu əmsala vurulur:
  `1 + (form − 6.5) × 0.02 + (əhval − 65) / 35 × 0.02`, 0.95–1.05 arasında məhdudlaşdırılır.
  Yəni ən yaxşı halda +5%, ən pis halda −5%. Komandanın günlük təsadüfi formu (±4) qalır.
- **Kompüter menecerləri.** Formu pis olan (5.9-dan aşağı) əsas heyət oyunçusunu, eyni mövqedə
  formu yaxşı olan (7.0 və yuxarı) və reytinqi çox da aşağı olmayan ehtiyatla əvəz edirlər.
- **Ekran.** Heyət səhifəsində hər oyunçunun formu (rəqəm və rəng) və əhval-ruhiyyəsi (söz:
  Çox pis / Pis / Normal / Yaxşı / Əla) görünür.

**Variantlar.**
- Formu son 5 matçın sadə ortalaması kimi saxlamaq. Bunun üçün hər oyunçuya reytinq siyahısı
  saxlamaq lazım olardı. Çəkili ortalama bir ədədlə eyni işi görür.
- Daha güclü təsir (±10%). Bu halda real futbola uyğunlaşdırılmış balans pozulardı və güclü
  klubların seriyaları çox uzanardı.
- Əhval-ruhiyyəyə maaş və müqavilə narazılığını da qatmaq. Bu, maaş sistemi ilə (6-cı iş)
  birlikdə ediləcək.

**Niyə.** Bu, menecerə real qərar verdirir: formdan düşmüş ulduzu oynatmaq, yoxsa formda olan
ehtiyatı? Ehtiyatda oturan ulduz da narazı qalır, ona görə rotasiyanın bir bədəli var. Təsir
kiçikdir (±5%), ona görə reytinq hələ də əsas amildir.

**Geri qaytarmaq.** Bütün rəqəmlər bir faylda, `Simulation/PlayerSpirit.cs`-dədir. Əmsalları
sıfırlasan, mühərrik əvvəlki kimi işləyər.

---

## Q4 — Ölkə kubokları: dizayn (2026-12-23)

**Qərar.** Hər liqanın öz kuboku olur. Kuboklara real adları verildi, liqa adlarında olduğu kimi
latın hərfləri ilə: FA Cup, Copa del Rey, Coppa Italia, DFB-Pokal, Coupe de France, KNVB Beker,
Taca de Portugal, Turkiye Kupasi, Belgian Cup, Scottish Cup, OFB Cup, Swiss Cup, DBU Pokalen.

- **İştirakçılar.** Yalnız həmin liqanın klubları iştirak edir, çünki oyunda aşağı liqalar yoxdur.
- **Format.** Hər tur tək oyundan ibarətdir, heç-heçədə penaltilər vurulur. Klub sayı 2-nin
  qüvvəti olmadıqda ən zəif klublar birinci turu oynayır, ən güclülər isə birbaşa növbəti tura
  keçir. Məsələn, 20 klub olanda 8 klub birinci turda 4 matç oynayır, 12 klub birbaşa 1/8
  finala keçir. Sonrakı turların püşkü hər tur bitəndə sərbəst atılır, FA Cup-da olduğu kimi.
- **Sıralama.** Birinci mövsümdə klublar gücünə görə, sonrakı mövsümlərdə ötən mövsümün
  cədvəlinə görə sıralanır.
- **Təqvim.** Matçlar həftənin 3-cü günündə, Avropa matçı olmayan həftələrdə keçirilir:
  birinci tur 4-cü həftə, 1/8 final 8-ci, 1/4 final 14-cü, 1/2 final 20-ci, final isə 37-ci
  həftədə, Avropa finallarından bir həftə əvvəl.
- **Avropa yeri.** Kubok qalibi ölkəsinin Avropa Liqasındakı birinci yerini tutur. Liqada
  Çempionlar Liqasına düşübsə, bu yer cədvəldə növbəti kluba keçir. Real UEFA qaydası belədir.
- **Mükafat.** Hər turu udmaq liqa çempionluğu mükafatının bir hissəsini ödəyir: birinci tur
  0.5%, 1/8 final 1%, 1/4 final 1.5%, 1/2 final 2.5%, final uduzana 3%, qaliba 8%. Kuboku
  qazanmaq çempionluğun təxminən səkkizdə biri qədər pul gətirir.

**Variantlar.**
- İki oyunlu turlar. Bu halda həftələr dolardı, yorğunluq da çox artardı. Real kuboklar da
  əsasən tək oyunla keçirilir.
- Aşağı liqaların klublarını kuboka əlavə etmək. Bunun üçün yüzlərlə yeni klub və oyunçu
  lazım olardı.
- Bütün turlar üçün sabit cədvəl (bracket). Sərbəst püşk daha realdır və hər turu maraqlı edir.

**Niyə.** Kubok mövsümə həftə ortası ikinci hədəf qatır və yorğunluq ilə rotasiya qərarlarını
gücləndirir. Zəif klubun da Avropaya gedə biləcəyi bir yol yaranır. Artıq var olan
`DomesticCup` növü və penalti qaydaları istifadə olundu, verilənlər bazasında dəyişiklik
lazım olmadı.

**Geri qaytarmaq.** Kuboklar `DomesticCupService.CreateAll` ilə yaradılır: mövsümün
yaradılmasında və mövsüm keçidində bu iki çağırışı silsən, kuboklar olmaz. Avropa yeri
`cupWinners` parametri boş olanda əvvəlki kimi paylanır.

**Qeyd: sürət.** API vasitəsilə 13 liqa, Avropa və kuboklarla tam mövsüm kompüterimdə təxminən
8 dəqiqə çəkdi, yəni həftədə təxminən 13 saniyə. Pulsuz serverdə bu, daha yavaş ola bilər.
Bunu 5-ci işdən sonra ayrıca yoxlayacağam.

**Nəticə (2026-12-23).** Yoxladım və düzəltdim: həftə indi təxminən 1.7 saniyə çəkir, tam
mövsüm 8 dəqiqə əvəzinə 63 saniyə. Detallar: [worklog.md, bölmə 9](worklog.md).

---

## Q5 — Kompüter klublarının transferləri: dizayn (2026-12-23)

**Vəziyyət.** Kompüter klubları arasında transfer kodu artıq var idi, amma çox zəif işləyirdi:
- bütün oyunda açıq pəncərə həftəsinə cəmi 4 transfer düşürdü, yəni mövsümə təxminən 12;
- klub yalnız mövqedəki **ən yaxşı** oyunçusundan yaxşısını alırdı;
- alınan oyunçu heç vaxt ilk 11-ə düşmürdü, çünki kompüter klublarının ilk 11-i dəyişmirdi;
- qış pəncərəsinin vaxtı bazadan təsadüfi oxunan liqanın uzunluğuna görə hesablanırdı.

**Qərar.**
- **Hər klubun növbəsi var.** Hər "keçiddə" hər kompüter klubu bir dəfə hərəkət etmək şansı
  alır. Yay pəncərəsində 3 keçid olur və hər birində şans 60%-dir. Qışda hər həftə 1 keçid olur,
  şans 30%-dir. Bir klub bir pəncərədə ən çoxu 3 oyunçu alır.
- **Ehtiyaca görə alış**, bu ardıcıllıqla:
  1. minimumda qalan xətt üçün ehtiyat oyunçu;
  2. 32 yaşdan böyük əsas oyunçuya 28 yaşdan kiçik varis (40% ehtimalla);
  3. ilk 11-in ən zəif yerinə ondan ən azı 2 xal yaxşı oyunçu.
- **Seçim.** Uyğun və büdcəyə sığan ən yaxşı 3 oyunçudan biri təsadüfi seçilir ki, bütün
  klublar eyni oyunçunun dalınca getməsin.
- **Real məhdudiyyətlər:**
  - kompüter klubu ulduzunu başqa kompüter kluba satmır; ulduzu yalnız menecerin təklifi
    ala bilər;
  - əsas heyət oyunçusu özündən xeyli zəif (ilk 11-in ortalaması 3 xaldan çox aşağı) kluba
    keçmir, ehtiyat oyunçu isə keçə bilər;
  - bu pəncərədə keçmiş oyunçu yenidən satılmır.
- **İlk 11.** Transferdən sonra həm alan, həm satan kompüter klubu ilk 11-ni yenidən seçir
  (`ElevenPicker`): hər yer o rolda ən dəyərli oyunçuya verilir.
- **Yeni save-in ilk yayında** kompüter klubları arasında transfer olmur, çünki heyətlər bu
  yayın real heyətləridir və real transferlər artıq olub. Qış pəncərəsi isə birinci mövsümdə də
  işləyir.
- **Pəncərənin vaxtı** ən uzun liqaya görə hesablanır, Avropa və kuboklarda olduğu kimi. 38
  həftəlik mövsümdə qış pəncərəsi 19–20-ci həftələrdədir.

**Nəticə (13 liqa, 216 klub, real heyətlər):** yayda təxminən 360, qışda 120 transfer olur.
216 klubdan təxminən 200-ü ən azı bir oyunçu alır. Alan klubların ilk 11 ortalaması təxminən 0.6
xal artır. Ən bahalı transferlər 100–150 mln avro arasındadır və bərabər səviyyəli klublar
arasında olur: Chelsea → Man Utd, Bayern → Liverpool. Yay pəncərəsinin hesablanması 1.5
saniyə çəkir.

**Variantlar.**
- Sərbəst oyunçular (müqaviləsi bitmiş) bazarı. Müqavilə sistemi olmadığı üçün bunu 6-cı
  işə saxladım.
- Kompüter klublarının ulduzlarını da satması. Bu halda hər pəncərədə 200 mln avroluq
  transferlər çox olurdu və liqalar çox tez qarışırdı.

**Geri qaytarmaq.** Rəqəmlər `TransferMarketRunner`-in başındakı sabitlərdə və
`AiTransferPolicy`-dədir (`NeedOf`, `IsKeyPlayer`, `WouldJoin`). İlk yay qaydasını silmək üçün
`DoBusinessBetweenClubsAsync`-in ilk sətrini silmək kifayətdir.

---

## Q6 — Maaşlar, müqavilələr və idarə heyəti: dizayn (2026-12-23)

**Vəziyyət.** Klubun pulu yalnız transfer və mükafatlarla dəyişirdi. Oyunçu saxlamağın heç bir
qiyməti yox idi, ona görə ən yaxşı strategiya bütün pulu ulduzlara xərcləmək idi. Menecerin də
heç bir hədəfi yox idi: nə qədər pis oynasa da, işini itirmirdi.

**Qərar.** İş üç hissədən ibarətdir və hər biri ayrıca işləyir.

### 1. Maaşlar və gəlir

- **Hər oyunçunun həftəlik maaşı var.** Maaş reytinqdən və liqadan asılıdır, bazar dəyərindən
  yox. Real futbolda da maaşı oyunçunun səviyyəsi və liqanın pulu müəyyən edir.
  - Formula: illik maaş = liqa əmsalı × €4 mln × e^((reytinq − 75) / 7), həftəlik = illik / 52.
  - Premier League-də: 65 reytinq ≈ €18 min/həftə, 75 ≈ €77 min, 85 ≈ €320 min, 90 ≈ €650 min.
  - Liqa əmsalları: İngiltərə 1.0, İspaniya 0.75, Almaniya və İtaliya 0.7, Fransa 0.6,
    Türkiyə 0.5, Portuqaliya və Niderland 0.35, Belçika 0.3, Şotlandiya, Avstriya və İsveçrə
    0.25, Danimarka 0.2.
  - 21 yaşa qədər gənclər ilk müqavilədə maaşın 60%-ni alır.
  - Ən aşağı maaş həftədə €1 000-dır.
- **Hər klubun həftəlik gəliri var:** bilet, sponsor və televiziya birlikdə. Oyun yaradılanda
  gəlir klubun maaş fondunun 110%-i qədər qoyulur. Yəni heyətini dəyişməyən klub kiçik
  mənfəətlə işləyir, mükafat pulları isə bunun üstünə gəlir.
- **Hər oynanılan həftə** klubun büdcəsinə gəlir əlavə olunur, maaşlar çıxılır.
- **Mövsüm sonunda gəlir dəyişir.** Klub gözləniləndən yuxarı yer tutsa gəlir artır, aşağı
  tutsa azalır, ən çoxu ±5%. "Gözlənilən yer" mövsümün əvvəlində liqadakı ilk 11 gücünə görə
  sıralamadır. Bu, zəif klubların hər il bir az da kasıblaşdığı spiral yaratmır: zəif klub
  sonuncu yeri tutanda gözləniləni etmiş olur.
- **Transfer artıq yalnız qonorar deyil.** Alınan oyunçunun maaşı da klubun hər həftəki
  balansına yazılır. Satış maaş fondunu boşaldır. Kompüter klubu yeni oyunçunun maaşı onun
  həftəlik balansını mənfiyə salacaqsa onu almır, büdcəsi bir mövsümlük maaşı ödəməyə
  çatmırsa.
- **Büdcə mənfiyə düşə bilər.** Onda klub transferdə heç kəsi ala bilmir.

### 2. Müqavilələr

- **Hər oyunçunun müqaviləsi var:** 1–5 il. Oyun yaradılanda müddət yaşa görə verilir:
  23 yaşa qədər 3–5 il, 24–29 yaş 2–4, 30–32 yaş 1–2, 33 yaş və yuxarı 1 il.
- **Mövsüm keçidində** hər müqavilədən bir il çıxılır.
- **Kompüter klubları** müqaviləsi bitən əsas oyunçularını və 29 yaşa qədər olanları yeniləyir,
  qalanlarını buraxır.
- **Menecer** müqaviləsinin son ilində olan oyunçuları mövsüm ərzində yeniləməlidir. Bunu
  etməsə, oyunçu mövsüm sonunda pulsuz gedir.
  - Yeniləyəndə oyunçu yeni maaş istəyir: formula üzrə maaş, əhvalı 50-dən aşağıdırsa +15%.
  - Əhvalı 35-dən aşağı olan oyunçu ümumiyyətlə yeniləmək istəmir. Bu, əhval-ruhiyyəni
    müqaviləyə bağlayır: oynatmadığın ulduzu saxlaya bilməzsən.
  - 34 yaş və yuxarı oyunçu yalnız 1 illik müqavilə imzalayır.
- **Buraxılan oyunçu** o xəttdə ən çox ehtiyacı olan və səviyyəsinə uyğun kompüter klubuna
  pulsuz keçir. Transfer tarixçəsində qonorarı 0 olan transfer kimi görünür. Uyğun klub
  tapılmasa, oyunçu karyerasını bitirir.
- **Transferlə gələn oyunçu** yeni klubu ilə yeni müqavilə imzalayır. Müddət yaşa görə
  verilir, maaş isə yeni klubun liqasına görə hesablanır.

### 3. İdarə heyəti (yalnız menecer rejimində)

- **Mövsüm hədəfi.** Hər mövsümün əvvəlində idarə heyəti klubun gözlənilən yerinə görə hədəf
  qoyur:
  - gözlənilən 1-ci yer → çempion olmaq;
  - 2–4 → ilk dördlükdə bitirmək;
  - 5-ci yerdən cədvəlin ortasına qədər → cədvəlin yuxarı yarısında bitirmək;
  - qalanları → son üç yerdən yuxarıda bitirmək.
- **Etimad (0–100).** Yeni klubda 60-dan başlayır.
  - 8-ci həftədən sonra hər liqa turundan sonra dəyişir: hədəfin içindəsənsə +1, hədəfdən
    kənardasansa geridə qaldığın yer sayına görə −1, −2 və ya −3.
  - Büdcə mənfidədirsə, hər həftə əlavə −2.
  - Mövsümün sonunda hədəfə çatmaq +15, çatmamaq −20 verir.
- **İşdən çıxarılma.** Etimad 0-a düşəndə və ya mövsüm sonunda 20-dən aşağı olanda menecer işdən
  çıxarılır. O, save-i itirmir: yeni klub seçir və etimad 60-dan yenidən başlayır.
- **Allah rejimində** idarə heyəti yoxdur, amma maaşlar və müqavilələr bütün dünyada işləyir.

**Variantlar.**
- Sərbəst oyunçular bazarı (klubu olmayan oyunçular siyahısı). Bunun üçün oyunçunun klubsuz
  qala bilməsi lazımdır, yəni verilənlər bazasında böyük dəyişiklik. Buraxılan oyunçunun
  birbaşa kompüter klubuna keçməsi eyni effekti daha sadə verir.
- Maaşı bazar dəyərindən hesablamaq. Bazar dəyəri yaşdan çox asılıdır: 19 yaşlı istedad
  dəyərli olur, amma az maaş alır. Ona görə reytinq daha düzgündür.
- Kubok və Avropa hədəfləri. Sonraya saxladım, çünki liqa hədəfi kifayət qədər aydındır.

**Geri qaytarmaq.** Rəqəmlər `Finances/Wages.cs`, `Finances/Contracts.cs` və `Careers/Board.cs`
fayllarının başındakı sabitlərdədir.

## Q7 — Növbəti iş: xəbər lenti (2026-12-23)

**Qərar.** Q1 siyahısı bitdi. Növbəti iş xəbər lentidir. Səbəb: maaşlar, idarə heyəti, zədələr,
transferlər, kuboklar və Avropa artıq işləyir, amma menecer onların çoxunu yalnız ayrı-ayrı
səhifələrə baxanda görür. Xəbər lenti hər həftə nə baş verdiyini bir yerdə göstərir.

Bundan sonrakı sıra (dəyişə bilər):
1. Xəbər lenti.
2. Zədələrin növü və yorğunluqdan asılı riski.
3. İcarə.
4. Skautinq.

**Dizayn.**
- **Nə yazılır.** Hər həftənin sonunda:
  - menecerin klubunda zədələr və qırmızı vərəqə cəzaları;
  - menecerin klubunun alışları və satışları, onun oyunçularına gələn təkliflər;
  - dünyada €40M və daha baha transferlər;
  - qış pəncərəsinin açılması və bağlanması; pəncərə açılanda müqaviləsi bu mövsüm bitən
    oyunçuların sayı;
  - idarə heyətinin etimadı 40-dan və 20-dən aşağı düşəndə xəbərdarlıq, 75-dən yuxarı qalxanda
    təriflə; işdən çıxarılma;
  - liqanın, ölkə kubokunun və Avropa kubokunun qalibi müəyyən olunan həftə.
- **Mövsüm keçidində:** idarə heyətinin qərarı və yeni hədəf, klubdan müqaviləsi bitib gedənlər
  və futbolu bitirənlər.
- **Allah rejimində** yalnız dünya xəbərləri (qaliblər, baha transferlər) yazılır.
- **Saxlanma.** Hər save-də ən çoxu 300 xəbər qalır, köhnələr silinir. Bir xəbər təxminən
  200 baytdır, yəni save başına ~60 KB.
- **Oxunmamış xəbərlər** menyuda rəqəmlə göstərilir. Xəbərlər səhifəsi açılanda hamısı oxunmuş olur.
- **Matç nəticələri yazılmır**, çünki idarə panelində onsuz da görünür və lenti doldurardı.

**Variantlar.**
- Oyunçuların narazılığı haqqında xəbərlər (əhval 35-dən aşağı). Sonraya saxladım: əvvəlcə
  əsas hadisələrin lentdə necə göründüyünə baxmaq istəyirəm.
- Menecerin cavab verə bildiyi məktublar (məsələn, idarə heyətinə və ya oyunçuya cavab). Bu
  ayrıca böyük işdir və cavabların nəyə təsir etdiyini də düşünmək lazımdır.

**Əlavə: kubok idarə heyəti üçün də sayılır (2026-12-23).** Yoxlamada Spurs Avropa Liqasını
qazandığı həftə menecer işdən çıxarıldı, çünki idarə heyəti yalnız liqa cədvəlinə baxırdı.
İndi kubok qazanılan həftə etimad əvvəlcə artır, sonra cədvələ görə dəyişir:
Çempionlar Liqası +30, Avropa Liqası +25, Konfrans Liqası +20, ölkə kuboku +15
(`Careers/Board.cs`, `TrophyBonus`). Mövsüm hədəfi əvvəlki kimi liqadan qoyulur.

**Əlavə: yay fasiləsi (2026-12-23).** Yoxlamada gördüm ki, mövsüm keçidində oyunçuların
kondisiyası, sarı vərəqələri və zədələri yeni mövsümə keçir. Yeni mövsüm 40 kondisiyalı
oyunçularla başlayırdı. İndi yayda hər kəs dincəlir (kondisiya 100), sarı vərəqələr silinir,
zədələr sağalır. Qırmızı vərəqə cəzası realdakı kimi qalır və növbəti mövsümdə çəkilir
(`SeasonRollover.AgeEveryone`).

## Q8 — Zədələrin növü və yorğunluq riski: dizayn (2026-12-23)

**İndi necədir.** Zədə yalnız foldan yaranır (hər folda 0.6%), matçda təxminən 0.13 zədə olur.
Bütün zədələr eynidir: 1–4 həftə. Yorğunluğun zədəyə təsiri yoxdur, ona görə oyunçuları
növbə ilə oynatmağın yeganə səbəbi onların zəifləməsidir.

**Qərar.**
- **Növlər** (`Domain/Enums/InjuryKind.cs`, yalnız sona əlavə olunur) və sağalma müddəti, həftə ilə:
  - zərbə: 1–2;
  - əzələ zədəsi: 2–5;
  - bağ zədəsi: 5–12;
  - sınıq: 8–16.
- **Foldan gələn zədə** çox vaxt zərbədir: zərbə 55%, əzələ 15%, bağ 20%, sınıq 10%.
- **Yorğunluqdan gələn zədə** (təmassız): meydandakı hər oyunçu üçün hər dəqiqə kiçik bir şans
  yoxlanılır. Şans gücü 70-dən aşağı düşdükcə artır, 40-da 4 dəfə çox olur. Belə zədələrin
  75%-i əzələ zədəsidir, 15%-i bağ, 10%-i zərbə.
  - Tam dincəlmiş komanda üçün matçda təxminən 0.07 belə zədə gözlənilir, yəni bütün zədələr
    birlikdə təxminən 0.2 olur. Kondisiyası aşağı olan oyunçu ilə başlayan komandada bu rəqəm
    xeyli artır.
- **Qayıdış.** Zədədən qayıdan oyunçunun formu 6.0-dan yuxarı olmur (normal 6.5-dir): o,
  oyun ritmini itirib.
- **Yay** 8 həftəlik sağalma sayılır. Uzun zədə (məsələn, 14 həftəlik sınıq) yeni mövsümə
  qalan həftələri ilə keçir. Bu, Q7-dəki "yayda zədələr sağalır" qaydasını dəqiqləşdirir.
- **Ekran.** Heyət səhifəsində, idarə panelində və xəbərlərdə zədənin növü yazılır.

**Variantlar.**
- Zədə riskini oyunçunun yaşından və keçmiş zədələrindən asılı etmək. Bunu sonraya saxladım:
  əvvəlcə yorğunluğun təsirini görmək istəyirəm.
- Tibb heyəti və ya sağalmanı sürətləndirən xərclər. Bu, maliyyə sisteminə yeni bir xərc
  qatır, ayrıca iş tələb edir.

**Əlavə: zədə tezliyi (2026-12-23).** Real bazada tam mövsüm oynayanda matç başına cəmi 0.13
zədə çıxdı və istənilən anda oyunçuların yalnız 1.5%-i zədəli idi. Top liqalarda oyunda
alınan, oyunçunu matçdan kənarda qoyan zədələr matç başına təxminən 0.4-dür. Ona görə:
- fol zamanı zədə ehtimalı 0.006-dan 0.012-yə (`EngineConstants.InjuryChancePerFoul`),
- yorğunluqdan zədə 0.000022-dən 0.00005-ə qaldırıldı (`InjuryRules.StrainChancePerMinute`).
İndi matç başına 0.33 zədə var, istənilən anda oyunçuların təxminən 3.4%-i zədəlidir. Realda
bu pay daha yüksəkdir (10%-ə yaxın), amma fərqin çoxu məşqdə alınan zədələrdir. Məşqi
modelləşdirmirik, ona görə o fərqi süni şəkildə bağlamadım.

## Q9 — İcarə (2026-12-23)

**Sual.** Gənc oyunçunu başqa kluba icarəyə vermək və başqa klubdan oyunçu götürmək necə
işləsin ki, bunun real faydası olsun?

**Qərar.**
- **Kim icarəyə gedə bilər.** Yalnız 23 yaşa qədər oyunçu, və yalnız klubun əsas heyətində
  olmayan (ehtiyat) oyunçu. Kompüter klubu ulduzunu və ya əsas oyunçusunu icarəyə vermir.
- **Müddət.** İcarə mövsümün sonuna qədərdir. Mövsüm keçidində oyunçu öz klubuna qayıdır,
  sonra müqavilələr və inkişaf hesablanır. Yayda da, qışda da icarə yalnız transfer pəncərəsi
  açıq olanda mümkündür.
- **Pul.** İcarə haqqı yoxdur. Oyunçunun maaşını icarəyə götürən klub ödəyir.
- **Heyət həddi.** İcarədə olan oyunçular öz klubunun 32 nəfərlik həddinə daxildir
  (`Team.PlayersOnLoan`), ona görə qayıdanda klub həddi aşmır. Minimum hədlər isə yalnız
  klubda olan oyunçularla yoxlanılır.
- **Menecer icarəyə götürür.** Transfer bazarında "İcarəyə götür" düyməsi. Klub dərhal cavab
  verir: oyunçu ehtiyatdadırsa razılaşır, əsas heyətdədirsə rədd edir. Bazar əsas heyətdə olan
  gənclər üçün düyməni heç göstərmir (real bazada ilk yoxlamada siyahının başı Lamine Yamal kimi
  ulduzlarla dolu idi və hamısı rədd cavabı verirdi).
- **Menecer icarəyə verir.** Heyət səhifəsində "İcarəyə ver". Oyun onu əsas heyətdə oynaya
  biləcəyi ən güclü kompüter klubunu tapır, yəni onun reytinqi həmin klubun öz xəttindəki ən
  zəif əsas oyunçusundan aşağı deyil. Klub yalnız özündən zəif komandaya icarə verir (real
  futbolda da böyük klub gəncini rəqib nəhəngə yox, kiçik kluba göndərir). Belə klub yoxdursa,
  icarə alınmır.
- **Kompüter klubları da icarə edir.** Yay pəncərəsində hər kompüter klubu ən çoxu bir gənc
  ehtiyatını (21 yaşa qədər, reytinqi 60 və yuxarı) əsas heyətdə oynayacağı kluba verir.
- **Faydası: oynamaq gənci inkişaf etdirir.** Hər oyunçunun mövsümdə oynadığı matçlar
  sayılır (`Player.SeasonAppearances`). Mövsüm keçidində 23 yaşa qədər oyunçu:
  - 20 və daha çox matç oynayıbsa, inkişafına +1 əlavə olunur (reytinqi 84-dən aşağıdırsa);
  - 5-dən az matç oynayıbsa, inkişafından 1 çıxılır, amma reytinqi azalmır.
  Bu, icarəyə səbəb verir: ehtiyatda oturan gənc yerində sayır, icarədə oynayan böyüyür.
- **Xəbər və tarixçə.** İcarələr transfer tarixçəsində "İcarə" kimi yazılır, xəbər lentinə
  yeni növ `Loan` əlavə olunur, yayda icarədən qayıdanlar da yazılır.

**Variantlar.**
- İcarə haqqı və maaşın bölüşdürülməsi: realdır, amma bazarı xeyli mürəkkəbləşdirir və
  menecerə az şey verir. Sonraya saxladım.
- İcarəni vaxtından əvvəl geri çağırmaq və ya alma opsiyası: eyni səbəbdən sonraya.

**Bilinən məhdudiyyət.** Mövcud save-lərdə bu mövsümün matçları sayılmayıb, ona görə
miqrasiyadan sonrakı ilk mövsüm keçidində gənclərin bəziləri "az oynayıb" sayıla bilər.

**Əlavə: xəbər lentindəki boşluq (2026-12-23).** Yoxlamada görüldü ki, menecerin iki həftə
arasında etdiyi alış, satış və icarələr xəbər lentinə düşmürdü: onlar əvvəlki həftənin nömrəsi
ilə yazılır, lent isə yalnız yeni həftəyə baxırdı. İndi lent menecerin əvvəlki həftədəki öz
sövdələşmələrini də götürür. Müqaviləsi bitib pulsuz gedənlər buraya daxil deyil, onlar yay
xəbərlərində artıq var.

## Q10 — Skautinq (2026-12-23)

**Sual.** Transfer qərarı qumar yox, bilgi əsasında olsun: menecer hər oyunçunun dəqiq
reytinqini əvvəlcədən görməsin, onu öyrənmək üçün nəsə etsin.

**Qərar.**
- **Kim görünür.** Menecer rejimində dəqiq reytinqi bunlar üçün görür:
  - öz klubunun oyunçuları;
  - öz liqasındakı (öz ölkəsindəki) bütün klubların oyunçuları — onları hər həftə görür;
  - skautun hesabat verdiyi oyunçular.
  Qalan hamı üçün reytinq və göstəricilər **təxminidir**: hər oyunçu üçün sabit bir xəta ilə
  (reytinqdə ±4-ə qədər, göstəricilərdə ±6-ya qədər) göstərilir və "≈" işarəsi ilə yazılır.
  Xəta oyunçuya bağlıdır, səhifəni yeniləməklə dəyişmir. Tanrı rejimində duman yoxdur.
- **Harada.** Komanda siyahıları və komanda səhifəsi, transfer bazarı, axtarış, göndərilən
  təkliflər. Canlı matçda rəqibin heyəti dəqiq görünür: matçda oyunçunu öz gözünlə görürsən.
  Bazar dəyəri ictimai məlumatdır, o dəyişmir.
- **Skaut göndərmək.** Bazarda "Skaut göndər" düyməsi. Hər hesabat €100K-dır və növbəti
  həftədən sonra hazır olur. Eyni anda ən çoxu 3 hesabat gözləyə bilər (skaut heyəti
  kiçikdir). Hazır hesabat save boyu qüvvədədir: skaut oyunçunu tanıyır, sonrakı illərdə də
  dəqiq reytinq görünür.
- **Xəbər.** Hesabat hazır olanda xəbər lentində "Skaut hesabatı: X" yazılır, dəqiq reytinqlə.
- **Bazarda sıralama və filtr** göstərilən (təxmini) reytinqlə işləyir, ki siyahının sırası
  dəqiq reytinqi açmasın.
- **Kompüter klubları və mühərrik** dəqiq reytinqlə işləyir; duman yalnız menecerin ekranıdır.

**Variantlar.**
- Hər oyunçuya gizli "potensial" əlavə edib skautun onu açması: daha dərin, amma inkişaf
  sistemini dəyişir. Sonraya saxladım.
- Skautları işə götürmək, maaş vermək, bölgələrə göndərmək: menecer oyununun özüdür, amma
  ilk addım üçün çoxdur.

## Q11 — Növbəti siyahı və birinci iş: tarix və kuboklar (2026-12-23)

**Siyahı** (Q7 bitdi; sıra ilə):
1. **Tarix və kuboklar** — hər ilin çempionları, kubok qalibləri, bombardirlər; menecerin kubok
   vitrini.
2. **Mövsüm mükafatları** — liqanın ən yaxşı oyunçusu və ən yaxşı gənci (orta matç reytinqi ilə).
3. **İkinci liqalar, yüksəlmə və düşmə** — böyük məlumat işi (yüzlərlə klub), ona görə sonda.

**Qərar (1).**
- Mövsüm keçidində hər liqa üçün çempionla yanaşı **bombardir** yazılır (oyunçu, klub, qol;
  yalnız liqa matçları, öz qapısına qol sayılmır). Bərabərlikdə daha çox məhsuldar ötürməsi
  olan, sonra əlifba sırası.
- Hər **kubok** (ölkə kubokları, Çempionlar, Avropa və Konfrans liqaları) üçün də qalib və
  kubokun bombardiri yazılır.
- **"Tarix" səhifəsi:** hər turnirin illərə görə qalibləri və bombardirləri; menecerin klubunun
  qələbələri vurğulanır.
- **Karyera səhifəsi:** menecerin klubunun qazandığı bütün kuboklar (liqa və kuboklar) vitrin
  kimi. Karyera cədvəli əvvəlki kimi yalnız liqanı göstərir.
- **Yay xəbəri:** menecerin liqasının bombardiri.
- Mövcud save-lərin keçmiş illəri üçün bombardir və kubok qalibləri yoxdur: o illər oynanılanda
  bu məlumat yazılmırdı.

**Qərar (2): mövsüm mükafatları** (2026-12-23).
- Hər liqada mövsüm keçidində iki mükafat verilir: **mövsümün oyunçusu** və **ən yaxşı gənc**
  (mövsümün sonunda 21 yaş və ya kiçik).
- Ölçü: liqa matçlarındakı orta matç reytinqi. Namizəd olmaq üçün liqa turlarının ən azı yarısında
  reytinq almaq lazımdır, ona görə bir-iki parlaq matç kifayət etmir. Bərabərlikdə daha çox matç
  oynayan, sonra ad.
- Mükafatlar tarixə (`SeasonRecord`) yazılır, "Tarix" və karyera səhifələrində görünür. Menecerin
  liqasının qalibləri yay xəbərində elan olunur, qalib menecerin öz oyunçusudursa xəbər bunu deyir.
- Mükafatın oyuna təsiri yoxdur: reytinqə, dəyərə və ya əhvala heç nə əlavə etmir. Səbəb: reytinq
  onsuz da formu və əhvalı formalaşdırır, əlavə bonus eyni şeyi iki dəfə saymaq olardı.
- Matç statistikası saxlanmayan köhnə matçlar (statistikadan əvvəl oynanılanlar) sayılmır.

**Qərar (3): ikinci liqalar, yüksəlmə və düşmə** (2026-12-23).
- **Hansı liqalar.** EA FC-nin reytinq verdiyi beş ikinci liqa: Championship (İngiltərə, 24 klub),
  2. Bundesliga (Almaniya, 18), Segunda Division (İspaniya, 22), Serie B (İtaliya, 20), Ligue 2
  (Fransa, 18). Cəmi 102 klub. Heyətlər 2026/27 Wikipedia səhifələrindən götürülür, reytinqlər
  əvvəlki kimi fut.gg-dən (FC 27, yoxdursa FC 26). Qalan 8 ölkənin ikinci liqası EA-da yoxdur.
  Orada oyunçuların hamısını özümüz uydurmalı olardıq, ona görə bu ölkələrdə hələlik düşmə yoxdur.
- **Yüksəlmə və düşmə.** Hər ölkədə birinci liqanın son 3 klubu düşür, ikinci liqanın ilk 3 klubu
  yüksəlir. Pley-off-lar (İngiltərə, İspaniya, İtaliya, Almaniya və Fransada var) hələlik
  modelləşdirilmir: 3-cü yer birbaşa yüksəlir. Bu sadələşdirmədir, sonra əlavə etmək olar.
  B komandaları (məsələn Real Sociedad B) yüksələ bilməz, onların yerinə növbəti klub qalxır.
- **Təqvim.** Mövsüm ən uzun liqanın uzunluğundadır (Championship: 46 tur). Hazırda da 18 klublu
  liqalar (34 tur) 38 turluqlardan tez bitir, yəni bu, mövcud qaydanın davamıdır. Birinci liqalar
  38-ci həftədə bitir, Avropa və kubok finalları mövsümün son həftəsindədir. Turları bütün mövsümə
  bərabər yaymaq sonrakı təkmilləşdirmədir.
- **Avropa.** Avropa yerləri yalnız birinci liqanın cədvəlindən verilir. İkinci liqa klubu ölkə
  kubokunu qazansa, realdakı kimi kubokun Avropa Liqası yerini alır.
- **Kuboklar.** Ölkə kubokunda ikinci liqa klubları da oynayır (realdakı kimi). 32-dən çox klub
  olan kuboklar üçün yeni tur əlavə olunur: `CupRound.RoundOf32`.
- **İqtisadiyyat.** İkinci liqanın maaş əmsalı birinci liqanınkının 30%-i, mükafat pulu 15%-i.
  Klubun həftəlik gəliri əvvəlki kimi başlanğıc maaş fondundan hesablanır.
- **İdarə heyəti.** İkinci liqada gözlənilən yeri ilk 3 olan kluba yeni hədəf verilir:
  `BoardGoal.Promotion` (3-cü yer və ya yuxarı). Digər klublara cədvəlin yuxarı yarısı hədəfi
  verilir.
- **Menecer** ikinci liqa klubunu da seçə bilər. Yüksəlmə və düşmə mövsüm keçidində olur və yay
  xəbərində elan edilir.
- **Məlumatın mənbəyi** (verilənlər yığılandan sonra əlavə olundu). Bazar dəyərləri
  footballtransfers.com-dan götürülmədi: sayt indi bütün avtomatik sorğuları Cloudflare ilə
  bloklayır və onu aşmırıq. İkinci liqa oyunçularının dəyərini oyunun formulası (reytinq və yaş)
  hesablayır. Oynanıla bilməyən 9 klubda (Celta Fortuna, Sabadell, Eldense, Real Sociedad B,
  Tenerife, Ascoli, Benevento, Sampdoria, Südtirol) öz reytinq qaydamız 18 oyunçuya tətbiq olundu: xəttin ortalaması
  − 4, gənclərə yaşa görə −1/−2. İcarədəki oyunçu oynadığı klubda sayılır (Tim Oermann
  Leverkusen-dən Wolfsburg-a). Həm əsas komandanın, həm B komandasının heyətində nömrə ilə
  qeydiyyatda olan gənc əsas komandada saxlanılır (Celta-da Burcio və El-Abdellaoui, Real
  Sociedad-da Marchal).
- **Cədvəlin zonaları** (yoxlamada tapıldı). Cədvəldəki rəngli zonalar sabit idi: hər liqada
  ilk 2 yer "Çempionlar Liqası", son 2 yer "Düşmə". İndi onları server verir: Avropa yerləri
  ölkənin UEFA bölgüsündən, yüksəlmə ikinci liqanın ilk 3 yeri, düşmə isə yalnız altında liqa
  olan liqanın son 3 yeri. Yəni ikinci liqası olmayan Avstriya və ya Şotlandiyada düşmə zonası
  göstərilmir. Kubok qalibinin Avropa yerini dəyişməsi cədvəldə göstərilmir.

## Q12 — Növbəti siyahı və birinci iş: liqa turlarını mövsümə yaymaq (2026-12-23)

**Niyə.** İkinci liqalar mövsümü 46 həftəyə uzatdı (Championship). Birinci liqalar isə hələ də
ilk 34–38 həftədə oynayır. Avropa kuboklarının pley-off turları mövsümün uzunluğuna görə qurulur,
ona görə Çempionlar Liqasının yarımfinalı (42–43-cü həftələr) və finalı (46) liqa bitəndən
sonraya düşür. Premier League-də oynayan menecer son 8 həftədə yalnız Avropa matçı oynayır və ya
heç nə oynamır. Bunu yoxlamada gördüm, real futbolda belə olmur.

**Siyahı** (sıra ilə):
1. **Liqa turlarını mövsümə yaymaq.** Hər liqanın turları 46 həftəyə bərabər paylanır, aradakı
   boş həftələr milli komanda fasilələri kimi olur. Bütün liqalar mövsümün son həftəsində bitir.
2. **Yüksəlmə pley-off-u.** İkinci liqada 3–6-cı yerlər pley-off oynayır, qalib üçüncü yüksələn
   klub olur. Bu, Q11 (3)-də qəbul etdiyimiz sadələşdirməni aradan qaldırır.
3. **Mövsümün sürəti.** 18 liqa ilə bir mövsüm ~105 saniyə çəkir. Ölçüb ən yavaş hissəni
   sürətləndirmək.

**Qərar (1).**
- `R` turlu liqanın `r`-ci turu bu həftədə oynanılır: `1 + round((r − 1) · (L − 1) / (R − 1))`.
  Burada `L` mövsümün uzunluğudur. Yəni birinci tur 1-ci həftədə, sonuncu tur son həftədə olur,
  boş həftələr isə bərabər yayılır. 46 turlu Championship-də boş həftə yoxdur.
- Ölkə kuboku və Avropa matçları öz günlərində qalır (3, 2–4). Liqanın boş həftəsində də
  oynanıla bilərlər.
- Cədvəl və təqvim səhifələri indiki kimi turları göstərir ("Tur 12 / 38"). Həftə nömrəsi
  ayrıca göstərilir.
- Köhnə save-lər: artıq yaradılmış təqvim dəyişmir, yeni yayılma növbəti mövsümdən başlayır.

**Qərar (2): yüksəlmə pley-off-u** (2026-12-23).
- İkinci liqanın ilk 2 klubu birbaşa yüksəlir. 3–6-cı yerlər pley-off oynayır: yarımfinalda
  3-cü ilə 6-cı, 4-cü ilə 5-ci. Qalib üçüncü yüksələn klub olur. B komandası pley-off-a da
  düşmür, onun yerini növbəti klub tutur.
- Bütün matçlar tək oyunludur, yüksək yerdə bitirən klubun meydanında keçirilir. Heç-heçə
  olarsa penaltilər vurulur. Realda yarımfinallar iki oyunludur, amma iki həftə ilə məhdudlaşmaq
  üçün tək oyun seçdim.
- **Təqvim.** İkinci liqası olan mövsüm 2 həftə uzanır: 48 həftə (`SeasonCalendar.PlayoffWeeks`).
  Liqalar 46-cı həftədə bitir, yarımfinal 47-ci, final 48-ci həftədə, 6-cı gün oynanılır.
  Avropa finalı da 48-ci həftəyə keçir, realdakı kimi liqalardan sonraya. İkinci liqası olmayan
  köhnə save-lərin təqvimi dəyişmir.
- **Yarış.** Yeni yarış növü: `CompetitionKind.PromotionPlayoff`. Pley-off ikinci liqa bitən
  həftə püşkə atılır. Mövsüm pley-off bitmədən başa çatmır. Menecer öz klubunun pley-off
  matçını canlı oynaya bilər. Mükafat pulu yoxdur, yüksəlmənin özü mükafatdır.
- Pley-off qalibi tarixə yazılır, xəbər lentində elan olunur. Cədvəldə 3–6-cı yerlər ayrıca
  "Pley-off" zonası kimi göstərilir.
- İdarə heyəti: `BoardGoal.Promotion` hədəfi olan klub pley-off-u qazanıb yüksələrsə, hədəf
  yerinə yetirilmiş sayılır.

**Qərar (3): mövsümün sürəti** (2026-12-23).
- Ölçdüm: 48 həftəlik mövsüm 115 saniyə çəkirdi. Vaxtın dörddə biri Avropa matçı olmayan
  günlərdə gedirdi: 8000 oyunçunun gündəlik bərpası hər gün bazaya ayrıca yazılırdı.
- Qərar: həftə ortası matçı olan klubların oyunçuları əvvəlki kimi gündən-günə bərpa olunur.
  Qalanlar eyni günləri liqa günündən əvvəl bir dəfəyə alır. Kondisiya matçlar arasında yalnız
  artır və 100-də kəsilir, ona görə nəticə eynidir. Oyun qaydası dəyişmir.
- Avropa yarışı gecə heç nə dəyişmədisə, yadda saxlama ötürülür.
- Nəticə: 83 saniyə (−28%). Qalan vaxtın çoxu liqa matçlarının özü və onların yazılmasıdır.
  Bunları sürətləndirmək mühərriki və ya verilənlər modelini dəyişmək deməkdir, indilik etmirəm.

---

## Q13 — Növbəti siyahı və birinci iş: məşq (2026-12-23)

**Siyahı** (sıra ilə):
1. **Məşq.** Oyunda məşq ümumiyyətlə yox idi. Menecerin mövsüm boyu verdiyi ən adi qərardır:
   oyunçuları dincəltmək, yoxsa gəncləri inkişaf etdirmək.
2. **Menecerə iş təklifləri.** Uğurlu menecerə başqa klublar təklif göndərir, işdən çıxarılan
   menecer isə reputasiyasına uyğun klub seçir.
3. **Telefonda istifadə.** Əsas səhifələri dar ekranda yoxlamaq və düzəltmək.

**Qərar (1): məşq** (2026-12-23).
- Üç səviyyə: **Yüngül / Normal / Ağır**. Seçim klubda saxlanılır və dəyişdirilənə qədər qalır.
  Mövcud `InstructionLevel` enum-u işlədilir, yeni enum yoxdur.
- **Hər həftə**, liqa günündən əvvəl: yüngül məşqdə kondisiya +4, ağırda −4 olur (0–100 arası).
  Yorğun oyunçu daha tez zədələnir, bu qayda artıq var. Ağır məşqin riski də buradan gəlir.
- **Yayda**: klub mövsümün yarıdan çox həftəsində ağır məşq edibsə, 23 yaşa qədər gənclər +1
  inkişaf edir (88 reytinqdən aşağı olanlar), 30 yaşdan yuxarılar isə −1 əlavə zəifləyir.
  Yarıdan çox həftədə yüngül məşq edibsə, 30 yaşdan yuxarıların zəifləməsi 1 xal azalır, amma
  heç kim yüngül məşqdən güclənmir. Həftələr sayılır, ona görə son həftədə seçimi dəyişmək
  nəticə vermir.
- Kompüter klubları normal məşq edir, onların balansı dəyişmir.

**Qərar (2): menecerin reputasiyası və iş təklifləri** (2026-12-23).
- **Problem.** İndi işdən çıxarılan menecer istənilən klubu seçə bilir, hətta Real Madridi.
  Mövsüm keçidindən sonra, ilk matçdan əvvəl də istənilən kluba keçmək olur. Karyerada
  irəliləmək üçün heç nə qazanmaq lazım deyil.
- **Reputasiya** (`Season.ManagerReputation`) klubların gücü ilə eyni şkaladadır: ilk 11-in orta
  reytinqi (`Team.TeamOverall`). Menecer ilk klubunu seçəndə reputasiya o klubun gücünə bərabər
  olur. Mövsümün sonunda dəyişir:
  - hədəf yerinə yetirildi +2, yetirilmədi −2;
  - liqa çempionluğu +2, hər kubok (ölkə kuboku, Avropa) +1, pley-off qalibiyyəti +1;
  - işdən çıxarılma −3 (həmin an).

  Hədlər: 50–95.
- **İş təklifləri** (`Season.JobOffers`, klubların siyahısı). Ən çoxu 3 klub, gücü menecerin
  reputasiyasından 1 xaldan çox olmayan klublar arasından seçilir; reputasiyaya ən yaxın olanlar
  önə keçir. B komandaları təklif vermir.
  - İşdən çıxarılanda: menecerin əvvəlki klubu istisna olmaqla, təkliflər həmin an verilir.
    Menecer yalnız onlardan birini seçə bilər.
  - Mövsüm keçidində: hədəfi yerinə yetirən menecerə indiki klubundan güclü klublar təklif
    verir. Menecer ilk matça qədər birini qəbul edə, ya da qala bilər.
- **Klub seçimi qaydası** (`SetUserTeamAsync`):
  - 1-ci mövsüm, ilk matçdan əvvəl: hər klub seçilə bilər, əvvəlki kimi.
  - Sonrakı mövsümlər, ilk matçdan əvvəl: yalnız təklif olunan klublar.
  - İşdən çıxarılandan sonra: yalnız təklif olunan klublar.
- **Ekran.** Karyera səhifəsində reputasiya və təkliflər göstərilir, hər təklifin yanında "Qəbul
  et" düyməsi olur. Xəbər lentində təklif gələndə xəbər yazılır.

**Qərar (3): telefonda istifadə** (2026-12-23).
On iki əsas səhifəni 390 px enində (adi telefon) yoxladım. Problemlərin bir kökü var idi: `sm:`/`lg:` ilə sütun verən gridlər dar ekranda sütunsuz qalırdı, CSS isə belə sütunu içindəki ən geniş cədvəl qədər genişləndirirdi. Nəticədə idarə panelində, statistikada və Avropa səhifəsində bütün səhifə ekrandan çıxırdı.
- Belə 25 gridə dar ekran üçün açıq sütun verildi (`grid-cols-1`, yəni `minmax(0,1fr)`). İndi geniş cədvəl öz kartının içində sürüşür, səhifə yox.
- Statistikanın yuxarı rəqəmləri və karyeranın beş göstəricisi telefonda iki sütunda düzülür.
- İdarə panelinin düymələri sığmayanda növbəti sətrə keçir.
- Heyət meydançasında soyadlar telefonda kiçik yazılır və qısalır, yan-yana duran mərkəz müdafiəçilərinin adları üst-üstə düşmür.
- Cədvəl, xəbərlər, klub, kuboklar, karyera, tarix, transferlər və komandalar səhifələri artıq düzgün idi, toxunulmadı.

## Q14 — Növbəti siyahı və birinci iş: standart vəziyyətləri vuranlar (2026-12-23)

**Siyahı** (sıra ilə):
1. **Standart vəziyyətləri vuranlar.** Künc, cərimə və penalti zərbəsini həmişə mühərrik özü seçirdi. Menecerin ən adi qərarlarından biri idi və oyunda yox idi.
2. **Rəqib haqqında hesabat.** Növbəti matçdan əvvəl rəqibin sxemi, oyun tərzi, formu və ən təhlükəli oyunçuları. Məlumat artıq var, yalnız bir yerə yığılmayıb; menecerə taktikanı matça görə seçmək üçün səbəb verir.
3. **Stadion gəliri.** Klubun gəliri indi həftəlik sabit məbləğdir. Ev oyunları bilet gəliri gətirsin: tamaşaçı sayı klubun böyüklüyündən, cədvəldəki yerdən və rəqibdən asılı olsun.

**Qərar (1): standart vəziyyətləri vuranlar** (2026-12-23).
- Menecer üç oyunçu seçir: künc, cərimə və penalti üçün. Seçilməyəndə, ya da seçilən oyunçu meydanda olmayanda, mühərrik əvvəlki kimi işin ən yaxşısını götürür (künc: ən yaxşı ötürmə, cərimə: zərbə 60% + ötürmə 40%, penalti: ən yaxşı zərbə).
- Qapıçı seçilə bilməz; seçilsə də mühərrik onu saymır.
- Kapitan əlavə etmədim: mühərrikdə onun dəyişdirəcəyi heç nə yoxdur, sözdə olardı.
- Seçilən oyunçu klubdan gedəndə seçim öz-özünə "avtomatik"ə qayıdır (DTO onu boş göstərir), ayrıca təmizləmə lazım deyil.
- Kompüter klubları seçmir, ən yaxşısı vurur.

**Qərar (2): rəqib haqqında hesabat** (2026-12-23).
- Hesabat həmişə menecerin **növbəti** matçı üçündür (istənilən turnir). Ayrıca səhifə: `/seasons/:id/opponent`, idarə panelindəki "Növbəti matç" kartından keçid.
- Rəqibin planı təxmin deyil: kompüter menecerinin kick-off-da istifadə etdiyi eyni kod (`AiManager.PrepareMatch`) menecerin **indiki** ilk 11-inə qarşı işlədilir. Sxem, tərz, beş tapşırıq və ilk 11 (rotasiya daxil) matçda olacağı kimidir. Menecer heyətini dəyişsə, plan da dəyişə bilər; səhifə bunu deyir və hər açılanda yenidən oxunur.
- Kondisiya matç gününə qədər həftənin verdiyi istirahətlə hesablanır (həftə dövrünün eyni qaydası). Rəqibin bizdən əvvəl başqa matçı varsa, ondan sonra nə qalacağını bilmək olmur; hesabat bunu açıq yazır.
- Qeydlər yalnız mühərrikin həqiqətən etdiyi şeylərdir və rəqəmlər mühərrikin sabitlərindən gəlir (presinq +15% yorğunluq, +20% fol; dərin xətt +3% sıxlıq; sürət fərqi ≥ 8 — kompüterin özü də bu həddə xətti geri çəkir; havada üstünlük ≥ 4 — standart vəziyyətlərin hesablandığı ölçü).
- Sürət və hava qeydləri oyunçuları menecerin gördüyü kimi götürür: skaut olunmamış xarici oyunçunun göstəriciləri təxminidir, oyunun qalan hissəsindəki kimi. Kompüterin planı isə real göstəricilərlə qurulur — bu, onun öz qərarıdır, gizli rəqəm göstərilmir.
- Kompüter menecerinin oyun içindəki dəyişiklikləri (70-ci dəqiqədən sonra presinq və s.) hesabatda yoxdur: onlar hesabdan asılıdır.

**Qərar (3): stadion gəliri** (2026-12-23).
- Klubun gəlirinin dörddə biri (`Gate.Share = 0.25`) artıq hər həftə yox, ev oyunlarının biletindən gəlir. Ev liqa oyununun "dolu stadion" dəyəri elə seçilib ki, adi tamaşaçı (85% dolu) ilə bir mövsümün ev liqa oyunları həftənin artıq ödəmədiyi məbləğə bərabər olsun. Real bazada bütün 216 klub üçün tam mövsüm: liqa biletləri €3,226M, köhnə həftəlik pay €3,099M (4% fərq).
- Stadionun dolması: adi 85%; klubun liqada oyun başına xalı ortadan (1.35) hər 1 xal yuxarı +10%; özündən 3+ reytinq güclü rəqib gələndə +8%; 55%–100% arası.
- Kubok və Avropa ev oyunları bunun **üstünədir**, realda olduğu kimi; uzun kubok yolu pul gətirir. Avropa bileti bahadır: Çempionlar Liqası ×1.25, Avropa Liqası ×1.1, pley-off ×1.1. İlk variantda ×1.5 idi; bütün mövsümdə Avropa biletləri €903M əlavə edirdi, bu, çox səxavətli göründü və endirdim.
- Kompüter klublarının transfer hesabı (`AiTransferPolicy`) tam gəliri saymağa davam edir: mövsüm üzrə orta gəlir eynidir.
- Köhnə save-lərdə artıq oynanmış matçlar migrasiyada "ödənmiş" (0) yazılır, yoxsa növbəti həftə hamısı birdən ödənərdi.

**Yoxlamada tapılan köhnə xəta: təqvimdə ev/səfər.** Real bazada Arsenal-ın ilk 19 liqa oyununun hamısı səfərdə idi; Premier League-in hər klubu 19 ev oyununu bir ardıcıllıqda oynayırdı. Səbəb `RoundRobinScheduleGenerator`-da idi: ev/səfər `(tur + indeks) % 2` ilə seçilirdi, fırlanan klubun indeksi isə hər tur bir artır, ona görə cütlük heç vaxt dəyişmirdi. Dairə metodunun qaydası ilə düzəltdim (sabit klub tura görə, qalanları indeksin cütlüyünə görə): ən uzun ardıcıl ev və ya səfər seriyası 19-dan 3-ə düşdü (12, 18, 20, 24 klubla yoxlandı). Bu, stadion gəliri olmasa da düzəldilməli idi: ev üstünlüyü mühərrikdə var. Yalnız yeni mövsümlərin təqvimi dəyişir; başlanmış mövsümün matçları olduğu kimi qalır. Avropanın liqa mərhələsi yoxlandı: hər klub 8-in 4-ünü (Konfrans 6-nın 3-ünü) evdə oynayır.

## Q15 — Növbəti siyahı (2026-12-23)

Kodda yoxladım nə var: əhval mühərrikdə oyunçunun göstəricilərinə təsir edir və 35-dən aşağı olanda oyunçu müqaviləni yeniləmir; müqavilə danışığı (tələb olunan maaş) artıq var. Əskik olanlar:

1. **Transfer istəyi.** Əhvalı uzun müddət aşağı qalan əsas oyunçu klubdan getmək istədiyini bildirir (xəbər lentində). Kompüter klubları ona daha tez təklif göndərir, qiyməti bir az düşür; menecer onu oynadıb əhvalını qaldırarsa istəyini geri götürür. Əhvalın indi yalnız matçda nəticəsi var, bu onu bazara bağlayır.
2. **Stadionun genişləndirilməsi.** Bilet gəliri artıq var; menecer büdcədən pul xərcləyib stadionu böyüdə bilsin (tikinti bir neçə həftə çəkir, gəlir artır). Pulun xərclənməsi üçün transferdən başqa ilk real seçim.
3. **İdarə heyətindən əlavə büdcə istəmək.** Etimad yüksək və klubun maliyyəsi yaxşıdırsa idarə heyəti transfer büdcəsi verir; aşağıdırsa rədd edir və etimad bir az düşür. Etimad sisteminə ikinci istiqamət verir.

Növbəti iş Q15 (1): transfer istəyi.

**Qərar (1): transfer istəyi** (2026-12-23).
- Əhvalı 35-dən aşağı (müqavilə danışığını rədd etdiyi həddin özü, `Contracts.RefusesBelowMorale`) olan oyunçu **4 həftə ardıcıl** belə qalsa, klubdan getmək istəyir. Yaxşı bir həftə sayğacı sıfırlayır.
- Yalnız heyətin sırasına görə oynamağı gözləyən oyunçular istəyir: ilk 18 (ən yaxşı qapıçı daxil; ikinci qapıçı və heyətin sonundakı gənclər yox). İcarədə olan oyunçu onu götürən klubdan getmək istəmir.
- Yalnız menecerin klubu izlənir. Kompüter klubu hər matçda ən yaxşı 11-i çıxarır, onun əsas oyunçuları bu qədər oturmur; onların istəyi oyunda heç nəyi dəyişməzdi.
- Nəticələri: (a) transfer pəncərəsi açıq olanda hər həftə onun oynayacağı bir klub (həmin mövqedəki ən yaxşısından 3 xaldan çox zəif olmamaq şərtilə) təklif göndərir, adi iki təklifin üstündən; (b) klubun istədiyi qiymət 15% aşağıdır, yəni təkliflər də aşağıdır; (c) müqaviləni yeniləmir.
- Əhvalı 55-ə qalxanda istəyini geri götürür və hər şey əvvəlki kimi olur. 35 ilə 55 arasındakı boşluq ondan ötrüdür ki, bir yaxşı matç istəyi dərhal silməsin.
- Oyunçu başqa kluba gedəndə istək öz-özünə düşür (istək klubun adına yazılır, `TransferRequestClubId`).
- Praktikada: hər matçda ehtiyatda qalan əsas oyunçunun əhvalı 65-dən təxminən 10 həftəyə 35-ə düşür, sonra 4 həftə; yəni ulduzu üç ay oturtsan, getmək istəyəcək. Bu, Q3-dəki əhvalın bazardakı ilk nəticəsidir.
- Menecerin "oyunçu ilə danışmaq" kimi əlavə düyməsi yoxdur: əhvalı qaldırmağın yolu onu oynatmaqdır.

Növbəti iş Q15 (2): stadionun genişləndirilməsi.

**Qərar (2): stadionun genişləndirilməsi** (2026-12-23).
- Menecer stadiona ən çoxu **3 tribuna** tikə bilər. Hər tribuna stadionu başlanğıcdakından **10%** böyüdür və hər ev oyununun (liqa, kubok, Avropa) bilet gəlirini o qədər artırır.
- Pul dərhal büdcədən çıxır, tribuna **12 həftə** sonra açılır. Eyni anda yalnız bir tribuna tikilir. Büdcə çatmırsa, tikmək olmur.
- Qiymət: birinci tribuna adi tamaşaçı ilə liqa biletlərindən **5 mövsümə** özünü ödəyir; hər növbəti 50% bahadır (7.5 və 10 mövsüm). Kubok və Avropa oyunları bu müddəti qısaldır. Yəni bu, klubda uzun qalmağa mərc olunan bir qərardır; işdən çıxarılan menecer tikdiyini klubda qoyur.
- Sadə model seçdim: böyük stadion eyni faizlə dolur, yəni gəlir tutumla birbaşa artır. "Tələbat tutumdan çox olanda dolur" modelində adi klub üçün tribuna heç nə qazandırmazdı, bu da seçimi mənasız edərdi.
- Kompüter klubları tikmir. Tikinti menecer getsə də davam edir.
- Tribuna açılanda xəbər lentində yazılır (`NewsKind.Stadium = 18`).

Növbəti iş Q15 (3): idarə heyətindən əlavə büdcə istəmək.

**Qərar (3): idarə heyətindən transfer büdcəsi** (2026-12-23).
- Menecer mövsümün hər yarısında (qış pəncərəsinin açıldığı həftəyə qədər və ondan sonra) **bir dəfə** idarə heyətindən transfer üçün pul istəyə bilər.
- Klubun büdcəsi mənfidədirsə, idarə heyəti etimaddan asılı olmayaraq pul vermir və etimad dəyişmir.
- Etimad **60-dan aşağıdırsa** rədd edir və etimad **5** düşür ("vaxtsız istək").
- Etimad 60–79: klubun **5 həftəlik** gəliri; 80 və yuxarı: **10 həftəlik**. Pul verilsə də etimad **2** düşür: idarə heyəti indi qarşılığını gözləyir. Beləliklə, istək pulsuz deyil, seçimdir.
- Rədd olunan istək də həmin yarının haqqını aparır.
- Başlanğıc etimad 60 olduğuna görə yeni menecer ilk gündən kiçik məbləğ ala bilər, amma bunun qiyməti 2 etimad xalıdır, bu da mövsümün əvvəlində hiss olunur.
- Pulun mənbəyi klubun sahibləridir: gəlir hesabına yazılmır, sadəcə büdcəyə əlavə olunur.

## Q16 — Növbəti siyahı (2026-12-23)

Q15 bitdi. Kodda nəyin olmadığına baxdım; növbəti üç iş:

1. **Oyunçu ilə söhbət.** Menecer narazı oyunçuya söz verə bilsin ("növbəti matçda oynayacaqsan"): əhval dərhal bir az qalxır, sözə əməl olunmasa daha çox düşür. Q15 (1)-in transfer istəyinə ikinci yol verir.
2. **Kompüter klubları da stadion tiksin.** Büdcəsi böyük və stadionu doluşan klublar zaman keçdikcə gəlirini artırsın; indi bu yalnız menecerin üstünlüyüdür.
3. **Mövsüm sonu maliyyə hesabatı.** Mövsümün gəliri və xərci (maaş, bilet, mükafat, transfer, tikinti) bir cədvəldə; klub səhifəsində və mövsüm keçidi pəncərəsində.

Növbəti iş Q16 (1): oyunçu ilə söhbət.

**Qərar (1): oyunçu ilə söhbət** (2026-12-23).
- Menecer əhvalı 65-dən (razı səviyyə) aşağı olan oyunçuya "növbəti matçda oynayacaqsan" deyə söz verə bilər. Əhval dərhal **+8**.
- Klubun növbəti matçında oynasa (ehtiyatdan çıxsa da), söz tutulub: matçın öz təsirinin üstünə **+4**.
- Oynaya bilə-bilə oynamasa, söz pozulub: **−12**, xəbər lentində yazılır və o, bu mövsüm başqa sözə inanmır. Zədəli və ya cəzalı olduğu matç sayılmır: söz onun oynaya biləcəyi matçı gözləyir.
- Zədəli, cəzalı, razı, artıq söz almış və ya sözü pozulmuş oyunçuya söz vermək olmur. İcarə ilə gələn oyunçu da (onun klubu başqadır) panelində söz düyməsi görmür.
- Yeni mövsüm hər şeyi sıfırlayır.
- Bu, transfer istəyinə ikinci yoldur: söz +8, tutulsa +4 və matçın təsiri əhvalı 55-ə tez çatdırır. Amma pozulsa, oyunçu daha da uzaqlaşır, yəni risk var.
- Söz vermək yalnız menecerin klubunda; kompüter klubları söz vermir.

**Qərar (2): kompüter klubları da stadion tikir** (2026-12-23).
- Mövsüm keçidində liqasında **ilk üçdə birdə** bitirən (stadionu dolu olan) və bankında tribunanın qiymətinin **ən azı 3 qatı** olan kompüter klubu bir tribuna tikməyə başlayır. Tribuna yeni mövsümün 12-ci həftəsində açılır.
- Hər yay ən çoxu bir tribuna, cəmi ən çoxu 3 — menecerin qaydaları ilə eyni. Qiymət də eynidir.
- 3 qat şərti ondan ötrüdür ki, klub oyunçu üçün lazım olan pulu tikintiyə xərcləməsin.
- Real bazada bir tam mövsümdən sonra 316 klubdan 107-si tikməyə başladı, hamısı varlı, yuxarıda bitirən klublardır (Arsenal, Chelsea, Barcelona, Bayern...). Bu, çox görünə bilər, amma nəticə kiçikdir: üç tribuna belə klubun gəlirini təxminən 7.5% artırır, və bunun üçün 15–20 mövsümlük gəlirin bir hissəsini xərcləyir.
- Menecerin klubu bu qaydadan kənardır: o, özü qərar verir.

**Qərar (3): mövsümün maliyyə hesabatı** (2026-12-23).
- Hər klub pulu yazıldığı başlıq altında saxlayır. Gələn: sponsor və televiziya (həftəlik gəlir), bilet, mükafatlar (liqa nəticələri, yer, kubok turları), oyunçu satışı, idarə heyətinin pulu. Gedən: maaşlar, oyunçu alışı, tikinti, skautlar.
- Büdcəni dəyişən hər yer yazır, ona görə hesabın balansı büdcənin mövsümdə dəyişdiyi qədərdir. Real bazada Arsenal-ın tam mövsümündə fərq 0 avro idi.
- Hesab mövsüm keçidində bağlanır və "keçən mövsüm" olur; klub yalnız bu və keçən mövsümü saxlayır. Uzun tarix lazım olsa, sonra ayrıca cədvəl kimi əlavə olunar.
- Yayda (mövsüm keçidindən sonra) edilən alış-satış və tikinti yeni mövsümün hesabına düşür, çünki o pul yeni mövsüm üçün xərclənir.
- Hesab yalnız klub səhifəsində görünür ("Mövsümün hesabı": bu mövsüm və keçən mövsüm yan-yana). Q16 siyahısında mövsüm keçidi pəncərəsi də yazılmışdı; onu etmədim, çünki keçiddən dərhal sonra klub səhifəsində keçən mövsümün tam hesabı var, pəncərə eyni rəqəmləri təkrarlayardı.

## Q17 — Növbəti siyahı (2026-12-23)

Q16 bitdi. Növbəti üç iş:

1. **Gənc oyunçuların inkişafı görünsün.** Heyət səhifəsində hər oyunçunun keçən mövsümdən bəri reytinq dəyişikliyi (+2, −1), mövsüm keçidi xəbərində ən çox inkişaf edənlər.
2. **Rəqibin analizi matçdan əvvəl.** İdarə panelində növbəti rəqibin son 5 nəticəsi, formasiyası, ən formda oyunçusu və zədəliləri.
3. **Klub rekordları.** Ən böyük qələbə, mövsümdə ən çox qol vuran, ən baha alış və satış; karyera səhifəsində.

Növbəti iş Q17 (1).

**Qərar (1): gənclərin inkişafı görünsün** (2026-12-23).
- Mövsüm keçidi pəncərəsi ən çox inkişaf edənləri onsuz da göstərirdi, amma pəncərə bağlanandan sonra bu bilgi itirdi. İndi hər oyunçu keçən mövsümün sonundakı reytinqini saxlayır.
- Heyət səhifəsində seçilmiş oyunçunun kartında reytinqin altında "▲ +3 yayda" / "▼ −2 yayda" yazılır. İlk mövsümdə (hələ yay olmayıb) və akademiyadan yeni qalxan oyunçuda heç nə yazılmır.
- Xəbər lentində yay xəbəri: menecerin klubunda 23 yaşa qədər, ən azı 2 xal irəliləyən ən çoxu 4 oyunçu ("Gənclər yay ərzində irəlilədi"). Geriləyənlər üçün xəbər yazmadım: veteranların hər yay düşməsi təbiidir, lent bununla dolardı.
- Heyət siyahısının sətrinə dəyişikliyi əlavə etmədim: sətir dar və adlar böyük şriftlədir, kartda kifayətdir.

**Qərar (2): rəqibin analizi artıq var** (2026-12-23).
- Yoxlayanda gördüm ki, bu, `Opponents/OpponentReport.cs` və "Rəqib" səhifəsi kimi artıq tam qurulub: son nəticələr, gözlənilən sxem və ilk 11, olmayanlar, bombardirlər, qarşılaşmaların tarixi və mühərrikə əsaslanan qeydlər. Yeni iş görmədim; Q17 (2) bağlıdır.

**Düzəliş: hədəfdən bir yer aşağıda olan menecer işdən çıxarılmır** (2026-12-23).
- Yoxlamada Bayern (hədəf: çempion) bütün mövsüm 2–3-cü yerdə gedib 38-ci həftədə işdən çıxarıldı: hədəfdən hər həftə bir yer aşağıda olmaq etimadı 1 azaldırdı və 30 tur ərzində 60-dan sıfıra düşürdü. Chelsea ilə də eyni oldu.
- İndi hədəfdən **bir yer** aşağıda olmaq həftəlik etimadı dəyişmir (`Board.Tolerance = 1`); daha aşağıda olmaq əvvəlki kimi azaldır, amma bir yer az (hədəf 4, 6-cı yer −1, 7-ci yer −2, ən çoxu −3).
- Mövsüm sonunda hədəfi qaçırmaq yenə −20-dir. Yəni çempionluq yarışında 2-ci bitirmək cəzalanır, sadəcə mövsümün ortasında işdən çıxarılmaq olmur. 3-cü yerdə gedən Bayern hələ də mövsüm sonunda işdən çıxarıla bilər.
- Klub səhifəsindəki izah yeniləndi.

**Qərar (3): klub rekordları** (2026-12-23).
- Rekordlar: ən böyük qələbə, ən ağır məğlubiyyət, bir mövsümdə ən çox qol vuran (bütün yarışlarda, klub üçün vurduğu qollar), ən baha alış və ən baha satış.
- Matçlar mövsüm keçidində silinir, ona görə bağlanan mövsümün rekordları keçiddə klubun sətrinə yazılır. Cari mövsüm canlı oxunur və müqayisə olunur: rekord qırılan kimi görünür.
- Qələbədə daha böyük fərq qalib gəlir, fərq eynidirsə daha çox vurulan qol (4–2 > 3–1). Məğlubiyyət də eyni qaydada. Bərabər rekord köhnəni əvəz etmir.
- Transferlər onsuz da saxlanılır, rekord haqlar ordan oxunur; icarələr sayılmır.
- Bütün klublar üçün yazılır, ona görə menecer başqa kluba keçəndə o klubun rekordları da görünür. Rekordlar karyeranın başlanğıcından sayılır (real tarixi bilmirik).
- Karyera səhifəsi menecerin özünündür; rekordlar klubundur, ona görə kart klub səhifəsindədir ("Klubun rekordları").

## Q18 — Növbəti siyahı (2026-12-23)

Q17 bitdi. Növbəti üç iş:

1. **Oyunçu müqayisəsi.** Transfer bazarında və heyətdə iki oyunçunu yan-yana müqayisə etmək: göstəricilər, yaş, maaş, dəyər, bu mövsümün matç reytinqi.
2. **Mövsümün ən yaxşı 11-i.** Liqa bitəndə matç reytinqlərinə görə hər mövqedə ən yaxşı oyunçular; mövsüm keçidi xəbərində və tarix səhifəsində.
3. **Menecerin karyera statistikası.** Karyera səhifəsində ümumi matç, qələbə, heç-heçə, məğlubiyyət, qələbə faizi, qazanılan kuboklar, idarə etdiyi klublar.

Növbəti iş Q18 (1).

**Qərar (1): oyunçu müqayisəsi** (2026-12-23).
- Transfer bazarında hər oyunçu kartında "Heyətimlə müqayisə et": pəncərədə bazardakı oyunçu sizin eyni mövqedəki oyunçunuzla yan-yana. Əvvəlcə eyni roldakı ən güclü oyunçunuz seçilir (alınacaq oyunçu onu əvəz edəcək), siyahıdan başqasını seçmək olur.
- Sətirlər: reytinq, yaş, altı göstərici (qapıçıda yox: onun öz göstəriciləri bazar siyahısında yoxdur), həftəlik maaş (bazardakı oyunçu üçün sizin klubda alacağı maaş). Üstün tərəf yaşılla; yaş və maaşda az olan üstündür.
- Skaut göndərilməyibsə reytinq təxminidir; pəncərə bunu yazır.
- Heyət daxilində iki öz oyunçunu müqayisə etmədim: heyət səhifəsində oyunçu kartı onsuz da bütün göstəriciləri göstərir, əsas ehtiyac alışdan əvvəldir.
- Yalnız frontend: lazım olan bütün məlumat bazar siyahısında və heyətdə var.

**Qərar (2): mövsümün 11-i** (2026-12-23).
- Hər liqa üçün mövsüm keçidində mövsümün oyunçusu ilə eyni qaydada seçilir: liqa matçlarının orta reytinqi, turların ən azı yarısında reytinq alanlar arasından.
- Sxem 4-3-3: 1 qapıçı, 4 müdafiəçi, 3 yarımmüdafiəçi, 3 hücumçu; hər oyunçu öz mövqeyinin xəttində. Bir xətdə kifayət qədər oyunçu yoxdursa, xətt natamam qalır, başqa mövqedən oyunçu doldurulmur.
- Tarix səhifəsində hər liqanın kartında ən son mövsümün 11-i; mövsüm keçidi xəbərlərində liqanın 11-i və menecerin seçilən oyunçuları.
- Düzəliş: mükafatlar oyunçunun indiki klubunu yazırdı, ona görə mövsüm ərzində satılan oyunçu yeni klubunun adı ilə çıxırdı (Premier League-in qapıçısı "Valencia CF"). İndi o liqada ən çox hansı klub üçün oynayıbsa, o yazılır; bu, mövsümün oyunçusu və ən yaxşı gənc mükafatlarına da aiddir.

**Qərar (3): menecerin karyera statistikası** (2026-12-23).
- Karyera səhifəsində "Menecer statistikası": hər klub üçün ayrıca sətir (mövsümlər, oyun, qələbə, heç-heçə, məğlubiyyət, qollar, qələbə faizi), birdən çox klub varsa cəmi. Bütün yarışlar sayılır; penaltilər seriyası ilə bitən matç heç-heçədir.
- Matç menecerin həmin həftə idarə etdiyi kluba yazılır: işdən çıxarıldığı həftədən sonrakı və yeni kluba gəlməzdən əvvəlki matçlar heç birinə sayılmır.
- Bu xüsusiyyətdən əvvəl başlanmış save-lərdə köhnə illər bilinmir: indiki klub bu ilin əvvəlindən onun sayılır. Kuboklar onsuz da "Kubok vitrini"ndədir, ona görə dövr sətrinə əlavə etmədim.

## Q19 — Növbəti siyahı (2026-12-23)

Q18 bitdi. Növbəti üç iş:

1. **Matçdan sonra menecerin şərhi / mətbuat konfransı.** Matçdan sonra iki-üç cavab variantı (oyunçuları təriflə, tənqid et, hakimi günahlandır); seçim komandanın əhvalına kiçik təsir edir.
2. **Oyunçunun mövsüm statistikası səhifəsi.** Oyunçuya basanda bu mövsümün matçları: qol, ötürmə, orta reytinq, kartlar, oynadığı dəqiqələr.
3. **Liqa cədvəlində forma sütunu.** Hər klubun son 5 nəticəsi (Q/H/M) cədvəldə.

Növbəti iş Q19 (1).

### Q19 Qərar (1) — mətbuat konfransı (2026-12-23)

- Menecerin klubu hər matçdan sonra bir dəfə jurnalistlərlə danışa bilər, yalnız **son** matç haqqında. Növbəti matç oynananda köhnəsinin fürsəti keçir. Cavab verməmək olar, heç nə dəyişmir.
- Üç cavab, hər birinin bir qiyməti var:
  - **Oyunçuları təriflə:** meydana çıxanlara qələbədən sonra +3, heç-heçədən sonra +2, məğlubiyyətdən sonra +1 əhval. 3 və daha çox qol fərqi ilə məğlubiyyətdən sonra tərif boş səslənir: əhval dəyişmir, idarə heyəti −2.
  - **Zəif oynayanları tənqid et:** qələbədən sonra hamıya −2 (ədalətsiz görünür). Qələbə olmayanda reytinqi 6.5-dən aşağı olanlara −4, 7.0 və yuxarı olanlara +1; idarə heyəti +1.
  - **Hakimi günahlandır** (yalnız qələbə olmayanda): meydana çıxanlara +2, idarə heyəti −2.
- Təsirlər qəsdən kiçikdir: həftəlik qələbə/məğlubiyyət ±3 əhvaldan böyük deyil. Seçim əhvalı tərpədir, amma heyətin taleyini həll etmir.
- İdarə heyətinin etimadı yalnız menecer rejimində dəyişir.
- Xəbər lentinə yazılmır: bu, həftənin sistemlərinin yox, menecerin öz hərəkətidir, nəticəsi kartda dərhal göstərilir.
- Harada: idarə panelində "Mətbuat konfransı" kartı, son matç oynanandan sonra.

### Q19 Qərar (2) — oyunçunun mövsüm səhifəsi (2026-12-23)

- Oyunçunun adına basanda onun bu mövsümkü səhifəsi açılır: cəmlər (oyun, dəqiqə, qol, assist, orta reytinq, matçın oyunçusu, kartlar; qapıçı və müdafiəçi üçün quru oyunlar) və oynadığı hər matç.
- Bütün turnirlər bir siyahıdadır: liqa, kubok, Avropa. Mövsüm ortasında klub dəyişən oyunçunun köhnə klubdakı matçları da qalır, cədvəldə klub sütunu çıxır.
- Səhifə yalnız matç protokolunda olanı göstərir. Reytinq və xüsusiyyətlər yoxdur, çünki rəqib oyunçularını skautinq gizlədir.
- Quru oyun: qapıçı və ya müdafiəçi ən azı 60 dəqiqə oynayıb və komanda qol buraxmayıb.
- Keçən mövsümlər göstərilmir: matçlar mövsüm keçidində silinir. Bu, sonra ayrıca iş ola bilər.
- Adlar keçid oldu: komanda səhifəsindəki kartlarda, matç səhifəsindəki oyunçu cədvəlində, statistika səhifəsindəki bombardir, assist, reytinq və kart cədvəllərində.

### Q19 Qərar (3) — cədvəldə forma (2026-12-23)

- Liqa cədvəlində hər klubun həmin turnirdəki son 5 nəticəsi: Q (yaşıl), H (sarı), M (qırmızı); sonuncu nəticə sağdadır.
- Yalnız tam cədvəl səhifəsində göstərilir. İdarə panelindəki kart dardır, orada sütun yoxdur.
- Forma yalnız həmin turnirin matçlarından götürülür (liqa cədvəlində liqa, Avropa cədvəlində Avropa), kubok və Avropa nəticələri liqa formasına qarışmır.

### Q19 — balans qeydi (2026-12-23)

- Sabadell-in 10–0 məğlubiyyəti araşdırıldı (worklog 42). Qol fərqlərinin paylanması real futbola uyğundur; mühərrik dəyişdirilmədi.

## Q20 — Növbəti siyahı (2026-12-23)

Q19 bitdi. Növbəti üç iş, oyunçu və klub səhifələrini dərinləşdirmək üçün:

1. **Oyunçunun keçmiş mövsümləri.** Mövsüm keçidində hər oyunçunun il üzrə cəmləri (klub, oyun, qol, assist, orta reytinq) saxlanır və oyunçu səhifəsində "Keçmiş mövsümlər" cədvəli göstərilir. İndi matçlar keçiddə silindiyi üçün bu məlumat itir.
2. **Klub səhifəsində bu mövsümün matçları.** Komanda səhifəsində heyətdən əlavə klubun bütün turnirlərdəki nəticələri və qalan matçları.
3. **Həftənin komandası.** Hər liqa turundan sonra menecerin liqasında matç reytinqlərinə görə 4-3-3; xəbər lentində, menecerin oyunçuları qeyd olunur.

Növbəti iş Q20 (1).

### Q20 Qərar (1) — oyunçunun keçmiş mövsümləri (2026-12-23)

- Mövsüm keçidində, matçlar silinməzdən əvvəl, hər oyunçunun il ərzində oynadığı hər klub üçün bir sətir saxlanır: oyun (əsas heyətdə), dəqiqə, qol, assist, orta reytinq, kartlar, matçın oyunçusu, quru oyunlar. Cəmlər bu ilin səhifəsindəki qaydalarla hesablanır.
- Yalnız meydana çıxanlar yazılır. Bir save-də bir il təxminən 7 500 sətir edir (real bazada ilk il 7 434; hər sətir ~100 bayt, ildə ~0.75 MB); pulsuz baza üçün qəbul edilən həcmdir. Save silinəndə sətirlər də silinir.
- Ayrıca cədvəldə saxlanır, oyunçunun özündə JSON kimi yox: həftəni oynadan sorğular bütün oyunçuları yükləyir və tarixçəni hər dəfə daşımamalıdır.
- Oyunçu səhifəsində "Keçmiş mövsümlər" cədvəli, son il yuxarıda. Bu dəyişiklikdən əvvəl bitmiş illər üçün məlumat yoxdur.

### Q20 — balans qeydi (2026-12-23)

- Güclü klubların bəzən çökməsi araşdırıldı (worklog 44). Mühərrik real liqalara uyğun hesab olundu; İngiltərədə nəticələrin daha təsadüfi görünməsi heyətlərin sıxlığından gəlir. `FormSwing` dəyişdirilmədi.
- Gələcək üçün qeyd: həftə ortası matçdan sonra liqada xal itkisi (−0.14 xal/oyun) realdakından bir az böyükdür. Hazırda toxunulmur; Avropa klubları üçün rotasiya qaydaları yenidən baxılanda nəzərə alınacaq.

### Q20 Qərar (2) — klub səhifəsində matçlar (2026-12-23)

- Komanda səhifəsində heyətin üstündə iki kart: "Nəticələr" (son oynanan yuxarıda, hesab matç səhifəsinə aparır, penaltilər mötərizədə) və "Qarşıdakı matçlar" (həftə və gün sırası ilə).
- Bütün turnirlər bir siyahıdadır: liqa, ölkə kuboku, Avropa, pley-off. Turnir adı hər sətirdə yazılır.
- Hadisələr yüklənmir; siyahı yalnız hesab və rəqib üçündür, detallar matç səhifəsindədir.
- "← Teams" düyməsi "← Komandalar" oldu.

### Q20 Qərar — rotasiya və bərpa (2026-12-23)

Worklog 44-ün nəticəsi ("mühərrik düzgündür, dəyişiklik yoxdur") yarımçıq idi. Əsl səbəb yorğunluq idi, bu bölmə onu düzəldir.

- **Problem:** menecer save-ində Arsenal (ən güclü heyət) 13 matçda 4 qələbə qazanmışdı; əsas oyunçuların kondisiyası 52–66, ehtiyatlarınkı 100 idi. Köhnə qayda yalnız 68-dən aşağı kondisiyalı oyunçunu dəyişirdi, həm də yalnız eyni rolda 85+ kondisiyalı ehtiyat varsa. Bu, demək olar heç vaxt işə düşmürdü.
- **Rotasiya (qərar):** yorğun əsas oyunçu bu gün həmin rolu ondan yaxşı oynayacaq təzə ehtiyata yer verir. "Bu gün" = reytinq × rola uyğunluq × təzəlik (`MatchPlayer.ReadinessFor`). Ehtiyat ən azı 1 xal üstün olmalıdır, kondisiyası əsas oyunçudan yüksək olmalı, eyni xətdə oynamalıdır; qapıçı yalnız qapıçı ilə əvəz olunur.
- **Bərpa (qərar):** kondisiya artıq həftədə sabit 32 xal deyil. Hər gün çatışmayan kondisiyanın 18%-i qayıdır, həftədə təxminən dörddə üçü. Köhnə qayda ilə həftədə bir oynayan, dəyişdirilməyən 11 hər həftə ~8 xal itirib 7-ci həftədə dibə (40) düşürdü. Həftədə iki matç oynayan Avropa klubu isə heç bir rotasiya ilə ayaqda qala bilmirdi: 22 başlanğıc × ~40 xal 25 oyunçunun bərpasından çoxdur. İndi həftədə bir oynayan 11 ~88-də, həftədə iki oynayan ~67-də sabitləşir; rotasiya bunu yaxşılaşdırır.
- **Ölçmə (GodMode, 3 mövsüm hər variant, 13 əsas liqa):**

| | Köhnə (4 mövsüm) | Yalnız rotasiya | Rotasiya + bərpa |
|---|---|---|---|
| Güc–xal korrelyasiyası (orta) | — | 0.69 | 0.72 |
| Ən güclü 3-dən ilk 4-ə düşən | 75% | 77% | 75% |
| Ən güclü klubun orta yeri | 2.94 | 3.53 | 2.90 |
| Ən güclü 3-dən 8+ yer düşən | 6% | 6% | 3% |
| Qol / matç | — | 2.92 | 2.95 |

- Menecer save-ində Arsenal-ın əsas oyunçuları 15-ci həftədə, matçlardan dərhal sonra 74 kondisiyadadır (əvvəl 52–66). Mövsüm də bir az tezləşdi (~100 s → ~82 s).
- İngiltərədə korrelyasiya hələ də dəyişkəndir (0.47–0.76). Bu, 20 klubluq bir mövsümün təbii səs-küyü və heyətlərin sıxlığıdır; daha dəyişiklik edilmədi.

### Q20 Qərar (3) — həftənin komandası (2026-12-23)

- Hər həftə menecerin liqasında tur oynanıbsa, xəbər lentinə "Həftənin komandası: <liqa>, <N>. tur" yazılır. Sıralama 4-3-3, hər xətt oyunçunun öz mövqeyinə görə, mövsümün komandası kimi.
- Yalnız turda ən azı 60 dəqiqə oynayanlar seçilir, ehtiyatdan 15 dəqiqəlik çıxış sayılmır. Bərabər reytinqdə qol + assist, sonra dəqiqə həll edir.
- Mətnin sonunda ən yüksək reytinq və "Sizin oyunçularınız: …" yazılır. Menecerin oyunçusu varsa, xəbər onun klubuna bağlanır.
- Liqanın boş həftəsində xəbər yoxdur. Xəbərə basanda statistika səhifəsi açılır. Yeni xəbər növü `TeamOfTheWeek = 21`, siyahının sonunda.

## Q21 — Növbəti siyahı (2026-12-23)

Q20 bitdi. Növbəti üç iş: matç günü və klubun idarəsi.

1. **Fasilədə komanda söhbəti.** Canlı matç 45-ci dəqiqədən sonra dayanır. Menecer üç tondan birini seçir: sakit, ruhlandırıcı və ya tələbkar. Təsir hesabdan asılıdır (öndə, bərabər, geridə) və ikinci hissədə oyunçuların oyununa kiçik əlavə verir. Seçməsə, matç 1x sürətdə 10 saniyədən sonra özü davam edir.
2. **Klubun texniki heyəti.** Fitnes məşqçisi bərpanı sürətləndirir, fizioterapevt zədə müddətini qısaldır, gənclər məşqçisi gənclərin inkişafını artırır. Hər birinin 3 səviyyəsi və həftəlik maaşı var, xərc klubun kitablarına yazılır. Kompüter klubları büdcələrinə görə seçim edir.
3. **Kubok və Avropa statistikası.** Statistika səhifəsində liqalardan əlavə ölkə kuboku və Avropa turnirləri də seçilə bilsin: bombardirlər, assistlər, reytinqlər.

Növbəti iş Q21 (1).

### Q21 Qərar (1) — fasilədə komanda söhbəti (2026-12-23)

- Canlı matç 45-ci dəqiqədən sonra dayanır (`HalfTime` vəziyyəti). Menecerə üç ton təklif olunur, hər birinin yanında nəyə yaradığı yazılır. Bu fasilədə oyunçu əvəz etmək və taktikanı dəyişmək də olur.
- Təsir ikinci hissədə komandanın hər oyunçusunun bütün göstəricilərinə faizlə tətbiq olunur. Ehtiyatlara da şamil olunur, çünki onlar da soyunub-geyinmə otağında idi:

| | Öndə | Bərabər | Geridə |
|---|---|---|---|
| Sakit danış | +2% | +1% | −1% |
| Ruhlandır | 0 | +2% | +2% |
| Daha çox tələb et | −2% | +1% | +3% |

- Kompüter menecerləri, həm ani matçlarda, həm də canlı matçda rəqib kimi, hesaba ən uyğun tonu seçir. Ona görə düzgün seçim menecerə üstünlük yox, bərabərlik verir; səhv seçim isə ona baha başa gəlir.
- Seçim edilməsə, ikinci hissə 1x sürətdə 15 saniyədən sonra özü başlayır (2x-də 7.5 s, 4x-də 3.75 s). "Sona keç" fasiləni də keçir.
- Söhbətin effekti yalnız bu matç üçündür, əhvala təsir etmir. Seçilmiş ton və faiz canlı ekranda göstərilir.

### Q21 Qərar (2) — klubun texniki heyəti (2026-12-23)

- Üç vəzifə var: fitnes məşqçisi, fizioterapevt, gənclər məşqçisi. Hər birinin səviyyəsi var: Adi (1), Yaxşı (2), Əla (3). Hər klub "Adi" ilə başlayır; köhnə save-lərdə də belədir.

| | Adi | Yaxşı | Əla |
|---|---|---|---|
| Həftəlik xərc (həftəlik gəlirin) | 0 | 1.5% | 4% |
| Fitnes: gündəlik bərpa | 18% | 20% | 22% |
| Fizioterapevt: zədə müddəti | adi | −15% | −30% |
| Gənclər: 21 yaşadək əlavə +1 xal şansı (yayda) | — | 35% | 70% |

- Xərc klubun öz gəlirinin payıdır, ona görə kiçik klub üçün də, böyük klub üçün də nisbətən eyni ağırlıqdadır. Xərc hər həftə kitablara "Texniki heyət" başlığı ilə yazılır və "Həftəlik balans"a daxildir.
- Menecer səviyyəni istədiyi vaxt dəyişə bilər, dəyişiklik dərhal qüvvəyə minir, işə götürmə haqqı yoxdur. Büdcə mənfidirsə, daha bahalı heyət tutmaq olmaz; azaltmaq isə həmişə olar.
- Kompüter klubları hər mövsümün əvvəlində qərar verir: gözlənilən yerə görə liqanın yuxarı üçdə birində olanlar hər üç vəzifədə "Yaxşı", qalanları "Adi". Menecerin klubu öz seçimini saxlayır. Yoxlamada "Yaxşı" heyətli klublar gəlirlərinin 1.9%-ni buna xərcləyib, mövsümü orta hesabla +€53.7M ilə bitirdilər; büdcəsi mənfiyə düşən olmadı.
- Gənclər məşqçisi yalnız "Adi"dən yuxarı olanda təsadüfi ədəd çəkir, ona görə adi heyətli klubların inkişafı əvvəlki kimidir.

### Q21 Qərar (3) — kubok və Avropa statistikası (2026-12-23)

- Statistika səhifəsindəki seçim qruplara bölündü: "Liqalar", "Ölkə kubokları", "Avropa" (Çempionlar, Avropa və Konfrans liqaları). Səhifə əvvəlki kimi menecerin öz liqası ilə açılır.
- Yüksəlmə pley-off-u siyahıya salınmadı: bir neçə matçdır və cədvəlləri boş qalır.
- Komanda formu cədvəlində yalnız matç oynamış klublar görünür. Səbəb: kubokda püşkdən sonra boş keçən və ya artıq çıxmış klublar boş sətir kimi görünürdü.
- Form artıq eyni həftənin günlərini də nəzərə alır: həftə ortası Avropa matçı ilə həftə sonu liqa matçı düzgün ardıcıllıqla yazılır.
- Reytinq siyahısının həddi (ən azı 3 matç) kuboklarda da eynidir. Kubokun əvvəlində siyahı boş qalır, bu normaldır.

## Q22 — Növbəti siyahı (2026-12-23)

Q21 bitdi. Növbəti üç iş:

1. **Sponsor müqaviləsi.** Mövsüm başında menecerə üç təklif gəlir: böyük sabit məbləğ, kiçik sabit məbləğ və hər qələbəyə bonus, ya da yerə görə böyük mükafat. Seçim bir mövsümlükdür. Pul kitablara ayrıca başlıqla yazılır. Kompüter klubları ən təhlükəsiz təklifi götürür.
2. **Kapitan.** Menecer heyətdən kapitan seçir. Kapitan meydanda olanda komanda fasilə söhbətindən və uduzmaqdan daha az sarsılır. Kapitanlıqdan alınan oyunçunun əhvalı düşür.
3. **Menecerin nailiyyətləri.** Karyera səhifəsində qazanılmış nailiyyətlər: ilk çempionluq, ilk kubok, Avropa kuboku, yüksəlmə, 100 matç və s. Hər yeni nailiyyət xəbər lentinə düşür.

Növbəti iş Q22 (1).

### Q22 Qərar (1) — sponsor müqaviləsi (2026-12-23)

- Hər mövsüm hər klub üç sponsor təklifindən birini imzalayır. Müqavilənin dəyəri klubun 6 həftəlik gəliri qədərdir:

| Təklif | İmzalananda | Sonra |
|---|---|---|
| Sabit məbləğ | dəyərin hamısı | — |
| Qələbə bonusu | dəyərin yarısı | liqada hər qələbəyə dəyər × 1.2 / liqa matçlarının sayı |
| Yer bonusu | dəyərin 40%-i | mövsüm sonunda: gözlənilən yer və ya yuxarı — dəyərin 0.9-u, hər yuxarı yer üçün +0.1 (ən çox 5 yer); 1–2 yer aşağı — 0.3; daha aşağı — heç nə |

- Qələbə bonusu liqa matçlarının 42%-ni udan klub üçün sabit məbləğə bərabərdir. Güclü klub üçün sərfəlidir, zəif klub üçün risklidir.
- Yer bonusu klubun mövsüm əvvəli gözlənilən yerinə (`ExpectedFinish`, heyətin gücünə görə) bağlıdır. Gözləntini doğrultsa sabit məbləğdən çox, doğrultmasa xeyli az qazandırır.
- **Pul artmır, yalnız yeri dəyişir.** Səbəb: əvvəllər həftəlik gəlir "sponsor və televiziya" idi. Sponsoru üstünə əlavə etsəydik, hər klubun pulu ~13% artardı və transfer bazarı şişərdi. Ona görə həftəlik ödəniş gəlirin 75%-dən 62%-nə endi. Kəsilən 13% 46 həftədə 6 həftəlik gəlirə bərabərdir, yəni sponsorun dəyərinə. Sabit məbləğ seçən klub əvvəlki qədər pul alır, sadəcə qabaqcadan.
- Təkliflər mövsümün 3-cü həftəsinin sonuna qədər açıqdır. Seçim etməyən klub (bütün kompüter klubları da) 3-cü həftədən sonra sabit məbləği avtomatik imzalayır. Bu, menecer klubu mövsümün əvvəlində dəyişəndə (Allah rejimində və ya yeni işə keçəndə) də seçim imkanı verir.
- Mövsüm keçidində bütün müqavilələr bitir, yeni mövsümdə təkliflər yenidən açılır.
- Pul kitablara yeni "Sponsor" başlığı ilə yazılır və `ClubBooks.Close` onu keçən mövsümə köçürür.
- Köhnə save-lərdə 3-cü həftədən sonra gələn ilk həftə klublar sabit məbləği alır. Mövsümün ortasındadırsa, bu bir dəfəlik kiçik qazancdır; ayrıca düzəltmədim.
- Xəbər lentinə yazılmır: seçim menecerin öz hərəkətidir, avtomatik imzalanma isə klub səhifəsində görünür.

### Q22 Qərar (2) — kapitan (2026-12-23)

- Menecer heyət səhifəsində istənilən oyunçunu kapitan təyin edir. Təyin etməyibsə və ya kapitan klubdan gedibsə, kapitanlıq təbii liderə keçir: reytinq üstəgəl 24 yaşdan yuxarı hər il üçün 0.5 xal. Kompüter klublarında kapitan həmişə təbii liderdir.
- **Fasilədə söhbət:** kapitan meydandadırsa, söhbətin mənfi təsiri yarıya enir (−2% → −1%, −1% → 0). Müsbət təsir dəyişmir. Səbəb: kapitan pis seçilmiş tonu soyunma otağında yumşaldır, amma yaxşı tonu gücləndirmir.
- **Məğlubiyyət:** kapitan matçda oynayıbsa, həmin matçda oynayan bütün oyunçuların əhvalı məğlubiyyətdən 2 xal az düşür (−3 əvəzinə −1). Ehtiyatda qalanların əhvalı buna görə dəyişmir.
- **Dəyişmək:** yeni kapitanın əhvalı +5 artır, kapitanlığı itirənin əhvalı −8 düşür. Eyni oyunçunu yenidən təyin etmək heç nəyi dəyişmir. Kompüter klublarının təbii lideri dəyişəndə əhval dəyişmir, çünki bunu heç kim qərar vermir.
- Təsir bilərəkdən kiçikdir: kapitan oyunun nəticəsini yox, uduzan və ya pis danışılan matçın zərərini azaldır.

### Q22 Qərar (3) — menecerin nailiyyətləri (2026-12-23)

- 13 nailiyyət var:
  - **Matç və qələbə:** İlk qələbə; 50, 100 və 250 matç; 100 qələbə.
  - **Kuboklar:** Liqa çempionu, Kubok qalibi, Dubl, Avropanın zirvəsi (Çempionlar Liqası), Avropa Liqası qalibi, Konfrans Liqası qalibi.
  - **Digər:** Yüksəlmə, Səyyah (3 fərqli klub).
- **Kubok kimə sayılır:** menecerin həmin il idarə etdiyi kluba. Mövsümün ortasında klubdan getdisə, köhnə klubun sonradan qazandığı kubok ona sayılmır.
- **Dubl:** liqa və ölkə kuboku eyni mövsümdə qazanılmalıdır.
- **Yüksəlmə:** ilk iki yerlə yüksəlmə mövsüm keçidində sayılır, pley-off qələbəsi isə final həftəsində.
- **Bir dəfəlik:** hər nailiyyət bir dəfə qazanılır və xəbər lentinə bir dəfə düşür. Qazanıldığı il saxlanılır.
- **Köhnə save-lər:** qazanılmış nailiyyətlər ilk yoxlamada səssizcə əlavə olunur, xəbər yazılmır. Səbəb: köhnə karyeranın bütün nailiyyətləri birdən lentə düşüb onu doldurmasın.
- **Saxlama:** nailiyyətlər adla saxlanılır (`Season.AchievementsJson`), rəqəmlə yox. Ona görə siyahı sərbəst dəyişdirilə bilər, sırası append-only deyil.
- **Göstərilmə:** karyera səhifəsində hamısı görünür; qazanılmayanlar solğundur. Xəbər karyera səhifəsinə aparır.

## Q23 — Növbəti siyahı (2026-12-23)

Q22 bitdi. Növbəti üç iş:

1. **Gənclər akademiyasından gələn oyunçular.** Hər yay klubun gənclər məşqçisinin səviyyəsindən asılı olaraq 1–3 gənc (16–17 yaş) gəlir. Menecer onları heyətə götürür və ya buraxır. Bunun üçün əvvəlcə mövcud gənclər akademiyasının (`YouthAcademy`) nə etdiyini yoxlamaq lazımdır.
2. **Matç öncəsi rəqib hesabatına skautun tövsiyəsi.** Rəqibin zəif tərəfinə görə bir taktika təklifi, məsələn "Sol cinahları zəifdir, sağdan hücum edin".
3. **Mövsümün xülasəsi.** Mövsüm keçidi pəncərəsində menecerin ilinə qısa baxış: ən yaxşı və ən pis nəticə, ən yaxşı oyunçu, qazanılan nailiyyətlər.

Növbəti iş Q23 (1).

### Q23 Qərar (1) — akademiyadan gələn gənclər (2026-12-23)

- **Mövcud `YouthAcademy` toxunulmadan qalır.** O, təqaüdə çıxanların yerinə hər kluba avtomatik gənc qoyur ki, heyətlər kiçilməsin. Yeni akademiya ondan ayrıdır: yalnız menecerin klubu üçündür və qərarı menecer verir.
- **Neçə gənc:** gənclər məşqçisinin səviyyəsi qədər: 1, 2 və ya 3.
- **Hansı mövqe:** hər gənc heyətin balansdan ən uzaq xəttinə gəlir (balans: 3 qapıçı, 9 müdafiəçi, 9 yarımmüdafiəçi, 5 hücumçu). Bərabərlikdə təsadüfi seçilir.
- **Reytinq:** heyətin orta reytinqindən 15 aşağı, məşqçinin hər səviyyəsi üçün +2, üstəgəl 0–4 təsadüfi; ən azı 48. Avtomatik gələnlərdən (11 aşağı, ən azı 54) bir az zəifdir, çünki bunlar əlavə oyunçulardır, itkinin əvəzi deyil.
- **Yaş:** 16–17. Milliyyət: heyətdə ən çox olan milliyyət.
- **Gözləmə:** gənclər heyətə dərhal girmir, `Season.AcademyJson`-da növbəti yaya qədər gözləyir. Səbəb: oyunda oyunçunu sərbəst buraxmaq yolu yoxdur, avtomatik heyətə girsəydilər menecer istəmədiyi gənci saxlamalı olardı.
- **Heyətə götürmək:** 3 illik ilk müqavilə, liqanın maaş qaydası ilə; nömrə 30-dan başlayaraq ilk boş nömrə; ehtiyatda başlayır. Heyət 32 nəfərdirsə, götürmək olmur.
- **Növbəti yay:** qərar verilməyən gənclər gedir, yerinə yeniləri gəlir. Menecer işdən çıxarılıbsa, o yay gənc gəlmir.
- **Xəbər:** yay xəbərlərində "Akademiyadan {n} gənc gəldi", klub səhifəsinə aparır.

### Q23 Qərar (2) — skautun tövsiyəsi (2026-12-23)

- **Yer:** rəqib hesabatı səhifəsində "Skautun tövsiyəsi" bölməsi. Hər tövsiyənin yanında "Tətbiq et" düyməsi var; o, menecerin taktikasında yalnız həmin göstərişi dəyişir.
- **Skaut matçı mühərrikin özündə oynadır.** Əvvəlcə tövsiyəni kanal gücündən hesablamağı sınadım ("onların sağ cinahı zəifdir, oyunu genişləndirin"). 40 real matçın 36-sında eyni şeyi, "Geniş"i təklif etdi. Mühərriki yoxlayanda məlum oldu ki, bu tövsiyə səhvdir: 3000 matçlıq sınaqda "Dar" oyun hər halda, hətta rəqibin cinahı zəif olanda da, ən yaxşı nəticəni verir. Yəni bərabər müqayisə mühərrikin həqiqətən mükafatlandırdığı şeyi göstərmirdi. Ona görə skaut indi matçı oynadır:
  - indiki taktika ilə 150 dəfə;
  - beş göstərişin hər birini (presinq, temp, oyunun eni, müdafiə xətti, ötürmə) bir-bir o biri iki səviyyəyə dəyişərək, hər biri 150 dəfə.
  - Rəqibi kompüter menecer qurur, matç günündəki kimi. Bütün variantlar eyni təsadüf ardıcıllığı ilə oynanır (eyni seed), yəni fərq ayardan gəlir, bəxtdən yox. Seed matçın id-sindən götürülür, səhifəni yeniləyəndə tövsiyə dəyişmir.
- **Nə təklif olunur:** matç başına ən azı 0.10 xal artıran dəyişikliklər, ən çoxu iki, ən faydalısı birinci. Mətndə hər iki variantın orta hesabı və xalı yazılır. Heç biri belə deyilsə: "Taktikanız bu rəqibə qarşı yaxşıdır".
- **Ayrıca sorğu:** hesablama ~1–2.5 saniyə çəkir (11 ayar × 150 matç). Hesabat bunu gözləməsin deyə tövsiyə `GET .../opponent/advice` ilə ayrıca yüklənir; səhifədə "Skaut matçı oynadır…" görünür.
- **Gizli reytinqlər:** sınaq matçları oyunçuların əsl göstəriciləri ilə oynanır, çünki mühərrik onlarla işləyir. Tövsiyə heç bir reytinqi göstərmir, yalnız orta nəticəni.
- **Taktika yalnız canlı matçda işləyir.** Ani oynanan matçlarda (həftəni oynat) mühərrik hər iki komandanı kompüterə verir. Kartda bu yazılıb.
- **Mühərrik balansı haqqında qeyd:** "Geniş" oyunun heç vaxt sərfəli olmaması mühərrikin balans problemidir. Bu iş ona toxunmur; növbəti siyahıya düşür.

### Q23 Qərar (3) — mövsümün xülasəsi (2026-12-23)

- **Yer:** mövsüm keçidi pəncərəsinin başında, "İliniz: {klub}" bölməsi, idarə heyətinin qərarından əvvəl.
- **Nə göstərilir:**
  - bütün turnirlərdə qeyd: matç, qələbə, heç-heçə, məğlubiyyət, qollar;
  - **ən yaxşı qələbə:** ən böyük fərq; bərabərdirsə, daha çox qol, sonra səfər qələbəsi, sonra daha gec olanı;
  - **ən ağır məğlubiyyət:** ən böyük fərq; bərabərdirsə, daha çox buraxılan qol, sonra evdə olanı, sonra daha gec olanı;
  - **ilin oyunçusu:** ən yüksək orta matç reytinqi, amma yalnız klubun matçlarının ən azı 40%-ində (ən azı 5 matçda) oynayanlar arasından;
  - **bombardir:** ən çox qol; bərabərdirsə, daha çox ötürmə;
  - bu il qazanılan nailiyyətlər, o cümlədən mövsüm keçidində verilənlər (yüksəlmə).
- **Hesablama vaxtı:** nəticələr mövsüm keçidindən əvvəl oxunur, çünki keçid ilin matçlarını silir. Oyunçu göstəriciləri keçiddə yazılan oyunçu sətirlərindən (`PlayerSeasonLines`) götürülür.
- **İşdən çıxarılan menecer** də ilinin xülasəsini görür: idarə etdiyi klubun ili.
- **Saxlanmır:** xülasə yalnız pəncərədə görünür; keçmiş illər üçün "Tarix" və karyera səhifələri var.

## Q24 — Növbəti siyahı (2026-12-23)

Q23 bitdi. Növbəti üç iş:

1. **"Geniş" oyunun mühərrik balansı.** Skautun sınaqları göstərdi ki, "Dar" en hər halda ən yaxşıdır, hətta rəqibin cinahı zəif olanda da (3000 matçlıq sınaq: zəif cinaha qarşı "Dar" 1.68 xal, "Geniş" 1.63). Cinah hücumunun keçmə ehtimalı yüksəkdir, amma onun fürsəti mərkəzdəkindən xeyli zəifdir. Məqsəd: zəif cinaha qarşı "Geniş" daha yaxşı olsun, güclü cinaha qarşı isə "Dar". Real futbol göstəriciləri (qol, zərbə, künc) dəyişməməlidir.
2. **Oyunçunun mövsümlük statistikası xəbər lentində.** Mövsümün ortasında (23. həftə) klubun ilk yarı xülasəsi: ən yaxşı oyunçu, bombardir, cədvəldəki yer, hədəfə münasibət.
3. **Kompüter klublarının məşqçi heyəti.** İndi texniki heyəti yalnız menecer seçir; kompüter klubları büdcəyə görə seçsin ki, zəngin klubların oyunçuları daha tez bərpa olunsun.

Növbəti iş Q24 (1).

### Q24 Qərar (1) — enin balansı (2026-12-23)

- **Problem:** mühərrikdə cinah hücumu tez-tez keçirdi, amma yaratdığı fürsət mərkəzdəkindən zəif idi, ona görə "Dar" en hər halda, hətta zəif cinaha qarşı da ən yaxşı idi.
- **Həll — fürsətin keyfiyyəti kanala görə:** mərkəzdən gələn fürsət 0.68, cinahdan gələn (açıq oyun zərbəsi və ya ötürmədən baş zərbəsi) 1.20 əmsalı alır (`EngineConstants.CentreChanceQuality`, `FlankChanceQuality`). Mərkəzdən keçmək asan deyil, amma keçəndə yaxşı fürsətdir; cinah isə tez açılır, indi onun fürsəti də dəyərlidir.
- **Nəticə (6000 matç, qol fərqi):**
  - bərabər komandalar arasında üç en demək olar eynidir (Dar +0.23, Normal +0.20, Geniş +0.20);
  - zəif mərkəzə qarşı "Dar" yaxşıdır (+0.69 / +0.64 / +0.59);
  - zəif cinaha qarşı "Geniş" yaxşıdır (+0.33 / +0.35 / +0.39).
- **Real göstəricilər qorunur:** real heyətlərlə 2.81 qol, 25.3 zərbə, 10.6 künc, standart vəziyyətdən qolların 26.6%-i.
- **Rədd edilən yollar:**
  - müdafiənin hücum olunan kanala uyğunlaşması: hər iki uc (Dar və Geniş) "Normal"dan yaxşı çıxdı, bu da məntiqsizdir;
  - komandanın özü zəif kanalı axtarması: fayda çox az idi və enin seçimini mənasız edirdi.
- **Testlər dəyişdi:**
  - tempo testi indi "daha çox hücum" vədini hücumların sayı ilə yoxlayır (+5%-dən çox), zərbələr isə sadəcə artmalıdır; əvvəl zərbə +3% tələb olunurdu, bu da 300 matçda səs-küy həddində idi;
  - skautun "zəif mərkəzə qarşı Dar" testi daha aydın zəiflik götürür (müdafiə −25), çünki yeni balansda kiçik zəiflikdə "Dar" ilə "Geniş" arasındakı fərq azdır.

### Q24 Qərar (2) — mövsümün ortasında xülasə (2026-12-23)

- **Nə vaxt:** klubun liqası mövsümü yarıya bölən turu oynadığı həftə (38 turdan 19-cu, 46 turdan 23-cü, 34 turdan 17-ci). Sabit "23. həftə" deyil, çünki liqaların tur sayı fərqlidir. O yarının bütün matçları oynanmayıbsa, xəbər yazılmır.
- **Kimə:** yalnız menecerin klubu üçün, ildə bir dəfə. Yeni xəbər növü: `NewsKind.MidSeason = 24` ("Mövsümün yarısı", cədvəl səhifəsinə aparır).
- **Nə yazılır:**
  - liqada yer, xal, qələbə, heç-heçə, məğlubiyyət, qollar;
  - lider ilə fərq, ya da "Cədvəlin başındasınız";
  - bombardir və ən yaxşı oyunçu: bütün turnirlər üzrə, ilin oyunçusu ilə eyni qayda ilə (klubun matçlarının ən azı 40%-i, ən azı 5 matç);
  - menecer rejimində idarə heyətinin hədəfi: "yoldasınız" və ya "N pillə geridəsiniz".

### Q24 Qərar (3) — kompüter klublarının texniki heyəti (2026-12-23)

- **Əvvəl:** kompüter klubu yalnız gözlənilən yerə baxırdı: liqanın ilk üçdə biri hər postda "Yaxşı", qalanları "Adi".
- **İndi büdcə də sayılır**, ölçü klubun banka qoyduğu həftəlik gəlirin sayıdır (başlanğıcda 12–72 həftə, ortası ~38):
  - borcu olan və ya 20 həftədən az pulu olan klub "Adi" saxlayır, nə qədər yüksəyə baxsa da;
  - ilk üçdə bir: "Yaxşı", 50 həftə və çox pulu varsa "Əla";
  - aşağıda: yalnız 50 həftə və çox pulu olan klub "Yaxşı" tutur (məsələn Brentford, Brighton, Fiorentina).
- **Nəticə:** başlanğıcda "Əla" heyəti Arsenal, Man City, Man Utd, Chelsea, Real Madrid, Barcelona, Juventus, Como, Atalanta və Rangers kimi zəngin güclü klublar tutur; İspaniyanın orta klublarının çoxu (Valencia, Osasuna, Getafe) pulsuzluqdan "Adi" qalır. Seçim hər mövsüm keçidində yenilənir; "Əla" heyət həftəlik gəlirin 12%-i qədərdir, ona görə xərcləyən klubun pulu azalır və növbəti il aşağı düşə bilər.
- **Menecerin klubu** öz seçdiyi heyəti saxlayır, əvvəlki kimi.

## Q25 — Növbəti siyahı (2026-12-23)

Q24 bitdi. Növbəti üç iş:

1. **Ayın oyunçusu.** Hər dörd həftədən bir menecerin liqasında ən yüksək orta reytinqli oyunçu xəbər lentinə düşür; o, menecerin oyunçusudursa, bu qeyd olunur və oyunçunun əhvalı qalxır.
2. **Matçdan əvvəl mətbuat konfransı.** Menecer matçdan əvvəl bir ton seçir (təriflə, təzyiq et, sakit qal). Ton komandanın əhvalına və bəzən formuna təsir edir; böyük matçlarda təsir daha güclüdür.
3. **Mövsümün ortasında transfer pəncərəsində kompüter klublarının ehtiyacı.** Zədələnən və ya formdan düşən əsas oyunçunun yerinə kompüter klubu qış pəncərəsində oyunçu axtarsın.

Növbəti iş Q25 (1).

### Q25 Qərar (1) — ayın oyunçusu (2026-12-23)

- **Nə vaxt:** hər 4 mövsüm həftəsindən bir (4, 8, 12… həftələr), menecerin liqası üçün.
- **Kim:** o 4 həftədə liqa matçlarında ən yüksək orta reytinq. Şərt: həmin dövrün turlarından biri xaric hamısında oynamaq, ən azı 2 matç. Bərabərlikdə daha çox qol + ötürmə, sonra daha çox matç.
- **Menecerin oyunçusudursa:** xəbərdə qeyd olunur və oyunçunun əhvalı 6 xal qalxır. Bu, xəbər lentinin hər şeyi yalnız oxuması qaydasından kiçik bir istisnadır: mükafat xəbərin özüdür, ayrıca sistem açmağa dəyməz.
- Yeni xəbər növü `NewsKind.PlayerOfTheMonth = 25` ("Ayın oyunçusu", statistika səhifəsinə aparır).

### Q25 Qərar (2) — matçdan əvvəl mətbuat konfransı (2026-12-23)

- **Mövcud olanla fərqi:** matçdan sonrakı mətbuat konfransı (`Careers/PressConference.cs`, idarə panelində) olduğu kimi qalır. Bu yenisi matçdan **əvvəl**dir: rəqib hesabatı səhifəsində, klubun növbəti matçı üçün bir dəfə.
- **Üç ton (`PressTone`, yeni append-only enum):**
  - **Təriflə:** hamının əhvalı +4; amma klub aydın favoritdirsə (ilk 11-in orta reytinqi rəqibdən 3+ xal yüksək) cəmi +1, çünki oyunçular bunu asan matç kimi eşidir.
  - **Tələbkar ol:** formda olanlar (form ≥ 7.0) +3, formdan düşənlər (form < 5.9) −4, qalanlar dəyişmir.
  - **Sakit qal:** hər oyunçunun əhvalı adi səviyyəyə (65) doğru fərqin 30%-i qədər yaxınlaşır.
- **Böyük matç:** Avropa və ya kubok matçı, ya da liqada ilk dördlükdə gözlənilən rəqib. Tərif və tələb 1.5 dəfə güclü olur; sakitlik dəyişmir.
- **Seçimdən əvvəl** hər ton üçün neçə oyunçunun əhvalının qalxacağı, enəcəyi və orta dəyişiklik göstərilir, ki menecer nəticəni əvvəlcədən görsün.
- **Saxlanan:** `Season.PreMatchPressMatchId`, `Season.PreMatchPressTone` (bir matça bir konfrans).

### Q25 Qərar (3) — qışda uzun zədəli əsas oyunçunun yeri (2026-12-23)

- **Təcili ehtiyac:** kompüter klubunun ən yaxşı 11 oyunçusundan biri 8 matç və daha çox zədəlidirsə, ehtiyatda da həmin xətdə ondan ən çox 4 xal aşağı sağlam oyunçu yoxdursa, klubun təcili ehtiyacı var.
- **Qış pəncərəsində** belə klub təsadüfə buraxmadan (adi iştah 30%-dir) mütləq bazara çıxır və o xətdə zədəlidən ən çox 3 xal aşağı oyunçu axtarır. Bir neçə zədəli varsa, ən yaxşısının yeri birinci doldurulur.
- **Yayda** dəyişiklik yoxdur: yay fasiləsində zədələr sağalır, adi ehtiyac qaydası işləyir.
- Pəncərədə 3 alış həddi, büdcə və maaş yoxlamaları əvvəlki kimidir.
- **Formdan düşən əsas oyunçu** üçün alış etmədim: form həftədən həftəyə dəyişir və kompüter menecerləri onu onsuz da formda olan ehtiyatla əvəz edir. Zədə isə konkret və uzunmüddətlidir.

## Q26 — Növbəti siyahı (2026-12-23)

Q25 bitdi. Növbəti üç iş:

1. ~~**İlin oyunçusu mükafatları liqa üzrə.**~~ Yoxlayanda məlum oldu ki, bu artıq var: mövsüm keçidində hər liqanın ilin oyunçusu, gənc oyunçusu, bombardiri və mövsümün komandası seçilir (`Careers/SeasonAwards.cs`), tarixə yazılır və xəbər lentinə düşür. Yerinə: **matç gününün xatırladıcısı** — idarə panelində növbəti matçın kartından skautun tövsiyəsinə və matçdan əvvəl mətbuat konfransına bir kliklə keçid, konfrans keçirilməyibsə qeyd.
2. **Rəqib menecerin taktiki reaksiyası canlı matçda daha görünən olsun.** Kompüter meneceri matç ərzində taktika dəyişəndə lentdə qısa qeyd çıxsın ("Rəqib presinqi artırdı"), ki menecer cavab verə bilsin.
3. **Klubun maliyyə hesabatı qrafiki.** Klub səhifəsində son həftələrin büdcə dəyişməsi qrafiklə göstərilsin (gəlir, maaş, transfer, digər).

Növbəti iş Q26 (2), sonra (1) və (3).

### Q26 Qərar (2) — kompüter menecerinin taktika dəyişikliyi lentdə (2026-12-23)

- Kompüter meneceri matç ərzində (1-ci dəqiqədən sonra) oyun tərzini və ya göstərişlərini dəyişəndə matçın hadisələrinə yeni növ yazılır: `MatchEventType.TacticChange = 10` (oyunçusuz).
- **Mətn sabitdir**, təsadüfi seçim yoxdur, ona görə matçın təsadüfi ardıcıllığı və nəticələri dəyişmir. Nümunə: "Taktika (Arsenal): hücuma keçdi; presinqi artırdı, tempi artırdı, müdafiə xəttini qaldırdı."
- Matçdan əvvəlki plan yazılmır, yalnız matç ərzindəki dəyişiklik: geridə qalanda hücum, hesabı qoruyanda geri çəkilmə və s.
- Ani oynanan matçlarda da yazılır, ona görə matç səhifəsinin hadisələrində də görünür (♟ işarəsi).

### Q26 Qərar (1) — matç gününün xatırladıcısı (2026-12-23)

- İdarə panelinin "Növbəti matç" kartı matçdan əvvəl mətbuat konfransının vəziyyətini göstərir: keçirilməyibsə rəqib hesabatına aparan qeyd (böyük matçdırsa bu da yazılır), keçirilibsə seçilən ton.
- Skautun tövsiyəsi üçün ayrıca keçid əlavə etmədim: kartdakı "Rəqib haqqında hesabat" düyməsi onsuz da həmin səhifəyə aparır.

### Q26 Qərar (3) — büdcə qrafiki (2026-12-23)

- **Klub səhifəsində** "Büdcə həftələr üzrə" xətt qrafiki: menecerin klubunun hər həftənin sonundakı büdcəsi, üzərinə gələndə həftənin rəqəmi, ilin əvvəlindən dəyişiklik; klub borca düşübsə sıfır xətti.
- **Saxlanma:** `Season.BudgetHistoryJson`, yalnız menecerin klubu üçün, həftə bağlananda (transfer bazarından sonra) bir nöqtə. Hər nöqtə klubu da yazır, işini dəyişən menecer yalnız yeni klubunun həftələrini görür. Yeni il başlayanda təmizlənir.
- Gəlir və xərclərin başlıqlar üzrə bölgüsü onsuz da "Klubun hesabları" cədvəlindədir, ona görə qrafik yalnız büdcənin gedişatını göstərir.

### Kamalın baxışı: Q24–Q26 (2026-12-23)

Kamal doqquz işi bir-bir nəzərdən keçirdi.
- **Qalır:** enin balansı, mövsümün ortasında xülasə, kompüter klublarının texniki heyəti, ayın oyunçusu, qışda uzun zədəli oyunçunun yeri, rəqibin taktika qeydi, büdcə qrafiki.
- **Silindi:** matçdan əvvəl mətbuat konfransı (Q25 (2)). Oyunda matçdan sonrakı konfrans onsuz da var, ikincisi artıq idi. Onunla birlikdə idarə panelindəki xatırladıcı (Q26 (1)) da silindi, çünki yalnız ona aid idi. Bazadakı iki sütun `RemovePreMatchPress` migrasiyası ilə götürülür; `PressTone` enumu da silindi.

## Q27 — Kod yoxlamasındakı 13 səhv (2026-12-23)

Kamal kod yoxlamasından 13 bəndlik siyahı gətirdi. Hər bəndi kodda yoxladım, hamısı təsdiqləndi və düzəldildi. Burada yalnız məhsul qərarı tələb edənlər yazılıb; qalanları sadə səhv idi (texniki detallar worklog-un 68-ci bölməsində).

- **(1) Ani simulyasiyada menecerin klubu.** Menecerin heyəti, sxemi və tapşırıqları dəyişmədən oynayır. Kompüter yalnız "köməkçi" kimi matçın məcbur etdiyi dəyişiklikləri edir: zədəli oyunçunu, qovulmuş qapıçını və planlanmış vaxtlarda yorğun oyunçunu dəyişir. Taktikaya və heyətə toxunmur, matçdan əvvəl rotasiya da etmir. Oyun tərzi saxlanmadığı üçün ani matçda "Balanslı" oynanılır; canlı matçda isə menecer onu özü seçir.
- **(3) Klubsuz menecer yayda.** İl ərzində işdən çıxarılıb heç bir təklifi qəbul etməyən menecerə mövsüm keçidində yeni təkliflər gəlir. Bunlar onun reputasiyasına görə verilir, onu çıxaran klub isə siyahıda olmur.
- **(5) Kubok qalibi reserv komandadırsa** Avropaya getmir. Onun yeri cədvəldə növbəti klubun olur, kubok olmayan ölkədə olduğu kimi.
- **(7) Boş həftələr.** Liqanın oynamadığı həftədə də zədələr sağalır və əhval-ruhiyyə normala qayıdır, çünki zədə zamanla keçir. Cəza isə yalnız liqanın oynadığı həftədə çəkilir, çünki cəza matçı buraxmaqla çəkilir.
- **(8) İdarə heyəti** meneceri yalnız liqa turu olan həftədə mühakimə edir. Beləcə qısa liqada da etimad hər tur üçün bir dəfə dəyişir.
- **(10) Yüksəlmə və düşmə.** Klubun gəliri yeni liqanın səviyyəsinə keçir, maaş nisbəti ilə eyni payda (ikinci liqa 30%). Düşəndə hər müqavilənin "düşmə bəndi" maaşı eyni payda azaldır, beləcə maaş fondu gəlirə nisbətən əvvəlki kimi qalır. Yüksələndə maaşlar dəyişmir, yeni müqavilələr yeni liqanın maaşı ilə bağlanır.
- **(11) Tərk edilən klub.** Menecer işdən çıxarılanda və ya başqa kluba keçəndə köhnə klubunda məşq yenidən "Normal" olur, standart vəziyyət icraçıları və kapitan da sıfırlanır. Artıq keçirilmiş məşq həftələri isə yay inkişafında yenə sayılır.
- **(12) Gənclər məşqçisi.** Onun işi yalnız yayda oxunur. Ona görə daha yüksək səviyyəli gənclər məşqçisi tutulanda mövsümün keçən həftələri üçün haqq fərqi dərhal ödənir, `Ledger.Staff` başlığı altında. Beləcə ilin hansı həftəsində tutulsa da, il ərzində eyni məbləğ ödənir. Bu məbləğ klub səhifəsində səviyyə düyməsinin izahında göstərilir. Fitnes məşqçisi və fizioterapevt hər həftə təsir edir, onlara bu qayda tətbiq olunmur.

## Q28 — Saytın yeni vizual kimliyi (2026-12-24)

Kamal tam yeni, "AI kimi görünməyən", premium futbol menecer oyunu görünüşü istədi; funksionallıq dəyişməməli idi. Qərarlarım:

- **Rəng.** Bənövşəyi tema tamamilə getdi. Fon qrafit-göydür (#080b10), səthlər bir pillə açıqdır, sərhədlər incə xətdir. İnterfeysin özü monoxromdur: əsas düymə təbaşir-ağdır (#eef2ea, tünd yazı), tək vurğu soyuq mavidir (#3ec6e0) və yalnız fokus, irəliləyiş və menecerin öz klubu üçündür. Qalan rənglər məlumatdır: nəticə, mövqe, zona, kart. Heç bir yerdə rəng keçidi (gradient düymə), parıltı və şüşə effekti yoxdur.
- **Şrift.** Inter (ümumi SaaS görünüşü) Archivo ilə əvəz olundu. Başlıqlar eyni ailənin dar, ağır variantıdır (font-stretch 66–72%), etiketlər və cədvəl başlıqları IBM Plex Mono-dur (yayım qrafikasındakı xırda yazı kimi).
- **Forma.** Künclər 4–6 px-dir, kartın kölgəsi yoxdur. İdarə panelində bölmələr qutuya salınmır: başlıq dar böyük hərflərlə yazılır və yanından incə xətt uzanır. Yalnız cədvəl, növbəti matç və taktika lövhəsi öz səthində durur.
- **Futbol elementləri.** Növbəti matç qaranlıq meydança üzərində matç günü qrafikası kimidir (biçmə zolaqları, mərkəz dairəsi, iki klub üz-üzə, "VS"). Formada olan oyunçu reytinqi küncdə olan oyunçu kartıdır. Meydançalar (heyət, canlı matç, taktika) parlaq yaşıldan tünd, zolaqlı çəmənə keçdi. Hər yarışın öz rəng nişanı var (ÇL göy, AL narıncı, KL yaşıl, kubok qırmızı).
- **Fotosuz oyunçular.** Kiçik ölçüdə baş hərflər mövqe rəngli dairədə, böyük ölçüdə mövqe rəngli silueti olan portret çərçivəsi. `PlayerAvatar` artıq `photoUrl` qəbul edir: foto əlavə olunanda hər yerdə avtomatik görünəcək, açılmasa çəkiliyə qayıdacaq. Loqosu olmayan klub üçün gerb dairə yox, qalxan formasındadır.
- **Toxuma.** Fonun üstündə çox zəif dən (noise) var ki, böyük qaranlıq sahələr boş ekran kimi görünməsin.

## Q29 — İstifadəçi kimi oynayanda çatışanlar (2026-12-24)

Yeni hesab açıb Napoli ilə menecer rejimində bir neçə həftə oynadım: canlı matç, həftələr, transfer bazarı, klub səhifəsi. Gördüklərimə görə dörd iş əlavə etdim.

- **Matçdan əvvəlki ekran.** "Matçı oyna" əvvəllər yalnız "Başlamağa hazırsınız" yazısı və bir düymə açırdı: kiminlə, harada oynadığım görünmürdü. İndi orada bunlar var: yarış, həftə, gün, iki klubun gerbi; menecerin ilk 11-i, hər oyunçunun kondisiyası; zədəli və cəzalılar; iki klubun son beş nəticəsi; skautun rəqib haqqında qeydləri. Başlanğıc oyun tərzi (müdafiə/balanslı/hücum) və sürət də burada seçilir. Əvvəllər həmişə "Balanslı, 1x" başlayırdı.
  - İlk 11-də zədəli və ya cəzalı oyunçu varsa, qırmızı xəbərdarlıq çıxır. Kondisiyası 75%-dən aşağı olan oyunçu da adı ilə göstərilir.
  - Skautun hesabatı növbəti matç üçündür. Açılan matç başqadırsa, rəqib bölməsində yalnız forma görünür.
- **Oynanmış matça qayıdanda** canlı səhifə artıq "Matçı başlat" göstərmir, matçın hesabatına keçir. Əvvəllər brauzer matçın ortasında bağlananda server matçı sona qədər oynayırdı. Qayıdan menecer isə yenə başlat düyməsini görürdü və basanda "artıq oynanılıb" xətası alırdı. Bunun üçün `GET /api/matches/{id}` əlavə olundu: hansı mövsüm, kim oynayır, matç bitibmi.
- **Canlı matçda "Meydandakılar" paneli.** Taktikanın altında menecerin meydandakı oyunçuları görünür: oynadığı rol, qalan gücü (60%-dən aşağı qırmızıdır), sarı vərəqəsi. Zədələnən və qovulanlar ayrıca göstərilir. Əvəzetmə düyməsi də buradadır. Əvvəllər kimin yorulduğunu yalnız əvəzetmə pəncərəsini açanda görmək olurdu.
- **Transfer bazarında izləmə siyahısı.** Hər oyunçu kartında ulduz var, "İzlədiklərim" düyməsi yalnız onları göstərir. Siyahı serverdə, mövsümdə saxlanır (`Season.ShortlistJson`, `Transfers/Shortlist.cs`): hər cihazda eynidir və illər boyu qalır. Ən çox 30 oyunçu, öz oyunçun olmaz. Oyunda heç nəyi dəyişmir, yalnız menecerin qeydidir.

Kiçik düzəlişlər:
- **İdarə panelindəki kubok kartı** "Kubok mövsüm bitəndən sonra başlayır" yazırdı. Halbuki kuboklar indi mövsüm içində oynanır. Ölkə kuboku olan mövsümdə kart menecerin kubokunu göstərir: növbəti tur, həftə və rəqib, ya da necə çıxdığı və ya kim qazandığı. Köhnə formatlı mövsümdə köhnə kart qalır.
- **"Oyunçu" kartı** liqanın bombardir siyahısından oxuyur. Klubun heç bir oyunçusu o siyahıda olmayanda kart matçlardan sonra da "Hələ statistika yoxdur" yazırdı. İndi belə halda klubun ən çox oynayan oyunçusunu göstərir.
- **Canlı matçın tablosunda** klubların gerbi görünür (əvvəllər baş hərfli qalxan idi).
- **Canlı matçın qeydinə yazılan düzülüş.** Səhifə həmişə "4-4-2" göndərirdi və matçın qeydinə (`TeamTactics`) bu yazılırdı. Mühərrik isə klubun öz düzülüşünü oynadırdı. İndi qeydə klubun öz düzülüşü yazılır.

## Q30 — Heyətlər EA FC 27-yə yenilənir, statlar mövqeyə görə ±1 dəyişir (2026-12-28)

Kamal bütün 18 liqanın heyətlərini ən son vəziyyətə və EA FC 27 reytinqlərinə gətirməyi istədi: hər liqaya bir agent. Səbəb: Enzo Fernández seed-də 83 idi, EA-da isə 86-dır. Bir də hər statın mövqeyə görə 1 artırılmasını və ya azaldılmasını istədi, nümunə olaraq: "orta sahadırsa pasını, zərbəsini artır, müdafiəsini azalt". Qərarlarım:

- **Mənbələr.** Heyətin tərkibi və nömrələr Wikipedia-dan götürülür, reytinqlər ea.com-dan (FC 27). FC 27 kartı yoxdursa, FC 26 kartı götürülür (fut.gg). İkisində də yoxdursa, oyunçu heyətə daxil edilmir. Transfermarkt istifadə olunmur, Cloudflare yan keçilmir.
- **Ümumi reytinq dəyişmir.** EA-nın reytinqi olduğu kimi qalır. ±1 yalnız altı stata tətbiq olunur.
- **±1 qaydası.** Hər stat düz 1 dəyişir: xəttin güclü tərəfi olan üç stat +1, qalan üçü −1. Ona görə oyunçunun statlarının cəmi dəyişmir və matçda gücü artıb-azalmır.
  - **GK:** diving, handling, reflexes +1; kicking, speed, positioning −1. Sahə oyunçusu statları həmişəki qaydaya görə bunlardan yazılır (pace=speed, passing=kicking, dribbling=positioning, defending=reflexes, physical=handling; shooting=20 dəyişmir).
  - **DEF:** defending, physical, pace +1; shooting, dribbling, passing −1.
  - **MID:** passing, shooting, dribbling +1; defending, pace, physical −1.
  - **FWD:** shooting, dribbling, pace +1; defending, passing, physical −1.
  - Hər stat 1–99 arasında saxlanır. Mövqe olaraq oyunçunun seed-dəki `position` sahəsi götürülür.
- **Bazar dəyəri.** Seed-də olan oyunçu öz `marketValue`-sini saxlayır. Yeni oyunçunun real dəyəri yoxdur, ona düstur qiymət verir.
- **Heyət qaydaları** əvvəlki kimidir: klubun düzülüşü saxlanır, ilk 11 hər mövqedə ən yüksək reytinqli oyunçudan qurulur, heyətdə 17–32 oyunçu olur və ən azı 2 qapıçı olur.
- **Gələcək transferlər sayılmır.** Wikipedia bəzi keçidləri vaxtından əvvəl göstərir ("2027–" və ya hələ nömrəsi olmayan icarə). Belə oyunçu indiki klubunda qalır: Richarlison (Spurs), Akieme (Reims), Oermann (Leverkusen). Trabzonspor-da Richarlison-un yerinə Onuachu, Wolfsburg-da Oermann-ın yerinə Adjetey başlayır. El-Abdellaoui həm Celta-da, həm Celta Fortuna-da göstərilirdi. O, Celta Fortuna-da qalır: orada ilk 11-dədir və onsuz klubda 16 oyunçu qalardı.
- **Kartı olmayan bəzi oyunçular seed-dəki rəqəmləri ilə qaldı.** Bu, yalnız klubun oynana bilməsi üçün edildi: 17 oyunçu və ya 2 qapıçı tamamlansın deyə. Moreirense-də 2, Ascoli, Benevento və Südtirol-da 1 qapıçı, Celta Fortuna-da 5, Sabadell-də 4 oyunçu. Qalan kartsız oyunçular (təxminən 710, əsasən gənclər) heyətə daxil edilmədi.

**Geri qaytarmaq.** ±1 qaydası birləşdirmə skriptində bir yerdədir. Onu söndürüb skripti yenidən işlətmək kifayətdir. Bütün dəyişikliyi geri almaq üçün `squads.json`-u git-dən bərpa etmək olar.

## Q31 — Bazar dəyəri hər oyunçu üçün öz düsturumuzla hesablanır (2026-12-29)

Kamal oyunun qiymətlərinin "bizə məxsus" olmasını istədi: seed-dəki real dəyərlər (footballtransfers) yox, hamıya eyni düstur. Səbəb: real dəyərlər reytinqə uyğun gəlmirdi. Məsələn, Wirtz 89 reytinqlə 74.7 milyon €, Bellingham 90 reytinqlə 147.5 milyon € idi. Düsturu və liqa əmsallarını Kamal seçdi, kod `Transfers/PlayerValuation.cs`-dədir.

```
dəyər = 300 000 € × 1.21^(min(reytinq, 76) − 55) × 1.14^(max(reytinq − 76, 0))
        × yaş əmsalı × mövqe əmsalı × liqa əmsalı
```

- **Əyri.** Reytinq 76-ya qədər hər xal ×1.21, 76-dan sonra ×1.14. Real bazarda ən yuxarıda qiymət yavaş artır. 55 və aşağısı əyrinin başlanğıcıdır (300 000 €). Nəticə 100 000-ə yuvarlanır, ən az 100 000 €, ən çox 200 milyon €.
- **Yaş əmsalları** əvvəlki kimidir. **Mövqe əmsalları:** GK 0.75, DEF 0.92, MID 1.10 (əvvəl 1.00; Kamal yarımmüdafiəçini hücumçuya yaxınlaşdırdı), FWD 1.15.
- **Liqa əmsalı** oyunçunun indiki klubunun liqasından götürülür: İngiltərə 1.10, İspaniya 1.05, İtaliya 1.00, Almaniya 1.00, Fransa 1.00, Portuqaliya 0.70, Hollandiya 0.70, Belçika 0.60, Şotlandiya 0.55, Avstriya 0.55, İsveçrə 0.55, Türkiyə 0.50, Danimarka 0.40, İngiltərə 2 0.35, İspaniya 2 0.32, İtaliya 2 0.30, Almaniya 2 0.28, Fransa 2 0.25. Cədvəldə olmayan yeni liqa 0.50 alır. Oyunçu başqa liqaya keçəndə dəyəri də dəyişir.
- **Seed-dəki `marketValue` qiymət vermir**, amma silinmir. Oyunçu inkişaf etdikcə yenə yenilənir (`Revalue`), ona görə geri qayıtmaq istəsək, rəqəm hələ də mənalı olacaq.
- **Başlanğıc büdcə** (heyət dəyərinin 25%-i) indi də dəyərdən hesablanır, ona görə klubların büdcəsi yeni oyunda dəyişir. Mövcud oyunlarda büdcə artıq yazılıb və dəyişmir. Qiymətlər isə hər dəfə hesablandığı üçün mövcud oyunlarda da dərhal yeni düsturla görünür.
- **Bir test dəyişdi.** "Ən yuxarıdakı 5 xal aşağıdakı 5 xaldan 10 dəfə baha olmalıdır" testi artıq 4 dəfə yoxlayır, çünki 76-dan sonra əyri yavaşlayır (indiki rəqəmlə təxminən 6 dəfə).

## Q32 — Q31-dən sonra iki düzəliş: bazar axtarışı və liqalar arası alqı-satqı (2026-12-29)

Q31-in review-sunda iki problem çıxdı. Hər ikisini mən həll etdim.

- **Qiymət filtri ilə bazar axtarışı boş qayıdırdı.** Əvvəl seed-dəki `marketValue` bazada birbaşa süzülürdü. Q31-dən sonra yalnız reytinq tavanı qalmışdı. Tavan isə ən ucuz hala görə hesablanır: 36+ yaşlı qapıçı, France 2 (×0.25). Belə oyunçu 99 reytinqlə də ~5 milyon €-ya düşür. Ona görə 5 milyon € və yuxarı büdcədə tavan heç kimi kənarda qoymurdu. Axtarış ən güclü 400 oyunçunu götürür, hamısını baha olduğu üçün atırdı. **İndi:** qiymət tavanı verilibsə, uyğun oyunçular bazadan yüngül şəkildə oxunur (reytinq, yaş, mövqe, klubun liqası). Hər birinin qiyməti dəqiq hesablanır və yalnız büdcəyə sığanlar tam yüklənir. Qiyməti yaddaşda hesablamaq səkkiz min oyunçu üçün də ucuzdur.
- **Ucuz liqadan alıb bahalı liqaya satmaq zəmanətli qazanc idi.** Oyunçunun qiyməti klubunun liqasından gəlir. Menecer Türkiyədən (×0.50) alırdı və növbəti həftə İngiltərə qiymətinə (×1.10) təklif alırdı: təxminən 2 qat. **İndi:** menecerin bu il aldığı oyunçuya kompüter klubları onun ödədiyi məbləğdən çox təklif etmir (`AiTransferPolicy.ResaleBid`). Yaydan sonra oyunçu yeni liqasının qiyməti ilə qiymətləndirilir. Bu vaxta qədər menecer bir mövsümlük maaş ödəyir, oyunçu da bir yaş böyüyür. Pulsuz gələn oyunçuya (haqq 0) və icarəyə bu məhdudiyyət tətbiq olunmur.
  - **Niyə başqa yol yox.** Qiymət alan və ya satan klubun liqasına bağlı olduqca bir istiqamətdə arbitraj qalır. Hər sövdələşməni menecerin liqasında qiymətləndirmək bunu bağlayardı, amma Q31-in "oyunçu başqa liqaya keçəndə dəyəri də dəyişir" qaydasını pozardı. Kəşfiyyatla ucuz liqada istedad tapmaq da mənasız olardı. Bu məhdudiyyət Kamalın qaydasını saxlayır, yalnız eyni il içində dərhal yenidən satmağı bağlayır.
  - Kompüter klubları öz aralarında alqı-satqını əvvəlki kimi satanın liqası ilə edir: onlar oyunçunu yenidən satmaq üçün almırlar.

## Q33 — "Həlledici an": menecer canlı matçın böyük anlarını özü oynayır (2026-12-29)

Kamal matça yalnız taktika ilə yox, öz əli ilə də təsir etmək istədi. Funksiyanın bütün qaydalarını o, 45 suala cavab verərək seçdi. Bu ilk mərhələ zərbə və penalti anlarını, bir də kubokda penalti seriyasını əhatə edir. Kod `Simulation/Moments.cs`, `Simulation/Shootout.cs`, `Live/LiveMatchSession.cs` və `frontend/src/components/moments/`-dədir.

- **Nə vaxt.** Yalnız menecerin canlı matçında, anlar açıq olanda. Mühərrik öz tərəfinin böyük fürsətində (qol ehtimalı ≥ 0.13) və hər penaltidə (həm öz, həm rəqibin) dayanır. Bir matçda ən çox 6 an olur, penalti seriyası bura daxil deyil. Sürətli simulyasiyada, başqa matçlarda və kompüter klubları arasında heç nə dəyişmir.
- **Vaxt.** Hər an üçün 10 saniyə verilir. Cavab gəlməsə, oyun özü mühərrikin hesabladığı kimi oynayır. "Fasilə" düyməsi vaxtı dayandırır. Matçı sona keçirəndə qalan anları oyun oynayır.
- **Zərbə.** Menecer qapıda bir nöqtə seçir, sonra güc zolağını saxlayır. Yaşıl zonanın eni oyunçunun zərbə statından asılıdır. Çox güclü vursa, top üstdən keçə bilər. Küncə nə qədər yaxın vursa, qapıçı o qədər çətin çatır, amma kənara getmə riski də artır.
- **Balans.** Mühərrikin qol ehtimalı başlanğıc nöqtəsidir. Orta zərbə onu dəyişmir. Mükəmməl zərbə təkbətəkdə 0.35-i 0.80-ə qaldırır, pis zərbə 0.10-a salır. Bu dəyişiklik ehtimalın log-odds-una tətbiq olunur. Kamal sonradan dəyişmək istəsə, bu rəqəmlər bir yerdə toplanıb.
- **Rəqibin penaltisi.** Menecer qapıçısının 5 istiqamətdən birinə atılmasını seçir: sol üst, sol alt, orta, sağ üst, sağ alt. Vuran əsasən küncləri seçir. Düz təxmin qapıçının statına görə topu tutmaq şansını artırır. Təsadüfi seçimlə penaltilərin təxminən dörddə üçü qol olur, mühərrikin özündəki kimi.
- **Penalti seriyası.** Əlavə vaxt hələ yoxdur. Qarşılaşmanı həll edən matç ümumi hesabda bərabər bitəndə, anlar açıqdırsa, seriya canlı matçın içində oynanır. Əvvəlcə menecer vuranların sırasını seçir (20 saniyə). Oyun bir sıra təklif edir: təyin olunmuş penalti ifaçısı birinci, sonra zərbə statına görə, qapıçı sonda. Ev sahibi birinci vurur. Hər tərəf 5 zərbə vurur, sonra qəti zərbələrə keçilir. Meydandakı hər kəs bir dəfə vurmadan heç kim ikinci dəfə vurmur. Bütün zərbələr menecerindir: öz zərbələrini o vurur, rəqibinkində qapıçını idarə edir. Hesab matçın `HomePenalties`/`AwayPenalties` sahələrinə yazılır, kubok qaydası (`CupRules.SettleLevelTies`) ikinci seriya keçirmir. Anlar bağlıdırsa, seriyanı əvvəlki kimi kubok keçirir.
- **Nəticə.** Menecerin özü oynadığı anlarda qol vuran oyunçunun, yaxud topu tutan qapıçının əhvalı +3, forması +0.15 olur. Qaçıranınkı və ya qol buraxanınkı eyni qədər azalır (`Live/MomentAftermath.cs`). Oyunun özü oynadığı an heç kimə təsir etmir.
- **Statistika və xəbər.** Hər matçın anları matçın statistikası ilə saxlanır. Matç hesabatında və "Statistika" səhifəsindəki "Əlavə statistika" düyməsində mövsüm üzrə görünür. Həftənin sonunda bir xəbər yazılır: neçə zərbədən neçəsi qol oldu, neçə penalti dayandırıldı, penalti seriyası olubsa, onun nəticəsi.
- **Ekran.** Kamera həmişə vuranın arxasındadır. Qapıçının 3 fərqli görünüşü var, hər an üçün biri seçilir. Şəkillər Kamalın yaratdığı fiqurlardır (`frontend/public/moments/`), loqo və real oyunçu siması yoxdur. Sağa atılış sola atılışın güzgü görüntüsüdür. Səs brauzerdə yaradılır (Web Audio), fayl yoxdur.
- **Ayarlar.** Anlar və səs mövsümün "Ayarlar" səhifəsində açılıb-bağlanır, ikisi də standart olaraq açıqdır. Matçdan əvvəlki ekranda da anları ayrıca bir matç üçün açıb-bağlamaq olar.
- **Sonraya qalanlar:** əlavə vaxt, ötürmə və müdafiə anları, cərimə zərbəsi, çətinlik səviyyəsi. Final və derbi üçün ayrıca xəbər də hələ yoxdur, yalnız həftəlik xəbər var.
