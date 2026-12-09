# Säkerhet

Säkerhetstesterna av appen och deras resultat. Testerna körs bara mot vår egen app, lokalt eller i driften, aldrig
mot Stena Lines system. Säkerhetsgenomgången av den driftsatta appen
([#17](https://github.com/klasolsson81/stena-line-servicelogg/issues/17)) lägger till sina fynd och lagningar här.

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
