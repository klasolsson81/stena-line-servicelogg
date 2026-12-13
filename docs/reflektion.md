# Reflektion

## 1. De viktigaste designbesluten och varför

### PostgreSQL överallt och Testcontainers i testerna
Jag valde PostgreSQL 17 rakt igenom – lokalt, i integrationstesterna, i Docker Compose och i drift hos Render ([#38], [#103]) – och valde bort SQLite i testerna ([#40]). Huvudskälet var att migreringar, tidszoner, textjämförelser och check constraints beter sig olika mellan databasmotorer. Hade jag kört SQLite i testerna hade jag riskerat gröna tester på sådant som sedan kraschar i drift. Dessutom använder både seeden och inloggningens kontospärr PostgreSQL:s advisory locks, vilket inte hade gått att testa mot SQLite överhuvudtaget.

Kostnaden är att Docker måste vara igång för att köra integrationstesterna och att varje testdatabas tar någon sekund att spinna upp ([#40], [#105]). Det är en kostnad jag gärna tar nu under utvecklingen – alternativet att jaga motor-specifika buggar i produktion är betydligt dyrare.

### Render gratis med Docker och keep-awake
För driften valde jag Renders gratisnivå med API:t i en Docker-container, frontenden som Static Site och en hanterad PostgreSQL-databas med extern åtkomst avstängd ([#47], [#108], [#119]). Jag valde bort både betald drift, Azure och min egen VPS. Att lägga ett skolarbete som ska säkerhetstestas på en VPS som redan kör ett annat system med riktig persondata hade varit en onödig risk, eftersom en deploy-nyckel då hade nått samma server.

Gratisnivån räcker för leverans och redovisning, men kommer med tydliga begränsningar: API:t somnar efter 15 minuter med en uppmätt kallstart på 28,4 sekunder, databasen försvinner efter 30 dagar utan backup, och API:t kör migreringar med samma databaskonto som vanliga anrop ([drift.md](drift.md#gratisnivåns-gränser)). För att slippa kallstart under demoperioden lade jag till ett schemalagt GitHub-workflow (`.github/workflows/keep-awake.yml`) som enligt schemat ska väcka `/health` var tionde minut fram till årsskiftet. GitHub kör schemat bara när det finns kapacitet, och det första dygnet kom bara en schemalagd körning, så jag lade till UptimeRobot som anropar `/health` var femte minut. Det är medvetet en tillfällig demo-lösning med slutdatum.

### Lagerarkitektur och tydliga gränser
Jag lade tid direkt i början på en fast struktur: tunna controllers, affärsregler i services och rena domänklasser utan databasberoenden, repositories ovanpå EF Core, DTO:er vid API-gränsen, `ProblemDetails` för alla fel och `TimeProvider` för all tid ([#101]). Det innebar lite mer boilerplate i början – samma fält återkommer i domänmodell, DTO:er och frontendens typer – men det betalade tillbaka sig snabbt när varje ny story bara kunde följa samma mönster.

Ett konkret exempel på värdet av den uppdelningen är `ProblemRepository`, där jag valde två separata metoder (en för hela rutten och en för en enskild enhet) i stället för en metod med valfri enhetsparameter ([#111]). Om `null` hade betytt "hämta allt" hade en enkel bugg i servicen kunnat läcka hela ruttens data till en vanlig personalroll.

### JWT, refresh-rotation och lagring i minnet
Access token är en signerad JWT (HS256) med 15 minuters livstid som enbart bär `sub`, `role`, `unit_type` och `unit_id`, aldrig namn eller e-post ([#109]). Till det kommer en refresh token på 32 slumpade bytes där bara SHA-256-hashen sparas i databasen, med rotation vid varje användning och en hård maxgräns på 7 dagar för hela kedjan ([#44], [#110]).

I React-appen valde jag att bara hålla tokens i minnet och valde bort `localStorage`, `sessionStorage` och cookies ([#107]). Eftersom personal kan använda delade enheter eller lägga ifrån sig telefonen vill jag inte att tokens ligger kvar efter att fliken stängts, och jag slapp bygga separat CSRF-skydd. Kostnaden är att en sidomladdning loggar ut användaren, och att minneslagring inte skyddar mot XSS medan sidan är öppen – det skyddet måste ligga i Reacts rendering och CSP. Från början använde klienten refresh token bara för att återkalla den vid utloggning, inte för att förnya access token, men det visade sig snabbt ohållbart: en anställd som loggar in vid skiftstart hade tappat allt i formuläret efter 15 minuter, så jag lade till automatisk förnyelse i klienten ([#114], [#133]).

### Rate limiting per klient
Jag satte ett tak på 5 anrop per minut för inloggning, förnyelse och utloggning, räknat per klient i ett fast fönster med HTTP 429 och `Retry-After` ([#112]). Ett gemensamt tak för alla valdes bort eftersom en enda klient då hade kunnat låsa ute hela besättningen. Anledningen till att taket behövs utöver kontospärren (5 fel låser ett konto i 5 minuter) är password spraying – testar någon samma vanliga lösenord mot många konton löser ingen enskild kontospärr ut.

Det svåraste här visade sig vara proxykedjan hos Render. Mitt ursprungliga antagande med `UseForwardedHeaders` och `ForwardLimit = 2` byggde på andrahandsinformation och höll inte när jag testade mot driften i [#17]. Efter det bytte jag till att läsa klientadressen via `CF-Connecting-IP` ([#153]), vilket gjorde att både inloggningstaket och taket på den publika sidan (300 anrop/minut, [#57]) faktiskt löste ut i produktion.

### Skiftregeln och platsnormalisering i ren domänkod
Både skiftregeln (`ShiftRule`) och platsnormaliseringen (`ProblemLocation.Normalize`) valde jag att lägga som rena C#-funktioner utan databas- eller SQL-beroenden ([#120], [#122]). Skift är ingen egen tabell i databasen utan räknas fram utifrån fartygets pågående avgång ombord (KF-11) eller 8 timmars förfluten tid i terminalen. Genom att samla regeln på ett ställe använder rättning (US-1.3), eskaleringsmarkering (US-2.3) och mätvärdet (M-1) exakt samma logik ([#132], [#134]).

För platsmatchning räckte `Trim` och skiftlägesokänslig jämförelse enligt kunden (KF-12). Jag valde bort valbar platslista och fuzzy matching. Det kostar att stavfel och olika skrivsätt som "Hytt 7312" och "7312" inte matchar varandra, men håller både formuläret och koden enkel i v1.

### Visuell riktning B Fält och tryckbudget
Jag började med att luta åt designriktning A (Logg), som var tätare, men bytte till **B Fält** efter att ha jämfört själva formuläret för att logga problem ([#96], [#102]). När kunden bekräftade att personalen loggar på sin egen jobbtelefon under pågående arbete (30 nov 2) vägde stora klickytor (minst 48 px, knappar på 56 px) och tydliga former utan färgberoende tyngre än att få in många rader på skärmen. Vi satte en hård tryckbudget – högst fyra tryck plus text för att logga och tre tryck plus notering för att stänga – och gjorde kategorierna till direkta knappar utan förvalt värde ([#96], [#113]). Kostnaden blev mindre täta listor och att ruttansvarigs vy vid datorn använder samma kortlayout som i mobilen i stället för prototypens tabell ([#118]).

### Mätvärden i API:t och `Seed:ResetDemoData`
Jag valde att låta API:t räkna fram M-1 och M-2 direkt via `GET /api/metrics` i stället för att ta fram dem manuellt med SQL-frågor ([#134], [#136]). Då bygger uppföljningen på exakt samma `ShiftRule` som resten av appen, och API:t kan uttryckligen skilja på `noDataYet` och `0 %`. Utöver det byggde jag en avstängd konfigurationsflagga (`Seed:ResetDemoData`) som rensar och seedar om problem, anteckningar och meddelanden relativt nuvarande klockslag ([#103]). Utan den åldras demodatan snabbt och avgångarna slutar vara pågående. Risken är att den raderar allt som lagts in manuellt om den råkar lämnas på, så den loggar en varning vid varje start.

---

## 2. Vad kundsvaren ändrade

Kundens svar i [02 Kundfrågor](02-kundfragor.md) styrde om stora delar av arkitekturen innan jag skrev första raden kod. Det enskilt viktigaste svaret var kombinationen av **KF-2** och **30 nov 3**: olösta problem ska följa med fartyget till nästa avgång, och terminalproblem hör till terminalen utan avgång. Det avgjorde hela domänmodellen – ett problem ägs av antingen ett fartyg eller en terminal (enforced med en check constraint i databasen, [#103]), inte av en avgång. Avgången är bara en referens för när problemet uppstod och löstes.

Andra svar som gav direkta avtryck i koden:
- **KF-5** (seedade avgångar, ingen bokningsintegration, en rutt) sparade mycket tid: jag slapp bygga en hel admin-roll och admin-vyer.
- **KF-6** och **30 nov 4–5** (rättning samma skift, arkivering utan radering, tre statusar med stängningsnotering) gjorde att jag skippade en separat arkivtabell och lät stängda statusar *vara* arkivet, med `Problem.Status` som concurrency token för att stoppa krockar mellan rättning och stängning ([#120], [#125]).
- **KF-11–KF-14** rätade ut de sista frågetecknen om vad ett skift är ombord, hur plats jämförs, att terminalen har en egen skiftledare och vilka sex kategorier som ska finnas (och att säkerhet inte får vara en av dem, 30 nov 9).
- **1 dec 1** och **1 dec 4** låste dataavgränsningen per fartyg och terminal (som jag lade i token, med 404 för annans data) samt kravet på att Hög-problem som legat öppna mer än ett skift ska markeras i appen utan e-post.

En tydlig kedja från fråga till färdig funktion syns i **KF-11**: svaret att ett skift är en avgång blev domänklassen `ShiftRule` ([#120]) → testades av `AK-1.3.1–1.3.3` och `AK-2.3.1` → styrde eskaleringsmarkeringen i V-2 ([#132]) → användes för att räkna ut M-1 i `GET /api/metrics` ([#134]) → och gav slutligen siffran 37,5 % (15 av 40) i leveransmätningen ([#144]).

I ett fall valde jag medvetet att avvika från kundens ordning: i **30 nov 7** satte kunden mönster i andra hand efter loggning och överlämning, men jag lyfte ändå in topp fem (US-3.1) som **Must** redan i [#30]. Skälet var att problemmeningen handlade både om skiftöverlämningen och om att ruttansvarig ska se återkommande fel – utan topp fem hade v1 bara löst halva problemet. Däremot följde jag kunden fullt ut där det höll nere komplexiteten, som att skippa platslista (KF-12), foton (4 dec 2) och offline-stöd (30 nov 10).

Två frågor hade jag velat ha tydligare svar på tidigare: exakt hur långt ett skift är i terminalen (där jag antog 8 timmar) och om *Kan inte åtgärdas ombord* ska räknas som stängt i listan men ändå ingå i 30-dagarsstatistiken. Båda står kvar som dokumenterade antaganden i [02 Kundfrågor](02-kundfragor.md#frågor-som-saknar-svar).

---

## 3. Avvägningarna och vad de kostar framåt

Under en intensiv byggvecka handlar mycket om att göra medvetna kompromisser i stället för att lämna halvfärdiga lösningar efter sig.

**Avvägningar jag är nöjd med:**
- Att lägga dataavgränsningen i databasfrågan med 404 för annans data och att inte ha någon separat arkivflagga som kan hamna i otakt. Det gör behörighetsmodellen enkel att verifiera och svår att råka bryta.
- Att hålla tokens i minnet och lägga till tyst förnyelse via refresh token. Det ger bra säkerhet på delade enheter samtidigt som personalen inte kastas ut mitt i ett skift.
- Att köra samma PostgreSQL 17-motor i testerna som i drift.

**Kompromisser och teknisk skuld som kostar framåt:**
- **Driftsmiljön:** Gratisnivån på Render innebär att databasen raderas efter 30 dagar utan backup, att API:t kör migreringar med sitt vanliga databaskonto (lindrat av att databasen inte nås från internet) och att keep-awake slutar 31 december. För skarp drift krävs en betald miljö och ett separat migreringskonto.
- **Tidsgränser och antaganden:** Arkivets datumfilter (`from`/`to`) räknar hela dagar i UTC ([#125]), vilket ger ett smalt gränsfall mellan 00:00 och 01:00 svensk vintertid. De 8 timmarna i terminalen är förfluten tid utan hänsyn till sommartid och bygger dessutom på ett antagande.
- **Kvarvarande teknisk skuld:** Om en terminal tas bort ur databasen medan en användare fortfarande har en giltig, signerad token mot det terminal-id:t ger `POST /api/problems` HTTP 500 ([#111]). Det kan inte hända i demon eftersom terminaler bara seedas, men det är en känd skuld jag skulle rätta tidigt om admin-funktioner läggs till.

**Det som fångades och lagades i säkerhetsgenomgången ([#17]):**
Tre brister som annars hade blivit kvar som teknisk skuld hittades och lagades före leverans: NUL-tecken i fritext gav 500 i stället för 400 (F-1, [#138]), API:t saknade säkerhetsheaders och skickade `Server: Kestrel` (F-2 och F-3, [#139]), och det saknades spårbarhetslogg för vem som rättade/tilldelade problem eller publicerade meddelanden (F-4, [#140]). Dessutom visade driftstestet att rate limitern inte löste ut bakom Renders proxy (F-5, [#153]). Att Data Protection-nycklarna sparas okrypterat bedömdes inte som ett fynd eftersom API:t inte använder Data Protection.

---

## 4. Vad nästa version ska innehålla och varför

Eftersom alla 8 Must-stories gick att få klara i tid hann jag även bygga samtliga fyra Could-stories – dubblettvarning (US-1.4, [#77]), tilldelning av ansvarig person (US-2.4, [#81]) samt publicering och läsning av avgångsmeddelanden (US-3.3 [#84], US-3.4 [#85]) – inklusive rate limiting ([#57]) och XSS-skydd ([#90]) för den publika sidan. Det gör att nästa version (v2) inte i första hand handlar om att jaga ikapp basfunktioner, utan om att göra appen redo för verklig drift.

Om jag bara fick prioritera tre saker till nästa version skulle det vara:
1. **Produktionsklar drift och databas:** Flytta från Renders gratisnivå till en betald drift utan kallstart, med automatiska backuper, ett separat databaskonto för migreringar och riktig logginsamling så att `AuditLog`-raderna från F-4 faktiskt går att läsa i produktion.
2. **Verifiering i skarp drift och avstämning med kunden:** Innan ny funktionalitet byggs behöver kunden bekräfta de två kvarvarande antagandena (8-timmarsskiftet i terminalen och hanteringen av *Kan inte åtgärdas ombord*). Därefter körs 7- och 30-dagarsmätningarna av M-1 och M-2 på riktig driftdata för att se var flaskhalsarna faktiskt sitter i vardagen.
3. **Foton på problem och enklare administration:** När personalen väl använder appen dagligen är foton (4 dec 2) och ett enkelt sätt att hantera avgångar och användare utan seed-kod (KF-5) det som ger mest direkt nytta, tillsammans med en eventuell platslista om fritexten visar sig ge för många stavfel i topp fem-statistiken.

På säkerhetssidan skulle jag också vilja stänga de öppna punkterna från [sakerhet.md](sakerhet.md): verifiera i drift att Cloudflare verkligen skriver över en klient-skickad `CF-Connecting-IP`, samt lägga till härdande headers som `Permissions-Policy` på frontenden.

---

## 5. Genomförande

Planen var två veckor: förstudie i Del A (v49) och bygge i Del B (v50) med leverans söndag 13 december.

**Förstudien (Del A)** sköts fram en dag från 6 till 7 december eftersom kundens svar i tråden kom 7 december, men samtliga 26 poster i Del A blev klara och stängda innan bygget drog igång på allvar.

**Byggfasen (Del B)** hade ett högt tempo i början och i slutet: 10 mergade PR:er den 8 december, 4 den 9 december, **0 PR:er den 10–11 december** och sedan en rejäl spurt den 12–13 december där de resterande Must-storyerna, drift/deploy, mätning, säkerhetsgenomgång och till slut även Could-storyerna landade. En konkret teknisk bromskloss var sårbarheten `CVE-2026-128145`, som publicerades den 10 december. Den gjorde `main` röd i CI den 12 december och blockerade backendspåren tills fixen ([#123]) mergades samma eftermiddag.

Under veckan fick planen justeras på flera ställen:
- Infra-ordningen ändrades till #14 → #47 → #15 eftersom Render kräver Docker för .NET ([#12]).
- Visuell riktning ([#96]) lades in före frontendens grund ([#39]) så att färg- och komponenttokens för B Fält satt från start.
- Klientens token-förnyelse ([#114]), CI-fixen för CVE:n ([#116], [#123]) och tre nya missbruksberättelser (MB-6–MB-8, [#138]–[#140]) tillkom efter hand.

Arbetssättet med en issue och en PR i taget, `Closes #<nr>`, grön CI och röda-före-gröna tester ([CONTRIBUTING.md](../CONTRIBUTING.md)) kändes ibland omständligt när klockan tickade, men det räddade mig från trasiga merges och gjorde att jag alltid hade ett fungerande `main` att falla tillbaka på. Lärdomen kring `Size`-uppskattningar och board-hygien är att själva koden för en story ofta höll sin uppskattning, men att kringarbete som proxy-felsökning, CI-brott och att hålla korten uppdaterade i GitHub Project lätt släpar efter när tempot är högt.

---

## 6. Förutsättningar, risker och begränsningar

Appen bygger på några tydliga förutsättningar: all data och alla konton är påhittade (med testlösenord öppet i README enligt #20), personalen har egna jobbtelefoner (30 nov 2), uppkoppling förutsätts finnas ombord (30 nov 10) och avgångar seedas för rutten Göteborg–Frederikshavn.

Den mest riskabla förutsättningen om appen skulle tas i skarp drift är **kravet på uppkoppling**. På en färja mellan Göteborg och Frederikshavn finns det döda zoner i bildäck och vissa hyttkorridorer – utan någon form av offline-kö riskerar personalen att falla tillbaka på lappar när det saknas täckning. Det är också den begränsning, tillsammans med att en sidomladdning loggar ut användaren, som personalen hade märkt först i vardagen.

**Säkerhetsläget efter granskningen ([#17], [#152]):**
Hotmodellens topp fem hot har dokumenterade och testade skydd: 404 och token-avgränsning mot IDOR (prövat med curl lokalt och i drift, se [sakerhet.md](sakerhet.md#efter-körningen-i-drift)), rollpolicyer mot eskalering, kontospärr + tak + refresh-rotation på inloggningen, `sync: false` och gitleaks mot hemlighetsläckage samt rate limiting på öppna endpoints.

Den viktigaste insikten från säkerhetsgenomgången var hur mycket de manuella testerna gav jämfört med de automatiska verktygen. Varken `dotnet list package --vulnerable`, `npm audit`, Dependabot, CodeQL eller gitleaks hittade något av de fem fynden (F-1–F-5). Samtliga hittades genom att faktiskt angripa den driftsatta appen med `curl` och skriva riktade integrationstester. Särskilt F-5 – att rate limitern fungerade i lokala tester men inte löste ut bakom Renders proxy förrän vi bytte till `CF-Connecting-IP` ([#153]) – visar varför man aldrig kan nöja sig med lokala tester för nätverks- och driftsskydd.

Om fritext och GDPR: eftersom inget raderas (KF-6) finns alltid risken att någon skriver in en passagerares namn i en problembeskrivning. I v1 hanteras det med en tydlig påminnelse i formuläret (V-3), men i en riktig produktionsdrift skulle det behövas rutiner för gallring eller maskning.

Om databasen som försvinner efter 30 dagar skulle jag vara helt rak mot kunden: den här instansen är en gratis demo-miljö med påhittad data för att testa arbetsflödet. Innan riktig drift måste den flyttas till en betald miljö med dagliga säkerhetskopior.

---

## 7. Resultat och effekter

Version 1.0 levererar hela kärnan mot problemmeningen i [#30]:
- **Lappar och muntlig överlämning** ersätts av mobilvänlig loggning (US-1.1) och skiftledarens överlämningsanteckning (US-2.2).
- **Borttappade problem vid skiftbyte** löses genom att öppna problem ligger kvar på fartyget med Hög överst (US-1.2) och eskaleras efter mer än ett skift (US-2.3).
- **Spårbarhet utan radering** säkras via roll- och tidsstyrd rättning (US-1.3) och obligatorisk stängningsnotering till arkivet (US-2.1).
- **Upprepade fel och uppföljning** löses med topp fem återkommande problem per fartyg (US-3.1) och sökbart arkiv (US-3.2).

Därtill finns de fyra Could-storyerna på plats, 39 acceptanskriterier och samtliga 20 kriterier i MB-1–MB-8 täckta av automatiserade tester (`[Trait("Krav", …)]` och `[Trait("Abuse", …)]` i backend, och MB-5.2 med ett komponenttest i frontenden), samt en driftsatt demo på `https://servicelogg-demo-web.onrender.com` och en genomgång i [demovideon](https://youtu.be/sSdlaPJuk5E) ([#19], [#155]).

### Vad mätresultaten i #16 faktiskt visar
Mätningen mot den driftsatta appen den 12 december kl. 21:15 UTC (`GET /api/metrics`, [#144]) gav:
- **M-1 åtgärdade inom ett skift:** 15 av 40 (37,5 %, mål minst 80 %).
- **M-1 Hög öppna mer än ett skift:** 6 av 8 (75,0 %, mål högst 5 %).
- **M-2 minskning av upprepade anmälningar (hela rutten):** 25 före, 18 nu (28,0 %, mål minst 50 %).
- **M-2 M/S Sydvind:** `ingen data än` (0 före, 0 nu).

Ingen av siffrorna nådde målen, och för kunden är förklaringen enkel: **det är inget fel i appen, utan ett direkt resultat av demodatan**. Seeden skapades medvetet med gamla öppna Hög-problem och återkommande fel för att kunna demonstrera eskalering, skiftöverlämning och topp fem-listan. Dessutom pågick skiftet fortfarande för 3 av de 13 öppna problemen vid mättillfället.

Med påhittad data kan jag därför **inte** påstå att kunden redan har fått färre återkommande fel. Det jag *kan* bevisa är att mätmetoden fungerar end-to-end i produktion, att beräkningarna använder samma regler som resten av appen och att `noDataYet` hanteras korrekt (som på M/S Sydvind) i stället för att vilseledande visa 0 %. Om appen löser kundens problem på riktigt (KF-10) går först att svara på efter 30–90 dagars skarp drift – men allt tekniskt underlag för att mäta det finns nu på plats.

Det jag är mest nöjd med i projektet – och det jag helst visar först i en kodintervju – är hur hela kedjan hänger ihop: från kundens svar i `docs/02` till rena domänregler (`ShiftRule`, `ProblemLocation`), behörighetsisolering i databasfrågan och spårbara tester med `[Trait("Krav", …)]` och `[Trait("Abuse", …)]` som faktiskt fångade riktiga brister när vi trycktestade driften.

---

## Källor

[02 Kundfrågor](02-kundfragor.md), [04 User stories](04-user-stories.md), [06 Teknisk plan](06-teknisk-plan.md),
[Hotmodell](hotmodell.md), [Drift](drift.md), [Säkerhet](sakerhet.md), [Mätning](matning.md),
[05 Design](05-design/README.md), [Demovideo](demovideo.md), [README](../README.md), mergade PR:er samt GitHub Project 3.

[#12]: https://github.com/klasolsson81/stena-line-servicelogg/issues/12
[#13]: https://github.com/klasolsson81/stena-line-servicelogg/issues/13
[#14]: https://github.com/klasolsson81/stena-line-servicelogg/issues/14
[#15]: https://github.com/klasolsson81/stena-line-servicelogg/issues/15
[#16]: https://github.com/klasolsson81/stena-line-servicelogg/issues/16
[#17]: https://github.com/klasolsson81/stena-line-servicelogg/issues/17
[#18]: https://github.com/klasolsson81/stena-line-servicelogg/issues/18
[#19]: https://github.com/klasolsson81/stena-line-servicelogg/issues/19
[#30]: https://github.com/klasolsson81/stena-line-servicelogg/issues/30
[#38]: https://github.com/klasolsson81/stena-line-servicelogg/issues/38
[#39]: https://github.com/klasolsson81/stena-line-servicelogg/issues/39
[#40]: https://github.com/klasolsson81/stena-line-servicelogg/issues/40
[#41]: https://github.com/klasolsson81/stena-line-servicelogg/issues/41
[#44]: https://github.com/klasolsson81/stena-line-servicelogg/issues/44
[#45]: https://github.com/klasolsson81/stena-line-servicelogg/issues/45
[#47]: https://github.com/klasolsson81/stena-line-servicelogg/issues/47
[#57]: https://github.com/klasolsson81/stena-line-servicelogg/issues/57
[#68]: https://github.com/klasolsson81/stena-line-servicelogg/issues/68
[#74]: https://github.com/klasolsson81/stena-line-servicelogg/issues/74
[#75]: https://github.com/klasolsson81/stena-line-servicelogg/issues/75
[#76]: https://github.com/klasolsson81/stena-line-servicelogg/issues/76
[#77]: https://github.com/klasolsson81/stena-line-servicelogg/issues/77
[#78]: https://github.com/klasolsson81/stena-line-servicelogg/issues/78
[#79]: https://github.com/klasolsson81/stena-line-servicelogg/issues/79
[#80]: https://github.com/klasolsson81/stena-line-servicelogg/issues/80
[#81]: https://github.com/klasolsson81/stena-line-servicelogg/issues/81
[#82]: https://github.com/klasolsson81/stena-line-servicelogg/issues/82
[#83]: https://github.com/klasolsson81/stena-line-servicelogg/issues/83
[#84]: https://github.com/klasolsson81/stena-line-servicelogg/issues/84
[#85]: https://github.com/klasolsson81/stena-line-servicelogg/issues/85
[#90]: https://github.com/klasolsson81/stena-line-servicelogg/issues/90
[#96]: https://github.com/klasolsson81/stena-line-servicelogg/issues/96
[#101]: https://github.com/klasolsson81/stena-line-servicelogg/pull/101
[#102]: https://github.com/klasolsson81/stena-line-servicelogg/pull/102
[#103]: https://github.com/klasolsson81/stena-line-servicelogg/pull/103
[#105]: https://github.com/klasolsson81/stena-line-servicelogg/pull/105
[#107]: https://github.com/klasolsson81/stena-line-servicelogg/pull/107
[#108]: https://github.com/klasolsson81/stena-line-servicelogg/pull/108
[#109]: https://github.com/klasolsson81/stena-line-servicelogg/pull/109
[#110]: https://github.com/klasolsson81/stena-line-servicelogg/pull/110
[#111]: https://github.com/klasolsson81/stena-line-servicelogg/pull/111
[#112]: https://github.com/klasolsson81/stena-line-servicelogg/pull/112
[#113]: https://github.com/klasolsson81/stena-line-servicelogg/pull/113
[#114]: https://github.com/klasolsson81/stena-line-servicelogg/issues/114
[#116]: https://github.com/klasolsson81/stena-line-servicelogg/issues/116
[#117]: https://github.com/klasolsson81/stena-line-servicelogg/pull/117
[#118]: https://github.com/klasolsson81/stena-line-servicelogg/pull/118
[#119]: https://github.com/klasolsson81/stena-line-servicelogg/pull/119
[#120]: https://github.com/klasolsson81/stena-line-servicelogg/pull/120
[#122]: https://github.com/klasolsson81/stena-line-servicelogg/pull/122
[#123]: https://github.com/klasolsson81/stena-line-servicelogg/pull/123
[#124]: https://github.com/klasolsson81/stena-line-servicelogg/pull/124
[#125]: https://github.com/klasolsson81/stena-line-servicelogg/pull/125
[#132]: https://github.com/klasolsson81/stena-line-servicelogg/pull/132
[#133]: https://github.com/klasolsson81/stena-line-servicelogg/pull/133
[#134]: https://github.com/klasolsson81/stena-line-servicelogg/pull/134
[#136]: https://github.com/klasolsson81/stena-line-servicelogg/pull/136
[#138]: https://github.com/klasolsson81/stena-line-servicelogg/issues/138
[#139]: https://github.com/klasolsson81/stena-line-servicelogg/issues/139
[#140]: https://github.com/klasolsson81/stena-line-servicelogg/issues/140
[#144]: https://github.com/klasolsson81/stena-line-servicelogg/pull/144
[#152]: https://github.com/klasolsson81/stena-line-servicelogg/issues/152
[#153]: https://github.com/klasolsson81/stena-line-servicelogg/pull/153
[#155]: https://github.com/klasolsson81/stena-line-servicelogg/pull/155
