# Servicelogg per avgång

**Ett enkelt sätt att logga serviceproblem per avgång, lämna över dem mellan skift och se vad som återkommer.**
Uppdragsgivaren är driftchefen för ombordservice i ett fiktivt case inspirerat av Stena Line. Arbetet gjordes i två
faser: först en förstudie där verksamheten, användarna och problemet kartlades innan någon kod skrevs, sedan en
byggfas där lösningen byggdes, testades och driftsattes.

> [!NOTE]
> **Status: version 1.0 levereras 13 december 2026.** Alla åtta Must-stories och de fyra önskvärda (Could) är
> byggda, testade och driftsatta, och alla 20 kriterier i missbruksberättelserna har tester. Appen körs med påhittad
> data på [servicelogg-demo-web.onrender.com](https://servicelogg-demo-web.onrender.com), med
> [ett testkonto per roll](#testkonton). Taggen `v1.0` sätts på merge-commiten för
> [#20](https://github.com/klasolsson81/stena-line-servicelogg/issues/20). Designbesluten och avvägningarna står i
> [reflektionen](docs/reflektion.md). Backlogen finns i
> [GitHub Project](https://github.com/users/klasolsson81/projects/3), och skärmdumpar av vyerna vid båda leveranserna i
> [`docs/board/`](docs/board/).

> [!IMPORTANT]
> Fiktivt case i kursen Objektorienterad programmering, avancerad, vid NBI/Handelsakademin. Caset är inspirerat av
> Stena Line och bygger på offentlig information. Stena Line har inte beställt något, och caset påstår inte att
> företaget har just det här problemet. Personerna i caset är påhittade, ingen logotyp används och all data är
> påhittad.

## Innehåll

- [Uppdraget](#uppdraget)
- [Leveranser](#leveranser)
- [Plan](#plan)
- [Spårbarhet](#spårbarhet)
- [Teknik](#teknik)
- [Kvalitet och säkerhet](#kvalitet-och-säkerhet)
- [Mätvärden](#mätvärden)
- [Repots struktur](#repots-struktur)
- [Kom igång](#kom-igång)
- [AI i arbetet](#ai-i-arbetet)
- [Författare](#författare)

## Uppdraget

Kunden beskriver problemet i ett kort mejl. Det är de små sakerna som går fel ombord: en hytt som inte går att låsa,
en butik som är stängd fast skylten säger öppet, en skylt i terminalen som skickar folk åt fel håll. Besättningen
märker det, men informationen försvinner ofta vid skiftbytet, och samma problem kommer tillbaka resa efter resa.

Kunden vill ha ett enkelt sätt att

- logga problem per avgång,
- lämna över dem mellan skift,
- se vad som återkommer,
- ibland säga något kort till passagerarna, till exempel att restaurangen stänger tidigare.

| Enligt caset | |
|---|---|
| Användare | Personal ombord och i hamn, skiftledare och en ruttansvarig som vill se mönster över tid |
| Utanför uppdraget | Säkerhetsrapportering till sjöss, som är strikt reglerad. Uppdraget gäller service och komfort |
| Inte sagt | Vem som får göra vad, vad som händer när något går fel, vad som är viktigast och var gränserna går |

Det som kunden inte har sagt tas reda på i förstudien, genom [frågor till kunden](docs/02-kundfragor.md) och en
[beskrivning av verksamheten](docs/01-foretaget.md) byggd på offentliga källor. Bygget börjar först när kraven,
designen och den tekniska planen finns.

## Leveranser

### Förstudien

| Del | Innehåll | Issue |
|---|---|---|
| [01 Företaget](docs/01-foretaget.md) | Verksamheten med källor, intressenter, personas, problemet i en mening och avgränsning | [#3](https://github.com/klasolsson81/stena-line-servicelogg/issues/3), [#29](https://github.com/klasolsson81/stena-line-servicelogg/issues/29), [#30](https://github.com/klasolsson81/stena-line-servicelogg/issues/30) |
| [02 Kundfrågor](docs/02-kundfragor.md) | Frågorna till kunden, svaren och vad varje svar ändrade | [#4](https://github.com/klasolsson81/stena-line-servicelogg/issues/4), [#28](https://github.com/klasolsson81/stena-line-servicelogg/issues/28), [#58](https://github.com/klasolsson81/stena-line-servicelogg/issues/58) |
| [03 Use cases](docs/03-use-cases.md) | Use case-diagram och use cases med alternativa flöden och felflöden | [#5](https://github.com/klasolsson81/stena-line-servicelogg/issues/5) |
| [04 User stories](docs/04-user-stories.md) | User stories med acceptanskriterier och MoSCoW, missbruksberättelser och spårbarhet | [#6](https://github.com/klasolsson81/stena-line-servicelogg/issues/6), [#31](https://github.com/klasolsson81/stena-line-servicelogg/issues/31), [#7](https://github.com/klasolsson81/stena-line-servicelogg/issues/7) |
| [05 Design](docs/05-design/README.md) | Skisser, wireframes och klickbar prototyp | [#8](https://github.com/klasolsson81/stena-line-servicelogg/issues/8), [#32](https://github.com/klasolsson81/stena-line-servicelogg/issues/32) |
| [06 Teknisk plan](docs/06-teknisk-plan.md) | Domänmodell, arkitektur, API-endpoints, behörighetsmatris och mätvärden | [#9](https://github.com/klasolsson81/stena-line-servicelogg/issues/9), [#33](https://github.com/klasolsson81/stena-line-servicelogg/issues/33), [#34](https://github.com/klasolsson81/stena-line-servicelogg/issues/34) |
| [Hotmodell](docs/hotmodell.md) | Vad som skyddas, var förtroendegränserna går och de största hoten, länkad från 06 | [#35](https://github.com/klasolsson81/stena-line-servicelogg/issues/35) |
| [AI-logg](docs/ai-logg.md) | Vad AI användes till och vad som ändrades | [#10](https://github.com/klasolsson81/stena-line-servicelogg/issues/10) |
| [Board](docs/board/) | Skärmdumpar av varje vy i GitHub Project vid varje leverans | [#11](https://github.com/klasolsson81/stena-line-servicelogg/issues/11), [#20](https://github.com/klasolsson81/stena-line-servicelogg/issues/20) |

### Byggfasen

| Del | Innehåll | Issue |
|---|---|---|
| [Backend](backend/) | .NET 10 Web API med inloggning, roller och dataavgränsning, med enhets- och integrationstester | [#25](https://github.com/klasolsson81/stena-line-servicelogg/issues/25), [#26](https://github.com/klasolsson81/stena-line-servicelogg/issues/26) |
| [Frontend](frontend/) | Appen för personal, skiftledare och ruttansvarig, och den publika avgångssidan, med komponenttester | [#25](https://github.com/klasolsson81/stena-line-servicelogg/issues/25) |
| Produktens user stories | US-1.1–US-3.4, alla åtta Must och fyra Could, med minst ett test per acceptanskriterium | [#71](https://github.com/klasolsson81/stena-line-servicelogg/issues/71), [#72](https://github.com/klasolsson81/stena-line-servicelogg/issues/72), [#73](https://github.com/klasolsson81/stena-line-servicelogg/issues/73) |
| [Drift](docs/drift.md) | Render, hemligheterna, driftsättningen efter grön CI och hur API:t hålls vaket | [#47](https://github.com/klasolsson81/stena-line-servicelogg/issues/47), [#15](https://github.com/klasolsson81/stena-line-servicelogg/issues/15), [#14](https://github.com/klasolsson81/stena-line-servicelogg/issues/14) |
| [Mätning](docs/matning.md) | M-1 och M-2 uppmätta i den driftsatta appen, och hur mätningen upprepas | [#16](https://github.com/klasolsson81/stena-line-servicelogg/issues/16) |
| [Säkerhet](docs/sakerhet.md) | Behörighetstestet med curl, granskningen i drift med ZAP, fynden F-1–F-5 och lagningarna | [#17](https://github.com/klasolsson81/stena-line-servicelogg/issues/17) |
| [Demovideo](docs/demovideo.md) | Hur demovideon gjordes, med AI-märkning och krediter | [#19](https://github.com/klasolsson81/stena-line-servicelogg/issues/19) |
| [Reflektion](docs/reflektion.md) | Designbesluten, vad kundsvaren ändrade, avvägningarna och resultatet | [#18](https://github.com/klasolsson81/stena-line-servicelogg/issues/18) |

### Länkar

| Länk | Status |
|---|---|
| [GitHub Project](https://github.com/users/klasolsson81/projects/3) | Backlogen med vyerna Board, Epics, Roadmap och Must |
| [`docs/`](docs/) | Förstudien, driften, mätningen, säkerhetsgranskningen, demovideon och reflektionen |
| [Klickbar prototyp](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/) | Huvudflödet för varje roll att klicka igenom, påhittad data ([#32](https://github.com/klasolsson81/stena-line-servicelogg/issues/32)) |
| [Driftsatt app](https://servicelogg-demo-web.onrender.com) | Påhittad data på Render, med inloggning. Första anropet kan ta en minut om API:t sover ([#47](https://github.com/klasolsson81/stena-line-servicelogg/issues/47), [docs/drift.md](docs/drift.md)) |
| [Demovideo](https://youtu.be/sSdlaPJuk5E) | AI-producerad trailer på 3:49, olistad på YouTube utan inloggning. Skärmarna visar appen, inspelad lokalt med påhittad data från `2ec1c6e` och, i två klipp, från `dbf3828`, som driftsattes den 13 december. Mellan de två ändrades bara översiktens bredd ([#150](https://github.com/klasolsson81/stena-line-servicelogg/issues/150)). Hur den gjordes står i [docs/demovideo.md](docs/demovideo.md) ([#19](https://github.com/klasolsson81/stena-line-servicelogg/issues/19)) |
| [`v1.0`](https://github.com/klasolsson81/stena-line-servicelogg/tree/v1.0) | Det som lämnas över till kunden. Taggen sätts på merge-commiten för [#20](https://github.com/klasolsson81/stena-line-servicelogg/issues/20) |

## Plan

Arbetet är uppdelat i två milestones med en iteration på en vecka var.

| Milestone | Iteration | Leverans |
|---|---|---|
| [Del A – Förstå kunden](https://github.com/klasolsson81/stena-line-servicelogg/milestone/1) | Del A – v49 (30 nov–6 dec) | Förstudien: docs 01–06, backlogen i GitHub Project och en klickbar prototyp |
| [Del B – Bygg och leverera](https://github.com/klasolsson81/stena-line-servicelogg/milestone/2) | Del B – v50 (7–13 dec) | Must-stories byggda, testade och driftsatta, taggat `v1.0` |

Varje arbetsområde är en epic, med sina delar som sub-issues.

| Epic | Milestone | Arbetsområde |
|---|---|---|
| [#2](https://github.com/klasolsson81/stena-line-servicelogg/issues/2) Förstudie | Del A | Verksamheten, användarna och problemet |
| [#22](https://github.com/klasolsson81/stena-line-servicelogg/issues/22) Kravspecifikation | Del A | Det som ska byggas är beskrivet, prioriterat och spårbart |
| [#23](https://github.com/klasolsson81/stena-line-servicelogg/issues/23) UX-design | Del A | Skisser, wireframes och klickbar prototyp |
| [#24](https://github.com/klasolsson81/stena-line-servicelogg/issues/24) Teknisk plan | Del A | Datamodell, arkitektur, behörigheter och mätvärden |
| [#25](https://github.com/klasolsson81/stena-line-servicelogg/issues/25) Teknisk grund | Del B | API, databas och frontend som storyna byggs på |
| [#26](https://github.com/klasolsson81/stena-line-servicelogg/issues/26) Inloggning och behörighet | Del B | Varje roll ser bara sin egen data |
| [#12](https://github.com/klasolsson81/stena-line-servicelogg/issues/12) Leverans och drift | Del B | Varje ändring byggs, testas och driftsätts automatiskt |
| [#27](https://github.com/klasolsson81/stena-line-servicelogg/issues/27) Uppföljning och överlämning | Del B | Mätvärden, säkerhetsgenomgång, reflektion och demo |

Produktens epics är [#71](https://github.com/klasolsson81/stena-line-servicelogg/issues/71) E1 Logga och hantera
serviceproblem, [#72](https://github.com/klasolsson81/stena-line-servicelogg/issues/72) E2 Överlämning och stängning
av problem och [#73](https://github.com/klasolsson81/stena-line-servicelogg/issues/73) E3 Analys, arkiv och
passagerarmeddelanden. De har user stories och missbruksberättelser som sub-issues
([#7](https://github.com/klasolsson81/stena-line-servicelogg/issues/7)) och byggdes i Del B. Leveranserna samlas i
[#11](https://github.com/klasolsson81/stena-line-servicelogg/issues/11) (förstudien) och
[#20](https://github.com/klasolsson81/stena-line-servicelogg/issues/20) (version 1.0).

| Datum | Händelse |
|---|---|
| Mån 30 nov | Förstudien börjar |
| Ons 2 dec | Sista dag för frågor till kunden |
| Tor 3 dec | Kunden svarar skriftligt |
| Fre 4 dec | Frågestund med kunden, med följdfrågor |
| Sön 6 dec | Förstudien levereras |
| Mån 7 dec | Besked om förstudien. Byggfasen börjar |
| Sön 13 dec | Lösningen levereras: driftsatt, taggad `v1.0` och med demovideo |

Kunden svarade i tråden 7 december, och följdfrågorna KF-11–KF-14 ställdes och besvarades samma dag. Förstudien blev
därför klar 7 december.

Hur en issue blir en mergad ändring står i [CONTRIBUTING.md](CONTRIBUTING.md).

## Spårbarhet

Varje user story ska gå att följa från kundens svar till en mergad PR. Id:na nedan används i dokumenten, i issues
och i testerna.

```mermaid
flowchart LR
    KF["Kundfråga och svar<br/>KF-n"] --> UC["Use case<br/>UC-n"]
    UC --> US["User story<br/>US-e.n"]
    US --> V["Vy i prototypen<br/>V-n"]
    US --> AK["Acceptanskriterium<br/>AK-e.n.k"]
    US --> I["Issue i<br/>GitHub Project"]
    AK --> T["Test<br/>Trait Krav eller Abuse"]
    MB["Missbruksberättelse<br/>MB-n.k"] --> T
    T --> PR["Mergad PR"]
    I --> PR
```

| Id | Vad | Exempel |
|---|---|---|
| `KF-<n>` | Kundfråga | KF-3 |
| `<datum> <nr>` | Svar i tråden på en annan frågelista: frågelistans datum och frågans nummer, se Källa i 02 Kundfrågor | 30 nov 5 |
| `E<n>` | Produktens epic | E2 |
| `US-<epic>.<n>` | User story | US-2.3 |
| `AK-<epic>.<n>.<k>` | Acceptanskriterium, blir `[Trait("Krav", "AK-2.3.1")]` i testet | AK-2.3.1 |
| `MB-<n>` / `MB-<n>.<k>` | Missbruksberättelse och dess kriterium, blir `[Trait("Abuse", "MB-1.1")]` i testet | MB-1.1 |
| `UC-<n>` | Use case | UC-2 |
| `UC-<n>.H` / `UC-<n>.A<k>` / `UC-<n>.F<k>` | Huvudflöde, alternativt flöde och felflöde i ett use case. Spårbarheten anges på den här nivån | UC-2.F3 |
| `V-<n>` | Vy i wireframes och prototyp | V-3 |
| `M-<n>` | Mätvärde | M-1 |

Hela kedjan per story står i [spårbarhetstabellen](docs/04-user-stories.md#spårbarhet).

## Teknik

Varje del byggdes i issuet som står i tabellen, och detaljerna beskrivs i den
[tekniska planen](docs/06-teknisk-plan.md).

| Del | Teknik | Issue |
|---|---|---|
| Backend | .NET 10 Web API i lager: controllers, services och repositories ovanpå EF Core. DTO:er, validering på servern, fel som ProblemDetails och `TimeProvider` för tid | [#37](https://github.com/klasolsson81/stena-line-servicelogg/issues/37) |
| Databas | PostgreSQL 17 och EF Core med migreringar, fylld med påhittad testdata | [#38](https://github.com/klasolsson81/stena-line-servicelogg/issues/38) |
| Frontend | React, Vite och TypeScript, med routing, en gemensam API-klient och laddnings- och feltillstånd | [#39](https://github.com/klasolsson81/stena-line-servicelogg/issues/39) |
| Inloggning | ASP.NET Core Identity, kortlivad JWT och roller | [#41](https://github.com/klasolsson81/stena-line-servicelogg/issues/41), [#42](https://github.com/klasolsson81/stena-line-servicelogg/issues/42), [#43](https://github.com/klasolsson81/stena-line-servicelogg/issues/43) |
| Tester | xUnit v3 med enhetstester och integrationstester mot API:t i minnet (`WebApplicationFactory`). Vitest och Testing Library i frontend | [#40](https://github.com/klasolsson81/stena-line-servicelogg/issues/40), [#39](https://github.com/klasolsson81/stena-line-servicelogg/issues/39) |
| CI | GitHub Actions på varje PR | [#13](https://github.com/klasolsson81/stena-line-servicelogg/issues/13) |
| Drift | En publik adress hos Render med hemligheter utanför repot, beskriven i [docs/drift.md](docs/drift.md). Docker compose och driftsättning direkt från GitHub Actions | [#47](https://github.com/klasolsson81/stena-line-servicelogg/issues/47), [#14](https://github.com/klasolsson81/stena-line-servicelogg/issues/14), [#15](https://github.com/klasolsson81/stena-line-servicelogg/issues/15) |

## Kvalitet och säkerhet

Sammanställningen visar på ett ställe hur lösningen håller. Varje siffra har datumet då den togs fram och en källa.
Hur varje del fungerar står i punkterna under tabellen.

| Vad | Resultat | Datum och källa |
|---|---|---|
| Enhetstester | 299, alla gröna | CI på `main` för `aa25314`, [körningen 49107960251](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49107960251) 13 dec 2026 12:11 UTC. Så körs de: [Köra testerna](#köra-testerna) |
| Integrationstester | 551, alla gröna, mot API:t i minnet och en egen PostgreSQL 17 i Testcontainers | Samma körning |
| Frontendtester | 370 i 20 filer, alla gröna, med Vitest och Testing Library | Samma körning, och `npm test` lokalt 13 dec 2026 |
| Missbrukstester | 124 testfall i backend märkta `[Trait("Abuse", …)]`, 13 enhetstester och 111 integrationstester, och 4 i frontenden med MB-id i namnet. Alla 20 kriterier i MB-1–MB-8 har minst ett test | `dotnet test --filter "Abuse~MB"` lokalt 13 dec 2026 på `aa25314`. Vilka tester som täcker varje kriterium står i [säkerhetsgranskningen](docs/sakerhet.md#missbruksberättelser-och-tester) |
| Tester per krav | Alla 39 acceptanskriterier, varav 29 i Must-storyna, har minst ett test märkt `[Trait("Krav", …)]` | Räknat per kriterium 13 dec 2026 på `aa25314` |
| ZAP baseline, passiv | Före lagningarna: API:t 0 hög, 0 medel, 1 låg och 1 information, webben 0, 0, 5 och 5. Efter: API:t 0, 0, 0 och 1, webben 0, 0, 5 och 5. Ingen regel gav FAIL, och larmen som är kvar är bedömda | Före 12 dec 2026 21:41–21:49 UTC och efter 13 dec 02:49–02:51 UTC, mot driften. [Före](docs/sakerhet.md#zap-baseline-före-lagningarna) och [efter](docs/sakerhet.md#zap-baseline-efter-lagningarna) |
| Sårbara paket | 0 före och 0 efter, enligt `dotnet list package --vulnerable --include-transitive`, `npm audit` och Dependabot | Före 12 dec 2026 och efter 13 dec 04:17 UTC, se [Verktygen](docs/sakerhet.md#verktygen) |
| CodeQL | 0 öppna larm före och efter | Före 12 dec 2026 och efter 13 dec 04:17 UTC, se [Verktygen](docs/sakerhet.md#verktygen) |
| Fynd i granskningen | F-1–F-5, alla lagade, var och en med ett test som var rött före lagningen | 12–13 dec 2026, se [Fynd](docs/sakerhet.md#fynd) |
| Hemligheter i historiken | `gitleaks detect`: inga läckor i 553 commits | 13 dec 2026 12:22 UTC på `aa25314` |
| M-1 | 37,5 % åtgärdade inom ett skift (målet är minst 80 %), och 75,0 % av Hög-problemen öppna över ett skift (målet är högst 5 %) | 12 dec 2026 21:15 UTC i driften, se [Mätvärden](#mätvärden) |
| M-2 | 28,0 % färre upprepade anmälningar på hela rutten (målet är minst 50 %) | Samma mätning |

Antalet tester gäller också taggen `v1.0`, eftersom ändringarna efter `aa25314` bara rör dokumentationen. CI kör alla
tester igen på varje push till `main`.

- **CI på varje PR** ([#13](https://github.com/klasolsson81/stena-line-servicelogg/issues/13)). Backend: restore,
  `dotnet format --verify-no-changes`, build och test. Frontend: `npm ci`, lint, Prettier, test och build. Rulesetet
  på `main` kräver gröna kontroller före merge.
- **Tester som spåras till krav** ([#40](https://github.com/klasolsson81/stena-line-servicelogg/issues/40)).
  Acceptanskriterier och missbruksberättelser blir tester, märkta `[Trait("Krav", "AK-…")]` och
  `[Trait("Abuse", "MB-…")]`, så att `dotnet test --filter "Krav=AK-1.2.1"` kör testerna för ett enskilt krav. Ett
  test ska ha varit rött innan det blev grönt, och det syns i commit-historiken, eller, för beteende som redan fanns,
  i PR:ens Hur testat (se [Tester](CONTRIBUTING.md#tester)).
- **Behörighet** ([#41](https://github.com/klasolsson81/stena-line-servicelogg/issues/41),
  [#42](https://github.com/klasolsson81/stena-line-servicelogg/issues/42)). Allt som inte uttryckligen är öppet
  kräver inloggning. Roll och dataavgränsning läses ur token, aldrig ur anropet. Saknad eller ogiltig token ger 401,
  fel roll ger 403 och annans data ger 404, så att svaret inte avslöjar att datan finns. Vad varje roll får göra och
  se står i [behörighetsmatrisen](docs/06-teknisk-plan.md#behörighetsmatris)
  ([#33](https://github.com/klasolsson81/stena-line-servicelogg/issues/33)). Integrationstesterna prövar 401, 403,
  404 och de lyckade fallen per roll, och [`scripts/sakerhetstest.ps1`](scripts/sakerhetstest.ps1) kör samma anrop
  med curl mot API:t. Skriptet är skrivet för PowerShell, och förväntad och faktisk statuskod per anrop står i
  [docs/sakerhet.md](docs/sakerhet.md).
- **Tokens och inloggningsförsök** ([#44](https://github.com/klasolsson81/stena-line-servicelogg/issues/44),
  [#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)). Refresh tokens roteras, och en
  återanvänd token återkallar hela kedjan. Inloggningen, förnyelsen och utloggningen har ett tak för antal anrop.
  - **Taket.** En klient får göra fem anrop per fönster på en minut mot `POST /api/auth/login`, `/refresh` och
    `/logout` tillsammans. Anrop över taket får 429 med `Retry-After`, antalet sekunder att vänta, och en
    ProblemDetails. Ett sådant anrop prövar inget lösenord och ger ingen token. Gränsen och fönstret står i
    `RateLimit:Auth` i `appsettings.json`. Fönstret är fast, så taket är fem anrop per minut i genomsnitt: vid
    gränsen mellan två fönster hinner en klient göra tio anrop på några sekunder. Mer i
    [den tekniska planen](docs/06-teknisk-plan.md#taket-för-antal-anrop).
  - **Skillnaden mot lockout.** Lockout skyddar ett konto: efter fem fel lösenord är kontot låst i fem minuter, vem som
    än försöker ([#41](https://github.com/klasolsson81/stena-line-servicelogg/issues/41)). Taket skyddar endpointen:
    den som prövar ett vanligt lösenord mot många konton, ett försök per konto, låser inget konto men stoppas av taket
    efter fem anrop. Skydden kompletterar varandra.
  - **Per klient.** Taket räknas på klientens adress, så att en enda klient inte kan stänga inloggningen för hela
    personalen. I driften är det Renders proxy som ansluter till API:t, inte klienten, så adressen läses från en
    header. Där läser API:t Cloudflares `CF-Connecting-IP`, som enligt Cloudflare har en enda adress
    (`ForwardedHeaders:ForwardedForHeaderName` i `appsettings.Production.json`). Att Cloudflare skriver över en
    `CF-Connecting-IP` som klienten själv skickar är ett antagande. I verifieringen i drift gav en egen header 403 och
    inget nytt tak, men anropen nådde troligen inte API:t
    ([säkerhetsgranskningen](docs/sakerhet.md#verifieringen-av-152-i-drift)), så det är inte prövat. En egen
    `X-Forwarded-For` påverkar då inget. Först lästes `X-Forwarded-For` med `ForwardLimit` 2, men granskningen i
    [#17](https://github.com/klasolsson81/stena-line-servicelogg/issues/17) visade att en klient då inte nådde taket i
    drift (F-5, lagat i #153). Efter lagningen visar ett test i drift att en mobil på ett annat nät inte delar datorns
    tak på den publika sidan. Att taken räknas på klientens adress följer av koden, konfigurationen och testerna, och
    ett eget tak per klient för inloggningen är inte prövat i drift. Två motiverade undantag kvarstår: orsaken före
    lagningen och en jämförelse av adressen API:t ser med testarens publika adress
    ([#152](https://github.com/klasolsson81/stena-line-servicelogg/issues/152),
    [säkerhetsgranskningen](docs/sakerhet.md#fynd)). Mer, och risken om
    API:t nås utan Cloudflare, i [den tekniska planen](docs/06-teknisk-plan.md#taket-för-antal-anrop).
    `ASPNETCORE_FORWARDEDHEADERS_ENABLED` får inte sättas: API:t stoppar vid start om den är `true`. Med `dotnet run`
    (Development) och i testerna läses `X-Forwarded-For`. Docker compose kör som Production och läser
    `CF-Connecting-IP` utan Cloudflare framför, så där kan en klient som sätter headern själv få ett nytt tak.
  - **Prova lokalt.** Med API:t igång ger loopen nedan 401 fem gånger och sedan 429. Den använder en e-post som inte
    finns, så inget konto låses. Den är skriven för PowerShell och använder `curl.exe`, eftersom `curl` i Windows
    PowerShell 5.1 är ett alias för `Invoke-WebRequest`. JSON skickas från en fil, så att skalet inte ändrar
    citattecknen.

    ```powershell
    $body = Join-Path $env:TEMP 'login.json'
    [IO.File]::WriteAllText($body, '{ "email": "ingen.alls@servicelogg.test", "password": "Fel-losenord-123" }')
    1..6 | ForEach-Object {
        curl.exe -s -o NUL -w "%{http_code}\n" -X POST http://localhost:5080/api/auth/login `
            -H "Content-Type: application/json" -d "@$body"
    }
    ```

    Med `-i` i stället för `-o NUL -w "%{http_code}\n"` visar curl också headern `Retry-After` och ProblemDetails.
    Taket gäller i en minut från det första anropet, sedan börjar räkningen om.
- **Säkerhetsgranskningen** ([#17](https://github.com/klasolsson81/stena-line-servicelogg/issues/17)). Den
  driftsatta appen och appen lokalt prövades med curl, före och efter lagningarna, och med ZAP baseline. Omfattningen,
  fynden, tabellerna och vilka tester som täcker varje missbruksberättelse står i [docs/sakerhet.md](docs/sakerhet.md).
  Skriptet `scripts/sakerhetstest.ps1` kör samma anrop igen. Säkerhetstester körs bara mot den egna appen, aldrig mot
  Stena Lines system.
- **Taket för den publika sidan** ([#57](https://github.com/klasolsson81/stena-line-servicelogg/issues/57)). Den
  publika sidan har ett eget tak: 300 anrop per minut och klient mot `GET /api/public/departures` och detaljen
  tillsammans, i `RateLimit:Public`. Taket är högt eftersom passagerarna ombord troligen delar fartygets adress.
  Klienten räknas på samma adress som för inloggningen, men räkningarna är skilda, och svaret över taket är detsamma:
  429 med `Retry-After`. Mer i [den tekniska planen](docs/06-teknisk-plan.md#taket-för-antal-anrop).
- **Hemligheter.** `dotnet user-secrets` lokalt, `.env` för docker compose, GitHub Secrets i Actions och
  miljövariabler i driften. Aldrig i repot och aldrig i en image.
- **Driftsättning** ([#15](https://github.com/klasolsson81/stena-line-servicelogg/issues/15)). När CI har blivit grön
  för en push till `main` anropar workflowet [`deploy.yml`](.github/workflows/deploy.yml) Renders deploy hooks för API:t
  och frontenden, med commiten som CI testade. En körning efter röd CI, efter en PR eller efter en annan branch hoppar
  över driftsättningen. Hooks ligger som GitHub Secrets (`RENDER_DEPLOY_HOOK_API` och `RENDER_DEPLOY_HOOK_WEB`), och
  automatisk driftsättning vid push är avstängd hos Render, så att inget når driften utan grön CI. En ändring som
  bara rör dokumentation ger också grön CI och driftsätter samma kod igen. Hur driften är uppsatt står i
  [docs/drift.md](docs/drift.md).
- **Bevakning av repot** ([#46](https://github.com/klasolsson81/stena-line-servicelogg/issues/46)). Sårbara
  beroenden, läckta nycklar och kända sårbarhetsmönster i koden upptäcks automatiskt, inte först vid en granskning.
  - **Dependabot alerts** larmar på fliken Security and quality när ett beroende har en känd sårbarhet. Larmen
    täcker npm-paketen i `frontend/`, även de transitiva via `package-lock.json`, de direkta NuGet-paketen i
    `backend/` och actions i workflowerna. **Dependabot security updates** öppnar då en PR som lyfter beroendet till
    en version där sårbarheten är lagad.
  - **NuGetAudit** kontrollerar alla NuGet-paket, även de transitiva, när `dotnet restore` löser upp paketen
    ([`backend/Directory.Build.props`](backend/Directory.Build.props)). Ett paket med hög eller kritisk
    allvarlighetsgrad stoppar restore och därmed CI, och lägre allvarlighetsgrad ger en varning. Kontrollen hämtar
    sårbarhetsdatan från nuget.org. Går den inte att hämta stoppar restore i CI (NU1900), eftersom kontrollen annars
    skulle släppa igenom alla paket. Lokalt är det en varning, så att det går att bygga offline.
  - En restore utan ändringar visar de tidigare varningarna utan att hämta nya larm, och backendjobbet i CI körs bara
    när `backend/` ändras och vid push till `main`. Ett nytt larm på ett transitivt paket syns alltså först i nästa
    sådan körning, och kan då stoppa en backend-PR som inte rör paketet.
  - **Runtimen i API:ts image** kontrolleras inte av NuGetAudit, som bara ser paketen. Därför låses imagen i
    [`backend/Dockerfile`](backend/Dockerfile) till en patchversion av ASP.NET Core utan kända sårbarheter med hög
    allvarlighetsgrad, och Dependabot föreslår nästa patch.
  - **Dependabot version updates** ([`.github/dependabot.yml`](.github/dependabot.yml)) föreslår nya versioner av
    NuGet-paketen i `backend/`, npm-paketen i `frontend/`, basimagerna i de två `Dockerfile` och actions i
    `.github/workflows/` en gång i veckan.
    Minor- och patchuppdateringar samlas i en PR per ekosystem, och majoruppdateringar kommer var för sig. Hur
    PR:erna hanteras står i [CONTRIBUTING](CONTRIBUTING.md#dependabots-prer).
  - **Secret scanning** larmar när en nyckel av en känd typ, till exempel en token till GitHub eller en nyckel till
    Azure, finns i repot eller i historiken. **Push protection** stoppar en push med de flesta av de nyckeltyperna
    innan den når GitHub, eftersom en nyckel som har nått historiken finns kvar där även om den tas bort i nästa
    commit. Den som pushar kan gå förbi spärren med en motivering, och då blir det ett larm. En connection string
    eller ett vanligt lösenord känns inte igen.
  - **CodeQL** (default setup) letar efter kända sårbarhetsmönster, till exempel SQL-injektion och XSS, i C#,
    JavaScript/TypeScript och workflowerna i GitHub Actions. Den analyserar varje PR mot `main` från en branch i
    repot (inte från forkar), varje push till `main` och en gång i veckan. Fynden visas i PR:en och på fliken
    Security and quality.
  - **Tröskeln:** ett code scanning-fynd med hög eller kritisk allvarlighetsgrad på rader som PR:en ändrar stoppar
    PR:en, genom regeln för code scanning i rulesetet på `main`. Fynd med lägre allvarlighetsgrad rapporteras utan
    att stoppa. NuGetAudit har samma tröskel för allvarlighetsgraden, men granskar hela paketgrafen och inte bara det
    PR:en ändrar. Om varje fynd stoppade bygget, oavsett allvar, skulle varningarna börja ignoreras.
  - Beroendena kan också kontrolleras lokalt med `dotnet list package --vulnerable --include-transitive` i
    `backend/` och `npm audit` i `frontend/`.
- **Mätvärden** ([#16](https://github.com/klasolsson81/stena-line-servicelogg/issues/16)). De två mätvärdena från
  den tekniska planen är mätta i den driftsatta appen, se [Mätvärden](#mätvärden).

## Mätvärden

De två mätvärdena kommer från förstudien ([#34](https://github.com/klasolsson81/stena-line-servicelogg/issues/34),
[Mätvärden](docs/06-teknisk-plan.md#mätvärden)) och mäter kundnytta: om lösningen hjälper kunden, inte bara om systemet
fungerar. Appen räknar fram dem själv ur de problem den lagrar, i `GET /api/metrics`, som bara Ruttansvarig når.
Mätningen och hur den upprepas står i [docs/matning.md](docs/matning.md).

| | Krav (nuläge, mål, tidsram) | Metod | Uppmätt | Målet nås? |
|---|---|---|---|---|
| **M-1** Problem som åtgärdas inom ett skift | Nuläge: ingen data än. Mål: minst 80 % åtgärdade inom ett skift, och högst 5 % av Hög-problemen öppna över ett skift. Tidsram: baslinje efter 7 dagars drift, utvärdering efter 30 och 60 dagar | `GET /api/metrics`: åtgärdade inom skiftet delat med alla problem som registrerats de senaste 30 dygnen, och Hög-problem öppna över ett skift delat med alla Hög-problem | 15 av 40 = **37,5 %** åtgärdade inom ett skift, och 6 av 8 = **75,0 %** Hög-problem öppna över ett skift | Nej, i inget av fallen |
| **M-2** Återkommande problemkombinationer per fartyg | Nuläge: ingen data än. Mål: minst 50 % färre upprepade anmälningar efter en åtgärd. Tidsram: baslinje efter 30 dagars drift, utvärdering efter 60 och 90 dagar | `GET /api/metrics`: förekomsterna av de kombinationer av kategori och plats som anmäldes minst två gånger under de 30 dygnen före, jämförda med samma kombinationer de senaste 30 dygnen, per fartyg och för rutten | Hela rutten: 25 före, 18 nu = **28,0 %** minskning. M/S Nordvind 28,0 %, M/S Sydvind **ingen data än** | Nej |

**Miljö.** Den driftsatta appen på Render (`https://servicelogg-demo-api.onrender.com`, commit `2aecfb2`), 12 december
2026 klockan 21:15 UTC, körd från en Windows 11-dator med [`scripts/mata.ps1`](scripts/mata.ps1) som Ruttansvarig (Eva
Nyman, ett påhittat konto). Perioden var 12 november 21:15 till 12 december 21:15 UTC, och för M-2 också de 30 dygnen
före, från 13 oktober. Datan är påhittad.

**Vad siffrorna betyder.** De visar att mätmetoden
fungerar i driften och att den skiljer "ingen data än" från 0 %. De säger inte att lösningen misslyckas. Demodatan är
skapad för att ge mätningen något att räkna på, så målen bedöms först i skarp drift. M-2 mäter här skillnaden mellan två
perioder och inte effekten av en åtgärd, eftersom ingen åtgärd har beställts i demodatan. Hela rutten är lika med M/S
Nordvind, eftersom M/S Sydvind saknar förekomster före perioden. 13 av de 40 problemen var öppna vid mätningen, och tre
av dem hade ett skift som inte var slut, så att det inte gick att avgöra dem än. De räknas ändå i nämnaren, så att
"åtgärdade inom ett skift" är försiktig. Problemet i Hytt 5104 lades in i driften samma kväll av den Claude-session som
leder bygget, med det påhittade seedkontot Malin Lind, för att kontrollera att det går att skriva i driften efter
driftsättningen. Det är inget en riktig person har rapporterat. Det finns kvar och är med i mätningen. Utan det är
siffran 15 av 39 = 38,5 %.

**Hur siffrorna följs upp efter leveransen.** Planen från #34, oförändrad:

| Mått | Hur | När | Med vem |
|---|---|---|---|
| M-1 | `GET /api/metrics` i produktionsmiljön | Vid leveransredovisningen, därefter var 14:e dag | Ruttansvarig och skiftledare, för att se om bemanning eller överlämningsrutiner behöver justeras |
| M-2 | `GET /api/metrics` i produktionsmiljön, jämförd med topp fem-listan | Vid leveransredovisningen, därefter varje månad | Ruttansvarig, i samband med driftgenomgång och beställning av landunderhåll (KF-4) |

Mätningen kan upprepas när som helst med `.\scripts\mata.ps1`, eller mot en lokal app med `-BaseUrl`.

## Repots struktur

```text
stena-line-servicelogg/
├── .github/
│   ├── ISSUE_TEMPLATE/          # epic, user story, missbruksberättelse och task
│   ├── dependabot.yml           # veckovisa uppdateringar av NuGet, npm, basimagerna och actions
│   ├── pull_request_template.md
│   └── workflows/               # CI på varje PR, driftsättning efter grön CI och keep-awake
├── backend/                     # .NET 10 Web API och dess Dockerfile
├── docs/
│   ├── 01-foretaget.md
│   ├── 02-kundfragor.md
│   ├── 03-use-cases.md
│   ├── 04-user-stories.md
│   ├── 05-design/               # skisser, wireframes och den klickbara prototypen
│   ├── 06-teknisk-plan.md
│   ├── ai-logg.md
│   ├── demovideo.md             # hur demovideon gjordes, med AI-märkning och krediter
│   ├── drift.md                 # driften hos Render: tjänster, hemligheter och steg
│   ├── hotmodell.md
│   ├── matning.md
│   ├── reflektion.md            # designbesluten, kundsvarens påverkan och avvägningarna
│   ├── sakerhet.md              # säkerhetstesterna och deras resultat
│   └── board/                   # skärmdumpar av GitHub Project
├── frontend/                    # React, Vite och TypeScript, och dess Dockerfile
├── scripts/                     # säkerhetstestet med curl och mätningen, för PowerShell
├── .env.example                 # mall för .env, som docker compose läser
├── render.yaml                  # Blueprint för driften hos Render
├── CLAUDE.md                    # regler för AI-assistenten i repot
├── compose.yaml                 # databasen, API:t och frontenden
├── CONTRIBUTING.md              # arbetsflöde från issue till main
└── README.md
```

## Kom igång

Appen finns driftsatt på [servicelogg-demo-web.onrender.com](https://servicelogg-demo-web.onrender.com), med
påhittad data och [testkontona](#testkonton) nedan. Första anropet kan ta upp till en minut om API:t sover, se
[Gratisnivåns gränser](docs/drift.md#gratisnivåns-gränser).

Lokalt startar hela lösningen med [docker compose](#hela-lösningen-med-docker-compose), utan .NET och Node. För
utveckling startas [databasen och API:t](#databasen) och [frontenden](#starta-frontenden-lokalt) var för sig, och mer
om API:t står i [CONTRIBUTING](CONTRIBUTING.md#köra-apit-lokalt). Hur testerna körs står i
[Köra testerna](#köra-testerna), och hur man arbetar i repot, från issue till mergad PR, i
[CONTRIBUTING.md](CONTRIBUTING.md).

### Testkonton

Alla konton har samma påhittade lösenord, `Servicelogg-Demo-2026`, lokalt och i den driftsatta appen. Det gäller bara
testdatan och är ingen hemlighet. Databasen har bara lösenordets hash, och lösenordet står i
[`SeedAccounts.cs`](backend/src/Servicelogg.Api/Data/Seed/SeedAccounts.cs).

| Roll | Konto | Enhet |
|---|---|---|
| Personal ombord | `malin.lind@servicelogg.test` | M/S Nordvind |
| Skiftledare ombord | `henrik.berg@servicelogg.test` | M/S Nordvind |
| Personal i terminal | `patrik.holm@servicelogg.test` | Terminal Göteborg |
| Skiftledare i terminal | `karin.sjo@servicelogg.test` | Terminal Göteborg |
| Ruttansvarig | `eva.nyman@servicelogg.test` | Hela rutten |
| Passagerare | Ingen inloggning. Den publika avgångssidan finns på `/departures` | |

Seeden har minst ett konto per roll och enhet, och alla står i [den tekniska planen](docs/06-teknisk-plan.md#databasen).
Vad varje roll får göra och se står i [behörighetsmatrisen](docs/06-teknisk-plan.md#behörighetsmatris). Efter fem fel
lösenord är kontot låst i fem minuter, och samma klient får 429 på sjätte inloggningsförsöket i samma fönster på en
minut, se [Inloggningen](#inloggningen).

### Hela lösningen med docker compose

Kräver bara Docker med Compose v2, till exempel Docker Desktop. API:t och frontenden byggs från sina egna
`Dockerfile`, och databasen är PostgreSQL 17. Från en tom klon:

1. Skapa `.env` från mallen och fyll i de två värdena, som är tomma i mallen. `.env` committas inte.

   ```bash
   cp .env.example .env
   openssl rand -hex 24      # ett lösenord till POSTGRES_PASSWORD
   openssl rand -base64 48   # en nyckel till Jwt__Key
   ```

   På Windows finns `openssl` i Git Bash. Saknas ett värde stoppar `docker compose` och säger vilket, till exempel
   `required variable Jwt__Key is missing a value`.

2. Bygg och starta.

   ```bash
   docker compose up --build
   ```

3. Öppna `http://localhost:8080` och logga in med ett av [testkontona](#testkonton), till exempel
   `malin.lind@servicelogg.test` med lösenordet `Servicelogg-Demo-2026`.

| Tjänst | Adress | Byggs från |
|---|---|---|
| `frontend` | `http://localhost:8080` | [`frontend/Dockerfile`](frontend/Dockerfile): Vite bygger appen, och nginx serverar den |
| `api` | `http://localhost:8081`, till exempel `/health` | [`backend/Dockerfile`](backend/Dockerfile) |
| `db` | `localhost:5432` | `postgres:17` |

- **Ordningen.** API:t startar när databasen svarar på sin healthcheck. Det kör migreringarna och seeden innan det tar
  emot anrop, så den påhittade datan finns när API:t svarar.
- **Portarna** är bara öppna på `127.0.0.1`, inte mot nätverket. De skiljer sig från utvecklingsportarna 5173 och
  5080, så compose och `npm run dev` eller `dotnet run` krockar inte.
- **API-adressen.** Vite skriver in `VITE_API_URL` (`http://localhost:8081`) i frontenden när imagen byggs, och CORS i
  API:t (`Frontend__Origin`) släpper bara igenom `http://localhost:8080`. Öppna därför appen på `localhost`, inte på
  `127.0.0.1`.
- **Miljön.** API:t körs i Production, som i driften, så OpenAPI-dokumentet finns inte.
- **Lösenordet** sätts när databasen skapas första gången. Byts det i `.env` efteråt når API:t inte databasen förrän
  volymen är borttagen med `docker compose down -v`.

```bash
docker compose up -d --build   # startar i bakgrunden
docker compose logs -f api     # visar API:ts logg
docker compose down            # stoppar, och databasen finns kvar i volymen
docker compose down -v         # stoppar och tar bort databasen
```

### Databasen

Kräver Docker och .NET 10 SDK. Databasen är PostgreSQL 17 i tjänsten `db` i [`compose.yaml`](compose.yaml), med
porten bara på `127.0.0.1`. Från en tom klon:

1. Skapa `.env` från mallen och fyll i värdena, som i
   [Hela lösningen med docker compose](#hela-lösningen-med-docker-compose). `.env` committas inte. Compose kräver
   båda värdena, också när bara `db` startas.

   ```bash
   cp .env.example .env
   ```

2. Starta databasen.

   ```bash
   docker compose up -d db
   ```

3. Spara connection string i user-secrets, med samma lösenord som i `.env`. Den hamnar utanför repot.

   ```bash
   cd backend
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Port=5432;Database=servicelogg;Username=servicelogg;Password=<lösenordet i .env>" --project src/Servicelogg.Api
   ```

4. Spara en signeringsnyckel för JWT i user-secrets. API:t signerar inloggningens tokens med den och startar inte
   utan en nyckel på minst 32 byte. Nyckeln är hemlig: den hamnar utanför repot och skrivs aldrig i
   `appsettings.json` eller i koden. Se [Inloggningen](#inloggningen).

   ```bash
   dotnet user-secrets set "Jwt:Key" "<nyckel>" --project src/Servicelogg.Api
   ```

   Byt `<nyckel>` mot en slumpad nyckel på 64 tecken, som någon av raderna nedan skriver ut. Den första fungerar i
   Git Bash, macOS och Linux, den andra i PowerShell.

   ```bash
   openssl rand -base64 48
   ```

   ```powershell
   $bytes = New-Object byte[] 48; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes); [Convert]::ToBase64String($bytes)
   ```

5. Starta API:t. Det kör migreringarna och seeden innan det tar emot anrop, så tabellerna och den påhittade datan
   finns när API:t svarar.

   ```bash
   dotnet run --project src/Servicelogg.Api
   ```

Vid första starten loggar EF Core ett fel när det letar efter tabellen `__EFMigrationsHistory`, innan migreringen har
skapat den. Det är väntat. Seeden lägger till avgångar för nu − 400 till nu + 90 dygn vid varje start. Problem,
anteckningar och avgångsmeddelanden seedas en gång, relativt tiden vid första starten, och åldras sedan. Vad seeden
innehåller står i [den tekniska planen](docs/06-teknisk-plan.md#databasen).

**Färsk demodata.** Inställningen `Seed:ResetDemoData` är av som standard. Värdet är `true` eller `false`, och ett annat
värde, till exempel `1` eller `yes`, stoppar starten med `InvalidOperationException` innan API:t tar emot anrop. När den
är på tar API:t vid start bort alla problem, överlämningsanteckningar och avgångsmeddelanden och seedar dem igen, räknat
från nu. Avgångar, enheter, användare och roller tas inte bort, och API:t loggar en varning med tiden. Lokalt slås den
på för en enda start:

```bash
dotnet run --project src/Servicelogg.Api -- --Seed:ResetDemoData=true
```

I Render slås den på med miljövariabeln `Seed__ResetDemoData=true` före inspelningen av demon och stängs av efteråt,
eftersom varje start med flaggan på också tar bort de problem, anteckningar och meddelanden som användarna har skapat.
Vill du börja om helt tar du bort databasens volym med `docker compose down -v` och gör om steg 2 och 5.

**Efter en schemaändring**, alltså en ny eller ändrad entitet eller konfiguration, skapas en migrering i `backend/`:

```bash
dotnet tool restore
dotnet ef migrations add <Namn> --project src/Servicelogg.Api --output-dir Data/Migrations
dotnet format --include-generated
```

`dotnet tool restore` installerar `dotnet-ef` i den version som står i `backend/.config/dotnet-tools.json`. `dotnet ef`
läser connection string från user-secrets. `dotnet format` ger migreringen samma format som resten av koden, eftersom CI
kontrollerar det. Med `--include-generated` formateras även de genererade filerna (`*.Designer.cs` och
`AppDbContextModelSnapshot.cs`), som annars behåller en BOM från `dotnet ef`. Migreringen committas tillsammans med
ändringen och körs nästa gång API:t startar. Saknas en migrering för en ändring i modellen startar inte API:t.

### Inloggningen

Varje användare loggar in med e-post och lösenord, och API:t svarar med en signerad access token som gäller i 15
minuter ([#41](https://github.com/klasolsson81/stena-line-servicelogg/issues/41)) och en refresh token
([#44](https://github.com/klasolsson81/stena-line-servicelogg/issues/44)).

```bash
curl -X POST http://localhost:5080/api/auth/login -H "Content-Type: application/json" \
  -d '{ "email": "malin.lind@servicelogg.test", "password": "Servicelogg-Demo-2026" }'
```

Porten 5080 gäller `dotnet run`. Med docker compose lyssnar API:t på `http://localhost:8081`.

```json
{ "accessToken": "eyJhbGciOiJIUzI1NiIs…", "expiresAt": "2026-12-10T08:15:00+00:00", "refreshToken": "…" }
```

- **Testkontona** står i [Testkonton](#testkonton). Alla har samma påhittade lösenord, `SeedAccounts.Password` i
  [`SeedAccounts.cs`](backend/src/Servicelogg.Api/Data/Seed/SeedAccounts.cs).
- **Tokenen** innehåller `sub` (användarens id), `role` och enheten som `unit_type` (`Ship` eller `Terminal`) och
  `unit_id`, och dessutom `iss`, `aud`, `exp`, `nbf` och `iat`. Ruttansvarig har ingen enhet. Tokenen har inget namn
  och ingen e-post, eftersom den bara är signerad och inte krypterad och kan läsas av den som har den.
- **Fel e-post och fel lösenord** ger samma 401 med samma meddelande. Efter fem misslyckade försök är kontot låst i
  fem minuter, och då ger även rätt lösenord samma 401. Samma klient får dessutom 429 från taket på sjätte anropet i
  samma fönster, innan lösenordet prövas. Inloggningarna för en e-post prövas en i taget, så en
  inloggning som kommer medan en annan för samma e-post pågår får också 401 och kan försöka igen.
- **Refresh token.** `POST /api/auth/refresh` med `{ "refreshToken": "…" }` ger ett nytt par, och anropet behöver
  ingen access token. `POST /api/auth/logout` med samma body avslutar inloggningen och svarar 204. Varje refresh
  token fungerar en gång. Används den igen återkallas hela kedjan från inloggningen, och kedjan gäller högst 7 dagar
  från inloggningen (`RefreshToken:Lifetime` i `appsettings.json`). Frontenden förnyar access token med refresh token
  när API:t svarar 401
  ([#114](https://github.com/klasolsson81/stena-line-servicelogg/issues/114)), så att det som skrivits inte
  försvinner, och skickar den till logout vid Logga ut, så att kedjan återkallas. Mer i
  [den tekniska planen](docs/06-teknisk-plan.md#refresh-token-och-utloggning).
- **Signeringsnyckeln** (`Jwt:Key`) ligger i user-secrets lokalt (steg 4 under [Databasen](#databasen)) och i
  miljövariabeln `Jwt__Key` i driften. Utan en nyckel på minst 32 byte stoppar API:t innan det rör databasen. Byts
  nyckeln slutar alla tokens som är signerade med den gamla att gälla. `Jwt:Issuer` och `Jwt:Audience` är inga
  hemligheter och ligger i `appsettings.json`. Testerna slumpar en egen nyckel för varje körning, så de behöver inga
  user-secrets.

### Starta frontenden lokalt

Kräver Node.js 22, version 22.22.2 eller senare, som i [`frontend/.nvmrc`](frontend/.nvmrc). Frontenden körs på
`http://localhost:5173`, samma adress som `Frontend:Origin` i API:t, så att CORS släpper igenom anropen.
`VITE_API_URL` i `frontend/.env` pekar ut API:t, som körs på `http://localhost:5080`. Saknas variabeln står det i
webbläsarens konsol.

```bash
cd frontend
npm ci
cp .env.example .env
npm run dev
```

Är port 5173 upptagen stoppar Vite i stället för att välja en annan port, som CORS skulle stoppa.

| Kommando | Gör |
|---|---|
| `npm run dev` | Startar utvecklingsservern på `http://localhost:5173` |
| `npm test` | Kör testerna med Vitest och Testing Library |
| `npm run lint` | Kontrollerar koden med ESLint |
| `npm run format:check` | Kontrollerar formateringen med Prettier. `npm run format` rättar den |
| `npm run build` | Typkontrollerar och bygger produktionsversionen i `frontend/dist/` |

### Köra testerna

Backendens tester kräver .NET 10 SDK och Docker. Integrationstesterna startar en egen PostgreSQL-container med
Testcontainers och tar bort den efteråt, så databasen i `compose.yaml` och user-secrets behövs inte. Kommandona körs i
`backend/`.

```bash
dotnet test                                   # alla tester
dotnet test tests/Servicelogg.UnitTests       # bara enhetstesterna, utan Docker
dotnet test --filter "Krav=AK-x.y.z"          # testerna för ett acceptanskriterium, till exempel AK-2.3.2
dotnet test --filter "Abuse=MB-n.k"           # testerna för en missbruksberättelse, till exempel MB-1.1
```

Filtret körs i båda testprojekten, och ett projekt utan träff skriver `No test matches the given testcase filter`,
också när det andra projektet har träffar. Ett filter som inte träffar något test alls avslutas ändå med 0, som om
allt var grönt. Kontrollera därför antalet, så att ett felstavat id inte ser ut som ett godkänt krav:

- **I en terminal** står `Test summary: total: n; failed: 0; …` sist. Utan träff är n 0.
- **När utdata går till en fil, och i CI,** skriver varje projekt med träffar en rad
  `Passed!  - Failed: 0, Passed: n, … Total: n`. Utan träff finns ingen sådan rad.

n ska stämma med antalet tester som är märkta med kravet.

Frontendens tester körs med `npm test` i `frontend/`. Reglerna för testerna, och hur ett test skrivs, står i
[CONTRIBUTING](CONTRIBUTING.md#tester).

## AI i arbetet

Repot, GitHub Project, backlogen, mallarna och dokumentationen av arbetssättet är framtagna med Claude Code, under
reglerna i [CLAUDE.md](CLAUDE.md). Det är också den tekniska planens domänmodell, arkitektur, endpointlista och
behörighetsmatris, hotmodellen, skisserna, wireframes och den klickbara prototypen, som AI tog fram på min begäran för
att hålla tempot i förstudien. Jag har granskat dem och avgjort frågorna där underlaget inte räckte. Analysen av
kunden, personas, kundfrågorna, use cases och user stories, och mätvärdena, är mitt eget arbete: där fick AI
strukturera, granska och ställa motfrågor, men inte skriva innehållet. Varje tillfälle loggas i
[`docs/ai-logg.md`](docs/ai-logg.md) med vad AI användes till och vad jag ändrade eller valde bort.

I byggfasen gäller uppgiftens regel: analysen av kunden och kundfrågorna är mina egna, och allt annat får skrivas
med AI. AI skriver kod, tester och workflows på min begäran, och jag granskar varje ändring i PR:en innan den mergas.
Jag ska kunna förklara allt som lämnas in, eftersom Inlämningsuppgift 3 är en kodintervju.

## Författare

**Klas Olsson** · .NET-student vid NBI/Handelsakademin, Göteborg · [GitHub @klasolsson81](https://github.com/klasolsson81)
