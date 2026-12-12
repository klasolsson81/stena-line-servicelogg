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
- **Skriptet ändrar databasen.** Det loggar in med de påhittade testkontona och loggar sex problem. Kör det mot en
  databas som får ändras.
- **Taket för inloggningen.** Skriptet loggar in sju gånger, och en klient får fem anrop per fönster på en minut mot
  login, refresh och logout ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)). Det sjätte får
  429, och då väntar skriptet så många sekunder som `Retry-After` säger, en minut, och försöker en gång till.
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
