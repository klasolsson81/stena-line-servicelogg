# Arbetsflöde

Så här planeras och levereras arbetet i repot. Planen finns i
[GitHub Project](https://github.com/users/klasolsson81/projects/3), och varje ändring går från issue till mergad PR.
Uppdraget och leveranserna beskrivs i [README](README.md).

## Innehåll

- [Från issue till main](#från-issue-till-main)
- [Issues](#issues)
- [GitHub Project](#github-project)
- [Definition of Done](#definition-of-done)
- [Konventioner](#konventioner)
- [Backend](#backend)
- [Frontend](#frontend)
- [Tester](#tester)
- [Sätta upp en ny dator](#sätta-upp-en-ny-dator)

## Från issue till main

```mermaid
flowchart LR
    Issue["Issue<br/>Backlog"] --> Ready["Redo att tas<br/>Ready"]
    Ready --> Branch["Branch från issuet<br/>In progress"]
    Branch --> PR["PR som stänger issuet<br/>In review"]
    PR --> CI["Gröna kontroller"]
    CI --> Merge["Merge commit till main<br/>Done"]
```

1. **Issue först.** Allt arbete börjar som en issue, skriven med någon av [mallarna](#issues). Issuet finns i
   GitHub Project med fälten ifyllda, och är det en del av en epic ligger det som sub-issue till epicen.
2. **En branch per issue**, skapad från issuet så att branchen och issuet hänger ihop i GitHub:

   ```bash
   gh issue develop <nr> --name <prefix>/<nr>-<kort-namn> --checkout
   ```

   Till exempel `gh issue develop 4 --name docs/4-kundfragor --checkout`. Kortet flyttas till In progress när
   arbetet börjar.
3. **Små commits** i formatet `<prefix>: <vad, på svenska>`, till exempel `docs: lägg till intressenter`.
4. **En PR per issue**, med `Closes #<nr>` i beskrivningen. [PR-mallen](.github/pull_request_template.md) har
   avsnitten Vad, Varför och Hur testat, raden `Krav:` med de AK och MB som PR:en uppfyller och testerna som bevisar
   dem, och en checklista. När PR:en är länkad till issuet flyttas kortet automatiskt till In review. En PR som
   bara gör en del av issuet har `Refs #<nr>` i stället. Kommer den från en branch som skapats med
   `gh issue develop`, blir den ändå kopplad till issuet under Development och stänger det vid merge, så kopplingen
   tas bort i PR:ens sidofält (Development) före merge.
5. **Merge commit**, inte squash, så att varje commit finns kvar i historiken. Det är där det syns att ett test var
   rött innan det blev grönt, eller, för beteende som redan fanns, i PR:ens Hur testat (se [Tester](#tester)).
   Issuet stängs och kortet flyttas automatiskt till Done.

### Status i GitHub Project

| Status | Betyder | Flyttas |
|---|---|---|
| Backlog | Issuet finns men är inte redo att tas | Automatiskt när issuet läggs till i projektet |
| Ready | Issuet är beskrivet, och det som det beror på är klart | Manuellt |
| In progress | Arbete pågår på en branch | Manuellt, när arbetet börjar |
| In review | En PR är öppen | Automatiskt när PR:en länkas till issuet |
| Done | PR:en är mergad | Automatiskt vid merge |

Korten flyttas när arbetet sker, inte i efterhand, så att boardens historik visar hur arbetet faktiskt gick till.

### `main` och rulesetet

`main` är skyddad av ett ruleset: ändringar går bara via PR med merge commit, och force push och radering av
branchen är blockerade. CI ([`ci.yml`](.github/workflows/ci.yml)) körs på varje PR mot `main` och vid varje push
till `main`. På en PR kontrolleras backend och frontend när ändringen rör `backend/` respektive `frontend/`, sitt
eget workflow eller en fil de delar (`ci.yml`, `.editorconfig` och `.gitattributes`). Vid push till `main`
kontrolleras båda, så att den senaste körningen på `main` täcker hela trädet. Jobbet `ci-status` samlar resultatet,
och rulesetet kräver att `ci-status` är grön före merge.

Rulesetet kräver också resultat från CodeQL
([#46](https://github.com/klasolsson81/stena-line-servicelogg/issues/46)). Ett fynd med hög eller kritisk
allvarlighetsgrad på rader som PR:en ändrar stoppar merge, och medan analysen körs väntar merge. Dependabots PR:er är
undantagna från regeln, och PR:er från forkar analyseras inte.

Rulesetet kräver inget godkännande. Repot har en enda utvecklare och GitHub låter ingen godkänna sin egen PR, så
kravet skulle stoppa varje merge. I stället granskas varje PR före merge mot
[PR-mallen](.github/pull_request_template.md): Vad, Varför och Hur testat är ifyllda, varje punkt i checklistan är
avbockad eller förklarad, och `ci-status` är grön. En PR som ändrar `.github/` säger dessutom varför behörigheter,
triggers eller secrets ändras.

### Dependabots PR:er

Dependabot öppnar PR:er med versions- och säkerhetsuppdateringar enligt
[`.github/dependabot.yml`](.github/dependabot.yml). De går inte från issue till main som ovan:

- De har inget issue och inget kort i GitHub Project, och branchnamnet börjar med `dependabot/`. Texten är på
  engelska med prefixet `chore:`, till exempel `chore: bump the npm-minor-patch group in /frontend with 2 updates`,
  och etiketten (`backend`, `frontend` eller `infra`) kommer från `dependabot.yml`.
- De granskas mot grön `ci-status` och paketets ändringslogg, som Dependabot länkar i PR:en, och mergas med merge
  commit som andra PR:er.
- Ligger en PR efter `main` kommenteras `@dependabot rebase`. Använd inte *Update branch* och slå inte ihop `main` i
  branchen, eftersom Dependabot då slutar uppdatera PR:en.
- Har någon annan än Dependabot pushat till branchen skapas PR:en om med `@dependabot recreate`, som skriver över
  ändringarna. En majoruppdatering som inte ska göras stängs med `@dependabot ignore this major version`.

### Prefix

Branchnamn och commits använder prefixen i tabellen. Branchen får prefix efter vad issuet levererar, och varje commit
efter vad den ändrar, till exempel `test:` för ett rött test på en `feat/`-branch.

| Prefix | Används till |
|---|---|
| `docs` | Dokumentation och planering |
| `feat` | Ny funktion (user story) |
| `fix` | Buggfix eller säkerhetslagning |
| `test` | Tester |
| `chore` | Konfiguration, CI och beroenden |

## Issues

Mallarna finns i [`.github/ISSUE_TEMPLATE/`](.github/ISSUE_TEMPLATE/).

| Mall | Används till | Titel | Etikett | Avsnitt |
|---|---|---|---|---|
| [Epic](.github/ISSUE_TEMPLATE/epic.md) | Ett arbetsområde eller en produktförmåga, med delarna som sub-issues | `Epic: …` | – | Mål, Delar, Underlag och avgränsning, Klart när |
| [User story](.github/ISSUE_TEMPLATE/user-story.md) | En user story med acceptanskriterier | `US-x.y: …` | `story` | Story, Acceptanskriterier, Spårbarhet |
| [Missbruksberättelse](.github/ISSUE_TEMPLATE/missbruksberattelse.md) | Det en obehörig försöker göra och det som ska nekas | `MB-x: …` | `security` | Berättelse, Det här ska nekas, Spårbarhet |
| [Task](.github/ISSUE_TEMPLATE/task.md) | Dokumentation, design, setup och drift | – | – | Bakgrund, Nuläge, Leverans, Underlag och avgränsning, Klart när |

- **Titeln säger vad som ska vara uppnått** när issuet är klart, inte vad som ska göras. Till exempel *Kunden har
  fått frågor om användare, flöden och gränser*, inte *Skriv kundfrågor*.
- **Datum står i milestone och iteration**, aldrig i titeln.
- **Klart när** innehåller bara kriterier som går att kontrollera. På en task är sista raden
  `Mergad via PR med Closes #<nr>`. En epic är klar när alla delar är klara.
- **Beroenden** skrivs under *Underlag och avgränsning* som `Del av #<nr>`, `Beror på #<nr>` och
  `Underlag till #<nr>`. Det som ligger i andra issues står under *Ingår inte*, med nummer.
- **Stora issues delas** när delarna görs vid olika tillfällen, till exempel före och efter kundens svar.

### Etiketter

| Etikett | Används till |
|---|---|
| `story` | User stories |
| `security` | Missbruksberättelser och säkerhetsarbete |
| `use-case` | Use cases |
| `design` | Skisser, wireframes och prototyp |
| `docs` | Dokumentation |
| `bug` | Fel i något som redan är levererat |
| `frontend`, `backend`, `infra` | Vilken del av lösningen ändringen gäller |

## GitHub Project

| Fält | Värden |
|---|---|
| Status | Backlog, Ready, In progress, In review, Done |
| Priority | Must, Should, Could, Won't |
| Size | XS, S, M, L, XL |
| Typ | Epic, Story, Missbruksberättelse, Task, Design, Docs, Bug |
| Role | Personal, Skiftledare, Ruttansvarig, Passagerare |
| Iteration | Del A – v49 (30 nov–6 dec), Del B – v50 (7–13 dec) |

Fältet heter **Typ** eftersom `Type` är ett reserverat namn i GitHub Projects.

| Milestone | Förfaller | Innehåll |
|---|---|---|
| [Del A – Förstå kunden](https://github.com/klasolsson81/stena-line-servicelogg/milestone/1) | 6 dec | Förstudien |
| [Del B – Bygg och leverera](https://github.com/klasolsson81/stena-line-servicelogg/milestone/2) | 13 dec | Bygget och leveransen av version 1.0 |

| Vy | Visar |
|---|---|
| Board | Kolumner per Status |
| Epics | Tabell grupperad per epic med Priority, Size, Role och Iteration |
| Roadmap | Arbetet per iteration |
| Must | Bara Must-stories, per epic |

En skärmdump av varje vy sparas i [`docs/board/`](docs/board/) vid varje leverans
([#11](https://github.com/klasolsson81/stena-line-servicelogg/issues/11),
[#20](https://github.com/klasolsson81/stena-line-servicelogg/issues/20)).

## Definition of Done

Gäller varje issue:

- Det som står under *Klart när* är uppfyllt och avbockat.
- Status, Priority, Size, Typ och Iteration är ifyllda, Role där issuet gäller en användarroll, och milestone är
  satt.
- Mergad via PR med `Closes #<nr>`, med grön `ci-status`.
- Dokumentation som ändringen påverkar är uppdaterad, i `docs/` och README.
- Inga hemligheter och inga riktiga personuppgifter. All data är påhittad.
- AI-hjälp är loggad i [`docs/ai-logg.md`](docs/ai-logg.md).

Dessutom för kod, från byggfasen:

- Varje acceptanskriterium och missbruksberättelse som issuet gäller har ett test, märkt med
  `[Trait("Krav", "AK-x.y.z")]` eller `[Trait("Abuse", "MB-n.k")]`, enligt reglerna under [Tester](#tester).
- Testet var rött innan det blev grönt, och det syns i commit-historiken, eller, för beteende som redan fanns, i
  PR:ens Hur testat (se [Tester](#tester)).
- Testerna är gröna lokalt (`dotnet test`, `npm test`) och i CI.
- `dotnet format --verify-no-changes` och Prettier hittar inget att ändra.

## Konventioner

- Dokumentation, issues, commits och PR:er skrivs på svenska. Kod och identifierare skrivs på engelska.
- [`.editorconfig`](.editorconfig) sätter UTF-8, LF och två blanksteg (fyra i C#, med file-scoped namespaces).
  [`.gitattributes`](.gitattributes) normaliserar radslut till LF.
- Id-konventionerna (KF, E, US, AK, MB, UC, V, M) står i [README](README.md#spårbarhet).
- Säkerhetstester körs bara mot den egna appen, aldrig mot Stena Lines system.

## Backend

Reglerna gäller all kod i `backend/`, så att varje story löser samma sak på samma sätt. De bygger på
[arkitekturen i den tekniska planen](docs/06-teknisk-plan.md#arkitektur) och sattes i
[#37](https://github.com/klasolsson81/stena-line-servicelogg/issues/37).

### Köra API:t lokalt

Kräver .NET 10 SDK, databasen och en signeringsnyckel för JWT i user-secrets, som båda sätts upp enligt
[README](README.md#databasen). Utan nyckeln startar inte API:t. Kommandona körs i `backend/`.

```bash
dotnet run --project src/Servicelogg.Api   # http://localhost:5080 i miljön Development
dotnet build
dotnet format --verify-no-changes
```

- I Development finns OpenAPI-dokumentet på `http://localhost:5080/openapi/v1.json`. Det ligger bakom
  fallback-policyn som allt annat och hämtas med en access token från inloggningen. CORS tillåter frontenden på
  `http://localhost:5173` (`Frontend:Origin` i `appsettings.Development.json`). I andra miljöer finns inget
  OpenAPI-dokument, och `Frontend:Origin` måste sättas, till exempel med miljövariabeln `Frontend__Origin`. Annars
  startar inte API:t.
- Ett paket läggs till med version, till exempel `dotnet add package <paket> --version 10.0.14`. Utan version hämtas
  den senaste versionen, som kan kräva en nyare .NET och då ger NU1202.
- `RestorePackagesWithLockFile` är påslaget för alla projekt i `backend/Directory.Build.props`. Varje projekt har en
  `packages.lock.json`, som committas tillsammans med ändringen i `.csproj`. CI cachar NuGet utifrån lock-filerna.
- NuGetAudit granskar alla paket i lock-filen vid restore, även de transitiva och de som bara används vid design,
  till exempel paketen som EF Core Design drar in för `dotnet ef`. Stoppar restore med NU1903 (hög) eller NU1904
  (kritisk) väljs en version där sårbarheten är lagad. Kommer den sårbara versionen transitivt uppgraderas det
  direkta paket som drar in den. Finns ingen lagad version är sista utvägen `<NuGetAuditSuppress Include="<advisory-url>" />` i
  projektfilen, med skälet i PR:en. NU1901 (låg) och NU1902 (medel) är varningar. NU1900 betyder att
  sårbarhetsdatan från nuget.org inte gick att hämta: i CI stoppar den restore, lokalt är den en varning.

### Mappar och `Program.cs`

| Mapp | Innehåll |
|---|---|
| `src/Servicelogg.Api/Controllers` | Controllers |
| `src/Servicelogg.Api/Dtos` | Request- och response-DTO:er |
| `src/Servicelogg.Api/Services` | Services med affärsreglerna, och deras interface |
| `src/Servicelogg.Api/Domain` | Entiteter, enums och domänlogik utan beroenden |
| `src/Servicelogg.Api/Repositories` | Repositories och deras interface |
| `src/Servicelogg.Api/Data` | `AppDbContext`, en konfiguration per entitet i `Configurations/`, migreringarna i `Migrations/` och seeden i `Seed/` |
| `src/Servicelogg.Api/Setup` | Extension-metoder som registrerar en funktion i `Program.cs` |
| `tests/Servicelogg.UnitTests` | Enhetstesterna, i samma mappar som koden de testar (se [Tester](#tester)) |
| `tests/Servicelogg.IntegrationTests` | Integrationstesterna mot hela API:t i minnet, med `ApiFactory` (se [Tester](#tester)) |

En mapp skapas av den första story som behöver den. Databasen beskrivs i
[den tekniska planen](docs/06-teknisk-plan.md#databasen).

`Program.cs` hålls kort, så att en ny funktion bara lägger till en rad. En funktion som kräver mer än ett anrop får en
extension-metod i `Setup/`, till exempel `AddErrorHandling()` och `UseErrorHandling()`. Pipelinen har den här
ordningen: `UseForwardedHeaders()`, så att resten ser klientens adress, felhanteringen, `UseCors()`,
`UseRateLimiter()` ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)), `UseAuthentication()`
och `UseAuthorization()` ([#41](https://github.com/klasolsson81/stena-line-servicelogg/issues/41)) och sist endpoints
(`MapHealthChecks`, `MapControllers`). Skälen till ordningen står i
[den tekniska planen](docs/06-teknisk-plan.md#taket-för-antal-anrop).

### Lagren

Ett anrop går controllers → services → repositories → EF Core.

| Lager | Gör | Gör inte |
|---|---|---|
| Controller | Har `[ApiController]`. Tar emot request-DTO:n, läser den inloggade användaren ur token, anropar en service och gör om resultatet till statuskod och response-DTO | Använder `DbContext` eller innehåller affärslogik |
| Service | Har affärsreglerna. Får sina beroenden via konstruktorn, som interface, och returnerar ett resultat eller en DTO. Går att testa utan databas | Returnerar `IActionResult`, statuskoder eller entiteter |
| Repository | Döljer EF Core bakom ett interface. Filtrerar i databasfrågan, även på enheten i token | Hämtar hela tabeller till minnet och filtrerar där |

- **Ingen ihopklistrad SQL.** Frågor skrivs med LINQ. Behövs SQL används `FromSql($"...")`, som gör om de
  interpolerade värdena till parametrar, aldrig `FromSqlRaw` eller `ExecuteSqlRaw` med värden från anropet. Indata
  blir då aldrig en del av SQL-texten.
- **En ändring sparas på en gång.** En ändring som skriver flera rader sparas med ett enda `SaveChangesAsync`, eller i
  en transaktion, så att den inte kan bli halvgjord.
- **`CancellationToken`** tas emot i controllerns action och skickas vidare genom service och repository till EF Core,
  så att ett avbrutet anrop också avbryter databasfrågan.

### Behörighet

- **Allt kräver inloggning** genom fallback-policyn i `Setup/AuthorizationSetup.cs`. En ny endpoint är alltså stängd
  tills någon öppnar den med `[AllowAnonymous]` eller `.AllowAnonymous()`. De öppna endpointerna står i
  `OpenEndpoints` i `tests/Servicelogg.IntegrationTests/Setup/AuthorizationSetupTests.cs`, och testet där blir rött
  för en endpoint som är öppen utan att stå i listan.
- **Rollkrav anges med en namngiven policy**, `[Authorize(Policy = Policies.UnitStaff)]`, aldrig med roller direkt i
  en controller. Policyerna motsvarar kolumnerna i [behörighetsmatrisen](docs/06-teknisk-plan.md#behörighetsmatris)
  och registreras på ett ställe, i `AuthorizationSetup`. En endpoint som alla roller får anropa har ingen policy.
- **Användaren läses ur token** med `CurrentUser.From(User)`: id från `sub`, roll från `role` och enhet från
  `unit_type` och `unit_id`. Servicen tar emot `CurrentUser`, aldrig en enhet från anropet.
- **Tokenen tolkas på ett ställe**, i `CurrentUser.Read`. Den godtar bara claimen som `TokenService` skriver dem: ett
  id, en känd roll och för en enhet en känd typ och ett positivt id, vart och ett exakt en gång. Fallback-policyn och
  de namngivna policyerna kräver att `Read` kan läsa användaren, och enhetskravet använder `Read`s enhet. En token som
  en policy släpper in kan alltså alltid läsas i servicen, och en token som inte kan läsas ger 403, aldrig 500.
- **Avgränsningen ligger i databasfrågan.** Repositoryt tar emot enheten och filtrerar på den i `Where`, och en post
  utanför avgränsningen ger `null`, som controllern gör till 404. Ingen kontroll i en if-sats efter hämtningen.

### DTO:er och mass assignment

- **DTO:er ut, aldrig entiteter.** En controller returnerar bara response-DTO:er, så att entiteternas övriga fält inte
  når klienten.
- **Request-DTO:er har bara fälten som klienten får sätta.** Det som servern bestämmer, som enheten och avgränsningen
  enligt [behörighetsmatrisen](docs/06-teknisk-plan.md#behörighetsmatris), skaparen och tidpunkterna, finns inte i
  request-DTO:n och sätts av servern från token och `TimeProvider`. Okända fält i JSON ignoreras, så ett extra fält
  som `role` eller `shipId` i en body ändrar ingenting (mass assignment, MB-2.3).
- **Fälten skickas i camelCase och enums som text**, till exempel `"High"`. Ett enumvärde som skickas som tal, ett
  namn som inte finns, till exempel `"Huge"`, eller en lista, till exempel `"Medium, High"`, ger 400 redan när JSON
  läses. Controllerna läser enums med `EnumNameConverter`, som bara godtar exakt ett av enumens namn. Ett enumfält i en
  request-DTO följer dessutom regeln under [Validering](#validering).

### Validering

- **Servern validerar varje request**, oavsett vad frontenden redan har kontrollerat.
- **Formen** prövas med attribut på request-DTO:n, till exempel `[Required]` och `[StringLength]`. `[ApiController]`
  svarar då 400 med ProblemDetails och felen per fält, innan actionen körs. `[Required]` underkänner också en text med
  bara blanksteg.
- **Ett enumfält i en request-DTO** deklareras nullable med `[Required, EnumDataType(typeof(T))]`, till exempel
  `[Required, EnumDataType(typeof(ProblemSeverity))] ProblemSeverity? Severity`. Utan `?` blir ett fält som saknas
  tyst värdet 0 (`Low`), eftersom `[Required]` inte ser att ett värde saknas i en typ som inte kan vara null.
  `EnumDataType` underkänner ett värde som inte finns i enumen. Det behövs när enumen inte läses från JSON, till
  exempel i en query, där ramverket läser `"Medium, High"` som flaggor och får värdet 3. Men en lista kan också bli ett
  värde som finns: `Cabin` är 0, så `"Cabin, Other"` blir `Other`. Därför godtar `EnumNameConverter` bara ett namn
  i JSON, och en query med en enum behöver samma kontroll när den byggs.
- **Ett strängfält i en request-DTO som når databasen som text**, fritext eller e-posten vid inloggningen, har
  `[NoControlCharacters]`, som underkänner kontrolltecken utom radbrytning och tabb. PostgreSQL vägrar NUL i text, så
  utan regeln blir NUL ett 500 i stället för ett 400 (MB-6.1, MB-6.2, MB-6.3). Ett fält som bara hashas, som
  lösenordet och refresh token, behöver inte regeln. Arkivets söktext är strängare och underkänner alla kontrolltecken.
- **Reglerna**, som beror på data, tid eller vem som anropar, prövas i servicen.

### Statuskoder

Samma utfall ger samma statuskod i alla endpoints, och felsvar skickas alltid som ProblemDetails.

| Utfall | Statuskod | I controllern |
|---|---|---|
| En hämtning eller uppdatering returnerar data | 200 | `Ok(dto)` |
| En POST skapar något | 201 med `Location`-header | `CreatedAtAction(...)`, som pekar på endpointen som hämtar det som skapades |
| Lyckat, utan innehåll | 204 | `NoContent()` |
| Ogiltig indata | 400 med felen per fält | Automatiskt från attributen, eller `ValidationProblem(...)` |
| Posten finns inte, eller ligger utanför avgränsningen | 404 | `NotFound()` |
| Krock med befintligt tillstånd | 409 | `Problem(title: "...", statusCode: StatusCodes.Status409Conflict)`, med en titel som säger vad som krockar |

401 kommer från inloggningen (#41) och policyerna
([#42](https://github.com/klasolsson81/stena-line-servicelogg/issues/42)), 403 från policyerna och 429 från rate
limitern ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)). Resten sätts av ramverket:

- 405 för en metod som sökvägen inte har.
- 413 för en body över 1 MB (Kestrels `MaxRequestBodySize` i `Program.cs`).
- 415 för en body som inte är JSON, till exempel `Content-Type: text/plain`.
- 500 vid ett oväntat fel: ett kort ProblemDetails utan stacktrace, och hela felet i loggen. Utvecklarsidan med
  stacktrace visas bara i Development.

### Tid

- **Aktuell tid läses från `TimeProvider`**, som tas emot via konstruktorn (`timeProvider.GetUtcNow()`), aldrig från
  `DateTime.Now` eller `DateTime.UtcNow`. Då kan testerna styra tiden.
- **Tidpunkter sparas i UTC** som `DateTimeOffset`.
- **Regler som beror på datum eller klockslag**, till exempel vilken dag en avgång hör till, räknas i kundens tidszon:
  `TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm")` och `TimeZoneInfo.ConvertTime(...)`. De räknas aldrig i
  serverns tidszon, eftersom servern i drift och i en container oftast går i UTC.
- **Datum utan klockslag** lagras som `DateOnly`.

## Frontend

Reglerna gäller allt i [`frontend/`](frontend/). Hur frontenden startas står i
[README](README.md#starta-frontenden-lokalt).

- **Alla anrop till API:t går via `apiFetch`** i `src/lib/apiClient.ts`. Adressen kommer från `VITE_API_URL`.
  Klienten avbryter ett anrop som inte svarar inom tidsgränsen, 15 sekunder om anropet inte anger en annan, och gör
  om ett felsvar till ett `ApiError` med ett begripligt meddelande och valideringsfelen per fält. Ett tomt svar, som
  204, ger `null`, så ett anrop som kan få ett tomt svar typas som `T | null`. ESLint stoppar `fetch`,
  `window.fetch` och `globalThis.fetch` utanför klienten.
- **Varje vy som hämtar data använder `QueryState`** i `src/components/QueryState.tsx`, ovanpå TanStack Query. Medan
  data laddas visas vyns egen skeleton, inte en spinner över hela sidan. Ett fel visas med ett begripligt meddelande
  och knappen Försök igen, och ett tomt resultat eller `null` visas som tomt, inte som ett fel. Medan Försök igen
  hämtar ligger felet kvar och fokus stannar på knappen.
- **Formulär validerar i klienten** med samma regler som request-DTO:n, så att användaren får besked direkt. Servern
  validerar ändå varje request (se [Validering](#validering)), och varje valideringsfel från API:t
  (`ApiError.fieldErrors`) visas vid sitt fält.
- **Text från API:t visas som text i React.** `dangerouslySetInnerHTML` används inte, så att en sparad `<script>`
  aldrig körs (MB-5.1, MB-5.2). ESLint stoppar det.
- **Utseende enligt riktning B Fält** ([#96](https://github.com/klasolsson81/stena-line-servicelogg/issues/96)).
  Färger, typsnittet Atkinson Hyperlegible Next, textstorlekar, rutnätet på 4 och 8 px och hörnradien kommer från
  tokens i `src/index.css`. Tailwinds standardvärden är borttagna, så bara tokens går att använda. Linjer används i
  stället för skuggor, och accentfärgen bara till primärknappen, länkar och valt läge.
- **Svårighetsgraden** visas alltid med komponenten `Severity`: färg, form och texten Hög, Medel eller Låg, aldrig
  bara färg. Hög är en triangel, Medel en romb och Låg en cirkel.
- **En primärknapp per vy.** I V-2 (Logga problem) och i formulärvyerna V-3, V-5 och V-6 ligger den i
  `BottomActions`, fast längst ner vid tummen i mobilen. Från md och uppåt står den i flödet. `BottomActions` ger
  innehållet en tom yta längst ner med dockans höjd (`--spacing-dock`) plus `env(safe-area-inset-bottom)`, och
  `scroll-padding-bottom` med samma höjd gör att ett fält med fokus aldrig hamnar bakom dockan.
- **Ikonerna** kommer från lucide-react, aldrig emojis. Radix-primitiver läggs till först när en story behöver en
  dialog, en meny eller ett val, och inget UI-kit används.
- **Tillgänglighet enligt WCAG 2.2 AA.** Synligt fokus, en etikett på varje fält och `role="alert"` eller
  `aria-live` för fel och bekräftelser. Rörelser tar 150–200 ms och respekterar `prefers-reduced-motion`.
- **Varje klickbart mål är minst 48 px högt** (`min-h-tap`), även länkar i toppraden som Logga ut och länken för att
  hoppa till innehållet. Undantaget är en länk mitt i en mening.
- **Fokusringen klipps aldrig.** En grupp med `overflow-hidden` klipper ringen på raderna inuti, så en radlänk i en
  sådan grupp, till exempel en problemrad, får klassen `outline-inset`, som lägger ringen innanför kanten. Har gruppen
  rundade hörn får första och sista raden också hörnradien minus linjen (`rounded-t-inner` och `rounded-b-inner`) i
  de yttre hörnen, annars bryts ringen i hörnet:

  ```tsx
  <ul className="overflow-hidden rounded border border-line bg-surface">
    <li className="border-line not-first:border-t first:*:rounded-t-inner last:*:rounded-b-inner">
      <Link to={paths.problem(problem.id)} className="block p-4 outline-inset">…</Link>
    </li>
  </ul>
  ```
- **Text som står efter varandra skiljs åt i texten, inte bara visuellt**, till exempel kategori och anmälare.
  Antingen med ett riktigt mellanslag, som i B Fälts V-2 (`<span>{category}</span> <span>{reportedBy}</span>`),
  eller med ett dolt `·` där mellanslagen står utanför det dolda elementet
  (`{category} <span aria-hidden="true">·</span> {reportedBy}`). Annars läser skärmläsaren *HyttMalin Lind*. I JSX
  måste mellanslaget stå på samma rad som delarna eller skrivas `{' '}`, eftersom JSX tar bort mellanslag vid en
  radbrytning. Prettier lägger bara in `{' '}` när den själv bryter raden.
- **Tester** skrivs med Vitest och Testing Library mot mockade API-svar och ligger bredvid koden som
  `*.test.ts` eller `*.test.tsx`. Ett test som bevisar ett acceptanskriterium eller en missbruksberättelse börjar
  med id:t, till exempel `it('AK-1.1.4: sparar inte utan kategori', …)`, så att `npm test -- -t "AK-1.1.4"` kör
  testerna för ett krav.

## Tester

Reglerna gäller backend och frontend och sattes i
[#40](https://github.com/klasolsson81/stena-line-servicelogg/issues/40). Hur testerna körs står i
[README](README.md#köra-testerna).

- **Varje acceptanskriterium och varje missbruksberättelse har minst ett test**, även det som ska nekas. I backend
  märks testet med `[Trait("Krav", "AK-x.y.z")]` eller `[Trait("Abuse", "MB-n.k")]`, så att
  `dotnet test --filter "Krav=AK-x.y.z"` kör testerna för ett krav. Ett mätvärde (M-1, M-2) märks på samma sätt med
  `[Trait("Krav", "M-<n>")]`, så att `dotnet test --filter "Krav=M-1"` kör dem. I frontend börjar testets namn med
  id:t (se [Frontend](#frontend)).
- **Testet committas rött innan koden gör det grönt.** Ett test som aldrig har varit rött visar inte att det kan fånga
  felet. Commiten med det röda testet får prefixet `test:` och kommer före commiten som gör testet grönt, så att det
  syns i historiken. Prövar testet något som redan fungerar, bryts koden tillfälligt tills testet blir rött.
  Brytningen committas inte, men beskrivs i PR:ens *Hur testat*.
- **Felvägarna är krav.** 400, 404 och 409 testas lika noga som de lyckade anropen, och nekade anrop lika noga som
  tillåtna. Ett endpoint som tar emot en request-body har tester för ogiltiga värden (400 med valideringsfelen per
  fält) och för trasig JSON (400 utan stacktrace).
- **Regler i services testas med enhetstester**, utan databas och utan riktig klocka: med fakes för repositories och
  `FakeTimeProvider` för tiden. **Flöden i API:t som beror på tid** testas med integrationstester som flyttar tiden
  med `FakeTimeProvider` från `ApiFactory`.

### Testprojekten

Projekten ligger i `backend/tests/` och ingår i `Servicelogg.slnx`, så `dotnet test` i `backend/` kör båda.

| Projekt | Innehåll | Kräver |
|---|---|---|
| `tests/Servicelogg.UnitTests` | Enhetstester av regler, utan databas och utan riktig klocka | .NET 10 SDK |
| `tests/Servicelogg.IntegrationTests` | Integrationstester mot hela API:t i minnet, med `WebApplicationFactory<Program>` | .NET 10 SDK och Docker |

Testerna skrivs med xUnit v3. Paketet `xunit.v3.mtp-off` gör att `dotnet test` kör dem med VSTest, så att filtret
`--filter "Krav=AK-x.y.z"` fungerar. Ett anrop i ett test som tar en `CancellationToken` får
`TestContext.Current.CancellationToken`, som analysatorn xUnit1051 kräver.

Ett test prövar en regel, och namnet säger vad som ska gälla, till exempel
`Build_lets_every_crossing_take_195_minutes`. Testfilen ligger i samma mappar som koden den testar, till exempel
`Data/Seed/DepartureScheduleTests.cs` för `Data/Seed/DepartureSchedule.cs`.

### En regel i en service

En fake är en klass i testprojektet som implementerar repositoryts interface med en lista i minnet. Servicen får
faken och en `FakeTimeProvider` via konstruktorn, precis som den får det riktiga repositoryt och `TimeProvider` i
API:t. Exemplet visar mönstret för AK-2.3.2, där ett Hög-problem i terminalen markeras efter 8 timmar, och bara de
delar som regeln behöver. `GetOpenAsync` och `IsFlagged` finns inte än, utan kommer med US-2.3, där deras namn
bestäms. De riktiga fakarna ligger i `backend/tests/Servicelogg.UnitTests/Repositories/`, och
`Services/ProblemServiceTests.cs` där bredvid testar reglerna för att logga och läsa ett problem på samma sätt.

```csharp
public class FakeProblemRepository : IProblemRepository
{
    private readonly List<Problem> problems = [];

    public void Add(Problem problem) => problems.Add(problem);

    // … de övriga metoderna i IProblemRepository

    public Task<List<Problem>> GetOpenAsync(int terminalId, CancellationToken cancellationToken) =>
        Task.FromResult(problems.Where(p => p.TerminalId == terminalId && p.Status == ProblemStatus.Open).ToList());
}

public class ProblemServiceTests
{
    // 08:00 i Stockholm.
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 10, 7, 0, 0, TimeSpan.Zero));
    private readonly FakeProblemRepository problems = new();
    private readonly FakeDepartureRepository departures = new();

    [Fact]
    [Trait("Krav", "AK-2.3.2")]
    public async Task A_high_problem_in_a_terminal_is_flagged_after_eight_hours()
    {
        problems.Add(new Problem
        {
            TerminalId = 1,
            Severity = ProblemSeverity.High,
            CreatedAt = time.GetUtcNow(),
            // … de övriga fälten
        });
        var service = new ProblemService(problems, departures, time);

        time.Advance(TimeSpan.FromHours(8) - TimeSpan.FromSeconds(1)); // 15:59:59
        Assert.False((await service.GetOpenAsync(terminalId: 1, TestContext.Current.CancellationToken)).Single().IsFlagged);

        time.Advance(TimeSpan.FromSeconds(1)); // 16:00:00
        Assert.True((await service.GetOpenAsync(terminalId: 1, TestContext.Current.CancellationToken)).Single().IsFlagged);
    }
}
```

### Ett integrationstest

`ApiFactory` kör hela API:t i minnet, med samma `Program.cs` som i drift:

- **Miljön `Testing`.** User-secrets och `appsettings.Development.json` läses inte, så testerna går likadant lokalt
  och i CI.
- **En egen databas.** `PostgresFixture` startar en container med PostgreSQL 17 (Testcontainers) en gång per
  körning, och varje test skapar en tom databas i den med `CreateDatabaseAsync()`. Testklasserna har
  `[Collection(DatabaseCollection.Name)]`, som ger dem fixturen via konstruktorn och kör dem en i taget. Containern
  tas bort när körningen är klar.
- **Inställningarna med `UseSetting`.** `Program.cs` läser `ConnectionStrings:Default` och `Frontend:Origin` medan
  tjänsterna registreras. `UseSetting` når dit i tid, men `ConfigureAppConfiguration` gör det inte. Ett enskilt test
  sätter fler inställningar med `Settings`, till exempel `Seed:ResetDemoData`.
- **En egen signeringsnyckel.** `ApiFactory` sätter `Jwt:Key` till en nyckel som slumpas för varje körning, så
  testerna behöver inga user-secrets.
- **Ett högt tak.** `ApiFactory` sätter både `RateLimit:Auth:PermitLimit` och `RateLimit:Public:PermitLimit` till
  1000, så att tester som loggar in eller läser den publika sidan många gånger inte får 429. Testerna av taken sätter
  en egen, liten gräns med `Settings`
  ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45),
  [#57](https://github.com/klasolsson81/stena-line-servicelogg/issues/57)). Rate limitern räknar fönstret på den
  riktiga klockan, inte på `FakeTimeProvider`, så testerna av taket har ett fönster på en timme, som aldrig hinner slå
  om under ett test.
- **En falsk klocka.** `ConfigureTestServices` byter `TimeProvider` mot en `FakeTimeProvider`, som testet når som
  `api.Time`. Den står på `ApiFactory.StartTime`, 16 november 2026 kl. 09:00 i Stockholm, tills testet flyttar den,
  så seeden blir likadan i varje körning. Tokenen utfärdas och valideras, och kontospärren räknas, med samma klocka.
- **Inloggad.** `await api.LoggedInAs(SeedAccounts.MalinLind)` loggar in via `POST /api/auth/login` med seedens
  lösenord och ger en `HttpClient` som skickar access token i `Authorization`.
- **En egen tjänst i ett test.** `TestServices` byter en av API:ts tjänster i ett enskilt test, till exempel
  `CountingPasswordHasher`, en spion runt lösenordshashern.

API:t migrerar och seedar databasen när det startar, vid första `CreateClient()`, `Services` eller `StartServer()`.
Testdatan är alltså seeden ([#38](https://github.com/klasolsson81/stena-line-servicelogg/issues/38)), och
`QueryDatabaseAsync` läser databasen efteråt. Seeden läser klockan när API:t startar, så ett test som behöver en
annan tid i seeden flyttar `api.Time` före första anropet. Efter starten flyttar testet tiden mellan anropen, till
exempel för en utgången token:

```csharp
[Collection(DatabaseCollection.Name)]
public class TokenTests(PostgresFixture postgres)
{
    [Fact]
    public async Task An_expired_access_token_gives_401()
    {
        await using var api = new ApiFactory(await postgres.CreateDatabaseAsync());
        var client = await api.LoggedInAs(SeedAccounts.MalinLind);

        api.Time.Advance(TimeSpan.FromMinutes(16)); // en access token gäller i 15 minuter

        var response = await client.GetAsync("/api/problems", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
```

## Sätta upp en ny dator

Kräver [Git](https://git-scm.com/) och [GitHub CLI](https://cli.github.com/). I byggfasen tillkommer .NET 10 SDK
och Node.js, och README:n beskriver då hur lösningen körs lokalt.

```bash
gh auth login --scopes project
gh repo clone klasolsson81/stena-line-servicelogg
cd stena-line-servicelogg
git config user.name "<namn>"
git config user.email "<e-post>"
```

Använd samma namn och e-post som på övriga datorer, så att alla commits kopplas till samma GitHub-konto. Scopet
`project` behövs för att läsa och ändra GitHub Project från terminalen.

### Ett arbetspass

```bash
git switch main
git pull
gh issue develop <nr> --name <prefix>/<nr>-<kort-namn> --checkout
# arbeta och committa
git push -u origin HEAD
gh pr create
```

När kontrollerna är gröna mergas PR:en med en merge commit, och branchen tas bort:

```bash
gh pr merge --merge --delete-branch
```

### Fortsätta på en befintlig branch

```bash
gh issue develop --list <nr>    # visar branchen som hör till issuet
git fetch
git switch <prefix>/<nr>-<kort-namn>
```
