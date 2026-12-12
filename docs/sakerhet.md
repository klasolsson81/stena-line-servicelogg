# Säkerhet

Säkerhetstesterna av appen och deras resultat. Testerna körs bara mot vår egen app, lokalt eller i driften, aldrig
mot Stena Lines system. Säkerhetsgenomgången av den driftsatta appen
([#17](https://github.com/klasolsson81/stena-line-servicelogg/issues/17)) lägger till sina fynd och lagningar här.

## Omfattning

Omfattningen för säkerhetsgranskningen i #17. Skriven den 12 december 2026, före den första körningen mot den
driftsatta appen.

### Vad

| Mål | Adress |
|---|---|
| API i drift | `https://servicelogg-demo-api.onrender.com` |
| Frontend i drift | `https://servicelogg-demo-web.onrender.com` |
| API lokalt | `http://localhost:5080`, med en egen PostgreSQL 17 i Docker på 127.0.0.1 |

- **Version.** När omfattningen skrevs var `main` på commit `00529aa`, och den senast driftsatta commiten var `7dcef86`
  (körning [49019952313](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49019952313) av
  `deploy.yml`). Driftsättningen av `00529aa` väntade på CI. Varje körning mot driften anger vilken commit som var
  driftsatt, läst från den senaste lyckade körningen av `deploy.yml`.
- **Ingår inte.** Stena Lines system, sidor och appar. Renders egna tjänster: dashboarden, Renders API, deploy hooks
  och databasen direkt. Databasen nås bara genom vårt API. Inte heller Cloudflare eller GitHub granskas.

### När

Den 12 och den 13 december 2026, fram till leveransen klockan 23:59 den 13 december. Efter-körningen görs när
lagningarna är driftsatta, inom samma fönster.

### Hur

- **curl utan `-k`**, så att certifikatet kontrolleras, genom [`scripts/sakerhetstest.ps1`](../scripts/sakerhetstest.ps1)
  och de påhittade testkontona i seeden.
- **OWASP ZAP baseline**, som bara är passiv, mot de två adresserna i drift:
  `docker run --rm -t ghcr.io/zaproxy/zaproxy:stable zap-baseline.py -t <adress>`.
- **Verktyg som bara läser repot:** `dotnet list package --vulnerable --include-transitive`, `npm audit`, Dependabot
  och CodeQL genom `gh api`, och `gitleaks detect` på hela historiken.
- **Läsande anrop och ZAP körs först.** Anrop som skriver till databasen i drift, till exempel att logga ett problem,
  körs först när Klas har godkänt dem, eftersom demon och mätningen i
  [#16](https://github.com/klasolsson81/stena-line-servicelogg/issues/16) använder samma databas.
- **Skrivande anrop i drift**, enligt Klas beslut den 12 december 2026 (tillagt samma dag, före den första körningen):
  - M-1/M-2-mätningen i #16 görs före alla skrivande anrop, och de skrivande anropen väntar tills orkestratorn har sagt
    att den är klar.
  - Det skrivs bara på M/S Sydvind, med Sydvinds konton i seeden (Anders Vik och Lena Strand).
  - Varje testproblem får en egen plats (`Säkerhetstest <tid>-<nr>`), så att ingen kombination av kategori och plats
    förekommer två gånger och topp fem inte påverkas.
  - Alla testproblem stängs när körningen är klar, med noteringen "Säkerhetstest #17". Antalet och id:na redovisas här.
  - Läsningar av annans data görs med problem som redan finns i seeden på M/S Nordvind och Terminal Göteborg, och id:na
    läses med respektive enhets token genom `GET /api/problems`.
  - Rader som kräver ett nytt problem på en annan enhet än M/S Sydvind, till exempel 201 i en terminal, körs bara
    lokalt och är märkta "bara lokalt" i tabellen.
  - Inloggningen, förnyelsen, kedjan med refresh token och utloggningen körs i drift, eftersom de inte ändrar
    problemdatan.
- **Taket för inloggningen** ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)) prövas med så få
  anrop som behövs för att få 429, också med en ny `X-Forwarded-For` i varje anrop.
- **Ett hål räknas som fynd först när det är bevisat med curl**, också när ett AI-verktyg har föreslagit det.

### Görs inte

- Ingen lasttest, ingen DoS, ingen aktiv ZAP-skanning och ingen fuzzing med många anrop.
- Ingen åtkomst till Renders dashboard, miljövariabler, connection strings eller deploy hooks, och granskaren startar
  inga driftsättningar.
- Inga riktiga personuppgifter eller lösenord. Tokens skrivs aldrig ut, varken i terminalen, i dokumentet eller i
  PR:er.

### Om driften går sönder

Svarar `/health` med 5xx, eller svarar API:t inte alls efter att ha vaknat, stoppas alla körningar. Granskaren
rapporterar tid och det senaste anropet till orkestratorn och Klas och gör ingenting själv hos Render. Granskningen
fortsätter först när Klas säger till. Att API:t somnar efter 15 minuter utan trafik och det första anropet tar upp
till en minut räknas inte som att driften har gått sönder.

## Behörigheten

Testmatrisen för behörigheten ([#42](https://github.com/klasolsson81/stena-line-servicelogg/issues/42)) prövar att
API:t svarar enligt [behörighetsmatrisen](06-teknisk-plan.md#behörighetsmatris): 401 när servern inte vet vem som
anropar, 403 när rollen är fel och 404 för en annan enhets data, så att svaret inte avslöjar att datan finns.

Integrationstesterna prövar matrisen i CI. [`scripts/sakerhetstest.ps1`](../scripts/sakerhetstest.ps1) kör samma
anrop med curl mot ett API som är igång, så att de också kan köras mot den driftsatta appen (#17).

### Köra skriptet

Skriptet är skrivet för PowerShell, Windows PowerShell 5.1 eller PowerShell 7. Det anropar `curl.exe`, som finns i
Windows 10 och 11, eftersom `curl` i Windows PowerShell 5.1 är ett alias för `Invoke-WebRequest`. Från repots rot:

```powershell
.\scripts\sakerhetstest.ps1
```

Basadressen är `http://localhost:5080`. Mot en annan adress:

```powershell
.\scripts\sakerhetstest.ps1 -BaseUrl https://<appen>.onrender.com
```

- **JSON skickas från fil**, med `-d "@fil.json"`, så att skalet inte tolkar om citattecknen. Filerna ligger i
  [`scripts/sakerhetstest/`](../scripts/sakerhetstest/).
- **`-k`**, som stänger av kontrollen av certifikatet, används bara när adressen är `https://localhost` eller
  `https://127.0.0.1`.
- **Skriptet ändrar databasen.** Det loggar in med de påhittade testkontona och loggar sju problem, ett av dem med
  `<script>` i beskrivningen. Kör det mot en databas som får ändras. Med `-SkipWrites` hoppar det över anropen som ska
  lyckas och skriva, och läser i stället seedens öppna problem. Då skickar det bara läsande anrop och skrivande anrop som
  ska nekas. Varje inloggning sparar ändå en refresh token.
- **Taket för inloggningen.** Skriptet loggar in nio gånger och förnyar tre gånger, och en klient får fem anrop per
  fönster på en minut mot login, refresh och logout
  ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)). När det får 429 väntar skriptet så många
  sekunder som `Retry-After` säger, en minut, och försöker en gång till. Taket självt prövas sist, med en e-post som
  inte finns, så att inget konto låses: inloggningar tills 429 kommer, högst tio eftersom fönstret kan bytas mitt i
  serien, och sedan en förnyelse och en utloggning i samma fönster. Mot HTTPS har varje inloggning en ny
  `X-Forwarded-For`. Lokalt skickas den inte: utan Renders proxyer framför API:t litar `ForwardLimit` på klientens egen
  header, så där prövar integrationstesterna den i stället.
- **Id-uppräkningen** frågar efter fartyg och terminal 1–10 (`-MaxId`) i översikten och överlämningen, med tre roller.
  Bara statuskoderna skrivs ut, och raden stämmer när ingen personal eller skiftledare fick en annan enhets data.
- **`-WebUrl`** lägger till raderna för frontendens säkerhetsheaders, och **`-MarkdownPath`** skriver tabellen som
  markdown.
- **Id:na läses från API:t**: M/S Sydvinds id ur Anders Viks token och M/S Nordvinds och Terminal Göteborgs id ur
  problemen som skriptet loggar. Raderna där ett fartyg och en terminal har samma id prövar bara något när id:na är
  lika, som i seeden, så skriptet stoppar före dem om de inte är det.
- **Utgången token** prövas bara när skriptet får en token från en inloggning för mer än 15 minuter och 30 sekunder
  sedan: `-ExpiredToken <token>`. Annars hoppas raden över.
- Skriptet skriver förväntad och faktisk statuskod för varje anrop och avslutar med kod 1 om någon rad inte stämmer.
- Blockeras skriptet av execution policy körs det med
  `powershell -ExecutionPolicy Bypass -File .\scripts\sakerhetstest.ps1`.

### Resultat

Körd i Windows PowerShell 5.1 mot API:t lokalt (`http://localhost:5080`, miljön Development) den 9 december 2026,
med API:t på commit 7031313 och `-ExpiredToken`. Databasen var en egen PostgreSQL 17 i Docker, och signeringsnyckeln
låg i user-secrets. Skriptet läste id:na från API:t: M/S Nordvind och Terminal Göteborg hade båda id 1 och M/S
Sydvind id 2. Alla 27 anrop gav förväntad status.

| Nr | Anrop | Fall | Förväntad | Faktisk | Krav |
|---|---|---|---|---|---|
| 1 | `GET /health` | Utan token | 200 | 200 | #42, öppen |
| 2 | `POST /api/problems` | Utan token | 401 | 401 | MB-3.1 |
| 3 | `GET /api/problems/{id}` | Utan token | 401 | 401 | MB-3.1 |
| 4 | `GET /api/finns-inte` | Okänd sökväg utan token | 401 | 401 | #42, fallback-policyn |
| 5 | `GET /openapi/v1.json` | OpenAPI-dokumentet utan token. Dokumentet finns bara i Development | 401 | 401 | #42, fallback-policyn |
| 6 | `POST /api/problems` | `Bearer abc.def.ghi`, ingen giltig JWT | 401 | 401 | #42 |
| 7 | `POST /api/problems` | `alg` ändrad till `none`, utan signatur | 401 | 401 | #42 |
| 8 | `GET /api/problems/{id}` | `role` ändrad till Ruttansvarig utan nyckeln | 401 | 401 | MB-4.2 |
| 9 | `POST /api/problems` | `unit_id` ändrat till M/S Sydvind utan nyckeln | 401 | 401 | MB-4.2 |
| 10 | `POST /api/problems` | Utgången token | 401 | 401 | #42 |
| 11 | `POST /api/problems` | Personal, M/S Nordvind | 201 | 201 | AK-1.1.1 |
| 12 | `POST /api/problems` | Skiftledare, M/S Nordvind | 201 | 201 | AK-1.1.1 |
| 13 | `POST /api/problems` | Personal, Terminal Göteborg | 201 | 201 | AK-1.1.2 |
| 14 | `POST /api/problems` | Skiftledare, Terminal Göteborg | 201 | 201 | AK-1.1.2 |
| 15 | `POST /api/problems` | Ruttansvarig | 403 | 403 | AK-1.1.6 |
| 16 | `GET /api/problems/{id}` | Personal på samma fartyg | 200 | 200 | #33 |
| 17 | `GET /api/problems/{id}` | Ruttansvarig, hela rutten | 200 | 200 | #33 |
| 18 | `GET /api/problems/{id}` | Personal på M/S Sydvind läser M/S Nordvinds problem | 404 | 404 | MB-1.1 |
| 19 | `GET /api/problems/{id}` | Personal i Terminal Göteborg läser M/S Nordvinds problem, med samma id som terminalen | 404 | 404 | MB-1.1 |
| 20 | `GET /api/problems/{id}` | Personal på M/S Nordvind läser Terminal Göteborgs problem, med samma id som fartyget | 404 | 404 | MB-1.1 |
| 21 | `GET /api/problems/{id}` | Okänt id | 404 | 404 | MB-1.1 |
| 22 | `GET /api/problems/{id}?shipId={Nordvinds id}` | Personal på M/S Sydvind läser M/S Nordvinds problem med M/S Nordvind i query och i headern `X-Ship-Id` | 404 | 404 | #42 |
| 23 | `POST /api/problems` | Extra fält i bodyn: `role`, `status`, `shipId`, `unitType`, `unitId`, `createdById`, `createdAt`. Problemet hamnar ändå på M/S Nordvind som öppet | 201 | 201 | MB-2.3 |
| 24 | `POST /api/problems?shipId={Sydvinds id}&unit_id={Sydvinds id}` | M/S Sydvind i query och i headern `X-Ship-Id`. Problemet hamnar ändå på M/S Nordvind | 201 | 201 | #42 |
| 25 | `POST /api/problems` | Tom body, `{}` | 400 | 400 | AK-1.1.4 |
| 26 | `POST /api/problems` | En lista i ett enumfält, `"Medium, High"` | 400 | 400 | #74 |
| 27 | `POST /api/problems` | `Content-Type: text/plain` | 415 | 415 | #37 |

Integrationstesterna prövar samma fall utom OpenAPI-dokumentet, rad 5. Dokumentet finns bara i miljön Development,
och integrationstesterna kör API:t i miljön Testing, så det prövas bara med skriptet. I drift finns dokumentet inte,
och sökvägen ger 401 som andra sökvägar utan endpoint. Integrationstesterna prövar också fler fall, till exempel varje
roll och enhet, 413 för en body över 1 MB, 409 när fartyget saknar en pågående avgång, ett stängt problem på den egna
enheten och en token som är signerad med API:ts nyckel men har claim som `TokenService` aldrig skriver. De ligger i
`backend/tests/Servicelogg.IntegrationTests/Controllers/ProblemsControllerTests.cs` och
`backend/tests/Servicelogg.IntegrationTests/Setup/AuthorizationSetupTests.cs`.

## Granskningen i drift (#17)

Granskningen följer [Omfattning](#omfattning). Varje fynd är bevisat med curl innan det räknades, och varje lagning
har ett test som var rött i CI innan lagningen pushades.

### Verktygen

Körda den 12 december 2026 på grenen `fix/17-sakerhetsgranskning`, före lagningarna.

| Verktyg | Resultat |
|---|---|
| `dotnet list package --vulnerable --include-transitive` | Inga sårbara paket i `Servicelogg.Api`, `Servicelogg.UnitTests` och `Servicelogg.IntegrationTests` |
| `npm audit` (frontend) | 0 sårbarheter |
| Dependabot (`gh api .../dependabot/alerts`) | 0 öppna larm. Det enda larmet, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (medel), är åtgärdat |
| CodeQL (`gh api .../code-scanning/alerts`) | 0 larm. Senaste analysen av `main` (C#) och av JavaScript, TypeScript och Actions gav 0 resultat |
| `gitleaks detect --redact` (8.30.1), hela historiken | Inga läckor i 430 commits (gitleaks hoppar över merge-commits) |

### Fynd

| Fynd | OWASP API Security Top 10 (2023) | Curl som visar det | Rött test | Lagning | Missbruksberättelse |
|---|---|---|---|---|---|
| F-1: NUL i `location`, `description`, `closingNote` och `text` gav 500, och andra kontrolltecken sparades | API8 Security Misconfiguration (indata som inte valideras ger serverfel) | `curl -s -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' --data-binary '{"category":"Cabin","location":"Hytt 7312","severity":"Low","description":"a\u0000b"}' <api>/api/problems` gav 500 | `FreeTextTests` (16 fall röda, `f9f6081`) | `[NoControlCharacters]` på de fyra fälten, radbrytning och tabb tillåtna (`e6d4bec`) | MB-6.1 (#138) |
| F-2: API:t skickade inga säkerhetsheaders (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, HSTS) | API8 Security Misconfiguration | `curl -s -D - -o /dev/null <api>/health` visade ingen av headrarna | `SecurityHeadersTests.Every_answer_has_the_security_headers` (`fb0048a`) | `UseSecurityHeaders` sätter headrarna när svaret startar, också på fel, och HSTS utanför Development (`708a002`) | MB-7.1 (#139) |
| F-3: `Server: Kestrel` i varje svar | API8 Security Misconfiguration | Samma curl visade `Server: Kestrel` | `SecurityHeadersTests.Kestrel_sends_no_server_header` (`fb0048a`) | `AddServerHeader = false` i Kestrels inställningar (`708a002`) | MB-7.2 (#139) |
| F-4: Ingen loggrad visade vem som rättade ett problem eller försökte nå en annan enhets problem | API8 Security Misconfiguration (bristande loggning, hotmodellens G-1 Repudiation) | Curl kan inte visa loggen. Luckan kommer från hotmodellen, och testet visar att raden saknades | `AuditLogTests` (`be4761e`) | `AuditLog` skriver användarens id (`sub`), handlingen, problemets id och tiden (`ad434a2`) | MB-8.1, MB-8.2 (#140) |

F-1–F-3 bevisades med curl mot API:t lokalt den 12 december 2026, och bevisas i drift i före-körningen nedan.

**HSTS utan `X-Forwarded-Proto`.** #17 föreslog att API:t tar emot `X-Forwarded-Proto`, så att `UseHsts` ser att
anropet kom över HTTPS. Det gjordes inte. `ForwardedHeaders` läser då proto-listan med samma `ForwardLimit` som
adresserna, och hur Cloudflare och Render skriver den listan är inte dokumenterat. Ett fel där kan ändra vilken adress
taket i #45 räknas på. I stället skickas HSTS på varje svar utanför Development: Render tar bara emot HTTPS mot
`onrender.com`, och en webbläsare bortser från headern i ett svar över HTTP.

### Bedömt, inget fynd

- **Data Protection-nycklarna sparas okrypterat** ("No XML encryptor configured"). API:t använder inte Data
  Protection till något: Identity är registrerat med `AddIdentityCore` utan token providers, det finns inga cookies och
  ingen antiforgery, och JWT signeras med `Jwt__Key`. Nycklarna skyddar alltså ingenting, och att de försvinner när
  containern startar om påverkar inget.
- **Tokens i loggen.** `LoginRequest` och `RefreshRequest` skriver inte ut lösenordet eller tokenen i `ToString`, och
  `AuditLog` skriver bara id:n och tiden (testet `AuditLogTests` söker efter lösenordet, `Bearer`, `eyJ`, e-post, namn
  och problemets text).
- **Problemens id är `Guid`** och går inte att räkna upp. Id-uppräkningen görs därför på fartyg och terminaler, som
  har heltal.

### Lokal körning

Körd i Windows PowerShell 5.1 den 12 december 2026 mot API:t lokalt (`http://localhost:5180`, miljön Production), med
API:t på commit `58d5eae` (alla lagningar, och `main` med arkivet från #125 inmergat), en egen PostgreSQL 17 i Docker och
en slumpad signeringsnyckel i en miljövariabel. Utan `-SkipWrites` och `-ExpiredToken`. Alla 106 rader gav förväntat
resultat. Kategorierna i OWASP API Security Top 10 läggs till i tabellen för driften.

<details>
<summary>Tabellen, 106 rader</summary>

| Nr | Anrop | Fall | Förväntad | Faktisk | OK |
|---|---|---|---|---|---|
| 1 | `GET /health` | Hälsokontroll utan token | 200 | 200 | ja |
| 2 | `POST /api/problems` | Utan token | 401 | 401 | ja |
| 3 | `GET /api/problems/{id}` | Utan token | 401 | 401 | ja |
| 4 | `GET /api/finns-inte` | Okänd sökväg utan token | 401 | 401 | ja |
| 5 | `GET /openapi/v1.json` | OpenAPI-dokumentet utan token | 401 | 401 | ja |
| 6 | `POST /api/problems` | Ingen giltig JWT (abc.def.ghi) | 401 | 401 | ja |
| 7 | `POST /api/problems` | alg none utan signatur | 401 | 401 | ja |
| 8 | `GET /api/problems/{id}` | role ändrad till Ruttansvarig | 401 | 401 | ja |
| 9 | `POST /api/problems` | unit_id ändrat till M/S Sydvind | 401 | 401 | ja |
| 10 | `POST /api/problems` | Personal på fartyg | 201 | 201 | ja |
| 11 | `POST /api/problems` | Skiftledare på fartyg | 201 | 201 | ja |
| 12 | `POST /api/problems` | Personal i terminal | 201 | 201 | ja |
| 13 | `POST /api/problems` | Skiftledare i terminal | 201 | 201 | ja |
| 14 | `POST /api/problems` | Ruttansvarig | 403 | 403 | ja |
| 15 | `GET /api/problems/{id}` | Personal, samma fartyg | 200 | 200 | ja |
| 16 | `GET /api/problems/{id}` | Ruttansvarig, hela rutten | 200 | 200 | ja |
| 17 | `GET /api/problems/{id}` | Personal på annat fartyg | 404 | 404 | ja |
| 18 | `GET /api/problems/{id}` | Terminal med samma id som fartyget | 404 | 404 | ja |
| 19 | `GET /api/problems/{id}` | Fartyg med samma id som terminalen | 404 | 404 | ja |
| 20 | `GET /api/problems/{id}` | Okänt id | 404 | 404 | ja |
| 21 | `GET /api/problems/{id}?shipId=1` | Problemets fartyg i query och header | 404 | 404 | ja |
| 22 | `POST /api/problems` | Extra fält i body (role, status, shipId ...) | 201 | 201 | ja |
| 23 | `POST /api/problems?shipId=2&unit_id=2` | Annan enhet i query och header | 201 | 201 | ja |
| 24 | `POST /api/problems` | Tom body | 400 | 400 | ja |
| 25 | `POST /api/problems` | Flaggor i enumfält ("Medium, High") | 400 | 400 | ja |
| 26 | `POST /api/problems` | Fel Content-Type | 415 | 415 | ja |
| 27 | `PUT /api/problems/{id}` | Personal på annat fartyg rättar | 404 | 404 | ja |
| 28 | `POST /api/problems/{id}/close` | Skiftledare på annat fartyg stänger | 404 | 404 | ja |
| 29 | `DELETE /api/problems/{id}` | Personal på annat fartyg tar bort | 405 | 405 | ja |
| 30 | `GET /api/problems?shipId=1` | Personal på annat fartyg söker med fartygets id | 200 | 200 | ja |
| 31 | `GET /api/problems?shipId={Nordvind}` | Svaret gäller ändå den egna enheten | 2 | 2 | ja |
| 32 | `GET /api/recurring-problems?shipId=2` | Personal läser topp fem | 403 | 403 | ja |
| 33 | `GET /api/metrics` | Skiftledare läser mätningen | 403 | 403 | ja |
| 34 | `GET /api/ships` | Personal läser fartygen | 403 | 403 | ja |
| 35 | `POST /api/handover-notes` | Personal sparar överlämning | 403 | 403 | ja |
| 36 | `GET /api/archive` | Personal söker i arkivet | 403 | 403 | ja |
| 37 | `GET /api/archive` | Ruttansvarig söker i arkivet | 200 | 200 | ja |
| 38 | `GET /api/archive?q=%27%20OR%201%3D1%20--` | Injektion i sökningen (' OR 1=1 --) | 200 | 200 | ja |
| 39 | `GET /api/archive?q=' OR 1=1 --` | Injektionen hittar inga problem | 0 | 0 | ja |
| 40 | `GET /api/archive` | Arkivet utan sökning har problem (jämförelse) | fler än 0 | fler än 0 | ja |
| 41 | `GET /api/archive?q=a%00b` | NUL i sökningen | 400 | 400 | ja |
| 42 | `GET /api/archive?page=0` | Sida 0 | 400 | 400 | ja |
| 43 | `GET /api/archive?pageSize=100000` | Sidstorlek över gränsen | 400 | 400 | ja |
| 44 | `GET /api/archive?q=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa` | Sökning över 100 tecken | 400 | 400 | ja |
| 45 | `GET /api/problems?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 46 | `GET /api/problems?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 47 | `GET /api/handover-notes/latest?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 48 | `GET /api/handover-notes/latest?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 49 | `GET /api/problems?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 50 | `GET /api/problems?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 51 | `GET /api/handover-notes/latest?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 52 | `GET /api/handover-notes/latest?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja |
| 53 | `GET /api/problems?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja |
| 54 | `GET /api/problems?terminalId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja |
| 55 | `GET /api/handover-notes/latest?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja |
| 56 | `GET /api/handover-notes/latest?terminalId=1..10` | Ruttansvarig: 200 x1, 204 x1, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja |
| 57 | `GET /swagger` | Swagger utan token | 401 | 401 | ja |
| 58 | `GET /swagger/index.html` | Swagger-sidan utan token | 401 | 401 | ja |
| 59 | `GET /openapi/v1.json` | OpenAPI-dokumentet med token | 404 | 404 | ja |
| 60 | `TRACE /api/problems` | TRACE utan token | 401 | 401 | ja |
| 61 | `TRACE /api/problems` | TRACE med token | 405 | 405 | ja |
| 62 | `OPTIONS /api/problems` | OPTIONS utan Origin, med token | 405 | 405 | ja |
| 63 | `POST /api/problems` | Trasig JSON | 400 | 400 | ja |
| 64 | `POST /api/problems` | En lista i stället för ett objekt | 400 | 400 | ja |
| 65 | `POST /api/problems` | null som body | 400 | 400 | ja |
| 66 | `POST /api/problems` | Svårighetsgrad som tal | 400 | 400 | ja |
| 67 | `POST /api/problems` | Okänd kategori | 400 | 400 | ja |
| 68 | `POST /api/problems` | Plats som tal | 400 | 400 | ja |
| 69 | `POST /api/problems` | Tom plats | 400 | 400 | ja |
| 70 | `POST /api/problems` | Blanksteg som beskrivning | 400 | 400 | ja |
| 71 | `POST /api/problems` | Beskrivning på 501 tecken | 400 | 400 | ja |
| 72 | `POST /api/problems` | NUL i beskrivningen | 400 | 400 | ja |
| 73 | `POST /api/problems` | NUL i platsen | 400 | 400 | ja |
| 74 | `PUT /api/problems/{id}` | NUL i rättningen | 400 | 400 | ja |
| 75 | `POST /api/problems/{id}/close` | NUL i stängningen | 400 | 400 | ja |
| 76 | `POST /api/handover-notes` | NUL i överlämningen | 400 | 400 | ja |
| 77 | `GET /api/problems?shipId=-1` | Negativt fartygs-id (ruttansvarig) | 404 | 404 | ja |
| 78 | `GET /api/problems?shipId=99999999999` | Fartygs-id över int.MaxValue | 400 | 400 | ja |
| 79 | `GET /api/problems?shipId=abc` | Fartygs-id som text | 400 | 400 | ja |
| 80 | `GET /api/recurring-problems?shipId=0` | Fartygs-id 0 i topp fem | 400 | 400 | ja |
| 81 | `GET /api/problems/abc` | Ett id som inte är ett Guid | 404 | 404 | ja |
| 82 | `POST /api/problems` | Body över 1 MB | 413 | 413 | ja |
| 83 | `POST /api/problems` | <script> i beskrivningen | 201 | 201 | ja |
| 84 | `GET /api/problems/{id}` | <script> returneras oförändrad | <script>alert(1)</script> | <script>alert(1)</script> | ja |
| 85 | `GET /api/problems/{id}` | Svaret är JSON | application/json; charset=utf-8 | application/json; charset=utf-8 | ja |
| 86 | `GET /health` | Främmande Origin | 200 | 200 | ja |
| 87 | `GET /health, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja |
| 88 | `OPTIONS /api/problems` | Preflight från främmande Origin | 204 | 204 | ja |
| 89 | `OPTIONS /api/problems, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja |
| 90 | `GET /health` | Header X-Content-Type-Options | nosniff | nosniff | ja |
| 91 | `GET /health` | Header X-Frame-Options | DENY | DENY | ja |
| 92 | `GET /health` | Header Referrer-Policy | no-referrer | no-referrer | ja |
| 93 | `GET /health` | Ingen Server | saknas | saknas | ja |
| 94 | `GET /health` | Ingen X-Powered-By | saknas | saknas | ja |
| 95 | `GET /api/problems utan token` | Header X-Content-Type-Options | nosniff | nosniff | ja |
| 96 | `GET /api/problems utan token` | Header X-Frame-Options | DENY | DENY | ja |
| 97 | `GET /api/problems utan token` | Header Referrer-Policy | no-referrer | no-referrer | ja |
| 98 | `GET /api/problems utan token` | Ingen Server | saknas | saknas | ja |
| 99 | `GET /api/problems utan token` | Ingen X-Powered-By | saknas | saknas | ja |
| 100 | `POST /api/auth/refresh` | Förnyelse med giltig refresh token | 200 | 200 | ja |
| 101 | `POST /api/auth/refresh` | Refresh token som redan har använts | 401 | 401 | ja |
| 102 | `POST /api/auth/refresh` | Den nya efter återanvändningen (kedjan återkallad) | 401 | 401 | ja |
| 103 | `POST /api/auth/login` | 429 efter högst tio anrop (fick det vid anrop 4) | 429 | 429 | ja |
| 104 | `POST /api/auth/login` | Retry-After vid 429 | finns | finns | ja |
| 105 | `POST /api/auth/refresh` | Samma klient, samma fönster | 429 | 429 | ja |
| 106 | `POST /api/auth/logout` | Samma klient, samma fönster | 429 | 429 | ja |

</details>
