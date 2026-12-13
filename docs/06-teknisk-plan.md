# 06 Teknisk plan

## Domänmodell

Modellen bygger på kundens svar i [02 Kundfrågor](02-kundfragor.md), på [use cases](03-use-cases.md), på
[user stories](04-user-stories.md) och på [behörighetsmatrisen](#behörighetsmatris). Entiteter och fält har de namn
de får i koden. Ett fält som kan sakna värde står som "null" i kommentaren.

```mermaid
erDiagram
    Route ||--o{ Departure : "har"
    Ship ||--o{ Departure : "seglar"
    Terminal ||--o{ Departure : "avgår från"
    Terminal ||--o{ Departure : "ankommer till"
    Ship |o--o{ Problem : "äger"
    Terminal |o--o{ Problem : "äger"
    Departure |o--o{ Problem : "rapporterat på"
    Departure |o--o{ Problem : "stängt på"
    Ship |o--o{ HandoverNote : "gäller"
    Terminal |o--o{ HandoverNote : "gäller"
    Departure ||--o{ PassengerMessage : "har"
    Ship |o--o{ AppUser : "arbetar på"
    Terminal |o--o{ AppUser : "arbetar i"
    AppUser ||--o{ Problem : "skapar"
    AppUser |o--o{ Problem : "stänger"
    AppUser ||--o{ HandoverNote : "skriver"
    AppUser ||--o{ PassengerMessage : "skriver"
    AppUser |o--o{ PassengerMessage : "ändrade senast"
    AppUser ||--o{ RefreshToken : "har"

    Route {
        int Id PK
        string Name "Göteborg–Frederikshavn"
    }
    Ship {
        int Id PK
        string Name "M/S Nordvind eller M/S Sydvind"
    }
    Terminal {
        int Id PK
        string Name "Terminal Göteborg eller Terminal Frederikshavn"
    }
    Departure {
        int Id PK
        string Code UK "t.ex. AVG-101"
        int RouteId FK
        int ShipId FK
        int FromTerminalId FK
        int ToTerminalId FK
        DateTimeOffset DepartsAt "UTC"
        DateTimeOffset ArrivesAt "UTC"
    }
    Problem {
        Guid Id PK
        int ShipId FK "ägare ombord, annars null"
        int TerminalId FK "ägare i terminalen, annars null"
        int ReportedDepartureId FK "avgången där det rapporterades, null i terminalen"
        int ResolvedDepartureId FK "avgången där det stängdes, null om öppet eller i terminalen"
        ProblemCategory Category "fast lista"
        string Location "fritext, 1–100 tecken"
        ProblemSeverity Severity "Low, Medium, High"
        string Description "1–500 tecken"
        ProblemStatus Status "Open, Fixed, CannotBeFixedOnboard. Stängt är arkiverat"
        string ClosingNote "krävs vid stängning, null om öppet"
        string AssigneeName "önskvärt, fritext, null"
        string CreatedById FK
        DateTimeOffset CreatedAt "UTC"
        string ClosedById FK "null om öppet"
        DateTimeOffset ClosedAt "UTC, null om öppet"
    }
    HandoverNote {
        Guid Id PK
        int ShipId FK "enheten ombord, annars null"
        int TerminalId FK "enheten i terminalen, annars null"
        string Text "fritext, 1–1000 tecken"
        string CreatedById FK "skiftledaren"
        DateTimeOffset CreatedAt "UTC, den senaste visas"
    }
    PassengerMessage {
        Guid Id PK
        int DepartureId FK
        string Text "1–200 tecken, ren text"
        bool IsHidden "dold i stället för raderad"
        string CreatedById FK "skiftledaren ombord"
        DateTimeOffset CreatedAt "UTC"
        string ChangedById FK "senast ändrat eller dolt av, null om aldrig ändrat"
        DateTimeOffset ChangedAt "UTC, null om aldrig ändrat"
    }
    AppUser {
        string Id PK "Identity"
        string Email UK "inloggning"
        string PasswordHash "Identity, aldrig klartext"
        string DisplayName "påhittat namn"
        string Role "via Identitys rolltabeller, en roll per användare"
        int ShipId FK "personal ombord, annars null"
        int TerminalId FK "personal i hamn, annars null"
    }
    RefreshToken {
        Guid Id PK
        string UserId FK
        string TokenHash UK "SHA-256, aldrig klartext"
        Guid FamilyId "kedjan som återkallas"
        DateTimeOffset CreatedAt "UTC"
        DateTimeOffset ExpiresAt "UTC, högst 7 dagar från inloggningen"
        DateTimeOffset UsedAt "UTC, null tills den roterats"
        DateTimeOffset RevokedAt "UTC, null tills den återkallats"
    }
```

### Beslut i modellen

- **Ett problem ägs av ett fartyg eller en terminal** (KF-2, 30 nov 3). En check constraint i databasen kräver att
  precis ett av `ShipId` och `TerminalId` är satt, och att `ReportedDepartureId` är satt för problem ombord och saknas
  för problem i terminalen. Alla öppna problem på fartyget visas på den pågående avgången, oavsett vilken avgång de
  rapporterades på, så inget flyttas mellan avgångar (UC-3.A2). `ResolvedDepartureId` sätts när ett problem ombord
  stängs.
- **Arkiverat är detsamma som stängt** (KF-6, 30 nov 4, 30 nov 5). Stängningen sätter `Status` till `Fixed` eller
  `CannotBeFixedOnboard` och fyller i `ClosingNote`, `ClosedById` och `ClosedAt`. Att `CannotBeFixedOnboard` är ett
  stängt läge bygger på UC-3.A1 och AK-2.1.2 (antagande om svaret 30 nov 5). Det finns ingen egen arkivflagga eller
  arkivtabell som kan komma i otakt med läget, och inget raderas. Arkivet består av alla stängda problem, så hela
  historiken går att söka, även mer än ett år bakåt.
- **Återkommande räknas fram och lagras inte** (KF-4, 30 nov 6). Topp fem för ett fartyg räknas vid anropet: de
  problem på fartyget som skapades de senaste 30 dygnen räknat från aktuell tid (`TimeProvider`), i alla lägen,
  grupperade på kategori och normaliserad plats (`Trim` och skiftlägesokänsligt, KF-12). En grupp med minst
  två problem är återkommande. Grupperna sorteras med flest problem först, och vid lika antal visas den grupp som
  senast rapporterades först (AK-3.1.2). De fem första visas (UC-4.A2, UC-4.A3). `CannotBeFixedOnboard` räknas med,
  så att ruttansvarig ser mönstret (UC-3.A1, AK-2.1.2; antagande om svaret 30 nov 5). Terminalens problem ingår inte,
  eftersom kunden vill se topp fem per fartyg.
- **Kategori, svårighetsgrad och läge är fasta listor** (enums), så att formuläret, valideringen och regeln för
  återkommande problem använder samma värden. I JSON skickas värdena som text.

  | Enum | Värden i koden | I gränssnittet |
  |---|---|---|
  | `ProblemCategory` | `Cabin`, `RestaurantAndShop`, `Cleaning`, `SignageAndWayfinding`, `TechnologyAndWifi`, `Other` | Hytt, Restaurang/butik, Städ, Skyltning/hitta, Teknik/wifi, Övrigt (KF-14). Ingen kategori för säkerhet (30 nov 9) |
  | `ProblemSeverity` | `Low`, `Medium`, `High` | Låg, Medel, Hög (KF-3). Ordningen används när listan sorteras med Hög överst (KF-8) |
  | `ProblemStatus` | `Open`, `Fixed`, `CannotBeFixedOnboard` | Öppen, Åtgärdad, Kan inte åtgärdas ombord (30 nov 5) |

- **Skift är ingen tabell** (KF-11). Skiftet räknas fram på servern ur de seedade avgångarna och aktuell tid från
  `TimeProvider`. `Departure` har heller inget fält som säger att avgången är avslutad.
  - Ombord är ett skift en avgång (KF-11). Skiftet är fartygets pågående avgång: den första av fartygets avgångar som
    inte har ankommit (`ArrivesAt` efter nu). Skiftet slutar när fartyget ankommer, så tiden i hamn mellan två
    avgångar hör till nästa avgång.
  - En avgång räknas som avslutad och överlämnad när fartygets nästa avgång är pågående (KF-11, AK-1.3.3, AK-2.3.1).
  - I terminalen, som inte har egna avgångar, är skiftet 8 timmar från problemets `CreatedAt` (KF-11; i terminalen
    antagande).
  - Personal får rätta ett eget problem samma skift, alltså innan avgången är avslutad och överlämnad: så länge
    `ReportedDepartureId` är fartygets pågående avgång, eller i terminalen så länge mindre än 8 timmar har gått sedan
    `CreatedAt` (KF-6, AK-1.3.1–AK-1.3.3, KF-11; i terminalen antagande).
  - Ett öppet problem med Hög har varit öppet mer än ett skift när det har följt med till minst en avgång till, alltså
    när `ReportedDepartureId` inte längre är den pågående avgången, eller i terminalen när 8 timmar eller mer har gått
    sedan `CreatedAt` (1 dec 4, AK-2.3.1, AK-2.3.2, KF-11; i terminalen antagande). Då markeras det. Markeringen
    visas för alla som ser enhetens lista, inte bara för skiftledaren (UC-2.A2,
    [behörighetsmatrisen](#behörighetsmatris)).
- **Dataavgränsningen enligt behörighetsmatrisen** bygger på fälten nedan. Inget av dem kan sättas av klienten.
  - `AppUser.ShipId` eller `AppUser.TerminalId` blir `unit_type` och `unit_id` i token vid inloggningen. Namnen
    bestämdes i #41 (se [Vilken data varje roll ser](#vilken-data-varje-roll-ser)). Ruttansvarig har ingen av dem och
    läser hela rutten, som är den enda i version 1 (KF-5).
  - Ett fartygs- eller terminal-id i anropet är bara ett filter för Ruttansvarig. För Personal och Skiftledare
    ignoreras det, och svaret gäller den egna enheten i token (MB-1.3, AK-1.2.3).
  - `unit_type` avgör vilken kolumn som jämförs med `unit_id`: `Problem.ShipId` och `HandoverNote.ShipId` när
    `unit_type` är `Ship`, och `Problem.TerminalId` och `HandoverNote.TerminalId` när den är `Terminal`. Fartyg och
    terminaler har var sin id-serie, så samma id kan finnas i båda. Ett avgångsmeddelande avgränsas genom sin avgångs
    `ShipId`.
  - `Problem.Status` ingår i avgränsningen för Personal och Skiftledare, som bara ser de öppna problemen på sin enhet.
    Ett stängt problem ger dem 404, eftersom arkivet läses av Ruttansvarig (UC-4.A1).
  - `Problem.CreatedById` jämförs med `sub` när Personal rättar ett problem.
- **Användare och roller.** `AppUser` är en användare i ASP.NET Core Identity (#41) med en roll, som lagras i
  Identitys rolltabeller (`AspNetUserRoles`). Kontona seedas (#38), och det finns ingen registrering. En ändrad enhet
  syns i token först vid nästa inloggning eller förnyelse av token.
- **Överlämningsanteckningen** sparas per enhet, och den senaste visas överst för nästa skift (4 dec 6). Äldre
  anteckningar ligger kvar. I terminalen skrivs den av skiftledaren i terminalen (KF-13).
- **Avgångsmeddelandet hör till en avgång**, inte till ett problem (KF-7). `IsHidden` tar bort det från den publika
  sidan utan att radera det (UC-5.A1).
- **Avgångens kod** (`Code`, till exempel `AVG-101`) är det namn som acceptanskriterierna och testdatan använder för en
  avgång. Koden seedas och är unik.
- **Refresh tokens** (#44) sparas bara som SHA-256-hash. `FamilyId` är kedjan som återkallas när en redan använd token
  dyker upp igen. En refresh token från rotation får samma utgångstid som den den ersätter, så kedjan lever högst 7
  dagar från inloggningen (`RefreshToken:Lifetime` i `appsettings.json`). `UsedAt` sätts när tokenen byts ut och
  `RevokedAt` när kedjan återkallas.
- **Tid** sparas i UTC som `DateTimeOffset` och visas i `Europe/Stockholm` (#37).
- **Rutt, fartyg, terminaler, avgångar och användare seedas** (KF-5, #38). Det finns ingen admin-roll och inga
  endpoints för att ändra dem.

### Must-stories i modellen

Acceptanskriterierna i varje Must-story i [04 User stories](04-user-stories.md) går att uppfylla med entiteterna och
fälten ovan.

| Story | Det i modellen som acceptanskriterierna bygger på |
|---|---|
| US-1.1 Logga ett nytt serviceproblem | `Problem` med `Category`, `Location`, `Severity`, `Description`, `CreatedById` och `CreatedAt`. Ombord sätts `ShipId` och `ReportedDepartureId`, i terminalen bara `TerminalId` (AK-1.1.1, AK-1.1.2). Ett klagomål från en passagerare är ett vanligt `Problem` (AK-1.1.3). `Category`, `Location`, `Severity` och `Description` krävs, och en plats eller beskrivning med bara blanksteg räknas som tom (AK-1.1.4). `ProblemCategory` saknar säkerhet (AK-1.1.5). `AppUser.Role` avgör att Ruttansvarig inte får logga problem (AK-1.1.6) |
| US-1.2 Visa öppna problem sorterade efter svårighetsgrad | `Problem.Status`, `Severity` och `CreatedAt` för sorteringen (AK-1.2.1). `Ship` och `Terminal` för ruttansvarigs val (AK-1.2.2). `Problem.ShipId` och `TerminalId` jämförs med enheten i token (AK-1.2.3) |
| US-1.3 Redigera problem under rätt behörighetsfönster | `Problem.CreatedById`, `ReportedDepartureId` och `CreatedAt`, tillsammans med `Departure.ArrivesAt` för skiftregeln (AK-1.3.1–AK-1.3.5, KF-11; i terminalen antagande) |
| US-2.1 Stänga ett problem med notering och arkivering | `Problem.Status` (`Fixed` eller `CannotBeFixedOnboard`), `ClosingNote`, `ClosedById`, `ClosedAt` och `ResolvedDepartureId` (AK-2.1.1, AK-2.1.2). `ClosingNote` krävs vid stängning, och en notering med bara blanksteg räknas som tom (AK-2.1.3). `AppUser.Role` avgör att Personal inte får stänga, och inget raderas (AK-2.1.4) |
| US-2.2 Skriva och ta emot överlämning mellan skift | `Problem.ShipId` som ägare, så att öppna problem följer fartyget till nästa avgång (AK-2.2.1). `HandoverNote` per enhet med `CreatedAt`, där den senaste visas (AK-2.2.2, AK-2.2.3; terminalen: KF-13). `AppUser.Role` avgör att Personal inte får skriva anteckningen (AK-2.2.4) |
| US-2.3 Eskalera Hög-problem som varit öppet mer än ett skift | `Problem.Severity`, `Status`, `ReportedDepartureId` och `CreatedAt`, tillsammans med `Departure.ArrivesAt` för markeringen (AK-2.3.1, AK-2.3.2, KF-11; i terminalen antagande) |
| US-3.1 Visa topp fem återkommande problem per fartyg | `Problem.ShipId`, `Category`, `Location` och `CreatedAt` i alla lägen, räknat fram vid anropet (AK-3.1.1–AK-3.1.3, KF-12) |
| US-3.2 Söka i det historiska arkivet | Stängda problem med ursprungsdata, `ClosingNote` och `ClosedAt`. Inget raderas, så ett år bakåt finns kvar. `ShipId`, `TerminalId` och `Category` används som filter (AK-3.2.1). Inget i modellen återöppnar ett stängt problem (AK-3.2.2) |

### Avvikelser i koden

Koden följer modellen ovan, med de här skillnaderna från #38 och #74:

- **Rutten heter `FerryRoute` i koden.** Web SDK:ns implicita `using Microsoft.AspNetCore.Routing` tar med klassen
  `Route`, så en entitet med samma namn ger tvetydiga typnamn i varje fil som använder båda. Tabellen heter `Routes`,
  och fälten `Departure.RouteId` och `Departure.Route` har kvar sina namn.
- **Fler check constraints än `Problem`s.** `CK_HandoverNotes_OneUnit` kräver att en överlämningsanteckning hör till
  precis ett av fartyg och terminal. `CK_AspNetUsers_AtMostOneUnit` tillåter högst en enhet per användare, eftersom
  Ruttansvarig inte har någon.
- **Avgångskoden i seeden** har formatet `AVG-261208-N1`: datum i `Europe/Stockholm`, fartygets bokstav och avgångens
  nummer under dygnet. Koden blir då unik för varje dygn i tidsschemat. Testerna bygger egna avgångar och kan använda
  koderna i acceptanskriterierna, till exempel `AVG-101`.
- **Rollerna** heter `Personal`, `Skiftledare` och `Ruttansvarig` i Identitys rolltabell och i claimet `role`. I koden
  nås de som `Roles.Staff`, `Roles.ShiftLeader` och `Roles.RouteManager`.
- **`shipId` eller `terminalId` som inte är ett heltal ger 400 för alla roller** i `GET /api/problems` (#75). Ramverket
  läser queryn före controllern, så också Personal och Skiftledare får 400 för `?shipId=abc`. Ett heltal läses
  aldrig för dem, och svaret är då 200 med den egna enheten (MB-1.3).
- **Skiftregeln är domänklassen `ShiftRule`** (#76). `ShiftRule.HasEnded(problem, currentDepartureId, now)` säger om
  skiftet som problemet loggades under har slutat: ombord när `ReportedDepartureId` inte längre är fartygets pågående
  avgång, i terminalen när 8 timmar eller mer har gått sedan `CreatedAt`. De 8 timmarna är förfluten tid, oberoende av
  sommartid: natten när sommartiden börjar slutar skiftet när klockan visar 9 timmar senare. US-1.3 låter skaparen
  rätta problemet tills dess, och US-2.3 markerar ett öppet problem med Hög efter det.
- **`canEdit` och `isFlagged` räknas utan egna frågor** (#76, #80). `ProblemService.CanEdit(user, problem,
  currentDepartureId, now)` och `ShiftRule.IsFlagged(problem, currentDepartureId, now)` är synkrona. Tjänsten hämtar
  den pågående avgången för problemets fartyg en gång per anrop, och listan i `GET /api/problems` använder enhetens
  avgång, som den redan hämtar till rubriken. En lista får då samma antal frågor oavsett hur många problem den har.
- **`isFlagged` räknas för alla som ser problemet** (#80), också för Ruttansvarig och i `GET /api/problems/{id}`.
  Det är sant för ett öppet problem med Hög vars skift har slutat enligt `ShiftRule`, och falskt för ett stängt
  problem.
- **En ändring eller stängning sparas bara om problemet fortfarande är öppet** (#76). `Problem.Status` är en
  concurrency token, så EF Core skriver `WHERE "Status" = 'Open'`. Har en skiftledare stängt problemet efter att det
  lästes ändras ingen rad, och svaret blir 404 som för en ändring som skickas efter stängningen.

## Arkitektur

Systemet är en React-app som anropar ett .NET 10 Web API med JSON över HTTPS. API:t har lagren controllers → services
→ repositories → EF Core, och EF Core läser och skriver databasen. Inloggningen sker med ASP.NET Core Identity och en
kortlivad JWT med roll och enhet (#41). Databasen är PostgreSQL 17, se [Databasen](#databasen).

Vad som skyddas, var förtroendegränserna går och vilka hot som är störst står i [hotmodellen](hotmodell.md).

```mermaid
flowchart LR
    subgraph Klient["Webbläsare, mobil först"]
        SPA["React-app<br/>Vite och TypeScript"]
    end
    subgraph Api[".NET 10 Web API"]
        MW["Middleware<br/>HTTPS, CORS, rate limiting,<br/>fel som ProblemDetails"]
        AUTH["JwtBearer och policyer<br/>401 utan giltig token,<br/>403 vid fel roll"]
        AC["AuthController"]
        ASVC["AuthService och TokenService<br/>lösenord, lockout och tokens"]
        UM["Identity UserManager, LoginLock<br/>och RefreshTokenRepository"]
        C["Controllers<br/>tunna: DTO in, DTO ut"]
        S["Services<br/>affärsregler och avgränsning ur token,<br/>tid från TimeProvider"]
        DL["Domänlogik<br/>skift, markering, plats, stängning"]
        R["Repositories<br/>frågor filtrerade på enheten"]
        EF["EF Core<br/>IdentityDbContext och migreringar"]
    end
    DB[("PostgreSQL 17")]

    SPA -->|"JSON över HTTPS,<br/>Authorization: Bearer"| MW
    MW --> AUTH
    AUTH -->|"login, refresh, logout:<br/>öppna"| AC
    AUTH -->|"fallback-policyn: token krävs,<br/>utom för publika läsningar"| C
    AC --> ASVC
    ASVC --> UM
    UM --> EF
    AC -.->|"JWT med sub, role,<br/>unit_type och unit_id"| SPA
    C -->|"request-DTO och CurrentUser"| S
    S --> DL
    S --> R
    R --> EF
    EF -->|"SQL med parametrar"| DB
```

### Lagren

Affärsreglerna ligger i services och i domänlogiken. Controllers är tunna, DTO:er används vid gränsen mot klienten,
alla fel skickas som ProblemDetails och all tid läses från `TimeProvider` (#37).

| Lager | Ansvar | Hör inte hit |
|---|---|---|
| React-app | Vyer per roll, mobil först. Formulär med samma valideringsregler som servern för snabb återkoppling. En gemensam API-klient som skickar access token. Döljer knappar som rollen saknar | Behörighetsbeslut. Det är API:t som nekar |
| Middleware, JwtBearer och policyer | HTTPS, klientens adress från plattformens proxy (`UseForwardedHeaders`), CORS för den egna frontenden (`Frontend:Origin`), taket `auth` för login, refresh och logout (429), `UseExceptionHandler` som ger ProblemDetails, JWT-validering (401), fallback-policyn och namngivna rollpolicyer (403) | Avgränsning per post |
| Controllers | Tar emot request-DTO:n, som `[ApiController]` validerar (400). Läser `CurrentUser` (`sub`, `role`, `unit_type`, `unit_id`) ur claims, anropar en service och översätter resultatet till statuskod och response-DTO. `AuthController` anropar `AuthService` på samma sätt | `DbContext` och affärsregler |
| Services | Affärsreglerna: avgränsningen ur token, vem som får ändra, stängning, markering, pågående avgång och topp fem. Vid inloggningen kontrollerar `AuthService` lösenordet, `TokenService` utfärdar access token och `RefreshTokenService` sköter kedjan av refresh tokens. Får sina beroenden via konstruktorn och returnerar resultat och DTO:er, aldrig HTTP-typer eller entiteter | HTTP och SQL |
| Domänlogik | Rena regler utan beroenden: skiftregeln, markeringen, normaliseringen av plats och livscykeln, till exempel `Problem.Close(...)` som kräver notering. Testas med enhetstester | Databas och HTTP |
| Repositories | Interface med EF Core bakom. Filtrerar i databasfrågan, även på enheten, med LINQ och parametrar. Vid inloggningen fungerar Identitys `UserManager` och ett `RefreshTokenRepository` som repositories, och `ILoginLock` låter inloggningarna för en e-post gå en i taget | Affärsregler |
| EF Core och Identity | `IdentityDbContext`, relationer, migreringar och seed (#38). Identity hashar lösenorden | |
| Databas | PostgreSQL 17, samma motor lokalt, i test och i drift (#38) | |

### Inloggning och roller

1. Användaren loggar in med e-post och lösenord (`POST /api/auth/login`). Inloggningarna för en e-post går en i taget:
   `AuthService` börjar en transaktion och tar i den ett advisory lock för den normaliserade e-posten
   (`pg_try_advisory_xact_lock` via `ILoginLock`), också när e-posten inte finns. Under låset hämtar den användaren med
   Identitys `UserManager`, jämför lösenordet med hashen med Identitys hasher, en gång per försök och före spärren, och
   räknar felet eller nollställer räkningen. Sedan committas transaktionen, och låset släpps (#41). Finns inte e-posten
   jämförs lösenordet mot en påhittad hash som hashern själv har skapat, och är kontot låst jämförs det ändå, så att
   svarstiden inte avslöjar om kontot finns (#41). Ett försök som kommer medan en annan inloggning för samma e-post
   pågår väntar inte på låset. Det prövar inget lösenord mot kontot och räknas inte, men jämför lösenordet mot den
   påhittade hashen och får samma 401. Så prövas högst fem lösenord innan kontot låses, hur försöken än kommer (#41).
   Kontot låses i fem minuter efter fem misslyckade försök. Identity räknar spärren med `DateTimeOffset.UtcNow`, så
   `AppUserManager` räknar den i stället med `TimeProvider`, samma klocka som tokenen (#41). Före allt detta prövas
   taket `auth`, som ger 429 när en klient har gjort fem anrop i samma fönster på en minut (#45, MB-4.1), se
   [Taket för antal anrop](#taket-för-antal-anrop).
2. `TokenService` utfärdar en JWT (HS256, 15 minuter) med `sub`, `role`, `unit_type` och `unit_id` från `AppUser`.
   Tokenen innehåller inget namn och ingen e-post. `RefreshTokenService` utfärdar en refresh token (#44), som sparas
   som hash via `RefreshTokenRepository`, se [Refresh token och utloggning](#refresh-token-och-utloggning). Båda
   utfärdas efter commit, så att låset bara hålls medan lösenordet prövas och felet räknas. Tokenerna varken läser
   eller ändrar räkningen.
3. React-appen håller båda tokenerna i minnet och skickar access token i `Authorization`-headern. Appen läser `role`,
   `unit_type` och `unit_id` ur tokenen för att välja vyer, men det är bara för visningen. Refresh token skickas bara
   när användaren loggar ut, se [Tokenlagringen](#tokenlagringen).
4. API:t kontrollerar varje anrop i den ordning som behörighetsmatrisen anger: token (401), roll (403), avgränsning i
   databasfrågan (404) och sist reglerna för en post som rollen får se. En token med ändrat claim har fel signatur och
   ger 401 (MB-4.2). Rollkraven är namngivna policyer, registrerade på ett ställe i `AuthorizationSetup` (#42):
   `UnitStaff` (Personal och Skiftledare med en enhet), `ShiftLeader` (Skiftledare med en enhet), `ShipShiftLeader`
   (Skiftledare ombord, för avgångsmeddelandena) och `RouteManager` (Ruttansvarig). Policyerna och servicarna läser
   användaren och enheten på samma ställe, `CurrentUser.Read`, så en token som en policy släpper in ger aldrig 500 i
   servicen. En token som `Read` inte kan läsa ger 403.

### Refresh token och utloggning

En access token går inte att återkalla innan den går ut, och därför gäller den bara 15 minuter. En refresh token låter
användaren få ett nytt par utan att logga in igen, och den går att återkalla (#44). Klienten förnyar med den när API:t
svarar 401 på ett anrop med access token (#114), se [Tokenlagringen](#tokenlagringen), och skickar den till logout, så
att kedjan återkallas när användaren loggar ut.

- **Tokenen** är 32 slumpade byte (`RandomNumberGenerator`) i Base64Url. Bara SHA-256-hashen sparas, som hex med 64
  tecken. SHA-256 räcker utan salt och långsam hashning, eftersom 32 slumpade byte inte går att gissa som ett
  lösenord.
- **I bodyn, inte i en cookie.** Login svarar `{ accessToken, expiresAt, refreshToken }`, och refresh och logout tar
  emot `{ refreshToken }`. Webbläsaren skickar aldrig en body av sig själv, så en annan webbplats kan inte få den att
  anropa refresh eller logout (CSRF), och API:t behöver inget skydd mot CSRF. En cookie med `HttpOnly` hade hållit
  tokenen borta från skript på sidan, men klienten håller den bara i minnet, som access token, och en cookie hade krävt
  `SameSite`, CSRF-skydd och CORS med inloggningsuppgifter.
- **Kedjan.** Inloggningen startar en kedja (`FamilyId`) som gäller i `RefreshToken:Lifetime`, 7 dagar. Varje
  `POST /api/auth/refresh` markerar tokenen som använd och ger ett nytt par, där den nya refresh token får samma
  utgångstid som den gamla. Kedjan lever därför högst 7 dagar från inloggningen, hur ofta den än förnyas. Rollen och
  enheten läses om från `AppUser`, så en ändring syns i den nya access token.
- **Återanvändning.** Dyker en redan använd token upp igen har två parter samma kedja, och servern kan inte avgöra
  vem som är användaren. Hela kedjan återkallas då, också den senast utfärdade tokenen, och båda måste logga in igen.
- **Samma 401.** En okänd, utgången, använd eller återkallad token ger samma 401, så svaret avslöjar inte vilket det
  var.
- **Utloggningen** (`POST /api/auth/logout`) återkallar hela kedjan som tokenen hör till och svarar 204, även när
  tokenen är okänd eller redan återkallad. Efteråt fungerar tokenen inte i något av fallen, och svaret avslöjar inte
  om den fanns.
- **Svarstiden** avslöjar däremot att en token finns. Uppmätt lokalt med en pool av anslutningar, i median jämfört
  med en okänd token, tar en använd eller återkallad token ungefär 3,7 ms längre vid refresh, eftersom rotationen
  prövar den och kedjan återkallas, och en lagrad token ungefär 1,8 ms längre vid logout. Accepterad risk (#44):
  32 slumpade byte går inte att räkna upp, och den som prövar en lagrad token återkallar dess kedja, om den inte
  redan är återkallad.
- **Avbrutna anrop.** Läsningen av tokenen och rotationen, också väntan på kedjans lås, får anropets
  `CancellationToken`. När rotationen har sett att tokenen redan är använd avbryts återkallelsen inte. Kopplar
  klienten ner innan dess ändras inget, och den som kopplade ner får varken svar eller token. Logout återkallar
  kedjan på samma sätt när tokenen väl är läst.
- **Samtidiga anrop.** Rotationen markerar tokenen med en villkorad `UPDATE` (`UsedAt IS NULL`, `RevokedAt IS NULL`
  och inte utgången) och lägger till efterföljaren i samma transaktion. Ändrades ingen rad var tokenen redan använd
  eller återkallad, och kedjan återkallas. Rotationen och återkallelsen tar dessutom ett advisory lock för kedjan
  (`pg_advisory_xact_lock(2, hashtext(FamilyId))`) och väntar på det. Utan låset kan en återkallelse som börjar
  under en rotation missa efterföljaren: dess `UPDATE` väntar på raden som rotationen har markerat, men ser bara de
  rader som fanns när den började. Med låset börjar den efter rotationens commit. Låset bestämmer ordningen och
  villkoret utfallet: av två samtidiga refresh med samma token får den första ett nytt par, och den andra hittar
  tokenen använd och återkallar kedjan, om dess klient fortfarande är ansluten.
- **Bearer.** En refresh token är ingen JWT, så den som skickas som Bearer-token ger 401.

### Tokenlagringen

Byggd i #43. React-appen håller access token och refresh token **i minnet**, i sessionsmodulen
`frontend/src/auth/session.ts`, och aldrig i `localStorage`, `sessionStorage` eller en cookie. Refresh token används
för att förnya access token (#114) och när användaren loggar ut (#44). Inget av alternativen är helt säkert, så valet
är en avvägning:

| Var tokenen ligger | Skyddar mot | Skyddar inte mot | När sidan laddas om |
|---|---|---|---|
| **I minnet (valt)** | Ett skript eller tillägg som läser webbläsarens lagring, och någon som öppnar utvecklarverktygen på en delad enhet efteråt: tokenen finns inte sparad någonstans. CSRF, eftersom webbläsaren aldrig skickar tokenen av sig själv | XSS medan sidan är öppen: ett skript som körs i appen kan göra anrop i användarens namn och läsa tokenerna, till exempel genom att lägga sig runt `fetch` | Tokenen är borta, och användaren loggar in igen |
| `localStorage` | CSRF, av samma skäl | Varje skript på appens adress kan läsa tokenen, även långt senare, och skicka den vidare. Den ligger kvar på disken tills den går ut | Användaren är kvar inloggad |
| `sessionStorage` | CSRF, av samma skäl | Som `localStorage`, men bara i fliken | Användaren är kvar inloggad i samma flik |
| HttpOnly-cookie | Att ett skript läser tokenen, även vid XSS | CSRF: webbläsaren skickar cookien av sig själv, så API:t behöver `SameSite` och ett eget CSRF-skydd. XSS kan ändå göra anrop medan sidan är öppen | Användaren är kvar inloggad |

**Varför minnet:**
- Tokenen går inte att hitta i efterhand. Det passar en delad surfplatta ombord, där nästa person ska börja
  utloggad.
- En stulen access token gäller bara i 15 minuter (#41). En HttpOnly-cookie skyddar bättre mot XSS, men kräver att
  API:t sätter och läser cookien och har CSRF-skydd, och #41 skickar tokenen som JSON. Refresh token kommer i
  bodyn (#44), och klienten håller den bara i minnet och skickar den bara till refresh och logout, se
  [Refresh token och utloggning](#refresh-token-och-utloggning).

**Vad minnet inte skyddar mot:** ett skript som körs på sidan. Det kan lägga sig runt `fetch` och läsa båda tokenerna
när appen tar emot eller skickar dem, till exempel i svaret från inloggningen, eller själv göra anrop i användarens
namn. Minnet skyddar bara mot att tokenen hittas i
efterhand. XSS måste därför stoppas av andra lager, se [G-3](hotmodell.md#g-3-react-app--webbläsarna) och
[luckorna](hotmodell.md#luckor-i-planen) i hotmodellen:
- React visar text som text, och `dangerouslySetInnerHTML` används inte (#39).
- En Content-Security-Policy som bara tillåter appens egna skript är planerad i #47. Den finns inte ännu.

**Vad det betyder för användaren:**
- **Omladdning och ny flik:** sessionen är tom. `RequireSession` skickar till inloggningen, och efter inloggningen
  kommer användaren till rollens startvy.
- **Utgången token (#114):** nästa anrop får 401. `apiFetch` förnyar då en gång med refresh token via
  `POST /api/auth/refresh`, sparar det nya paret bara i minnet och gör om anropet med samma body. Användaren märker
  ingenting, och det som skrivits i V-3 sparas. Förnyelsen sker bara när API:t svarar 401, aldrig i förväg eller med
  en timer.
  - **En förnyelse i taget.** Anrop som får 401 samtidigt delar på samma förnyelse. Varje refresh token fungerar en
    gång, så två förnyelser med samma token ser ut som en återanvändning och återkallar kedjan (#44). Ett anrop som
    får sitt 401 först när förnyelsen är klar, med den gamla tokenen, görs om med det nya paret utan en ny
    förnyelse.
  - **Bara för sin egen session.** Sessionsmodulen räknar sessioner (`getSessionGeneration`): inloggning, utloggning
    och utgång startar en ny, men en förnyelse gör det inte. Kommer ett sent 401 för en session som har tagit slut,
    till exempel när användaren loggar ut och nästa person loggar in innan svaret kommit, görs anropet inte om med
    den nya användarens token. Det sparar annars en ändring i fel användares namn. 401 lämnas som det är, och den
    nya sessionen rörs inte.
  - **När förnyelsen misslyckas:** ett 401, 429 eller nätverksfel från förnyelsen, eller ett nytt 401 på det
    omgjorda anropet, tömmer sessionen. Inloggningen visar *Du har loggats ut. Logga in igen.* Anropet görs aldrig
    om mer än en gång. Har användaren hunnit logga ut under förnyelsen kastas det nya paret bort.
  - **Auth-anropen förnyas aldrig.** Inloggningen, förnyelsen och utloggningen skickas utan access token, och ett 401
    därifrån (fel lösenord, en refresh token som inte gäller) tömmer ingenting.
- **Logga ut:** sessionen töms direkt, också när anropet misslyckas, så att nästa person på enheten börjar
  utloggad. Sedan skickar klienten refresh token till `POST /api/auth/logout`, utan access token, och API:t
  återkallar hela kedjan. Misslyckas anropet gäller kedjan tills den går ut, i högst 7 dagar från inloggningen, och
  likaså om användaren bara stänger fliken. Access token går inte att återkalla: har den lämnat enheten gäller den
  högst 15 minuter till.
- **Utloggning och 401:** TanStack Querys cache töms, så att nästa användare på samma enhet inte ser den förras
  data.
- **Roll och enhet:** appen läser `role`, `unit_type` och `unit_id` ur tokenens payload utan att kontrollera
  signaturen. De styr bara vad gränssnittet visar. Ändrar någon dem i webbläsaren ändras bara menyn, och API:t nekar
  ändå (MB-4.2).

### Taket för antal anrop

Login, refresh och logout går att anropa utan access token. Taket `auth` begränsar hur många anrop en klient får göra
mot dem (#45, MB-4.1). Det är ASP.NET Cores inbyggda rate limiter (`AddRateLimiter` och `UseRateLimiter`) med ett fast
fönster, registrerad i `Setup/RateLimitSetup.cs`. `AuthController` har `[EnableRateLimiting("auth")]`, så taket gäller
bara de tre endpointerna. Den publika sidan har ett eget tak (nedan), och `/health` och resten av API:t har inget.

- **Fem anrop per fönster.** `RateLimit:Auth:PermitLimit` (5) och `RateLimit:Auth:Window` (`00:01:00`) står i
  `appsettings.json` och prövas vid start, som `RefreshToken:Lifetime`: noll eller mindre stoppar API:t innan det rör
  databasen. I driften ändras de med miljövariabler, till exempel `RateLimit__Auth__PermitLimit`. Fönstret är fast:
  räkningen börjar om när en minut har gått sedan fönstret började, så taket är fem anrop per minut i genomsnitt (se
  Skur vid fönstergränsen nedan).
- **Gemensamt för de tre.** En klient får fem anrop totalt mot login, refresh och logout, inte fem mot var och en.
  Alla anrop räknas, också de som lyckas och de som får 400, eftersom taket prövas innan anropet läses.
- **Över taket** svarar API:t 429 med `Retry-After` i sekunder och en ProblemDetails med titeln "För många försök.
  Vänta en stund och försök igen.", samma text som `apiClient.ts` i frontenden har för 429. Inloggningssidan läser
  bara statuskoden och visar en egen text, "För många inloggningsförsök. Vänta en stund och försök sedan igen."
  (`texts.ts`, #43). `Retry-After` anger alltid hela fönstret, 60 sekunder, också när fönstret slår om tidigare.
  Anropet når aldrig `AuthService`, så det prövar inget lösenord, utfärdar ingen token, räknas inte mot kontots spärr
  och håller ingen anslutning till databasen.
- **Skillnaden mot lockout.** Spärren i Identity skyddar ett konto: fem fel lösenord låser kontot i fem minuter, hur
  många klienter som än försöker (#41). Taket skyddar endpointerna: en klient som prövar ett vanligt lösenord mot
  många konton, eller bara skickar många anrop, stoppas efter fem anrop, också när varje konto bara får ett försök.
  En klient hinner alltså låsa högst ett konto per fönster.
- **Per klient.** Taket räknas på klientens adress (`HttpContext.Connection.RemoteIpAddress`). Ett tak för alla
  tillsammans skulle låta en enda klient stänga inloggningen för hela personalen.

**Taket för den publika sidan.** `PublicDeparturesController` har `[EnableRateLimiting("public")]` (#57, MB-3.2). Det
är samma sorts tak som `auth`, med ett fast fönster och klienten räknad på samma adress, men med egna värden och egen
räkning. En passagerare över det publika taket kan alltså fortfarande logga in, och tvärtom. Listan och detaljen delar
taket.

- **300 anrop per minut.** `RateLimit:Public:PermitLimit` (300) och `RateLimit:Public:Window` (`00:01:00`) står i
  `appsettings.json` och prövas vid start på samma sätt som `RateLimit:Auth`. Taket är högt eftersom passagerarna
  ombord troligen delar fartygets publika adress bakom NAT, och då räknas de som en klient. En enskild klient stoppas
  ändå vid fem anrop per sekund i genomsnitt.
- **Vad ett besök kostar** (uppmätt i webbläsaren i granskningen av #57): 1 anrop när sidan öppnas, 1 till för varje
  byte av avgång, också tillbaka till en avgång som redan är hämtad, och 2 till varje gång fliken får fokus igen,
  eftersom både listan och avgången hämtas på nytt. En passagerare som öppnar sidan och väljer sin avgång kostar alltså
  2 anrop, och 300 räcker då för 150 sådana passagerare samma minut. En passagerare som dessutom går tillbaka till
  fliken två gånger under minuten kostar 6, och då räcker 300 för 50. Gränsen är ett beslut för Klas och ändras med
  `RateLimit__Public__PermitLimit` utan ny kod.
- **Över taket** blir svaret detsamma som för `auth`: 429 med `Retry-After` och en ProblemDetails. V-10 visar då sin
  felruta med *Försök igen* direkt. Avgångssidan försöker inte igen av sig själv vid 429, eftersom ett nytt anrop också
  får 429 tills fönstret har gått. Ett avvisat anrop förbrukar inget i det fasta fönstret. Vid andra fel försöker den
  två gånger till.

**Klientens adress hos Render.** API:t ser inte klientens adress direkt, utan adressen till plattformens proxy.
Proxyerna lägger till adresser sist i `X-Forwarded-For`, men de tar inte bort det som klienten själv har skickat i
headern. `UseForwardedHeaders` läser därför bara de sista adresserna, så många som
`ForwardedHeaders:ForwardLimit` säger, med tömda `KnownProxies` och `KnownIPNetworks`, eftersom plattformens adresser
inte är kända i förväg. En adress som klienten skriver i headern hamnar före dem och läses aldrig. Värdet prövas vid
start och måste vara minst 1.

- **Två proxyled.** Render har Cloudflare framför sin egen proxy. Cloudflare lägger till klientens adress i
  `X-Forwarded-For`, och Renders proxy lägger till Cloudflares adress. Med `ForwardLimit` 2 blir klientens adress den
  som Cloudflare lade till. Ett anrop med `X-Forwarded-For: 192.0.2.1` når alltså API:t som
  `192.0.2.1, <klientens adress>, <Cloudflares adress>`. Med 1 skulle alla klienter bakom samma Cloudflare-nod dela
  tak, och med 3 skulle klientens egen adress räknas.
- **Källor.** Renders dokumentation för web services säger bara att lastbalanseraren avslutar TLS och skickar vidare
  över HTTP ([render.com/docs/web-services](https://render.com/docs/web-services)). På
  [Renders önskelista](https://feedback.render.com/features/p/send-the-correct-xforwardedfor) svarade Render i maj
  2021 att den första adressen i listan är klientens. En kommentar på samma sida från mars 2024 och artikeln
  [Why does request.remote_ip work on Heroku but not Render?](https://rohitpaulk.com/articles/render-rails-remote-ip)
  (uppdaterad februari 2026, med uppmätta headers) såg i stället att Cloudflare ligger framför och att Renders proxy
  bara lägger till adresser och behåller det som klienten skickade. Den första adressen kan alltså vara klientens egen
  och förfalskas, och därför läser API:t de sista. Ingen av källorna är Renders egen dokumentation.
- **Prövas i drift.** Antalet proxyled prövas mot den driftsatta appen i #17, åt båda hållen. Sex anrop med en ny
  `X-Forwarded-For` i varje ska ge 429 på det sjätte, vilket visar att `ForwardLimit` inte är för högt. En annan klient
  ska samtidigt få 401 och inte 429, vilket visar att det inte är för lågt (då skulle alla bakom samma Cloudflare-nod
  dela tak). Det bevisar bara något om båda klienterna går via samma Cloudflare-adress, och två klienter på olika nät
  når normalt Render via olika adresser. #17 jämför därför också adressen som API:t ser för ett anrop, till exempel i
  en tillfällig loggrad med `RemoteIpAddress`, med testarens publika adress. Visar #17 ett annat antal proxyled ändras
  `ForwardedHeaders__ForwardLimit` i Render, utan ny kod.
- **Inte `ASPNETCORE_FORWARDEDHEADERS_ENABLED`.** Variabeln är det vanliga rådet för .NET bakom en proxy, men den
  får inte sättas här. Med `true` lägger hosten in en egen `UseForwardedHeaders` först i pipelinen, med samma
  inställningar. Den läser plattformens adresser, och den i `Program.cs` läser sedan adressen som klienten skrev
  själv, så en ny `X-Forwarded-For` i varje anrop ger ett nytt tak. API:t stoppar därför vid start om
  `ForwardedHeaders_Enabled` är `true`.
- **Lokalt** finns ingen proxy, så där kan en egen `X-Forwarded-For` ge en ny adress och ett nytt tak. Det gäller
  bara den egna datorn.

**I drift läses `CF-Connecting-IP` (#152).** Granskningen i #17 visade att taken inte räknades per klient med
`X-Forwarded-For` och `ForwardLimit` 2 (F-5): 310 och 620 anrop mot den publika sidan gav inget 429, inloggningens 429 kom
vid anrop 7, och logout fick 204 strax efter ett 429. Varför är inte bevisat, eftersom loggen i Render inte lästes.
Hypotesen är att kedjan har ett proxyled till, så att API:t läste en Cloudflare-adress som varierar. I stället läser
`UseForwardedHeaders` klientens adress från headern `ForwardedHeaders:ForwardedForHeaderName`, som är `CF-Connecting-IP`
i `appsettings.Production.json`. API:t kör som Production hos Render, eftersom `ASPNETCORE_ENVIRONMENT` inte är satt.
Lokalt, i Development och i testerna är den `X-Forwarded-For` som förut.

- **Varför `CF-Connecting-IP`.** Cloudflare skriver alltid headern med en enda adress, den som anslöt till Cloudflare, och
  skriver över ett värde som klienten har skickat
  ([Cloudflare: HTTP request headers](https://developers.cloudflare.com/fundamentals/reference/http-request-headers/)).
  Användare på Render rapporterar att `X-Forwarded-For` bara visar proxyadresser och att `CF-Connecting-IP` ger
  klientens
  ([Renders önskelista](https://feedback.render.com/features/p/send-the-correct-xforwardedfor),
  [Renders forum](https://community.render.com/t/what-number-of-proxies-sit-in-front-of-an-express-app-deployed-on-render/35981)).
  Ingen av källorna är Renders egen dokumentation, och därför prövas det i drift efter driftsättningen.
- **`ForwardLimit` spelar ingen roll.** Headern har en adress, och `UseForwardedHeaders` läser högst så många adresser
  som headern har. `ForwardedHeaders__ForwardLimit` 2 i Render ändrar alltså inget och kan stå kvar.
- **En egen `X-Forwarded-For` läses inte** när `CF-Connecting-IP` är vald, och ger varken ny adress eller nytt tak.
  `ClientAddressHeaderTests` prövar det, och att olika `CF-Connecting-IP` har var sitt tak.
- **Accepterad risk.** Når någon API:t utan att gå genom Cloudflare kan klienten själv sätta `CF-Connecting-IP` och få
  ett nytt tak för varje anrop. Hos Render nås API:t bara genom Cloudflare, under `onrender.com`. Flyttas API:t till en
  plattform utan Cloudflare framför, måste inställningen ändras.
- **Tomt värde** stoppar API:t vid start, eftersom ingen adress då skulle läsas.

Ordningen i pipelinen: `UseForwardedHeaders` först, så att allt efter det ser klientens adress. Sedan felhanteringen
och `UseCors`, och därefter `UseRateLimiter`, så att ett 429 har CORS-headern och frontenden kan läsa det (#43).
`UseRateLimiter` kommer före `UseAuthentication`, så att ett anrop över taket inte kostar någon validering av token.
Routingen sker före allt detta, så rate limitern ser vilken endpoint anropet gäller. Webbläsarens preflight räknas
inte, och två spärrar hindrar det var för sig:

- **`UseCors` svarar först.** `FrontendCorsSetup` registrerar en default policy, så `UseCors` svarar 204 på varje
  preflight innan anropet når `UseRateLimiter`, oavsett endpoint. Ordningen spelar alltså roll i dag.
- **Routingen.** Varken `AuthController` eller `PublicDeparturesController` har `[EnableCors]`, så routingen ger inte
  heller preflighten den endpoint som har taket.

Ett test per tak spikar att preflights inte räknas. Testet för `auth` blir rött först när båda spärrarna tas bort (B10
i PR #112). Den publika sidan skickar själv ingen preflight, eftersom en GET utan token är ett enkelt anrop, men en
preflight som räknades skulle låta en annan webbplats använda upp taket för alla passagerare på fartyget.

Accepterade risker:

- **Skur vid fönstergränsen.** Fönstret är fast, så en klient som gör fem anrop sist i ett fönster och fem först i
  nästa hinner göra tio anrop på några sekunder och låsa två konton. Taket håller fem anrop per minut i genomsnitt,
  och spärren per konto gäller ändå. Ett glidande fönster skulle jämna ut skuren, men issuet anger ett fast fönster.
- **Delad adress.** Personal som delar en publik adress, till exempel alla telefoner på ett fartygs nät, delar också
  taket. Inloggningarna vid ett skiftbyte kan då få 429 och vänta en minut. Gränsen kan höjas med en miljövariabel om
  det visar sig i drift.
- **IPv6.** Taket räknas per adress, och varje IPv6-adress räknas för sig. Den som har ett helt IPv6-nät kan byta
  adress inom det och få ett nytt tak för varje adress. Spärren per konto stoppar inte det när någon prövar ett
  lösenord mot många konton, vilket är just det taket ska stoppa. Adresserna under onrender.com har i dag bara IPv4,
  eftersom de saknar AAAA-post (kontrollerat 9 december 2026), så klienterna når API:t över IPv4 och risken godtas.
  Får appen IPv6 behöver beslutet prövas igen.
- **Den publika sidan på fartygets delade adress** (#57). En enda passagerare eller ett skript på fartygets nät kan
  använda upp det publika taket och stänga V-10 för alla ombord i upp till en minut, eftersom de troligen delar en
  publik adress. Gränsen kan höjas med `RateLimit__Public__PermitLimit` utan ny kod. Personalens inloggning påverkas
  inte, eftersom taken räknas var för sig.
- **IPv6 för den publika sidan** (#57). Som för inloggningen räknas varje IPv6-adress för sig, så den som har ett helt
  IPv6-nät kan få ett nytt publikt tak för varje adress. Adresserna under onrender.com har i dag bara IPv4, så risken
  godtas. Får appen IPv6 behöver beslutet prövas igen.
- **Många klienter.** Ett tak per klient stoppar inte många klienter samtidigt. Det skyddet kan bara plattformen ge
  (se [hotmodellen](hotmodell.md), G-2 Denial of service).

### Ett anrop genom lagren

Exemplet är Personal som rättar ett problem (UC-2.H steg 4–5, US-1.3), `PUT /api/problems/{id}`.

```mermaid
flowchart TD
    A["React-app skickar PUT /api/problems/{id}<br/>med Bearer-token och UpdateProblemRequest"] --> B{"JwtBearer:<br/>giltig token?"}
    B -->|"nej"| E401["401 ProblemDetails"]
    B -->|"ja"| C{"Rollpolicy:<br/>Personal eller Skiftledare?"}
    C -->|"nej"| E403R["403 ProblemDetails"]
    C -->|"ja"| D{"ProblemsController:<br/>giltig request-DTO?"}
    D -->|"nej"| E400["400 ProblemDetails med felen per fält"]
    D -->|"ja"| F["ProblemsController läser CurrentUser ur claims<br/>och anropar ProblemService"]
    F --> G["ProblemService hämtar via ProblemRepository<br/>ett öppet problem med id, unit_type och unit_id ur token,<br/>i samma databasfråga"]
    G --> H{"Hittat?"}
    H -->|"nej"| E404["404 ProblemDetails"]
    H -->|"ja"| I{"Domänlogik med aktuell tid från ProblemService:<br/>Skiftledare, eller skaparen under samma skift?"}
    I -->|"nej"| E403P["403 ProblemDetails:<br/>bara skiftledaren får ändra nu"]
    I -->|"ja"| J["ProblemService uppdaterar entiteten,<br/>repositoryt sparar med EF Core"]
    J --> K["ProblemsController svarar 200 med ProblemDto"]
```

Formen på indata, som obligatoriska fält, längder och tillåtna värden, prövas med attributen på request-DTO:n. Regler
som beror på data, tid eller vem som anropar, som enhet, skapare, skift och läge, prövas i servicen och domänlogiken.
Servicen returnerar ett resultat, och controllern gör om det till statuskod: hittades inte blir 404, nekat blir 403
och lyckat blir 200 med en DTO.

### Databasen

Byggd i #38. Koden ligger i `backend/src/Servicelogg.Api/Data/`.

- **Motorn är PostgreSQL 17.** Render, som valdes för driften (#47), har hanterad PostgreSQL i gratisnivån. Därför kan
  samma motor köras lokalt (tjänsten `db` i `compose.yaml`), i testerna (Testcontainers, #40), i Docker compose för hela
  lösningen (#14) och i driften. Migreringarna skrivs för en viss motor, och en annan motor i testerna kan dölja fel som
  bara syns i den riktiga, till exempel hur text jämförs, hur tidpunkter med tidszon sparas och hur check constraints
  skrivs. Major-versionen låses till 17 i `compose.yaml` och i Testcontainers-imagen (#40), och databasen hos Render
  skapas med samma major-version (#47), så att alla miljöer kör samma version.
- **`AppDbContext`** ärver `IdentityDbContext<AppUser>`, så Identitys tabeller (`AspNetUsers`, `AspNetRoles`,
  `AspNetUserRoles` med flera) ligger i samma databas och samma migrering som domänens tabeller. Den registreras med
  `AddDatabase` i `Setup/DatabaseSetup.cs` och får connection string från `ConnectionStrings:Default`.
  `AddDbContext` registrerar den scoped, alltså en instans per anrop, och ingen singleton tar emot den. I Development
  kontrollerar värden det när appen byggs (`ValidateScopes` och `ValidateOnBuild`).
- **Konfigurationen** ligger i en `IEntityTypeConfiguration<T>` per entitet i `Data/Configurations/`: längder,
  relationer, index och check constraints. Längderna är desamma som i [DTO:erna](#dtoer). Relationerna har
  `Restrict` vid borttagning, eftersom inget raderas (KF-6). Av domänens relationer tas bara en användares refresh
  tokens bort med användaren. Identitys egna tabeller (`AspNetUserRoles` med flera) har `Cascade` som standard.
- **Tid och enums.** `DateTimeOffset` blir `timestamp with time zone`, och Npgsql vägrar spara en tidpunkt som inte är
  i UTC. Enums sparas som text, till exempel `Cabin`, `High` och `Open`, så att databasen går att läsa utan koden och ett
  nytt värde i en enum inte ändrar betydelsen av de gamla. Texten sorteras i bokstavsordning (`High`, `Low`,
  `Medium`), så en fråga som sorterar på svårighetsgrad (KF-8) gör det med ett uttryck i LINQ, inte direkt på
  kolumnen. Datum utan klockslag blir `DateOnly`, men modellen har inga sådana fält än.
- **Index.** Unika index på `Departure.Code`, `RefreshToken.TokenHash` och namnen på rutt, fartyg och terminal.
  `(ShipId, ArrivesAt)` på `Departures` för fartygets pågående avgång, och `FamilyId` på `RefreshTokens` för att
  återkalla en kedja (#44). EF Core lägger själv index på de främmande nycklarna.
- **Migreringarna** ligger i `Data/Migrations/`. Den första, `InitialCreate`, innehåller hela modellen, även Identitys
  tabeller och `RefreshTokens`, så att #41 och #44 inte behöver en egen migrering. Databasen skapas bara från
  migreringarna, aldrig med `EnsureCreated`.
- **Migreringen körs när API:t startar.** `MigrateAndSeedDatabaseAsync` körs i `Program.cs` innan API:t tar emot
  anrop: först `MigrateAsync`, sedan seeden. Render Hobby har inget gratis steg före driftsättningen där migreringen
  annars kunde köras. `MigrateAsync` låser historiktabellen medan den kör och gör ingenting när databasen redan har
  alla migreringar. Har modellen ändringar som saknas i en migrering kastar EF Core ett fel, och API:t startar inte.
- **Underlag till containern och driften (#14 och #47).**
  - Containerimagen måste ha tzdata, eftersom `TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm")` i seeden
    annars kastar. `aspnet:10.0` (Ubuntu) har det, men chiseled och alpine har det bara i `-extra`-varianterna.
  - `ConnectionStrings__Default` skrivs i nyckel-värde-format (`Host=…;Database=…;Username=…;Password=…;SSL Mode=…`),
    eftersom Npgsql inte läser Renders `postgresql://`-URL.
- **Seeden** (`Data/Seed/`) körs efter migreringen vid varje start, i en transaktion, och läser tiden från
  `TimeProvider`. Transaktionen börjar med ett advisory lock (`pg_advisory_xact_lock`), så att två instanser som
  startar samtidigt mot samma databas, till exempel flera testvärdar i #40, seedar en i taget. Utan låset hittar båda
  att en rad saknas, båda lägger till den, och den andra kraschar på ett unikt index. Seeden gör så här:
  - Rutten Göteborg–Frederikshavn, fartygen M/S Nordvind och M/S Sydvind, terminalerna i Göteborg och Frederikshavn,
    rollerna och användarna läggs till om de saknas. De letas upp på namn och på normaliserad e-post.
  - Avgångarna är ett tidsschema för varje dygn från nu − 400 till nu + 90 dygn, räknat i `Europe/Stockholm`. Varje
    fartyg gör fyra överfarter om dagen på 3 timmar och 15 minuter och slutar dygnet i den hamn där det började.
    Seeden räknar fram koderna i fönstret och lägger bara till de avgångar vars kod saknas, så fönstret följer klockan:
    nya dygn fylls på vid varje start, och gamla ligger kvar.
  - Problem, överlämningsanteckningar och avgångsmeddelanden seedas en gång, när tabellen är tom, relativt tiden vid
    första starten. Datan har en pågående avgång med problem, Hytt 7312 med Hög som har följt med från en tidigare
    avgång och därför markeras, ett problem med Hög i Terminal Göteborg som varit öppet i 10 timmar, ett tydligt topp
    fem-mönster de senaste 30 dygnen, en period på 30 dygn före dem för M-2 och ett arkiv med stängda problem mer än
    ett år bakåt. Terminal Frederikshavn har ingen överlämningsanteckning, så tomtillståndet går att visa.
  - **`Seed:ResetDemoData`** (bool, av som standard, miljövariabeln `Seed__ResetDemoData` i drift) håller demodatan
    aktuell. Demodatan seedas relativt första starten och åldras. Den avgång som var pågående vid seeden förblir
    pågående tills den ankommer, enligt tidtabellen högst 4,5 timmar när seeden körs under dagen och cirka 10,5 timmar
    när den körs strax efter nattens sista ankomst. Därefter är den pågående avgången en ny avgång utan problem som
    rapporterats på den och utan avgångsmeddelanden. De öppna problemen på fartyget syns fortfarande, eftersom alla
    öppna problem på fartyget visas på den pågående avgången. Med flaggan på tar seeden bort `PassengerMessages`,
    `HandoverNotes` och `Problems` med `ExecuteDeleteAsync`, i samma transaktion och under samma lås, och seedar dem
    sedan som vanligt från nu. Ingen tabell refererar till de tre, så inget annat tas bort. Avgångar, enheter, användare
    och roller rörs inte, och avgångarna fylls på som vanligt. Inställningen läses med `IOptions<SeedOptions>`, och
    API:t loggar en varning med tiden varje gång flaggan används. Den slås på i Render före inspelningen av demon och
    stängs av efteråt, eftersom varje start med flaggan på också tar bort de problem, anteckningar och meddelanden som
    användarna har skapat.
  - Alla användare får samma påhittade lösenord, `SeedAccounts.Password`, som redovisas i README (#20). Seeden sätter
    det med `UserManager.AddPasswordAsync` i samma transaktion och bara för konton som saknar lösenord, så Identity
    kontrollerar lösenordsreglerna och databasen har bara hashen (#41). `LockoutEnabled` är satt så att spärren efter
    fem misslyckade försök gäller dem.

Seeden har en användare per roll och enhet, så att det finns data som en roll inte ska se
([behörighetsmatrisen](#behörighetsmatris)). Alla namn och e-postadresser är påhittade.

| Användare | E-post | Roll | Enhet |
|---|---|---|---|
| Malin Lind | `malin.lind@servicelogg.test` | Personal | M/S Nordvind |
| Sara Ek | `sara.ek@servicelogg.test` | Personal | M/S Nordvind |
| Henrik Berg | `henrik.berg@servicelogg.test` | Skiftledare | M/S Nordvind |
| Anders Vik | `anders.vik@servicelogg.test` | Personal | M/S Sydvind |
| Lena Strand | `lena.strand@servicelogg.test` | Skiftledare | M/S Sydvind |
| Patrik Holm | `patrik.holm@servicelogg.test` | Personal | Terminal Göteborg |
| Karin Sjö | `karin.sjo@servicelogg.test` | Skiftledare | Terminal Göteborg |
| Mette Lund | `mette.lund@servicelogg.test` | Personal | Terminal Frederikshavn |
| Rasmus Dahl | `rasmus.dahl@servicelogg.test` | Skiftledare | Terminal Frederikshavn |
| Eva Nyman | `eva.nyman@servicelogg.test` | Ruttansvarig | Hela rutten |

## API-endpoints

Alla sökvägar under `/api` tar emot och returnerar JSON. Request och response är DTO:er, aldrig entiteter, och
felsvar skickas som ProblemDetails. Reglerna nedan gäller alla endpoints.

- **Öppet eller inloggat.** Fallback-policyn kräver inloggning för allt som inte är markerat **Öppen** i tabellen.
  Öppna är `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /health` och de två publika
  läs-endpointerna för avgångssidan. Det finns ingen registrering. Ett anrop till något annat utan giltig token ger 401
  (MB-3.1, MB-4.2).
- **Roller.** Kolumnen Roller följer [behörighetsmatrisen](#behörighetsmatris). En inloggad roll som inte står i
  kolumnen får 403. Egen enhet är fartyget eller terminalen i token. En post på en annan enhet ger 404, samma svar som
  när posten inte finns (MB-1.1, MB-1.2). Personal och Skiftledare ser bara de öppna problemen på sin enhet, så ett
  stängt problem ger dem också 404. Arkivet med de stängda problemen läses av Ruttansvarig (UC-4.A1).
- **Skiftledare i terminalen** (KF-13) har samma behörighet som skiftledaren ombord, men för terminalen: att
  ändra andras öppna problem, stänga, tilldela ansvarig person och skriva överlämningsanteckningen. Det gäller
  `PUT /api/problems/{id}`, `POST /api/problems/{id}/close`, `PUT /api/problems/{id}/assignee` och
  `POST /api/handover-notes`. Skiftledaren i terminalen skriver inga avgångsmeddelanden (UC-5.F2).
- **Inget i anropet styr avgränsningen.** Ingen sökväg, query, header eller request-DTO tar emot roll, egen enhet,
  skapare, skift eller tidpunkter som servern sätter (`CreatedAt`, `ClosedAt`). Ett id i sökvägen pekar bara ut
  posten. Ett fartygs- eller terminal-id i query, `shipId` eller `terminalId`, är bara ett filter för Ruttansvarig,
  som får se hela rutten och väljer en enhet inom den. För Personal och Skiftledare ignoreras det: enheten läses
  alltid ur token, och svaret är detsamma som utan id, alltså 200 med den egna enhetens data, eller 204 när enheten
  inte har någon överlämningsanteckning än (MB-1.3, AK-1.2.3). En enskild post utanför den egna enheten ger 404
  (MB-1.1, MB-1.2). Okända fält i JSON ignoreras, så ett extra fält som `shipId` eller `role` i en
  body, eller `status` när ett problem skapas eller rättas, ändrar ingenting (MB-2.3). Läget ändras bara när
  skiftledaren stänger ett problem (`CloseProblemRequest.status`).
- **Statuskoder** har samma betydelse i alla endpoints (#37): 200 med data, 201 med `Location` när något skapas, 204
  utan innehåll, 400 vid ogiltig indata med felen per fält, 401, 403 och 404 enligt behörighetsmatrisen, 405 för en
  metod som sökvägen inte har, 409 vid krock med ett tillstånd och 429 med `Retry-After` över taket för antal anrop.
  Varje endpoint med body kan också ge 413 och 415, och varje endpoint kan ge 500 utan stacktrace. 405, 413, 415 och
  500 står inte på varje rad.
- **(önskvärt)** betyder att endpointen hör till ett önskvärt flöde och byggs efter kärnan (30 nov 7).
- **Use case och User story.** Kolumnen Use case pekar ut flödena i [use cases](03-use-cases.md), och kolumnen User
  story pekar ut storyn i [04 User stories](04-user-stories.md). Inloggningen och `/health` hör inte till någon user
  story.

| Metod | Sökväg | Roller | Request-DTO | Response-DTO | Statuskoder | Use case | User story |
|---|---|---|---|---|---|---|---|
| POST | `/api/auth/login` | **Öppen**, utan access token | `LoginRequest` | `TokenResponse` | 200, 400, 401, 429 | Förvillkor i UC-1–UC-5 | Behövs inte |
| POST | `/api/auth/refresh` | **Öppen**, utan access token | `RefreshRequest` | `TokenResponse` | 200, 400, 401, 429 | Förvillkor i UC-1–UC-5 | Behövs inte |
| POST | `/api/auth/logout` | **Öppen**, utan access token | `RefreshRequest` | – | 204, 400, 429 | – | Behövs inte |
| GET | `/health` | **Öppen**, utan access token | – | Text: `Healthy` eller `Unhealthy` | 200, 503 | – | Behövs inte |
| GET | `/api/problems` | Personal, Skiftledare: egen enhet ur token. Ruttansvarig: vald enhet | Query, bara för Ruttansvarig: `shipId` eller `terminalId` | `UnitProblemsDto` | 200, 400, 401, 404 | UC-2.H steg 1 och 3, UC-1.A1, UC-2.A2, UC-2.A3, UC-2.F3, UC-3.A2 | US-1.2, US-2.2, US-2.3 |
| POST | `/api/problems` | Personal, Skiftledare: egen enhet | `CreateProblemRequest` | `ProblemDto` | 201, 400, 401, 403, 409 | UC-1.H, UC-1.A2, UC-1.F1, UC-1.F2, UC-1.F3 | US-1.1 |
| GET | `/api/problems/similar` (önskvärt) | Personal, Skiftledare: egen enhet | Query: `category`, `location` | `ProblemDto[]` | 200, 400, 401, 403 | UC-1.A3 | US-1.4 |
| GET | `/api/problems/{id}` | Personal, Skiftledare: öppna problem på egen enhet. Ruttansvarig: alla, även stängda | – | `ProblemDto` | 200, 401, 404 | UC-2.H steg 4, UC-2.A3, UC-2.F3, UC-3.H steg 1, UC-4.H steg 3, UC-4.A1 | US-1.2, US-1.3, US-2.1, US-3.1, US-3.2 |
| PUT | `/api/problems/{id}` | Personal: eget öppet problem under samma skift. Skiftledare: öppna problem på egen enhet | `UpdateProblemRequest` | `ProblemDto` | 200, 400, 401, 403, 404 | UC-2.H steg 4–5, UC-2.A1, UC-2.F1, UC-2.F2, UC-2.F3, UC-4.F1 | US-1.2, US-1.3, US-3.2 |
| POST | `/api/problems/{id}/close` | Skiftledare: öppna problem på egen enhet | `CloseProblemRequest` | `ProblemDto` | 200, 400, 401, 403, 404, 409 | UC-3.H steg 1–3, UC-3.A1, UC-3.F1, UC-3.F2, UC-4.F1 | US-2.1, US-3.2 |
| PUT | `/api/problems/{id}/assignee` (önskvärt) | Skiftledare: öppna problem på egen enhet | `AssignProblemRequest` | `ProblemDto` | 200, 400, 401, 403, 404 | UC-3.A3 | US-2.4 |
| GET | `/api/handover-notes/latest` | Personal, Skiftledare: egen enhet ur token. Ruttansvarig: vald enhet | Query, bara för Ruttansvarig: `shipId` eller `terminalId` | `HandoverNoteDto` | 200, 204, 400, 401, 404 | UC-2.H steg 2, UC-2.A3 | US-1.2, US-2.2 |
| POST | `/api/handover-notes` | Skiftledare: egen enhet | `CreateHandoverNoteRequest` | `HandoverNoteDto` | 201, 400, 401, 403 | UC-3.H steg 4 | US-2.2 |
| GET | `/api/ships` | Ruttansvarig | – | `UnitDto[]` | 200, 401, 403 | UC-2.A3, UC-4.H steg 1, UC-4.A1 | US-1.2, US-3.1, US-3.2 |
| GET | `/api/terminals` | Ruttansvarig | – | `UnitDto[]` | 200, 401, 403 | UC-2.A3, UC-4.A1 | US-1.2, US-3.2 |
| GET | `/api/recurring-problems` | Ruttansvarig | Query: `shipId` (krävs) | `RecurringProblemDto[]` | 200, 400, 401, 403, 404 | UC-4.H, UC-4.A2, UC-4.A3 | US-3.1 |
| GET | `/api/archive` | Ruttansvarig | Query: `ArchiveQuery` | `PagedResult<ProblemDto>` | 200, 400, 401, 403 | UC-4.A1, UC-4.F1 | US-3.2 |
| GET | `/api/metrics` | Ruttansvarig | – | `MetricsDto` | 200, 401, 403 | – | Behövs inte (mätvärdena M-1 och M-2, #34, #16) |
| GET | `/api/departures` (önskvärt) | Skiftledare ombord: eget fartyg | – | `ShipDepartureDto[]` | 200, 401, 403 | UC-5.H steg 1, UC-5.A1 | US-3.3 |
| POST | `/api/departures/{departureId}/messages` (önskvärt) | Skiftledare ombord: eget fartygs pågående avgång | `CreatePassengerMessageRequest` | `PassengerMessageDto` | 201, 400, 401, 403, 404, 409 | UC-5.H, UC-5.A2, UC-5.F1, UC-5.F2 | US-3.3 |
| PUT | `/api/departures/{departureId}/messages/{messageId}` (önskvärt) | Skiftledare ombord: alla meddelanden på eget fartygs pågående avgång | `UpdatePassengerMessageRequest` | `PassengerMessageDto` | 200, 400, 401, 403, 404, 409 | UC-5.A1, UC-5.F1 | US-3.3 |
| POST | `/api/departures/{departureId}/messages/{messageId}/hide` (önskvärt) | Skiftledare ombord: alla meddelanden på eget fartygs pågående avgång | – | – | 204, 401, 403, 404, 409 | UC-5.A1 | US-3.3 |
| GET | `/api/public/departures` (önskvärt) | **Öppen**, utan access token | – | `PublicDepartureDto[]` | 200, 429 | UC-6.H steg 1, UC-6.A2 | US-3.4 |
| GET | `/api/public/departures/{departureId}` (önskvärt) | **Öppen**, utan access token | – | `PublicDepartureDetailDto` | 200, 400, 404, 429 | UC-6.H steg 2, UC-5.H steg 3, UC-6.A1, UC-6.F1 | US-3.3, US-3.4 |

### Kommentarer till endpointerna

- **Inloggningen** ger samma 401 för fel e-post och fel lösenord (#41). Refresh och logout tar emot refresh token i
  bodyn, inte i en cookie, så de behöver inget CSRF-skydd (#44, se
  [Refresh token och utloggning](#refresh-token-och-utloggning)). Refresh ger samma 401 för en okänd, utgången, använd
  och återkallad token. Logout svarar 204 även när refresh token är okänd eller redan återkallad, så att svaret inte
  avslöjar något. Taket `auth` gäller login, refresh och logout tillsammans och räknas per klient (#45), se
  [Taket för antal anrop](#taket-för-antal-anrop).
- **`GET /api/problems`** returnerar de öppna problemen på en enhet, med Hög först, sedan Medel och Låg, och äldst
  först inom samma nivå (KF-8, UC-1.A1, AK-1.2.1). Personal och Skiftledare får alltid enheten i token, även om
  anropet har `shipId` eller `terminalId`, och svaret är då 200 med den egna enhetens problem (AK-1.2.3, MB-1.3).
  Ruttansvarig måste ange precis ett av `shipId` och `terminalId`, annars 400, och en enhet som inte finns ger 404.
- **`POST /api/problems`** sätter ägaren från `unit_type` och `unit_id`, `ReportedDepartureId` till fartygets pågående
  avgång, `CreatedById` från `sub` och `CreatedAt` från `TimeProvider`. 409 betyder att fartyget saknar en pågående
  avgång bland de seedade avgångarna. `Location` pekar på `GET /api/problems/{id}`.
- **`GET /api/problems/similar`** returnerar öppna problem på egen enhet med samma kategori och normaliserad plats
  (KF-12), så att formuläret kan varna innan problemet sparas.
- **Problemets och avgångsmeddelandets id är `Guid`**, så att id:n inte går att räkna upp. De interna routerna har
  villkoren `{id:guid}`, `{departureId:int}` och `{messageId:guid}`. Ett id i fel format matchar då ingen route och
  ger 404 för den som är inloggad, samma som ett id som inte finns, och 401 utan token enligt fallback-policyn.
- **`PUT /api/problems/{id}`** ger 403 till Personal som inte skapade problemet eller vars skift har slutat, med
  beskedet att bara skiftledaren får ändra nu (UC-2.F1, UC-2.F2, AK-1.3.2–AK-1.3.4). Skiftet har slutat ombord när
  fartyget har ankommit och nästa avgång är pågående (AK-1.3.3, KF-11), och i terminalen när 8 timmar har gått sedan
  problemet skapades (AK-1.3.2, KF-11; i terminalen antagande). Ett stängt problem ger 404 för Personal och
  Skiftledare, enligt behörighetsmatrisen, så det går inte att ändra eller återöppna (UC-4.F1).
- **`POST /api/problems/{id}/close`** stänger och arkiverar problemet och svarar 200 med det stängda problemet som
  `ProblemDto` (AK-2.1.1). Servern sätter `ClosedById`, `ClosedAt` och, ombord, `ResolvedDepartureId` till fartygets
  pågående avgång. 409 betyder, som i `POST /api/problems`, att fartyget saknar en pågående avgång. Ett redan stängt
  problem ger 404, och Personal får 403 (AK-2.1.4, MB-2.1).
- **Radering.** Inget raderas (KF-6). `DELETE /api/problems/{id}` finns inte och ger 405 för inloggade (AK-2.1.4).
  Utan token ger den 401 enligt fallback-policyn.
- **`GET /api/handover-notes/latest`** ger 204 när enheten inte har någon anteckning än. Personal och Skiftledare får
  alltid enheten i token, och Ruttansvarig måste ange precis ett av `shipId` och `terminalId`, som i
  `GET /api/problems`.
- **`POST /api/handover-notes`** sparar en ny anteckning för enheten i token, och äldre anteckningar ligger kvar.
  `Location` pekar på `GET /api/handover-notes/latest`, som visar den nya anteckningen tills en nyare skrivs. Det
  finns ingen endpoint för en enskild anteckning, eftersom bara den senaste visas (UC-2.H steg 2, AK-2.2.2). Personal
  får 403 (AK-2.2.4, MB-2.1).
- **`GET /api/recurring-problems`** ger 0–5 rader, sorterade med högst `count` först. Vid lika antal visas den grupp
  som senast rapporterades först, enligt `lastReportedAt` (AK-3.1.2). En tom lista visas som tomtillståndet i UC-4.A3
  (AK-3.1.3). Ett fartyg som inte finns ger 404.
- **`GET /api/archive`** söker bland stängda problem, sorterade med det senast stängda först. Lika stängningstid avgörs av id, så en sida aldrig upprepar eller hoppar över ett problem. Status `Open` avvisas med 400, och felmeddelandet nämner bara de två stängda lägena.
- **`GET /api/departures`** returnerar fartygets pågående avgång och de avgångar som går efter den samma dag i
  `Europe/Stockholm`, med den pågående först och markerad (`isCurrent`), och med avgångarnas meddelanden, även dolda,
  det senaste först. Dagen är den som den pågående avgången går på, så ett fartyg som har kommit in för natten får
  morgondagens avgångar. Seeden har avgångar 90 dagar framåt, och V-9 behöver bara den pågående (#84).
- **Avgångsmeddelanden** publiceras, redigeras och döljs bara på det egna fartygets pågående avgång (UC-5.H, UC-5.A1,
  AK-3.3.1). Skiftledaren ombord får redigera och dölja alla meddelanden på den avgången, även de som en annan
  skiftledare har skrivit (AK-3.3.2). Servicen sätter då `ChangedById` från `sub` och `ChangedAt` från `TimeProvider`,
  så det syns vem som senast ändrade eller dolde ett meddelande (se [hotmodellen](hotmodell.md), G-1 Repudiation). En
  annan avgång på det egna fartyget, till exempel en som har ankommit eller en senare, ger 409 i `POST .../messages`,
  `PUT .../messages/{messageId}` och `POST .../messages/{messageId}/hide`. En avgång på ett annat fartyg, eller ett
  meddelande som inte hör till avgången, ger 404. Ett dolt meddelande går inte att ändra: `PUT` ger 404, som för ett
  stängt problem, så att ändringen inte skriver över vem som dolde det. `hide` på ett dolt meddelande ger 204 och
  ändrar ingenting. Personal och skiftledare i terminalen får 403 (UC-5.F2, AK-3.3.4, MB-2.2, KF-13). `Location`
  från `POST .../messages` pekar på `GET /api/public/departures/{departureId}`, där meddelandet visas. Det finns ingen
  endpoint för ett enskilt meddelande.
- **De publika endpointerna** visar bara meddelanden som inte är dolda. Listan visar dagens avgångar i
  `Europe/Stockholm`, och detaljen visar varje seedad avgång, så att länken från `POST .../messages` fungerar även när
  den pågående avgången avgår i morgon. Ett avgångs-id som inte finns ger 404, och ett som inte är ett heltal ger 400
  (UC-6.F1, AK-3.4.3). Frontend visar samma felsida för båda. Den publika routen har inget villkor som
  `{departureId:int}`, eftersom en sökväg som ingen route matchar faller under fallback-policyn och då ger 401 till en
  besökare utan inloggning. Taket för antal anrop ligger i #57 (MB-3.2, MB-3.3), räknas per klient och ger 429 med
  `Retry-After`.
- **`GET /api/metrics`** räknar fram mätvärdena i [Mätvärden](#mätvärden) ur de problem som appen redan lagrar (#16),
  så att leveransmätningen och uppföljningen gör samma beräkning. Svaret gäller de senaste 30 dygnen, från `from` till
  `to`, och M-2 jämför dem med de 30 dygnen före, från `recurringProblems.previousFrom` till `from`. Varje andel är en
  `RatioDto` och varje minskning en `ReductionDto`, och utan något att räkna på är den `noDataYet` med `percent`
  null, aldrig 0 %.
  Bara Ruttansvarig når den, och Personal och Skiftledare får 403.

### DTO:er

Fälten skickas i camelCase. Enums skickas som text, till exempel `"High"`. Textfält prövas efter `Trim` och sparas
trimmade, så att en text med bara blanksteg ger 400 (AK-1.1.4, AK-2.1.3). Response-DTO:erna innehåller inga
användar-id:n, e-postadresser eller lösenordshashar. Vem som loggade eller stängde ett problem och vem som skrev en
anteckning eller ett meddelande visas med visningsnamnet (`AppUser.DisplayName`) i vyerna. Om den som anropar får
ändra ett problem räknas ut på servern (`canEdit`). Den publika sidan visar inga namn.

| DTO | Fält | Regler och kommentar |
|---|---|---|
| `LoginRequest` | `email`, `password` | Båda krävs |
| `TokenResponse` | `accessToken`, `expiresAt` (#41), `refreshToken` (#44) | Access token gäller 15 minuter (#41). `refreshToken` är 32 slumpade byte i Base64Url och gäller högst 7 dagar från inloggningen (#44) |
| `RefreshRequest` | `refreshToken` | Krävs. I bodyn, inte i en cookie |
| `CreateProblemRequest` | `category`, `location`, `severity`, `description` | Alla krävs (KF-3, UC-1.F1, AK-1.1.4). `category` är ett av värdena i `ProblemCategory`. `location` 1–100 tecken efter `Trim`. `description` 1–500 tecken efter `Trim`. Inga fält för enhet, avgång, skapare eller tid |
| `UpdateProblemRequest` | `category`, `location`, `severity`, `description` | Samma regler som `CreateProblemRequest` |
| `CloseProblemRequest` | `status`, `closingNote` | `status` är `Fixed` eller `CannotBeFixedOnboard`. `closingNote` 1–500 tecken efter `Trim` (30 nov 5, UC-3.F1, AK-2.1.3) |
| `AssignProblemRequest` | `assigneeName` | 1–100 tecken efter `Trim`, fritext (önskvärt, 1 dec 5) |
| `ProblemDto` | `id`, `unitType`, `unitId`, `unitName`, `reportedDeparture`, `resolvedDeparture`, `category`, `location`, `severity`, `description`, `status`, `closingNote`, `assigneeName`, `createdByName`, `createdAt`, `closedByName`, `closedAt`, `isFlagged`, `canEdit` | `reportedDeparture` och `resolvedDeparture` är `DepartureRefDto` eller null. `createdByName` och `closedByName` är visningsnamn, `closedByName` null om öppet. `isFlagged` är sant för ett öppet problem med Hög som varit öppet mer än ett skift (KF-11, 1 dec 4), och skickas till alla som ser problemet. `canEdit` räknas för den som anropar |
| `UnitProblemsDto` | `unitType`, `unitId`, `unitName`, `currentDeparture`, `problems` | `currentDeparture` är `DepartureRefDto`, null i terminalen. `problems` är `ProblemDto[]` i sorteringsordning |
| `DepartureRefDto` | `id`, `code`, `from`, `to`, `departsAt` | `code` är avgångens kod, till exempel `AVG-101`. `from` och `to` är terminalernas namn |
| `CreateHandoverNoteRequest` | `text` | 1–1000 tecken efter `Trim` |
| `HandoverNoteDto` | `id`, `text`, `authorName`, `createdAt` | `authorName` är skiftledarens visningsnamn |
| `UnitDto` | `id`, `name` | För fartyg och terminaler |
| `MetricsDto` | `from`, `to`, `fixedWithinShift`, `highOpenOverShift`, `recurringProblems` | `from` och `to` är de 30 dygn som mätvärdena gäller, räknat från anropets tid (UTC). `fixedWithinShift` och `highOpenOverShift` är `RatioDto`, M-1:s två andelar. `recurringProblems` är `RecurrenceDto`, M-2 |
| `RecurrenceDto` | `previousFrom`, `reduction`, `ships` | `previousFrom` är starten på de 30 dygnen före perioden, som slutar där perioden börjar. `reduction` är `ReductionDto` för hela rutten, summerad över fartygen. `ships` är `ShipRecurrenceDto[]`, ett per fartyg sorterat på namn, också de utan problem |
| `ShipRecurrenceDto` | `shipId`, `shipName`, `recurringCombinations`, `reduction`, `recurringCombinationsNow`, `topFiveReports` | `recurringCombinations` är hur många kombinationer av `category` och normaliserad `location` som anmäldes minst två gånger på fartyget under de 30 dygnen före perioden, och `recurringCombinationsNow` hur många under perioden, det rullande 30-dagarsfönstret i "Vad som mäts". `topFiveReports` är summan av `count` i fartygets topp fem-lista för perioden, alltså samma rangordning, gräns och fem rader som `GET /api/recurring-problems` visar i V-7. Hela rutten har inte talen summerade: topp fem-listan hör till ett fartyg |
| `ReductionDto` | `before`, `now`, `percent`, `noDataYet` | `before` är antalet anmälningar av de kombinationerna före perioden och `now` antalet av samma kombinationer under perioden. `percent` är minskningen i procent med en decimal, negativ vid en ökning. Är `before` 0 är `noDataYet` sant och `percent` null |
| `RatioDto` | `count`, `total`, `percent`, `noDataYet` | `percent` är `count` av `total` i procent med en decimal. Är `total` 0 är `noDataYet` sant och `percent` null, så att "ingen data än" skiljs från 0 % |
| `RecurringProblemDto` | `category`, `location`, `count`, `openCount`, `lastReportedAt`, `problemIds` | `count` är minst 2. `openCount` är hur många av dem som är öppna nu. `lastReportedAt` är det senaste `createdAt` i gruppen och avgör ordningen vid lika antal. `location` är den senast rapporterade stavningen. `problemIds` leder till `GET /api/problems/{id}` |
| `ArchiveQuery` | `q`, `category`, `status`, `shipId`, `terminalId`, `from`, `to`, `page`, `pageSize` | Alla valfria. `q` söker i plats, beskrivning och stängningsnotering. `status` är `Fixed` eller `CannotBeFixedOnboard`. `from` och `to` gäller `closedAt`. `pageSize` högst 50. `from` och `to` är hela dygn i UTC (`yyyy-MM-dd`) och båda ingår, så `to=2026-11-30` tar med allt som stängdes före 1 dec 00:00 UTC. En period utan `to` har inget slut, och `to=9999-12-31` ger samma sak. `q` får inte innehålla styrtecken, eftersom Postgres avvisar NUL-tecknet |
| `PagedResult<ProblemDto>` | `items`, `page`, `pageSize`, `totalCount` | |
| `ShipDepartureDto` | `id`, `code`, `from`, `to`, `departsAt`, `arrivesAt`, `isCurrent`, `messages` | `messages` är `PassengerMessageDto[]` |
| `CreatePassengerMessageRequest` | `text` | 1–200 tecken efter `Trim` (30 nov 8, 4 dec 9, UC-5.F1, AK-3.3.3). Texten sparas och returneras oförändrad, bortsett från `Trim`. Den tolkas aldrig som HTML, och frontend visar den som text (MB-5.1, MB-5.2) |
| `UpdatePassengerMessageRequest` | `text` | Samma regler som `CreatePassengerMessageRequest` |
| `PassengerMessageDto` | `id`, `departureId`, `text`, `isHidden`, `authorName`, `createdAt`, `changedByName`, `changedAt` | `authorName` är visningsnamnet på skiftledaren som skrev meddelandet och `changedByName` på den som senast ändrade eller dolde det. `changedByName` och `changedAt` är null om meddelandet aldrig har ändrats. Bara i den interna listan, aldrig på den publika sidan |
| `PublicDepartureDto` | `id`, `shipName`, `from`, `to`, `departsAt`, `arrivesAt` | |
| `PublicDepartureDetailDto` | `id`, `shipName`, `from`, `to`, `departsAt`, `arrivesAt`, `messages` | `messages` är `PublicMessageDto[]` med `text` och `publishedAt`, bara meddelanden som inte är dolda. Inga id:n för meddelanden och inga uppgifter om personalen |

## Behörighetsmatris

Matrisen bygger på kundens svar i [02 Kundfrågor](02-kundfragor.md), på [use cases](03-use-cases.md) och på user
stories och missbruksberättelser i [04 User stories](04-user-stories.md). Appen har tre roller (`AppUser.Role`, claim
`role`): Personal, Skiftledare och Ruttansvarig (4 dec 1). Personal finns både ombord och i hamn, och Skiftledare även
i terminalen (KF-13). Båda har en kolumn för ombord och en för i hamn, eftersom enhetstypen i token (fartyg eller
terminal) ändrar några regler. Passagerare är ingen roll i appen utan en besökare utan inloggning (UC-6). Två regler i
matrisen vilar fortfarande på antaganden i [Frågor som saknar svar](02-kundfragor.md#frågor-som-saknar-svar) och
gäller tills kunden svarar: skiftet i terminalen, 8 timmar från att problemet skapades, märkt "(KF-11; i terminalen
antagande)", och att Kan inte åtgärdas ombord är ett stängt läge (svar 30 nov 5, UC-3.A1, AK-2.1.2).

### Vad varje roll får göra

- **Ja, eget fartyg** eller **Ja, egen terminal:** handlingen är tillåten för data på enheten i token. En enskild post
  på en annan enhet ger 404 (MB-1.1, MB-1.2).
- **Nej (401)**, **Nej (403)**, **Nej (404)** eller **Nej (405):** handlingen nekas med det svaret, se
  [Svar när något nekas](#svar-när-något-nekas).
- **Nej, egen enhet (200):** fartyget eller terminalen som anges i anropet ignoreras. Svaret är detsamma som
  utan id, alltså 200 med datan på enheten i token, eller 204 för överlämningsanteckningen när enheten inte har
  någon än. Data på en annan enhet når aldrig svaret (MB-1.3, AK-1.2.3).
- **(önskvärt):** handlingen hör till ett önskvärt flöde och byggs efter kärnan (30 nov 7).
- **Flöde och krav (källa):** flödet i use cases, de acceptanskriterier (AK) och missbruksberättelser (MB) som prövar
  raden, och inom parentes kundens svar.

| Handling | Flöde och krav (källa) | Personal ombord | Personal i hamn | Skiftledare ombord | Skiftledare i terminalen (KF-13) | Ruttansvarig | Passagerare (oinloggad) |
|---|---|---|---|---|---|---|---|
| Logga ett problem, även ett klagomål från en passagerare | UC-1.H, UC-1.A2, UC-1.F3, AK-1.1.1–AK-1.1.3, AK-1.1.6 (KF-3, 1 dec 1, 1 dec 10) | Ja, eget fartyg | Ja, egen terminal | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Få en varning om ett liknande öppet problem innan det sparas (önskvärt) | UC-1.A3, AK-1.4.1 (KF-10, KF-12) | Ja, eget fartyg | Ja, egen terminal | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Se översikten: senaste överlämningsanteckningen och de öppna problemen med Hög överst, där ett problem med Hög som varit öppet mer än ett skift är markerat, och öppna ett enskilt problem | UC-2.H steg 1–3, UC-2.A2, UC-2.A3, AK-1.2.1, AK-1.2.2, AK-2.2.1–AK-2.2.3, AK-2.3.1, AK-2.3.2 (KF-2, KF-8, 1 dec 1, 1 dec 4, 4 dec 6, KF-11; i terminalen antagande) | Ja, eget fartyg | Ja, egen terminal | Ja, eget fartyg | Ja, egen terminal | Ja, alla fartyg och terminaler | Nej (401) |
| Rätta ett eget öppet problem under samma skift | UC-2.H steg 4–5, AK-1.3.1, AK-1.3.2 (KF-6, KF-11; i terminalen antagande) | Ja, eget problem, så länge avgången det rapporterades på är aktiv | Ja, eget problem, inom 8 timmar från att det skapades | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Ändra ett öppet problem som någon annan har skapat, eller ett eget efter skiftets slut | UC-2.A1, UC-2.F1, UC-2.F2, AK-1.3.2–AK-1.3.5 (KF-6, 1 dec 2, KF-11; i terminalen antagande) | Nej (403) | Nej (403) | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Öppna ett enskilt problem på en annan enhet än sin egen | UC-2.F3, AK-1.2.3, MB-1.1 (30 nov 3, 1 dec 1, 1 dec 7) | Nej (404) | Nej (404) | Nej (404) | Nej (404) | Ja, alla fartyg och terminaler | Nej (401) |
| Hämta listan över öppna problem eller överlämningsanteckningen för en annan enhet genom att ange dess id i anropet | UC-2.F3, UC-2.A3, AK-1.2.2, AK-1.2.3, MB-1.3 (30 nov 3, 1 dec 1, 1 dec 7) | Nej, egen enhet (200) | Nej, egen enhet (200) | Nej, egen enhet (200) | Nej, egen enhet (200) | Ja, alla fartyg och terminaler | Nej (401) |
| Ändra ett problem på en annan enhet än sin egen | UC-2.F3, MB-1.2 (30 nov 3, 1 dec 1) | Nej (404) | Nej (404) | Nej (404) | Nej (404) | Nej (403) | Nej (401) |
| Stänga ett öppet problem med en notering, som Åtgärdad eller Kan inte åtgärdas ombord | UC-3.H steg 1–3, UC-3.A1, UC-3.F2, AK-2.1.1, AK-2.1.2, AK-2.1.4, MB-2.1 (KF-13, 30 nov 1, 30 nov 5, 1 dec 2) | Nej (403) | Nej (403) | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Skriva överlämningsanteckningen till nästa skift | UC-3.H steg 4, AK-2.2.2–AK-2.2.4, MB-2.1 (1 dec 2, 4 dec 6) | Nej (403) | Nej (403) | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Tilldela ett öppet problem till en ansvarig person (önskvärt) | UC-3.A3, AK-2.4.1 (1 dec 5, 4 dec 4) | Nej (403) | Nej (403) | Ja, eget fartyg | Ja, egen terminal | Nej (403) | Nej (401) |
| Läsa ett stängt problem | UC-3.H steg 3, UC-4.A1, AK-2.1.1, AK-3.2.1 (30 nov 4, 1 dec 2) | Nej (404) | Nej (404) | Nej (404) | Nej (404) | Ja, hela rutten | Nej (401) |
| Ändra eller återöppna ett stängt problem | UC-4.F1, AK-3.2.2 (KF-6, 30 nov 4) | Nej (404) | Nej (404) | Nej (404) | Nej (404) | Nej (403) | Nej (401) |
| Radera ett problem | UC-3.F2, AK-2.1.4 (KF-6, 30 nov 4) | Nej (405) | Nej (405) | Nej (405) | Nej (405) | Nej (405) | Nej (401) |
| Se de fem vanligaste återkommande problemen per fartyg de senaste 30 dagarna | UC-4.H, UC-4.A2, UC-4.A3, AK-3.1.1–AK-3.1.3 (KF-4, KF-12, 30 nov 6, 4 dec 8) | Nej (403) | Nej (403) | Nej (403) | Nej (403) | Ja, alla fartyg | Nej (401) |
| Söka i arkivet över stängda problem, minst ett år bakåt | UC-4.A1, AK-3.2.1 (30 nov 4) | Nej (403) | Nej (403) | Nej (403) | Nej (403) | Ja, hela rutten | Nej (401) |
| Se mätvärdena M-1 och M-2 för de senaste 30 dygnen | Mätvärden i #34, mätning i #16 | Nej (403) | Nej (403) | Nej (403) | Nej (403) | Ja, hela rutten | Nej (401) |
| Publicera ett eller flera avgångsmeddelanden på högst 200 tecken (önskvärt) | UC-5.H, UC-5.A2, UC-5.F2, AK-3.3.1, AK-3.3.4, MB-2.2 (KF-7, KF-13, 30 nov 1, 30 nov 8, 1 dec 2, 4 dec 9) | Nej (403) | Nej (403) | Ja, eget fartygs aktuella avgång | Nej (403) | Nej (403) | Nej (401) |
| Redigera eller dölja ett avgångsmeddelande (önskvärt) | UC-5.A1, AK-3.3.2 (30 nov 1, 1 dec 2) | Nej (403) | Nej (403) | Ja, alla meddelanden på eget fartygs aktuella avgång | Nej (403) | Nej (403) | Nej (401) |
| Läsa den publika avgångssidan: avgångarna på rutten och deras aktiva meddelanden (önskvärt) | UC-6.H, UC-6.A1, UC-6.A2, AK-3.4.1, AK-3.4.2 (30 nov 8, 1 dec 9, 4 dec 9) | Ja | Ja | Ja | Ja | Ja | Ja, utan inloggning |

- **Skiftet:** ombord är ett skift en avgång (KF-11). "Samma skift" betyder innan avgången är avslutad och överlämnad.
  En avgång är avslutad när fartyget har ankommit. Då blir fartygets nästa avgång aktiv, och tiden i hamn hör till
  den (AK-1.3.3, AK-2.3.1). "Öppet mer än ett skift" betyder att problemet har följt med till minst en avgång till. Det finns inget eget läge för en avslutad avgång och
  ingen tabell för skift, utan servern räknar fram den aktiva avgången ur de seedade avgångarna. I terminalen, som inte
  har egna avgångar, är ett skift 8 timmar från att problemet skapades (KF-11; i terminalen antagande).
- **Markeringen av Hög:** att ett problem med Hög har varit öppet mer än ett skift markeras för skiftledarens skull
  (1 dec 4). Markeringen visas för alla som ser enhetens översikt: Personal och Skiftledare på enheten och
  Ruttansvarig (UC-2.A2, AK-2.3.1, AK-2.3.2). Den räknas fram ur data som alla med tillgång till översikten redan ser,
  och övrig personal ser listan (1 dec 2), så den döljs inte för Personal.
- **Stängda problem:** Personal och Skiftledare ser bara de öppna problemen på sin enhet. Ett stängt problem tas bort
  från listan över aktiva problem (UC-3.H steg 3, AK-2.1.1) och läses i arkivet, som bara Ruttansvarig har (UC-4.A1,
  AK-3.2.1). Ett stängt problem ger därför 404 för Personal och Skiftledare, även på den egna enheten.
- **Avgångsmeddelanden:** skiftledaren ombord publicerar, redigerar och döljer alla meddelanden på fartygets aktuella
  avgång, oavsett vem som skrev dem (UC-5.H, UC-5.A1, AK-3.3.1, AK-3.3.2). En avgång på ett annat fartyg ger 404. Att
  en annan avgång på det egna fartyget nekas är en regel för avgångens läge, inte för rollen, och svaret står i
  endpointlistan (#9).
- **Radering:** inget raderas, stängda problem arkiveras (KF-6, 30 nov 4). Det finns ingen endpoint för att radera
  ett problem, så ett DELETE-anrop ger 405 för alla inloggade roller, och problemet finns kvar (AK-2.1.4). Utan token
  blir svaret 401, som för allt bakom fallback-policyn.
- **Passagerare:** varje intern handling ger 401, och frontend skickar då användaren vidare till inloggningssidan
  (UC-6.F2, AK-3.4.4, MB-3.1). Passagerare har inget konto, eftersom kontona seedas och det inte finns någon
  registrering.
- **Flöden utan egen rad:** UC-1.A1 (Hög överst) och UC-3.A2 (olösta problem ligger kvar på fartyget) är systemets
  beteende i översikten. UC-1.F1, UC-3.F1 och UC-5.F1 är validering (400) som gäller den som får göra handlingen
  (AK-1.1.4, AK-2.1.3, AK-3.3.3). UC-1.F2 gäller vilka kategorier formuläret har: Hytt, Restaurang/butik, Städ,
  Skyltning/hitta, Teknik/wifi och Övrigt, utan kategori för säkerhet (KF-14, AK-1.1.5). UC-6.F1 (en avgång som inte
  finns) ger 404 till alla, eftersom avgången inte finns (AK-3.4.3).

### Vilken data varje roll ser

Avgränsningen läses bara ur den inloggade användarens token, aldrig ur URL, query, body eller andra headers som
klienten kan sätta. Tokenen är signerad av API:t. Ändrar någon ett claim, till exempel `role` eller `unit_id`,
stämmer inte signaturen och anropet avvisas med 401 (MB-4.2). En utgången token avvisas också med 401.

| Claim | Innehåll | Avgör |
|---|---|---|
| `sub` | Användarens id | Vem som skapade ett nytt problem, och om Personal får rätta ett problem (skaparen) |
| `role` | Personal, Skiftledare eller Ruttansvarig | Vilka handlingar användaren får göra (annars 403) |
| `unit_type` | `Ship` eller `Terminal`. Saknas för Ruttansvarig | Ombord eller i hamn: hur skiftet räknas, som en avgång ombord eller 8 timmar i terminalen (KF-11; i terminalen antagande), och om skiftledaren får skriva avgångsmeddelanden (KF-7, KF-13) |
| `unit_id` | Fartygets eller terminalens id. Saknas för Ruttansvarig | Vilken data användaren ser. En enskild post på en annan enhet ger 404, och listor hämtas bara för den här enheten |

Namnen `unit_type` och `unit_id` bestämdes i #41. De skrivs i snake_case som de registrerade claimen (`sub`, `iat`)
och krockar inte med något av dem. `unit_type` är texten `Ship` eller `Terminal` och `unit_id` ett heltal i JSON.
Utöver de fyra claimen i tabellen har tokenen bara `iss`, `aud`, `exp`, `nbf` och `iat`, och ingen e-post, inget namn
och inga hemligheter, eftersom den bara är signerad och inte krypterad.

| Roll | Ser | Får ändra | Avgörs av |
|---|---|---|---|
| Personal ombord | De öppna problemen på sitt fartyg, oavsett vilken avgång de rapporterades på (KF-2, AK-2.2.1), och fartygets senaste överlämningsanteckning (4 dec 6) | Egna öppna problem, så länge avgången de rapporterades på är fartygets aktiva avgång (KF-6, KF-11, AK-1.3.1, AK-1.3.3) | `role` = Personal, `unit_type` = `Ship` och `unit_id`. Vid rättning även `sub` mot problemets skapare |
| Personal i hamn | De öppna problemen i sin terminal och terminalens senaste överlämningsanteckning (30 nov 3, 1 dec 7; överlämningsanteckningen i terminalen: KF-13, AK-2.2.3) | Egna öppna problem inom 8 timmar från att de skapades (KF-6, AK-1.3.2, KF-11; i terminalen antagande) | `role` = Personal, `unit_type` = `Terminal` och `unit_id`. Vid rättning även `sub` mot problemets skapare |
| Skiftledare ombord | Samma som Personal ombord, och alla avgångsmeddelanden på fartygets aktuella avgång (önskvärt) | Alla öppna problem på fartyget, stängning med notering, överlämningsanteckningen, tilldelning av ansvarig person (önskvärt) och att publicera, redigera och dölja alla avgångsmeddelanden på fartygets aktuella avgång (önskvärt; UC-5.H, UC-5.A1; 30 nov 1, 1 dec 2) | `role` = Skiftledare, `unit_type` = `Ship` och `unit_id` |
| Skiftledare i terminalen (KF-13) | Samma som Personal i hamn | Alla öppna problem i terminalen, stängning med notering, överlämningsanteckningen och tilldelning av ansvarig person (önskvärt). Inga avgångsmeddelanden, eftersom de hör till en avgång (KF-7, KF-13) | `role` = Skiftledare, `unit_type` = `Terminal` och `unit_id` |
| Ruttansvarig | Hela rutten Göteborg–Frederikshavn: alla fartyg och terminaler, öppna problem, överlämningsanteckningar, arkivet minst ett år bakåt och de fem vanligaste återkommande problemen per fartyg (1 dec 1, KF-4, 30 nov 4) | Inget, bara läsning (1 dec 1) | `role` = Ruttansvarig. Tokenen har ingen enhet. Version 1 har en rutt (KF-5), så rollen räcker |
| Passagerare (oinloggad) | Bara den publika avgångssidan: avgångarna på rutten och de aktiva meddelandena för varje avgång (30 nov 8, 1 dec 9). Inga problem, anteckningar eller uppgifter om personalen | Inget | Ingen token. Bara de endpoints som uttryckligen är öppna: `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /health` och de publika läs-endpointerna för avgångssidan. Allt annat ligger bakom fallback-policyn |

- **Inget i anropet styr avgränsningen.** Request-DTO:er har inga fält för roll, enhet, skapare eller skift. Läget
  ändras bara när skiftledaren stänger ett problem och väljer Åtgärdad eller Kan inte åtgärdas ombord
  (`CloseProblemRequest.status`, AK-2.1.1, AK-2.1.2). Fält som klienten ändå skickar med, till exempel `role`, eller
  `status` när ett problem skapas eller rättas, ignoreras (MB-2.3). Skaparen sätts från `sub` och enheten från
  `unit_type` och `unit_id`. Den aktiva avgången och skiftet räknas ut på servern från de seedade avgångarna och
  aktuell tid (`TimeProvider`).
- **Ett id i URL:en pekar bara ut posten.** Ett problems, en avgångs eller ett avgångsmeddelandes id i URL:en säger
  bara vilken post anropet gäller. För Personal och Skiftledare jämför API:t postens fartyg eller terminal med
  `unit_id` i token, och stämmer de inte blir svaret 404, samma som när posten inte finns (MB-1.1, MB-1.2). För dem
  räknas också ett stängt problem som utanför avgränsningen, eftersom de bara ser de öppna problemen på sin enhet
  (UC-4.A1). Ruttansvarig har ingen enhet i token och får läsa poster på hela rutten.
- **Listor och sökningar filtreras på enheten i token** när datan hämtas, så att data utanför avgränsningen aldrig
  når svaret.
- **Ett fartygs eller en terminals id i anropet är bara ett filter för Ruttansvarig.** Ruttansvarig väljer fartyg
  eller terminal (UC-2.A3, UC-4.H, AK-1.2.2). Eftersom rollen får se hela rutten är valet ett filter inom
  avgränsningen, inte en avgränsning i sig. För Personal och Skiftledare ignoreras ett fartygs eller en terminals id i
  URL eller query, och svaret är 200 med datan på den egna enheten i token. Personal på M/S Nordvind som anger
  M/S Sydvind får alltså M/S Nordvinds problem (MB-1.3, AK-1.2.3).

### Svar när något nekas

Samma regel gäller i hela API:t, och svaren skickas som ProblemDetails.

| Svar | När | Exempel |
|---|---|---|
| 401 Unauthorized | Inte inloggad: ingen token, ändrad token (signaturen stämmer inte) eller utgången token. Gäller allt utom de öppna endpointerna | Passageraren öppnar översikten (UC-6.F2, AK-3.4.4, MB-3.1). Någon ändrar `role` i sin token till Ruttansvarig (MB-4.2) |
| 403 Forbidden | Inloggad, men rollen får inte göra handlingen | Ruttansvarig loggar eller ändrar ett problem (UC-1.F3, UC-4.F1, AK-1.1.6, AK-3.2.2). Personal stänger ett problem eller sparar en överlämningsanteckning (UC-3.F2, AK-2.1.4, AK-2.2.4, MB-2.1). Skiftledaren i Terminal Göteborg publicerar ett avgångsmeddelande (UC-5.F2, AK-3.3.4, MB-2.2) |
| 404 Not Found | Läsning, ändring eller borttagning av en enskild post som rollen inte får se, eller som inte finns. En lista eller sökning som rollen får göra ger i stället 200 med den egna enhetens data (steg 3 nedan). 404 i stället för 403, så att svaret inte avslöjar att datan finns | Personal på M/S Nordvind öppnar ett problem på M/S Sydvind eller ändrar ett problem i Terminal Göteborg (UC-2.F3, MB-1.1, MB-1.2). Skiftledaren på M/S Nordvind döljer ett meddelande på en avgång med M/S Sydvind. Personal öppnar ett stängt problem |
| 405 Method Not Allowed | Inloggad, men handlingen finns inte i API:t. Gäller radering av ett problem, eftersom inget raderas (KF-6) | DELETE mot ett problem, oavsett roll (AK-2.1.4) |
| 429 Too Many Requests | En klient har gjort fler anrop mot login, refresh och logout än taket `auth` tillåter. Svaret har `Retry-After` | Ett skript prövar lösenord mot inloggningen, och det sjätte försöket i samma fönster på en minut får 429 utan token (MB-4.1) |

API:t kontrollerar i den här ordningen. På login, refresh och logout, som är öppna, prövas taket `auth` (429) först,
före allt annat i anropet ([Taket för antal anrop](#taket-för-antal-anrop)).

1. **Token.** Saknas den, är den ändrad eller har den gått ut blir svaret 401.
2. **Roll för handlingen.** Får rollen inte göra handlingen blir svaret 403. För avgångsmeddelanden krävs också
   enhetstypen `Ship`. Det prövas innan någon data läses, så svaret säger inget om en enskild post.
3. **Avgränsning.** Finns posten inte, eller ligger den utanför avgränsningen i token, blir svaret 404. Båda fallen
   ger samma svar. För Personal och Skiftledare räknas ett stängt problem som utanför avgränsningen, eftersom de bara
   ser de öppna problemen på sin enhet (UC-3.H steg 3, UC-4.A1). En lista eller sökning nekas inte. Den hämtas för
   enheten i token, och för Personal och Skiftledare ignoreras en annan enhet i anropet, så svaret blir 200 med den
   egna enhetens data (MB-1.3, AK-1.2.3).
4. **Regler för en post som rollen får se.** Personal som försöker ändra en kollegas problem får 403 (UC-2.F2,
   AK-1.3.4). Skaparen som försöker ändra efter skiftets slut, när fartygets nästa avgång är aktiv eller efter 8 timmar
   i terminalen, får 403 med beskedet att bara skiftledaren nu får ändra (UC-2.F1, AK-1.3.2, AK-1.3.3). Problemet syns
   redan för Personal, så 403 avslöjar inget.

Borttagning i 404-regeln gäller till exempel att dölja ett avgångsmeddelande (UC-5.A1). Problem raderas aldrig
(KF-6, AK-2.1.4). Frontend döljer knappar och vyer som rollen saknar (UC-1.F3, UC-2.A3), men det är API:t som nekar.
Valideringsfel (400) och övriga statuskoder hör till endpointlistan (#9).

## Mätvärden

### M-1 Andel problem som åtgärdas inom ett skift (eller innan nästa avgång)

- **Typ:** Kundnytta
- **Följer upp del av problemet (#30):** Att olösta service- och komfortproblem inte glöms bort och blir liggande obehandlade över flera skift när muntlig överlämning och lappar ersätts (KF-1, KF-2, KF-10, 1 dec 4).
- **Vad som mäts:** Procentuell andel registrerade problem som stängs med status åtgärdad inom samma skift (samma avgång ombord eller inom 8 timmar i terminalen), samt andelen problem med svårighetsgrad Hög som ligger öppna över mer än ett skift.
- **Nuläge:** Ingen data än (källa: KF-1 och KF-10 beskriver att lappar tappas bort och att problem blir liggande utan åtgärd, men ingen siffra finns uppmätt). Vid leveransmätningen i #16 (v50) verifieras mätmetoden mot den driftsatta appens påhittade testdata, och i skarp drift tas en första baslinje fram efter de första 7 dagarnas loggning.
- **Mål:** Minst 80 % av inrapporterade problem åtgärdas inom ett skift, och högst 5 % av problem med svårighetsgrad Hög ligger öppna mer än ett skift.
- **Tidsram:** Mätmetoden verifieras vid leveransen (#16, v50) mot den driftsatta appens påhittade testdata. Baslinjen tas fram efter 7 dagars skarp drift, och målet utvärderas efter 30 och 60 dagars skarp drift i produktionsmiljön.
- **Mätmetod:** Appen räknar fram båda andelarna själv ur problemens `CreatedAt`, `ClosedAt`, `ReportedDepartureId` och `ResolvedDepartureId`, och Ruttansvarig hämtar dem med `GET /api/metrics` (#16). Perioden är de senaste 30 dygnen: de problem som skapades från och med nu minus 30 dygn. Om ett problem stängdes inom skiftet avgör `ShiftRule` (samma avgång ombord, 8 timmar förfluten tid i terminalen), frågad vid stängningen, och för ett problem som fortfarande är öppet frågad nu. Ett Hög-problem som stängdes efter att skiftet hade slutat räknas som öppet mer än ett skift, oavsett läge vid stängningen. Ett öppet problem på ett fartyg utan pågående avgång räknas som öppet mer än ett skift. Åtgärdsgrad inom ett skift räknas som `(antal problem stängda med status Åtgärdad inom samma avgång ombord eller inom 8 timmar i terminalen / totalt antal registrerade problem under perioden) * 100`. Andel Hög-problem öppna mer än ett skift räknas som `(antal Hög-problem som varit öppna mer än en avgång ombord eller mer än 8 timmar i terminalen / totalt antal registrerade Hög-problem under perioden) * 100`. Om nämnaren är 0 för respektive beräkning redovisas utfallet som `"ingen data än"` i stället för `0 %`, så att avsaknad av registreringar skiljs från 0 %.
- **Krav på domänmodell och endpoints:** Kräver att `Problem` lagrar tidsstämplar för skapande och stängning (`CreatedAt`, `ClosedAt` i UTC), ursprungsavgång och stängningsavgång (`ReportedDepartureId`, `ResolvedDepartureId`) samt status och svårighetsgrad (`Status`, `Severity`) enligt den tekniska planen samt endpointen `GET /api/metrics` som räknar fram andelarna.
- **Uppföljning efter leverans:** Följs upp vid leveransredovisningen (#16) och därefter var 14:e dag av ruttansvarig och skiftledare för att se om bemanning eller överlämningsrutiner behöver justeras.

### M-2 Andel återkommande problemkombinationer per fartyg (30 dagar)

- **Typ:** Kundnytta
- **Följer upp del av problemet (#30):** Att samma fel inte anmäls upprepade gånger utan åtgärd och att ruttansvarigs uppföljning av återkommande brister underlättas (KF-4, KF-10, 30 nov 6).
- **Vad som mäts:** Antal återkommande problemkombinationer (samma `Category` och normaliserad `Location` som förekommit $\ge 2$ gånger under ett rullande 30-dagarsfönster) per fartyg, samt totalt antal anmälningar inom topp fem-listan.
- **Nuläge:** Ingen data än (källa: KF-9 anger 5–15 problem per avgång och KF-10 att samma hytt kan anmälas tio gånger, men digital 30-dagarshistorik saknas). Vid leveransmätningen i #16 (v50) verifieras mätmetoden mot den driftsatta appens påhittade testdata, och i skarp drift tas en första baslinje fram efter de första 30 dagarnas loggning.
- **Mål:** Minst 50 % minskning av antalet upprepade anmälningar på samma kategori och plats efter att en åtgärd eller landlagning beställts utifrån topp fem-listan.
- **Tidsram:** Mätmetoden verifieras vid leveransen (#16, v50) mot den driftsatta appens påhittade testdata. Baslinjen fastställs efter de första 30 dagarnas skarp drift, och målet utvärderas efter 60 och 90 dagars skarp drift i produktionsmiljön.
- **Mätmetod:** Appen räknar fram minskningen själv, och Ruttansvarig hämtar den i produktionsmiljön med `GET /api/metrics` (#16), per fartyg och för hela rutten. Till skillnad från topp fem-listan i `GET /api/recurring-problems?shipId={shipId}` räknas alla kombinationer, inte bara de fem vanligaste. Grupperingen och normaliseringen av platsen (`ProblemLocation.Normalize`, KF-12) och gränsen på minst två förekomster är desamma som i topp fem-listan, och alla problem räknas, även stängda. Det som räknas är de upprepade anmälningarna: de kombinationer som anmäldes minst två gånger under föregående 30-dagarsperiod (period 1), deras förekomster i period 1 och förekomsterna av samma kombinationer under den aktuella perioden (period 2). Perioderna ligger tätt mot varandra: period 1 börjar 60 dygn före anropet och slutar där period 2 börjar, 30 dygn före anropet. Terminalernas problem ingår inte, eftersom kombinationerna räknas per fartyg. Räknas genom att jämföra antalet förekomster per `(Category, Location)`-par under aktuell 30-dagarsperiod mot föregående 30-dagarsperiod: $\frac{\text{antal förekomster period 1} - \text{antal förekomster period 2}}{\text{antal förekomster period 1}} \times 100$, där period 1 är den föregående 30-dagarsperioden och period 2 den aktuella. Om period 1 saknar förekomster av återkommande kombinationer (nämnaren $= 0$) visas `"ingen data än"` i stället för `0 %` minskning, så att tom historik skiljs från utebliven förbättring.
- **Krav på domänmodell och endpoints:** Kräver att `Problem` lagrar `ShipId`, `Category`, `Location` och `CreatedAt` (UTC) samt stödjer aggregerings-endpointen `GET /api/recurring-problems` (finns redan i planen) och endpointen `GET /api/metrics` som räknar fram minskningen.
- **Uppföljning efter leverans:** Följs upp vid leveransredovisningen (#16) och därefter månadsvis av ruttansvarig i samband med driftgenomgång och beställning av landunderhåll (KF-4).
