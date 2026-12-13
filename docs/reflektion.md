# Reflektion

> **UTKAST – underlag som Klas skriver om med egna ord. Punkterna är fakta med källor, inte färdig text.**
>
> Issuet ([#18]) kräver att reflektionen är skriven med egna ord av den som tog besluten. Det här dokumentet är
> därför bara en samling fakta att skriva utifrån. Ta bort rutan, punkterna och frågorna när texten är skriven.

## Så här läser du underlaget

- **Källor.** Varje påstående har en källa: ett KF-id i [02 Kundfrågor](02-kundfragor.md), en PR eller issue, en fil
  i repot eller ett test. Svar på andra frågelistor anges som i 02: frågelistans datum och frågans nummer, till
  exempel *30 nov 5*.
- **Platshållare.** `[SIFFRA: …]` och `[STATUS: …]` är sådant som ändras fram till inlämningen. Mätningen ([#16]) och
  säkerhetsgenomgången ([#17]) är ifyllda, med [sakerhet.md](sakerhet.md) och [matning.md](matning.md) som källa.
- **Observation.** Det som är Claudes iakttagelse och inte står i en källa är märkt *Obs.* Stryk eller skriv om det om
  det inte stämmer med hur du ser det.
- **Underlaget är hämtat** från `main` den 12 december 2026 (d472a4c) och från GitHub Project 3 samma dag.
- **Frågorna** under varje avsnitt är till dig. De har inga rätta svar. De är till för att få fram din egen röst.

---

## 1. De viktigaste designbesluten och varför

Varje beslut har samma fyra rader: vad som valdes, vad som valdes bort, varför och vad valet kostade eller kostar
framåt.

### 1.1 PostgreSQL överallt, och Testcontainers i testerna

- **Valdes:** PostgreSQL 17 lokalt, i testerna, i Docker compose och i drift. Beslutet togs 8 december, före start
  ([#38], kommentaren 8 dec; [#103]).
- **Valdes bort:** SQLite i testerna ([#40], kommentaren 8 dec: "Testcontainers i stället för SQLite").
- **Varför:**
  - Migreringarna skrivs för en viss motor. En annan motor i testerna kan dölja fel som bara syns i den riktiga, till
    exempel hur text jämförs, hur tidpunkter med tidszon sparas och hur check constraints skrivs
    ([06 Teknisk plan, Databasen](06-teknisk-plan.md#databasen)).
  - Render, som valdes för driften, har hanterad PostgreSQL i gratisnivån (samma avsnitt).
  - Major-versionen är låst till 17 i `compose.yaml`, i Testcontainers-imagen och hos Render, så alla miljöer kör
    samma version.
- **Kostade:**
  - Docker krävs för integrationstesterna ([#40], Avvikelser).
  - En databas per test kostar ungefär en sekund per start, och integrationstesterna tog ungefär 15 s när det fanns
    tio ([#105], Val att granska).
  - *Obs.* Inloggningens spärr och seeden använder advisory locks i PostgreSQL
    ([06, Inloggning och roller](06-teknisk-plan.md#inloggning-och-roller)), så koden är bunden till motorn.
    Det hade inte gått med SQLite.

### 1.2 Render gratis, med Docker för API:t och en keep-awake

- **Valdes:** Render Hobby, gratisnivån. Beslutet togs 8 december ([#47], kommentaren 8 dec;
  [drift.md, Valet av plattform](drift.md#valet-av-plattform)).
  - API:t körs som Docker Web Service, eftersom Render inte har någon .NET-runtime. Samma `backend/Dockerfile` används
    i compose och hos Render ([#108]).
  - Frontenden är en Static Site och databasen är Render Postgres med extern åtkomst avstängd (`render.yaml`, [#119]).
  - Main driftsätts automatiskt efter grön CI ([#121], [#15]).
- **Valdes bort:** Render betald, Azure och en egen VPS (jämförelsen i drift.md). Särskilt en befintlig VPS som kör ett
  annat system med riktig persondata: den här appen ska säkerhetstestas, och en deploy-nyckel hade nått den servern.
- **Varför:** gratisnivån räcker för leveransen och presentationen (drift.md). Appen har bara påhittad data.
- **Kostade:**
  - API:t somnar efter 15 minuter. Kallstarten är mätt till 28,4 s ([#47], kommentaren 12 dec).
  - Ett schemalagt workflow (`.github/workflows/keep-awake.yml`) anropar `/health` var 10:e minut och slutar
    2026-12-31. Renders villkor tillåter det inte uttryckligen och förbjuder det inte heller, så det är en
    demo-lösning med slutdatum. Reserven är UptimeRobot eller att väcka API:t för hand
    ([drift.md, Gratisnivåns gränser](drift.md#gratisnivåns-gränser)).
  - Databasen tas bort 30 dagar efter att den skapades, har 1 GB och ingen säkerhetskopia (samma avsnitt).
  - Bara en gratis Web Service ryms i timmarna (750 per månad och arbetsyta).
  - Det finns inget separat migreringskonto. API:t kör migreringarna vid start med samma konto som alla anrop, och
    skyddet är i stället att databasen inte går att nå från internet
    ([drift.md, Migreringar och demodata](drift.md#migreringar-och-demodata)).

### 1.3 Lagerarkitekturen

- **Valdes:** controllers → services → repositories → EF Core. Controllers är tunna, affärsreglerna ligger i services
  och i domänlogik utan beroenden, DTO:er används vid gränsen, alla fel är ProblemDetails och all tid kommer från
  `TimeProvider` ([06, Lagren](06-teknisk-plan.md#lagren); [#101]).
- **Valdes bort:** att varje story löser felsvar, validering och tid på sitt eget sätt, med regler i controllers
  ([#101], Varför).
- **Varför:** mönstret sätts en gång och storyna följer det. Reglerna blir lätta att testa, till exempel
  skiftregeln som är en ren domänklass utan databas ([`ShiftRule.cs`](../backend/src/Servicelogg.Api/Domain/ShiftRule.cs),
  [#120]).
- **Ett exempel på beslutet i detalj:** `ProblemRepository` har två metoder, en för hela rutten och en för en enhet,
  i stället för en med valfri enhet. Med en valfri enhet hade `null` betytt "allt", och ett fel i servicen hade öppnat
  hela rutten ([#111], Beslut).
- **Kostade:** inte uttalat i källorna. Fyll i om du vill ha med något, till exempel att samma fält finns i entitet,
  DTO och frontendens typer.

### 1.4 JWT och refresh tokens med rotation, och tokens bara i minnet

- **Valdes:**
  - Access token är en JWT (HS256) på 15 minuter med `sub`, `role`, `unit_type` och `unit_id`, utan namn och e-post
    ([#109]; [06, Inloggning och roller](06-teknisk-plan.md#inloggning-och-roller)).
  - Refresh token är 32 slumpade byte, bara SHA-256-hashen sparas, varje token fungerar en gång, och en återanvänd
    token återkallar hela kedjan. Kedjan lever högst 7 dagar från inloggningen ([#110]; [#44]).
  - React-appen håller båda tokenerna bara i minnet ([#107]; [06, Tokenlagringen](06-teknisk-plan.md#tokenlagringen)).
- **Valdes bort:** `localStorage`, `sessionStorage` och HttpOnly-cookie (jämförelsetabellen i Tokenlagringen).
- **Varför:**
  - En JWT går inte att återkalla innan den går ut, därför 15 minuter ([#110], Varför).
  - Tokenen går inte att hitta i efterhand. Det passar en delad surfplatta ombord där nästa person ska börja utloggad.
  - En HttpOnly-cookie hade krävt `SameSite` och ett eget CSRF-skydd.
  - Rotationen gör att en stöld upptäcks när både den stulna och den rätta tokenen används.
- **Kostade:**
  - En omladdning loggar ut användaren.
  - Minnet skyddar inte mot XSS medan sidan är öppen. Det måste stoppas av andra lager (React, CSP), se
    Tokenlagringen och [hotmodellen G-3](hotmodell.md#g-3-react-app--webbläsarna).
  - Klienten använde först inte refresh token alls ([#110], Varför). Utan förnyelse tappar den som loggar in vid
    skiftets början allt som skrivits i formuläret efter 15 minuter, så [#114] lades till ([#133]).
  - Låset som ser till att högst fem lösenord prövas gav tre accepterade risker, bland dem en liten skillnad i
    svarstid ([#41], kommentaren 8 dec; hotmodellen, Luckor i planen).

### 1.5 Taket för inloggningen

- **Valdes:** fem anrop per fast fönster på en minut, per klient, gemensamt för login, refresh och logout. Över taket
  ger 429 med `Retry-After`. Klientens adress läses med `UseForwardedHeaders` och `ForwardLimit` 2
  ([#112]; [06, Taket för antal anrop](06-teknisk-plan.md#taket-för-antal-anrop)).
- **Valdes bort:**
  - Ett gemensamt tak för alla. En enda klient hade kunnat stänga inloggningen för hela personalen ([#112], Varför).
  - `CF-Connecting-IP` i stället för `X-Forwarded-For`, och Renders adresser i `KnownProxies`, eftersom adresserna
    inte är kända och kan ändras ([#112], Beslut).
- **Varför:** kontots spärr (fem fel låser kontot i fem minuter) skyddar ett konto men inte endpointen. Den som
  prövar ett vanligt lösenord mot många konton låser inget konto ([#112], Varför).
- **Kostade:**
  - Antalet proxyled bygger inte på Renders egen dokumentation, bara på en artikel med uppmätta headers och en
    kommentar på Renders önskelista ([#112], Avvikelser). Det prövades mot den driftsatta appen i [#17], och taket
    nåddes inte där före [#153], se fynd F-5 i avsnitt 3.
  - Alla anrop räknas, också de som lyckas och de som får 400.
  - Fast fönster gör att taket i genomsnitt är fem per minut och att en skur kan komma vid fönstergränsen (docs/06).
  - Det motsvarande taket för den publika avgångssidan ([#57]) byggdes senare, och i drift nåddes det vid anrop 301
    med 300 tillåtna per minut (sakerhet.md, serien mot den publika sidan).

### 1.6 Skiftregeln: en avgång ombord, 8 timmar i terminalen

- **Valdes:**
  - Ombord är ett skift en avgång (KF-11). Skiftet är fartygets pågående avgång och slutar när fartyget ankommer.
  - I terminalen, som saknar avgångar, är ett skift 8 timmar förfluten tid från `CreatedAt`.
  - Skift är ingen tabell. Det räknas fram på servern med `TimeProvider` i domänklassen `ShiftRule` och används för
    att rätta (US-1.3), markera (US-2.3) och mäta (M-1)
    ([06, Beslut i modellen](06-teknisk-plan.md#beslut-i-modellen); [#120]; [#132]; [#134]).
- **Valdes bort:** att lagra skiftet som en egen entitet eller ett fält på avgången (06, "Skift är ingen tabell").
- **Varför:** kunden svarade att ett skift är en avgång (KF-11), och en regel på ett ställe betyder samma sak för
  rättning, markering och mätning ([#132], Varför).
- **Kostade:**
  - 8 timmarna i terminalen är ett antagande. Kunden svarade bara om avgångar ombord
    ([02, Frågor som saknar svar](02-kundfragor.md#frågor-som-saknar-svar)).
  - De 8 timmarna är förfluten tid och följer inte sommartiden (06, Avvikelser i koden).
  - Ett fartyg utan pågående avgång ger 409 när någon loggar ett problem ([#111]).

### 1.7 Normaliseringen av plats

- **Valdes:** två problem gäller samma plats när texten är densamma efter `Trim` och utan hänsyn till stora och
  små bokstäver (KF-12). Regeln är en ren funktion, `ProblemLocation.Normalize`
  ([`ProblemLocation.cs`](../backend/src/Servicelogg.Api/Domain/ProblemLocation.cs)), inte SQL, så att den är lätt att
  testa och förklara ([#122], Beslut).
- **Valdes bort:** en valbar platslista och smartare matchning. Kunden sa att det inte behövs och att en lista är
  "inget krav" (KF-12).
- **Varför:** kundens svar. Enkel textjämförelse räcker i v1.
- **Kostade:** stavfel och olika skrivsätt för samma plats missas. Kunden accepterade det (KF-12). Att "Hytt 7312" och
  "7312" inte är samma plats följer av regeln. *Obs.* Det står inte i en källa att detta diskuterades.

### 1.8 Designriktning B Fält och tryckbudgeten

- **Valdes:** B Fält, valt bland tre riktningar (A Logg, B Fält, C Skylt). Du valde först A Logg med B:s fasta knapp
  och bytte till B efter att ha jämfört formuläret Logga problem
  ([05 Design, Vald visuell riktning](05-design/README.md#vald-visuell-riktning); [#102]; [#96]).
- **Valdes bort:** A Logg (tätast, men klickytor på 44 px och mindre) och C Skylt (tyngst, en fylld skylt på varje
  rad). Jämförelsen finns i [riktningar/README.md](05-design/riktningar/README.md).
- **Varför:** större klickytor (minst 48 px, knappar på 56 px), lättare att träffa med tummen, och formerna skiljer
  sig åt utan färg. Kunden sa att alla har en egen jobbtelefon och att loggningen måste fungera i mobilen
  (30 nov 2).
- **Tryckbudgeten:** Logga problem högst 4 tryck plus text, Stäng problem högst 3 tryck plus notering. Alla tre
  riktningar höll budgeten ([#96], kommentaren 8 dec). V-3 byggdes med kategorierna som knappar och inget förvalt
  ([#113]).
- **Kostade:**
  - Översikten (V-2) och tabellen i V-7 blir mindre täta, och det accepterade du (05 Design, Vald visuell riktning).
  - Den fasta knappen tar cirka 80 px och olivgrönt kan uppfattas som trist (riktningar/README.md, Gör sämre).
  - Ruttansvarigs lista vid dator använder samma kort som i mobilen, inte prototypens tabell ([#118], Avvikelser).
- **Källa till alternativen:** du valde skälen bland alternativ som AI tog fram (05 Design, samma avsnitt).

### 1.9 Mätvärdena räknas fram i API:t

- **Valdes:** appen räknar fram M-1 och M-2 själv och Ruttansvarig hämtar dem med `GET /api/metrics` ([#134] för M-1,
  [#136] för M-2; [06, Mätvärden](06-teknisk-plan.md#mätvärden)). Mätvärdet använder samma `ShiftRule` som rättning och markering.
  Är nämnaren 0 svarar API:t `noDataYet` och inte 0 %.
- **Valdes bort:** *Obs.* Alternativet (att räkna för hand eller i ett externt verktyg) står inte uttryckligen i
  källorna. Skriv det om du vill ha det med.
- **Varför:** den som ska följa upp får siffran ur samma data och samma regler som appen använder, och "ingen data än"
  skiljs från 0 % (06, M-1 Mätmetod).
- **Kostade/begränsningar:**
  - M-2 jämför de senaste 30 dygnen med de 30 dygnen före, per fartyg och för hela rutten, och räknar alla
    kombinationer, inte bara topp fem (06, M-2 Mätmetod; [#136]). Först var planen att jämförelsen mot föregående period
    skulle räknas med en fråga direkt mot databasen. Det ändrades i [#136]. Mätningen i [#16] använde den (källa: `docs/matning.md` i [#144]).
  - Målen (minst 80 % åtgärdade inom ett skift, högst 5 % Hög öppna mer än ett skift, minst 50 % färre upprepade
    anmälningar) gäller skarp drift efter 30–90 dagar. Mot påhittad data verifieras bara mätmetoden (06, M-1 och M-2,
    Tidsram).

### 1.10 `Seed:ResetDemoData`

- **Valdes:** en inställning (av som standard) som tar bort alla problem, anteckningar och avgångsmeddelanden vid
  starten och seedar om dem från nu. Avgångar, enheter och användare rörs inte
  ([drift.md, Migreringar och demodata](drift.md#migreringar-och-demodata); [#103]).
- **Varför:** seeden är relativ till första starten och åldras. Den pågående avgången slutar vara pågående och
  problemen hamnar långt bak i tiden. Demon ska visa en pågående avgång med problem.
- **Kostade:** varje start med flaggan på tar också bort det som användare har skapat. Den ska bara slås på före en
  demo och av efteråt, och API:t loggar en varning varje gång (drift.md).

### 1.11 Fler beslut som kan vara värda en rad

| Beslut | Valdes | Valdes bort / kostade | Källa |
|---|---|---|---|
| Arkiverat är stängt | Ingen arkivflagga eller arkivtabell. Status `Fixed` eller `CannotBeFixedOnboard` är arkivet. Inget raderas | Inget kan komma i otakt. Kostnaden: att *Kan inte åtgärdas ombord* är ett stängt läge bygger på ett antagande | 06, Beslut i modellen; KF-6; [#125] |
| Återkommande räknas fram, lagras inte | Topp fem räknas vid anropet över 30 dygn på kategori och normaliserad plats | Ingen flagga som kan bli fel. Kostnad: räknas vid varje anrop | 06, Beslut i modellen; KF-4; 30 nov 6; [#122] |
| Annans data ger 404, inte 403 | Avgränsningen ligger i databasfrågan och kommer ur token, aldrig ur anropet | Svaret avslöjar inte att datan finns | 06, Behörighetsmatris; [#111]; [sakerhet.md](sakerhet.md) |
| Stängning och ändring bara om problemet fortfarande är öppet | `Problem.Status` är en concurrency token | En kapplöpning mellan rättning och stängning ger 404 | 06, Avvikelser i koden; [#120] |
| Dagar i UTC i arkivet | `from` och `to` är hela dagar i UTC | En stängning 00:00–01:00 svensk tid på vintern räknas till dagen före | [#125], Beslut |
| Taket bara på inloggningens endpoints | Taket gäller login, refresh och logout | `/health` och resten av API:t har inget tak | 06, Taket för antal anrop |

### Frågor till dig om avsnitt 1

- Vilket av besluten var svårast att fatta, och vad vägde till slut över?
- Vilket beslut skulle du ta annorlunda om du började om i morgon, och vad hade det kostat?
- Vilket beslut kan du förklara bäst för en annan utvecklare vid kodintervjun, och vilket skulle du behöva läsa på?
- Vad är skillnaden mellan det som kostar dig nu (till exempel Docker i testerna) och det som kostar kunden senare
  (till exempel att databasen försvinner efter 30 dagar)?

---

## 2. Vad kundsvaren ändrade

Kundens svar finns i [02 Kundfrågor](02-kundfragor.md), där kolumnen *Vad svaret ändrade* redan säger vad varje svar
ledde till. Tabellen nedan tar bara med svar som ändrade lösningen, och pekar på var ändringen syns i koden, vyn eller
testet. Svar som inte ändrade något (till exempel 4 dec 3, 4 dec 5 och 4 dec 8) är utelämnade.

| Svar | Kort svar | Ändring | Var det syns |
|---|---|---|---|
| KF-1 | Muntligt och på lappar. Det som inte hann åtgärdas tappas | Problemet i en mening ([#30]). Överlämningsanteckning (US-2.2) | [01, Problemet i en mening](01-foretaget.md#problemet-i-en-mening); V-6 [`HandoverNotePage.tsx`](../frontend/src/pages/HandoverNotePage.tsx), [`HandoverNotesController.cs`](../backend/src/Servicelogg.Api/Controllers/HandoverNotesController.cs); [#117] |
| KF-2 | Olösta problem följer fartyget till nästa avgång, överst | Ett problem ägs av fartyget (inte avgången), med avgången där det rapporterades och där det löstes | 06, Beslut i modellen; [`Problem.cs`](../backend/src/Servicelogg.Api/Domain/Problem.cs); V-2 [`OpenProblemList.tsx`](../frontend/src/problems/OpenProblemList.tsx); [#118] |
| KF-3 | Kategori, plats (fritext), svårighetsgrad, beskrivning | Obligatoriska fält. Svårighetsgrad som fast lista. Valideringen i DTO:n | [`CreateProblemRequest.cs`](../backend/src/Servicelogg.Api/Dtos/CreateProblemRequest.cs); V-3 [`LogProblemPage.tsx`](../frontend/src/pages/LogProblemPage.tsx); AK-1.1.4; [#113] |
| KF-4 | Topp fem återkommande per fartyg, 30 dagar | Aggregerad endpoint och vy. Återkommande lagras inte | `GET /api/recurring-problems` ([`RecurringProblemsController.cs`](../backend/src/Servicelogg.Api/Controllers/RecurringProblemsController.cs)); V-7 [`RecurringProblemsPage.tsx`](../frontend/src/pages/RecurringProblemsPage.tsx); AK-3.1.1–3.1.3; [#122] |
| KF-5 | Avgångar seedas, ingen koppling till bokning, en rutt | Ingen admin-roll, inget admin-gränssnitt, en rutt | [`DepartureSchedule.cs`](../backend/src/Servicelogg.Api/Data/Seed/DepartureSchedule.cs); 06, Beslut i modellen; [#103] |
| KF-6 | Skaparen rättar samma skift, skiftledaren ändrar, ingen tar bort | Roll- och tidsbaserad rättning. Arkivering i stället för radering | [`ShiftRule.cs`](../backend/src/Servicelogg.Api/Domain/ShiftRule.cs), `PUT /api/problems/{id}`; AK-1.3.1–1.3.5, AK-2.1.4; [#120] |
| KF-7 | Ett meddelande hör till en avgång, inte till ett problem | Främmande nyckel till avgången, endpoint under avgången | 06, Beslut i modellen. Byggt: US-3.3 ([#84], stängd 12 dec 23:16 UTC) och US-3.4 ([#85], stängd 13 dec 00:09 UTC) |
| KF-8 | Hög ska synas tydligt överst | Sortering med Hög först, markering av Hög som varit öppen mer än ett skift | V-2; AK-1.2.1, AK-2.3.1–2.3.2; [#118]; [#132] |
| KF-9 | Cirka 5–15 problem per avgång. Hytter och skyltar återkommer oftast | Underlag till M-2 och till seedens datamängd | 06, M-2 Nuläge |
| KF-10 | Inget olöst problem försvinner vid skiftbytet, och samma hytt anmäls inte tio gånger | Definitionen av framgång blev M-1 och M-2 | 06, Mätvärden; [#134]; `GET /api/metrics` |
| KF-11 | Ett skift är en avgång | `ShiftRule`, skift är ingen tabell. Antagandemärkningarna för skift ombord togs bort | 06, Beslut i modellen; [#120]; [#132] |
| KF-12 | Exakt samma text, utan hänsyn till versaler och mellanslag i ändarna | `ProblemLocation.Normalize`. Ingen platslista | [`ProblemLocation.cs`](../backend/src/Servicelogg.Api/Domain/ProblemLocation.cs); [#122] |
| KF-13 | Terminalen har en egen skiftledare som stänger dess problem | Terminalens skiftledare får stänga och skriva överlämning | Policyn `ShiftLeader` i [`AuthorizationSetup.cs`](../backend/src/Servicelogg.Api/Setup/AuthorizationSetup.cs); [#124] |
| KF-14 | Sex kategorier, ingen för säkerhet | Enum `ProblemCategory` och knapparna i V-3. "Hytt & Inredning" blev "Hytt" | [`ProblemCategory.cs`](../backend/src/Servicelogg.Api/Domain/ProblemCategory.cs); V-3; AK-1.1.5; [#113] |
| 30 nov 3 | Problem i terminalen loggas på terminalen | Terminal som egen ägare vid sidan av fartyg | check constraint `Problem` (precis ett av `ShipId` och `TerminalId`), 06, Beslut i modellen; [#103] |
| 30 nov 4 | Inget raderas. Lösta problem söks fram minst ett år bakåt | Arkivet, sökbart utan gräns bakåt | V-8 [`ArchivePage.tsx`](../frontend/src/pages/ArchivePage.tsx), [`ArchiveController.cs`](../backend/src/Servicelogg.Api/Controllers/ArchiveController.cs); AK-3.2.1; [#125] |
| 30 nov 5 | Tre lägen, och en notering när man stänger | `ProblemStatus`, `Problem.Close(...)` kräver notering | [`Problem.cs`](../backend/src/Servicelogg.Api/Domain/Problem.cs); V-5 [`CloseProblemPage.tsx`](../frontend/src/pages/CloseProblemPage.tsx); AK-2.1.1–2.1.3; [#124] |
| 30 nov 6 | Samma kategori och plats inom 30 dagar är återkommande | Regeln för topp fem och M-2 | 06, Beslut i modellen; [#122] |
| 30 nov 9 | Säkerhet ska inte loggas. Visa en hänvisning | Ingen kategori för säkerhet. Hänvisning i formuläret | `frontend/src/problems/texts.ts`; AK-1.1.5; [#113] |
| 30 nov 10 | Offline är inte viktigt | Inget offline-stöd byggs | 01, Scope, Inte med |
| 1 dec 1 | Per fartyg för besättningen, per terminal för hamnpersonal. Ruttansvarig läser allt | Dataavgränsning ur token. Läsläge för Ruttansvarig | `UnitChoice.For` ([#118]); 06, Behörighetsmatris; AK-1.2.3 |
| 1 dec 4 | Skiftledaren ska få veta om ett Hög-problem varit öppet mer än ett skift. En markering i appen räcker | US-2.3: markering i appen, ingen e-post | [#132]; AK-2.3.1–2.3.2 |
| 1 dec 5 | Att tilldela en person är bra att ha | Could, byggs inte som Must | US-2.4 ([#81]) |
| 4 dec 6 | En kort överlämningsanteckning från skiftledaren är välkommen | `HandoverNote`, V-6 och överlämningskortet i V-2 | [#117] |
| 4 dec 9 | Meddelanden på en publik sida, max 200 tecken | Publik avgångssida (Could) | US-3.4 ([#85]), stängd 13 dec 00:09 UTC |

- **Hur kedjan går från fråga till test (ett exempel att följa):** KF-11 (ett skift är en avgång) → `ShiftRule`
  ([#120]) → AK-1.3.1–1.3.3 och AK-2.3.1 med tester märkta `[Trait("Krav", "AK-…")]` → markeringen i V-2
  ([#132]) → M-1 räknas med samma regel ([#134]) → 15 av 40 problem åtgärdade inom skiftet, 37,5 % (mätt 12 dec 21:15 UTC, `docs/matning.md` i [#144]).
- **Svar som kunden aldrig gav och som ändå styrde:** terminalens skiftlängd och hur *Kan inte åtgärdas ombord*
  ska räknas i listan och statistiken. De är antaganden och står i
  [02, Frågor som saknar svar](02-kundfragor.md#frågor-som-saknar-svar).
- **Ett svar som ändrade prioriteringen:** kunden satte mönster i andra hand (30 nov 7), men topp fem är ändå Must
  enligt beslutet i [#30], för att hela problemmeningen ska lösas i första leveransen
  ([04, US-3.1](04-user-stories.md#us-31-visa-topp-fem-återkommande-problem-per-fartyg)).

### Frågor till dig om avsnitt 2

- Vilket kundsvar ändrade mest, och vad hade lösningen sett ut som utan det?
- Fanns det ett svar du hade velat ha tidigare, eller en fråga du borde ha ställt?
- Var valde du att följa kunden fullt ut (till exempel ingen platslista), och var valde du något annat (topp fem som
  Must)? Hur resonerade du?
- Vilket svar var svårast att översätta till kod?

---

## 3. Avvägningarna och vad de kostar framåt

Beslutens kostnader står i avsnitt 1. Här är avvägningarna samlade som vad som vanns och vad det kostar framåt. Det
som är tekniskt skuld eller en begränsning är märkt så.

| Avvägning | Vad som vanns | Vad det kostar framåt | Källa |
|---|---|---|---|
| Gratis drift på Render | 0 kr, publik adress, automatisk driftsättning | Databasen försvinner efter 30 dagar. Keep-awake har slutdatum. Begränsning | 1.2; drift.md |
| Samma konto för migrering och anrop | Inget steg före driftsättningen som gratisnivån saknar | API:ts konto kan ändra tabeller. Skuld, lindrad av att databasen inte nås från internet | drift.md; hotmodellen G-4 |
| Tokens i minnet | Inget lagrat att stjäla efteråt. Inget CSRF-skydd behövs | Omladdning loggar ut. XSS skyddas bara av andra lager | 1.4; 06, Tokenlagringen |
| Taket per klient och fast fönster | En klient kan inte stänga inloggningen för alla | `ForwardLimit` 2 är otestat mot driften. Skur vid fönstergränsen | 1.5; [#112] |
| 8 timmar i terminalen | Skiftregeln fungerar utan avgångar | Antagande utan kundsvar | 1.6; 02, Frågor som saknar svar |
| Enkel platsjämförelse | Lätt att förklara och testa | Stavfel missas. Begränsning, godkänd av kunden | 1.7; KF-12 |
| Ingen arkivflagga | Inget som kan komma i otakt | *Kan inte åtgärdas ombord* räknas som stängt och ingår i topp fem, båda antaganden | 06, Beslut i modellen; 02, Frågor som saknar svar |
| Dagar i UTC i arkivet | Servern behöver ingen tidszonsdatabas | Gränsfall vid midnatt svensk tid | [#125] |
| Måttet räknas av appen | Samma regler och data som appen | Målen kan inte prövas förrän appen används på riktigt | 1.9 |
| Seedad demodata | Demon visar en pågående avgång med problem | `Seed:ResetDemoData` raderar användarens data om den lämnas på | 1.10 |
| Inga Could-stories först | Must-stories hann byggas och testas | Se avsnitt 4 | 04, Prioritering (MoSCoW) |

**Känt och inte rättat (teknisk skuld), per 12 december:**
- En signerad token med ett terminal-id som inte finns i databasen ger 500 på `POST /api/problems`. Det kan bara hända
  om en terminal tas bort medan tokens finns ([#111], Avvikelser).
- **Lagat i säkerhetsgenomgången ([#17]):** de tre som stod här som kandidater den 12 december bevisades och lagades.
  - NUL-tecken i fritext gav 500 i stället för 400. Det är F-1 (MB-6, [#138]) och gällde också `email` vid inloggningen
    och texten i ett avgångsmeddelande.
  - API:t saknade säkerhetsheaders och skickade `Server: Kestrel`. Det är F-2 och F-3 (MB-7, [#139]).
  - Ingen loggrad visade vem som rättade eller tilldelade ett problem eller vem som publicerade ett avgångsmeddelande.
    Det är F-4 (MB-8, [#140]).
  - Källa för alla fyra: [sakerhet.md, Fynd](sakerhet.md#fynd).
- **Bedömt som inget fynd:** Data Protection-nycklarna sparas okrypterat. API:t använder inte Data Protection till
  något, så nycklarna skyddar ingenting (sakerhet.md, Bedömt, inget fynd).

### Frågor till dig om avsnitt 3

- Vilken avvägning är du mest nöjd med, och vilken är du minst nöjd med?
- Vad är en kompromiss du gjorde med öppna ögon, och vad var det du valde bort?
- Vilken av skulderna ovan skulle du rätta först, och varför just den?
- Vad hade varit rimligt att göra av tiden om du hade haft en vecka till?

---

## 4. Vad nästa version ska innehålla och varför

Underlaget nedan är kandidater med källa. Prioriteringen och motiveringen är din.

- **Could-stories, byggda efter den första planen:** alla fyra är stängda som genomförda på GitHub 13 dec.

  | Story | Varför Could | Status |
  |---|---|---|
  | US-1.4 Varna vid liknande öppet problem ([#77]) | Eget förslag mot dubbletter (KF-10), inte nödvändigt för v1-kärnan | Stängd 13 dec 01:48 UTC |
  | US-2.4 Tilldela ansvarig person ([#81]) | Kunden: "bra att ha" (1 dec 5, 4 dec 4) | Stängd 13 dec 01:18 UTC |
  | US-3.3 Publicera avgångsmeddelanden ([#84]) | Kunden satte meddelanden sist (30 nov 7) | Stängd 12 dec 23:16 UTC |
  | US-3.4 Läsa publika meddelanden utan inloggning ([#85]) | Hänger ihop med US-3.3 | Stängd 13 dec 00:09 UTC |

  Källa: [04, Prioritering (MoSCoW)](04-user-stories.md#prioritering-moscow). Acceptanskriterierna för dem
  (AK-1.4.1, AK-2.4.1, AK-3.3.1–3.3.4, AK-3.4.1–3.4.4) hade inga tester på `main` 12 december och har tester med
  `[Trait("Krav", …)]` på `main` 13 december.
- **Skydden som hör till de publika meddelandena är byggda:** taket för den publika avgångssidan ([#57], stängd
  13 dec 02:05 UTC) som ska stå emot `X-Forwarded-For` (MB-3.3, [#68]) och skydd mot skript i meddelandena (MB-5,
  [#90], stängd 13 dec 05:59 UTC). De hör till US-3.3 och US-3.4 (hotmodellen, topp fem hot 3 och 5). Det taket
  nåddes först efter [#153], se F-5 i avsnitt 3.
- **Fynden från säkerhetsgenomgången ([#17], sakerhet.md):** alla fem fynd är lagade, och granskningen är stängd.
  Det som inte är visat är underlag för vad som kan prövas vidare:
  - Orsaken till F-5 före [#153] är en hypotes (en proxyled till i kedjan), inte bevisad.
  - Om Cloudflare skriver över en `CF-Connecting-IP` som klienten skickar är inte prövat i drift.
  - Loggraderna från `AuditLog` är bevisade med test men inte lästa i drift, eftersom loggen i Render inte läses.
  - Möjlig härdning: `Permissions-Policy` och liknande headers på frontenden (sakerhet.md, Prövades inte / öppet).
- **Mätresultatet** (12 dec 21:15 UTC, driftsatta appen, [#144]): ingen av siffrorna nådde målet. M-1 åtgärdade inom ett
  skift var 37,5 % (mål minst 80 %), Hög öppna mer än ett skift var 75,0 % (mål högst 5 %) och M-2 minskade med 28,0 %
  (mål minst 50 %). Vad siffrorna säger om vad som ska göras härnäst är din bedömning, se frågorna nedan.
- **Frågor som kunden aldrig besvarade** och som bör ställas före nästa version: skiftets längd i terminalen och hur
  *Kan inte åtgärdas ombord* ska räknas ([02, Frågor som saknar svar](02-kundfragor.md#frågor-som-saknar-svar)).
- **Det som kunden uttryckligen lämnade utanför v1** och som kan bli aktuellt: foton, offline-läge, e-postnotiser,
  koppling till Mina Resor, ett admin-gränssnitt för avgångar, fler rutter, och en valbar platslista
  ([01, Scope, Inte med](01-foretaget.md#inte-med); KF-5; KF-12).
- **Drift:** ett betalt val utan sömn och med säkerhetskopia, och ett separat migreringskonto
  ([drift.md](drift.md#gratisnivåns-gränser)).
- **Mätningen i skarp drift:** baslinje efter 7 dagar (M-1) och 30 dagar (M-2) och utvärdering efter 30–90 dagar
  (06, M-1 och M-2, Tidsram).

### Frågor till dig om avsnitt 4

- Om du bara fick ta med tre saker i nästa version, vilka och varför?
- Vilken Could-story är mest värd att bygga först, och vad säger det om hur kunden arbetar?
- Vad i mätresultatet (#16) eller fynden (#17) överraskade dig, och vad ändrar det?
- Vad skulle du fråga kunden först?

---

## 5. Genomförande

Hur arbetet följde planen och tidsramen.

- **Planen:** två milestones med en iteration på en vecka var. Del A – v49 (30 nov–6 dec) var förstudien. Del B – v50
  (7–13 dec) var bygget, med leverans söndag 13 december ([README, Plan](../README.md#plan)).
- **Förstudien (Del A):** alla 26 poster i Del A är Done i Project 3 (läst 12 dec).
  - Kunden svarade skriftligt i tråden 7 december (planen sa 3 december) och följdfrågorna KF-11–KF-14 besvarades samma
    dag. Förstudien blev därför klar 7 december, inte 6 ([README, Plan](../README.md#plan); 02).
- **Byggfasen (Del B):** 53 poster i Del B i Project 3 den 12 dec: 27 Done, 2 In review, 7 In progress och 17 Backlog.
  [STATUS: räkna om vid inlämning] 8 av 8 Must-stories är Done ([#74], [#75], [#76], [#78], [#79], [#80], [#82], [#83]).
  Merge-takt, räknat från `gh pr list --state merged`:

  | Datum | Mergade PR:er |
  |---|---|
  | 7 dec | 18 (förstudien) |
  | 8 dec | 10 (CI, API:ts grund, frontendens grund, databasen, testprojekten, inloggning, visuell riktning, Dependabot) |
  | 9 dec | 4 (frontendens inloggning, refresh tokens, loggning av problem, taket) |
  | 10–11 dec | 0 |
  | 12 dec | 15 (Docker compose, drift och deploy, alla övriga Must-stories, M-1) |

  - Inga PR:er mergades 10–11 december. Orsaken står inte uttryckligen i någon källa. En delförklaring är
    CVE-2026-128145 som publicerades 10 dec och gjorde `main` röd, så att alla backendspår var blockerade tills [#123]
    mergades 12 dec ([#123], Varför). Bekräfta vad som hände.
- **Ändringar i ordningen och i omfattningen under bygget:**
  - Infra-spåret blev #14 → #47 → #15, eftersom Render kör API:t som Docker ([#12], kommentaren 8 dec; [#14]).
  - Den visuella riktningen ([#96]) lades till i Del B och valdes före frontendens grund ([#39]), så att B:s tokens
    kunde läggas in där ([#102]; [#100]).
  - Klientens förnyelse av token ([#114]) lades till, efter att refresh token först inte användes i klienten ([#110]).
  - CI-reparationen efter CVE:n ([#116], [#123]) hörde inte till planen.
  - Genomgången av alla vyer ([#97]) och tre nya missbruksberättelser (MB-6–MB-8, [#138]–[#140]) tillkom 12 dec.
  - Taket för den publika avgångssidan ([#57]) och Could-storyerna byggdes sist, efter Must-storyerna. [#57], [#77],
    [#81], [#84] och [#85] är stängda som genomförda 12–13 dec.
  - Dokumentationen följde med: till exempel flyttades avvikelserna från domänmodellen in i 06 under Avvikelser i
    koden ([#103]).
- **Arbetssättet:** en issue och en PR i taget, `Closes #<nr>`, merge commit, aldrig direkt till `main`, och en
  grön CI före merge ([CONTRIBUTING.md](../CONTRIBUTING.md); [#13]). Testerna ska ha varit röda före gröna, och det syns
  i commit-historiken eller PR:ens *Hur testat*.
- **Board:** Project 3 med fälten Status, Priority, Size, Typ, Role och Iteration, och vyerna Board, Epics, Roadmap
  och Must ([README, Länkar](../README.md#länkar); [docs/board](board/README.md)).
  - *Obs.* Den 12 dec ligger MB-1–MB-5 ([#86]–[#90]) och epics som [#12] och [#25]–[#27] kvar i Backlog fast arbetet
    är gjort eller pågår, och MB-1–MB-4 har tester märkta `Abuse` på `main`. Kolla att korten stämmer med verkligheten
    före inlämningen. [STATUS: flytta korten]
- **AI i arbetet:** logg i [ai-logg.md](ai-logg.md). Den här reflektionen ska inte vara en rad där. Du skriver den.

### Frågor till dig om avsnitt 5

- Vad gick enligt planen, och vad gick inte? Vad hände 10–11 december?
- Vad flyttade eller strök du, och hur bestämde du vad som skulle bort?
- Hur fungerade arbetssättet med en issue och en PR i taget när tiden blev knapp?
- Vad lärde du dig om uppskattningar (Size) jämfört med verkligheten?

---

## 6. Förutsättningar, risker och begränsningar

### Förutsättningar

- **Data:** all data är påhittad. Rutten Göteborg–Frederikshavn, M/S Nordvind och M/S Sydvind, två terminaler och
  påhittade personer. Avgångarna seedas och integreras inte med något bokningssystem (KF-5; seed i drift.md).
- **Användare:** tre roller (Personal, Skiftledare, Ruttansvarig). Konton seedas och det finns ingen registrering
  (06, Inloggning och roller). Alla seedkonton har samma påhittade lösenord, som README redovisar (drift.md).
- **Enhet och uppkoppling:** all personal har en egen jobbtelefon (30 nov 2) och uppkoppling antas finnas
  (30 nov 10).
- **Skiftet:** ett skift är en avgång (KF-11) och 8 timmar i terminalen (antagande).
- **Drift:** Render gratis, Docker, en gratis Web Service, databasen försvinner efter 30 dagar, keep-awake till
  31 dec (drift.md). Konton på GitHub och Render har tvåstegsverifiering (drift.md, Säkerheten i driften).
- **Utvecklingsmiljö:** Docker krävs för integrationstesterna och för att starta hela lösningen utan .NET och Node
  ([#40]; [#108]).

### Risker som finns kvar

- **Hotmodellens topp fem** ([hotmodell.md, Topp fem hot](hotmodell.md#topp-fem-hot)) och var skydden står:
  1. Läsa annans data genom att byta id. Skydd: avgränsning ur token och 404. Testat med
     [`sakerhet.md`](sakerhet.md) (27 anrop, alla gav förväntad status 9 dec) och `Abuse`-tester.
  2. Personal gör skiftledarens handlingar eller höjer sin roll. Skydd: policyer och `Krav`- och `Abuse`-tester
     (MB-2.1, MB-2.3, MB-4.2).
  3. Någon tar över ett skiftledarkonto och når passagerarna. Skydd: spärr, tak ([#45]), refresh-rotation. Delen om
     passagerarna kom med US-3.3 och US-3.4 ([#84], [#85]), med skydd mot skript (MB-5, [#90]) och tak ([#57]).
  4. En hemlighet läcker. Skydd: `Jwt__Key` och anslutningssträngen är `sync: false` i `render.yaml`, gitleaks, secret
     scanning och push protection ([#47], kommentaren 12 dec).
  5. De öppna endpointerna överbelastas. Skydd: taket för inloggningen och taket för den publika sidan ([#57]). Båda
     nåddes i drift först efter [#153] (F-5).
- **Accepterade risker:** de tre från inloggningens spärr ([#41], kommentaren 8 dec), och att en access token som lämnat
  enheten gäller högst 15 minuter till (06, Tokenlagringen).
- **Fritext kan innehålla personuppgifter** om passagerare och inget raderas. Skydd: en hänvisning i formuläret
  (hotmodellen, Luckor i planen; V-3).
- **`ForwardLimit` 2 mot Render prövades i drift ([#17]) och höll inte (F-5).** Före [#153] nåddes inte taket från en
  klient: 310 och 620 anrop mot den publika sidan gav bara 200 (taket är 300 per minut), och utloggningen släpptes
  igenom efter ett 429 på förnyelsen. API:t läser sedan [#153] klientens adress från `CF-Connecting-IP`. Efter det
  nåddes inloggningens tak vid anrop 6 och den publika sidans vid anrop 301 från vår klient, och en ny
  `X-Forwarded-For` gav inget eget tak. Orsaken före lagningen är en hypotes och är inte bevisad (sakerhet.md, Fynd).
- **Resultat av säkerhetsgenomgången ([#17], [#152]):** fem fynd, alla lagade, var och en med ett test som var rött
  i CI före lagningen. Verktygen (`dotnet list package --vulnerable`, `npm audit`, Dependabot, CodeQL, gitleaks) hittade
  inget av dem. De hittades med curl mot appen och med ett integrationstest för F-4. Fynden: F-1 NUL i fritext gav 500,
  F-2 inga säkerhetsheaders, F-3 `Server: Kestrel`, F-4 ingen loggning av vem som gjorde vad, F-5 taket nåddes inte i
  drift. Omfattningen, körningarna och motiverade undantag står i [sakerhet.md](sakerhet.md#omfattning).
- **Motiverade undantag i granskningen:** anrop som Cloudflare stoppade (injektionen i arkivet och `TRACE`), anrop som
  bara kördes lokalt eftersom de hade ändrat data som andra ser i drift, och jämförelsen av adressen API:t ser med
  testarens publika adress, som inte gjordes eftersom inga adresser loggas. Mobiltestet (Klas mobil på mobildata fick
  avgångarna medan datorns adress hade 429) visar att en annan klient inte delar taket, men bevisar inte ensamt att
  nyckeln är klientens adress (sakerhet.md, Prövades inte / öppet).

### Begränsningar i v1.0

- En rutt. Inga foton, offline, e-post, Mina Resor eller admin-gränssnitt för avgångar (01, Scope, Inte med).
- Personal och Skiftledare ser bara öppna problem. Arkivet läses av Ruttansvarig (06, Beslut i modellen).
- Ingen ändring av ett stängt problem och ingen återöppning (AK-3.2.2).
- Platsmatchning missar stavfel (KF-12).
- Appen är en demo med slutdatum i drift. [STATUS: v1.0 taggad, se #20]
- Tid visas i `Europe/Stockholm` och sparas i UTC (06, Beslut i modellen).

### Frågor till dig om avsnitt 6

- Vilken förutsättning är mest riskabel om den inte håller (till exempel att alla har uppkoppling)?
- Vilken risk är du mest orolig för, och vad hade du gjort åt den med mer tid?
- Vilken begränsning hade kunden märkt först i vardagen?
- Vad skulle du säga till kunden om att databasen försvinner efter 30 dagar?

---

## 7. Resultat och effekter

- **Vad v1.0 ger kunden:**
  - Problemet i en mening ([#30]): service- och komfortfel lämnas över muntligt eller på lappar, olösta problem tappas
    bort vid skiftbyte, och samma fel anmäls upprepade gånger utan åtgärd, vilket försvårar ruttansvarigs uppföljning
    ([01, Problemet i en mening](01-foretaget.md#problemet-i-en-mening)).
  - Delarna mot problemet i en mening, med den story som bygger dem:

    | Del av problemet | Story | Status |
    |---|---|---|
    | Lappar och muntlig överlämning | US-1.1 logga i mobilen ([#74]), US-2.2 överlämningsanteckning ([#79]) | Done |
    | Olösta problem tappas vid skiftbyte | US-1.2 öppna problem med Hög först ([#75]), US-2.3 markering ([#80]) | Done |
    | Rättning och stängning utan att något raderas | US-1.3 ([#76]), US-2.1 ([#78]) | Done |
    | Samma fel anmäls upprepade gånger | US-3.1 topp fem per fartyg ([#82]) | Done |
    | Uppföljning av återkommande brister | US-3.1, US-3.2 arkivet ([#83]) | Done |

- **Testunderlag:** på `main` 12 dec hade 29 acceptanskriterier och 8 missbruksberättelsekriterier (MB-1.1, 1.2, 1.3,
  2.1, 2.3, 3.1, 4.1, 4.2) tester med `[Trait("Krav", …)]` och `[Trait("Abuse", …)]`, och Could-storyerna hade inga.
  På `main` 13 dec har 39 olika acceptanskriterier och 19 olika missbruksberättelsekriterier märkta tester i backend
  (MB-5.2 prövas i frontenden), räknat med `grep` på traits. Alla 20 kriterier i MB-1–MB-8 har minst ett test
  (sakerhet.md, Missbruksberättelser och tester). Senast räknade totaler: 70 enhetstester och 175 integrationstester (9 dec, [#45], kommentaren).
  [SIFFRA: antal tester och CI-körning vid v1.0]
- **Mätt med M-1 och M-2 ([#16]):**
  - Mätt 12 december 2026 klockan 21:15 UTC som Ruttansvarig mot den driftsatta appen (merge-commit 2aecfb2), med
    `GET /api/metrics`. Källa: `docs/matning.md` och `scripts/mata.ps1` i [#144], mergad.
  - Datan är seedens påhittade data plus ett problem (Hytt 5104, Låg) som skapades för hand i driften samma kväll. Utan
    det är M-1 15 av 39, 38,5 % (matning.md).

    | Mått | Täljare | Nämnare | Uppmätt | Mål |
    |---|---|---|---|---|
    | M-1 åtgärdade inom ett skift | 15 | 40 | 37,5 % | Minst 80 % |
    | M-1 Hög öppna mer än ett skift | 6 | 8 | 75,0 % | Högst 5 % |
    | M-2 minskning av upprepade anmälningar, hela rutten | 25 före, 18 nu | 25 | 28,0 % | Minst 50 % |
    | M-2 M/S Sydvind | 0 före, 0 nu | 0 | ingen data än | Minst 50 % |

  - Av de 40 problemen var 13 öppna vid mätningen, och tre av dem hade ett skift som ännu pågick. De räknas i nämnaren
    men inte i täljaren (matning.md).
  - Källa till målen och mätmetoden: [06, Mätvärden](06-teknisk-plan.md#mätvärden).
  - **Vad siffrorna kan säga:** mot påhittad data i den driftsatta appen verifieras bara att mätmetoden fungerar. Målen
    gäller skarp drift efter 30–90 dagar. De säger alltså inte att kunden har nytta av lösningen än (06, M-1 och M-2,
    Tidsram).
  - **Om det inte ens finns data att mäta:** API:t svarar "ingen data än" och inte 0 % (06, M-1 Mätmetod).
- **Jämfört med problemet i en mening ([#30]):**
  - M-1 följer upp att olösta problem inte glöms bort och blir liggande över flera skift. Där var 6 av 8 Hög-problem
    öppna mer än ett skift.
  - M-2 följer upp att samma fel inte anmäls upprepade gånger utan åtgärd. Där minskade upprepade anmälningar med
    28,0 % på rutten, och M/S Sydvind hade "ingen data än".
  - Källa för vilken del av meningen varje mått följer upp: 06, M-1 och M-2, *Följer upp del av problemet*.
  - Kundens egen definition av framgång efter en månad är att inget olöst problem försvinner vid skiftbytet och att samma
  hytt inte anmäls tio gånger utan åtgärd (KF-10).
- **Demon ([#19], stängd via [#155]):** en olistad, AI-producerad trailer på 3:40 på
  [YouTube](https://youtu.be/4buzJreChps). Den visar Personal, Skiftledare, Ruttansvarig och den publika sidan, och
  två försök som nekas (MB-1.1 ger 404, MB-4.1 ger 429). Hur den gjordes, med AI-märkning och krediter, står i
  [demovideo.md](demovideo.md). Punkten *Huvudflödet för varje roll visas i den driftsatta appen* är uppfylld med
  två avvikelser som Klas godtog 13 dec (kommentaren i [#19]): skärmarna är inspelade mot en lokal körning av
  `2ec1c6e` med färsk seed, vars backend, frontend och `render.yaml` är identiska med versionen i drift, och några
  steg visas inte (Personal redigerar sitt problem, Skiftledare och Ruttansvarig loggar in, Ruttansvarig ser
  översikten i läsläge).
- **Leveransen:** driftsatt app på `https://servicelogg-demo-web.onrender.com`, kontrollerad 12 december
  ([#47], kommentaren 12 dec). [STATUS: taggen v1.0 i #20]

### Frågor till dig om avsnitt 7

- Vad kan du säga om resultatet och vad kan du inte säga med påhittad data? `docs/matning.md` i [#144] föreslår att
  siffrorna visar att mätmetoden fungerar och att målen bedöms i skarp drift. Håller du med, och hur vill du säga det
  med egna ord?
- Ingen siffra nådde målet. Hur vill du förklara det för kunden: som ett fel i lösningen, som ett resultat av
  demodatan, eller något annat?
- Löser lösningen problemet i en mening? Vilken del löser den bäst, och vilken delvis?
- Vad skulle kunden säga efter en månad med appen om de svarade på KF-10 igen?
- Vad är du mest stolt över, och vad skulle du visa först i kodintervjun?

---

## Källor som används

[02 Kundfrågor](02-kundfragor.md), [04 User stories](04-user-stories.md), [06 Teknisk plan](06-teknisk-plan.md),
[Hotmodell](hotmodell.md), [Drift](drift.md), [Säkerhet](sakerhet.md), [05 Design](05-design/README.md),
[README](../README.md), de mergade PR:erna och issuens beslutskommentarer, och GitHub Project 3 (läst 12 december 2026).

[#12]: https://github.com/klasolsson81/stena-line-servicelogg/issues/12
[#13]: https://github.com/klasolsson81/stena-line-servicelogg/issues/13
[#14]: https://github.com/klasolsson81/stena-line-servicelogg/issues/14
[#15]: https://github.com/klasolsson81/stena-line-servicelogg/issues/15
[#16]: https://github.com/klasolsson81/stena-line-servicelogg/issues/16
[#17]: https://github.com/klasolsson81/stena-line-servicelogg/issues/17
[#18]: https://github.com/klasolsson81/stena-line-servicelogg/issues/18
[#19]: https://github.com/klasolsson81/stena-line-servicelogg/issues/19
[#25]: https://github.com/klasolsson81/stena-line-servicelogg/issues/25
[#27]: https://github.com/klasolsson81/stena-line-servicelogg/issues/27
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
[#86]: https://github.com/klasolsson81/stena-line-servicelogg/issues/86
[#90]: https://github.com/klasolsson81/stena-line-servicelogg/issues/90
[#96]: https://github.com/klasolsson81/stena-line-servicelogg/issues/96
[#97]: https://github.com/klasolsson81/stena-line-servicelogg/issues/97
[#100]: https://github.com/klasolsson81/stena-line-servicelogg/pull/100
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
[#121]: https://github.com/klasolsson81/stena-line-servicelogg/pull/121
[#122]: https://github.com/klasolsson81/stena-line-servicelogg/pull/122
[#123]: https://github.com/klasolsson81/stena-line-servicelogg/pull/123
[#124]: https://github.com/klasolsson81/stena-line-servicelogg/pull/124
[#125]: https://github.com/klasolsson81/stena-line-servicelogg/pull/125
[#132]: https://github.com/klasolsson81/stena-line-servicelogg/pull/132
[#133]: https://github.com/klasolsson81/stena-line-servicelogg/pull/133
[#134]: https://github.com/klasolsson81/stena-line-servicelogg/pull/134
[#136]: https://github.com/klasolsson81/stena-line-servicelogg/pull/136
[#144]: https://github.com/klasolsson81/stena-line-servicelogg/pull/144
[#138]: https://github.com/klasolsson81/stena-line-servicelogg/issues/138
[#139]: https://github.com/klasolsson81/stena-line-servicelogg/issues/139
[#140]: https://github.com/klasolsson81/stena-line-servicelogg/issues/140
[#152]: https://github.com/klasolsson81/stena-line-servicelogg/issues/152
[#153]: https://github.com/klasolsson81/stena-line-servicelogg/pull/153
[#155]: https://github.com/klasolsson81/stena-line-servicelogg/pull/155
