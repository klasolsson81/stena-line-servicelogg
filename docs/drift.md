# Drift

Hur Servicelogg körs på en publik adress, hur den driftsätts, vilka hemligheter den behöver och var de ligger.
Planen står i issue [#47](https://github.com/klasolsson81/stena-line-servicelogg/issues/47), och den automatiska
driftsättningen i [#15](https://github.com/klasolsson81/stena-line-servicelogg/issues/15). Allt här gäller en påhittad
demo. Det finns ingen riktig persondata i driften.

## Innehåll

- [Valet av plattform](#valet-av-plattform)
- [Vad som körs](#vad-som-körs)
- [Hemligheter och miljövariabler](#hemligheter-och-miljövariabler)
- [Migreringar och demodata](#migreringar-och-demodata)
- [Driftsätta från en tom klon](#driftsätta-från-en-tom-klon)
- [Driftsätta en ändring](#driftsätta-en-ändring)
- [Loggar och /health](#loggar-och-health)
- [Gratisnivåns gränser](#gratisnivåns-gränser)
- [Kontroll i drift](#kontroll-i-drift)
- [Säkerheten i driften](#säkerheten-i-driften)

## Valet av plattform

Render Hobby, gratis nivå. Beslutet togs 8 december i #47.

| | Render (gratis) | Render (betald) | Azure | Egen VPS |
|---|---|---|---|---|
| **Pengar** | 0 kr. Databasen tas bort efter 30 dagar | En månadsavgift per tjänst och för databasen, ingen sömn | Betalt per resurs, kräver kreditkort och budgetvakt | Fast månadsavgift |
| **.NET** | Docker, eftersom Render inte har någon .NET-runtime | Samma | Egen App Service-miljö för .NET | Vad som helst, installeras för hand |
| **Säkerhet** | TLS och proxy ingår, databasen kan stängas för internet. Ingen separat migreringsroll | Samma, och mer isolering | Många inställningar, och därmed många sätt att göra fel | Allt är mitt eget ansvar, från brandvägg till uppdateringar |
| **Ansvar** | Render: servrarna, TLS, nätet. Jag: koden, hemligheterna, kontot | Samma | Microsoft: plattformen. Jag: det mesta runt omkring | Jag: hela maskinen |

Gratisnivån valdes eftersom den räcker för leveransen och presentationen. Det den kostar är att API:t somnar efter 15
minuter utan trafik (se [Gratisnivåns gränser](#gratisnivåns-gränser)) och att databasen försvinner efter 30 dagar,
vilket inte spelar roll för en demo med påhittad data. En befintlig VPS valdes bort: den kör ett annat system med riktig
persondata, och den här appen ska säkerhetstestas (#17). En deploy-nyckel hade nått den servern.

## Vad som körs

Allt beskrivs i [`render.yaml`](../render.yaml), en Blueprint som Render läser från `main`.

| Tjänst | Typ | Namn | Adress |
|---|---|---|---|
| API | Web Service, Docker, gratis | `servicelogg-demo-api` | `https://servicelogg-demo-api.onrender.com` |
| Frontend | Static Site, gratis | `servicelogg-demo-web` | `https://servicelogg-demo-web.onrender.com` |
| Databas | Render Postgres 17, gratis | `servicelogg-demo-db` | Bara Renders privata nät |

Render bildar adressen av tjänstens namn (`<namn>.onrender.com`), så namnen i `render.yaml` och adresserna måste hänga ihop.
Alla tre ligger i Frankfurt, så att API:t når databasen över det privata nätet.

- **API:t** byggs av [`backend/Dockerfile`](../backend/Dockerfile), samma fil som docker compose använder (#14).
  Imagen är Ubuntu med tzdata, som `Europe/Stockholm` behöver, och låst till en patchversion av ASP.NET Core utan kända
  sårbarheter med hög allvarlighetsgrad. Render skickar trafik till `PORT` (10000), så `ASPNETCORE_HTTP_PORTS` är satt
  till 10000. Render anropar `/health` för att se att tjänsten lever.
- **Frontenden** byggs av Render med `npm ci && npm run build` och serveras som filer. `VITE_API_URL` läses av Vite vid
  bygget och hamnar i filerna, så den är en adress och ingen hemlighet. Alla adresser som inte är en fil får
  `index.html` (rewrite `/*`), så att React Router kan visa sidan efter en omladdning.
- **Säkerhetsheadrarna** sätts på frontendens svar i `render.yaml`: `Content-Security-Policy` med `script-src 'self'`
  och en `connect-src` som bara tillåter API:ts adress, `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`,
  `X-Frame-Options: DENY` och `Referrer-Policy: no-referrer`.
- **Databasen** har extern åtkomst avstängd (`ipAllowList: []`), så bara tjänster hos Render når den. Versionen är
  satt till 17, eftersom Render annars väljer 18 och resten av projektet kör 17.
- **Båda tjänsterna har automatisk driftsättning avstängd** (`autoDeployTrigger: "off"`). Driftsättningen startas av
  GitHub Actions efter grön CI (se [Driftsätta en ändring](#driftsätta-en-ändring)).

Adresserna står på tre ställen i `render.yaml`: `Frontend__Origin`, `VITE_API_URL` och `connect-src`. Ger Render en
tjänst en annan adress än ovan, för att namnet är upptaget, ändras de, adressen i
[`keep-awake.yml`](../.github/workflows/keep-awake.yml) och adressen i monitorn hos UptimeRobot.

## Hemligheter och miljövariabler

Namn och syfte, aldrig värden. Inget värde ligger i repot, i `appsettings.json` eller i en image.

| Variabel | Tjänst | Syfte | Var den ligger |
|---|---|---|---|
| `Jwt__Key` | API | Nyckeln som signerar inloggningens JWT, minst 32 byte | Renders miljövariabler, satt för hand. `sync: false` i `render.yaml` |
| `ConnectionStrings__Default` | API | Anslutningen till databasen, i nyckel-värde-format (Npgsql läser inte Renders `postgresql://`-adress) | Renders miljövariabler, satt för hand. `sync: false` i `render.yaml` |
| `Frontend__Origin` | API | Den enda adress som CORS släpper in, frontendens | `render.yaml` (en adress, ingen hemlighet) |
| `ForwardedHeaders__ForwardLimit` | API | Hur många adresser API:t läser i headern för klientens adress. Spelar ingen roll i drift, eftersom `CF-Connecting-IP` har en adress (#152) | `render.yaml` |
| `ForwardedHeaders:ForwardedForHeaderName` | API | Headern som klientens adress läses från. `CF-Connecting-IP` i Production, alltså hos Render och i docker compose, som Cloudflare skriver med en enda adress (#152). `X-Forwarded-For` med `dotnet run` (Development) och i testerna | `appsettings.Production.json` (ingen miljövariabel) |
| `ASPNETCORE_HTTP_PORTS` | API | Porten som API:t lyssnar på, samma som Renders `PORT` | `render.yaml` |
| `Seed__ResetDemoData` | API | Slås på för hand före en demo, se [nedan](#migreringar-och-demodata). Av som standard | Renders miljövariabler, satt för hand vid behov |
| `VITE_API_URL` | Frontend | API:ts adress, som Vite skriver in i filerna vid bygget | `render.yaml` |
| `RENDER_DEPLOY_HOOK_API`, `RENDER_DEPLOY_HOOK_WEB` | GitHub Actions | Adresserna som startar en driftsättning, hemliga eftersom de räcker för att starta en | GitHub Secrets (läggs in av Klas, används av #15) |

**Klientens adress kommer från Cloudflare.** Taken för inloggningen och den publika sidan räknas per klient på
`CF-Connecting-IP`, som API:t läser eftersom det kör som Production. `ASPNETCORE_ENVIRONMENT` får därför inte sättas
till något annat i Render. Om API:t nås utan Cloudflare kan klienten sätta headern själv. Observerat: svaren från API:t
hos Render har Cloudflares headers (`cf-cache-status`), men Render dokumenterar inte om API:t kan nås på annat sätt, så
risken är accepterad. Docker compose sätter inte heller `ASPNETCORE_ENVIRONMENT`, så containern kör som Production och
läser `CF-Connecting-IP` utan Cloudflare framför. Där räknas taken på anslutningen när headern saknas, och en klient
som sätter den själv kan få ett nytt tak, vilket bara gäller den egna datorn. Se
[06 Teknisk plan](06-teknisk-plan.md#taket-för-antal-anrop).

**`ASPNETCORE_FORWARDEDHEADERS_ENABLED` får inte sättas.** API:t anropar redan `UseForwardedHeaders` med
`ForwardLimit`. Med variabeln skulle adresserna läsas två gånger, och då räknas adressen som klienten själv skriver i
`X-Forwarded-For`, så taken för inloggningen och den publika sidan går att komma runt. API:t stoppar vid start om
variabeln är satt.

Lokalt ligger samma hemligheter i `dotnet user-secrets` eller i `.env` för docker compose (se README).

## Migreringar och demodata

**Migreringarna körs när API:t startar.** `MigrateAsync` körs i `Program.cs` före första anropet, och sedan seeden.
Render Hobby har inget gratis steg före driftsättningen där migreringen annars kunde köras, och en gratis
Web Service har inget skal. `MigrateAsync` gör ingenting när databasen redan har alla migreringar.

Det betyder att **det inte finns något separat migreringskonto**. Samma konto, databasens enda användare, kör
migreringarna och sedan alla anrop, och kan därför ändra tabeller. #47 hade önskat ett konto för API:t med bara läs-
och skrivrätt, och ett annat för migreringar. Det går inte att få här: Render skapar en användare per databas, och ett
andra konto skulle kräva ett skal mot databasen som den gratis nivån saknar, och en driftsättning som kör
migreringarna i ett eget steg. Skyddet ligger i stället i att databasen inte går att nå från internet, så bara API:t
kan använda kontot.

**Seeden** lägger till rutten, fartygen, terminalerna, rollerna, användarna och avgångarna som saknas vid varje start,
och problem, anteckningar och meddelanden en gång när tabellen är tom. Alla konton har samma påhittade lösenord, som
README redovisar.

**`Seed:ResetDemoData`** (miljövariabeln `Seed__ResetDemoData`, `true` eller `false`) håller demodatan aktuell. Datan
seedas relativt första starten och åldras: den pågående avgången slutar vara pågående, och problemen hamnar långt bak i
tiden. Med flaggan på tas alla problem, överlämningsanteckningar och avgångsmeddelanden bort vid starten och seedas om
från nu. Avgångar, enheter, användare och roller rörs inte. **Slå på den bara före en demo, och stäng av den efteråt**,
eftersom varje start med flaggan på också tar bort det som användare har skapat. API:t loggar en varning varje gång den
används. Så här slås den på:

1. Render → `servicelogg-demo-api` → Environment → lägg till `Seed__ResetDemoData` med värdet `true` → Save. Tjänsten
   startar om.
2. Kontrollera i loggen att varningen om att demodatan seedades om finns med.
3. Ändra värdet till `false` (eller ta bort variabeln) efter demon. Det startar om tjänsten en gång till, utan att
   datan rörs.

## Driftsätta från en tom klon

Görs en gång. Kontot hos Render finns redan, med tvåstegsverifiering, och Renders GitHub-app är installerad med
åtkomst bara till det här repot (`klasolsson81/stena-line-servicelogg`, inga andra).

1. **Skapa Blueprinten från det kopplade repot.** Render → New → Blueprint → välj `klasolsson81/stena-line-servicelogg`
   → branchen `main`. Ge Blueprinten namnet `servicelogg` (det namnet används nedan). Filen `render.yaml` läses in.
   Render visar tre resurser: `servicelogg-demo-db`,
   `servicelogg-demo-api` och `servicelogg-demo-web`.
2. **Fyll i de två hemligheterna** som Render frågar efter:
   - `Jwt__Key`: en nyckel från `openssl rand -base64 48`. Den skrivs inte i chatten eller i repot.
   - `ConnectionStrings__Default`: databasen finns inte än, så skriv `Host=ska-fyllas-i` nu. Det rätta värdet sätts i
     steg 4.
3. **Skapa.** Render skapar databasen först och bygger sedan API:t och frontenden. Den första driftsättningen av API:t
   misslyckas eller blir aldrig frisk, eftersom connection string inte stämmer än. Det är väntat.
4. **Sätt connection string.** Render → `servicelogg-demo-db` → Info (alla värden hör till den här databasen): läs
   Internal Hostname (börjar på `dpg-`), Port, Database och Username, och Password. Skriv så här på en rad i
   `servicelogg-demo-api` → Environment → `ConnectionStrings__Default`:

   ```text
   Host=<Internal Hostname>;Port=5432;Database=<Database>;Username=<Username>;Password=<Password>
   ```

   Använd den interna adressen, inte den externa, som är avstängd. Databasens namn och användare kan ha fått ett
   suffix av Render, så kopiera dem från sidan. Lösenordet får inte innehålla semikolon. Save, och tjänsten startar om.
5. **Kontrollera adresserna.** Render → `servicelogg-demo-api` och `servicelogg-demo-web` visar sina adresser. De ska vara de
   som står i [Vad som körs](#vad-som-körs). Är de det inte, ändra som beskrivs där i en PR som mergas till `main` (rulesetet kräver PR), och kör sedan
   Blueprintens synk (Blueprints → `servicelogg` → Manual sync) och driftsätt om.
6. **Kontrollera.** `https://servicelogg-demo-api.onrender.com/health` ska svara 200 `Healthy` (första anropet efter
   en start kan ta upp till en minut), och frontenden ska visa inloggningen. Loggen i `servicelogg-demo-api` visar
   migreringarna och seeden vid första starten.
7. **Deploy hooks.** Render → varje tjänst → Settings → Deploy Hook → kopiera adressen, och lägg in den som GitHub
   Secret (`RENDER_DEPLOY_HOOK_API` och `RENDER_DEPLOY_HOOK_WEB`, Settings → Secrets and variables → Actions). Adressen
   räcker för att starta en driftsättning, så den delas inte och skrivs inte ut. Den kan bytas med *Regenerate hook*.
8. **Länkarna.** Lägg länken till frontenden i README, på raden *Driftsatt app*, och länken till den första körningen av
   [`deploy.yml`](../.github/workflows/deploy.yml) som driftsatte en merge, i #15. Resultatet av kontrollerna i den
   driftsatta appen skrivs i PR:en för #47.

Databasen skapas av API:t när det startar första gången. Inget görs för hand i den.

## Driftsätta en ändring

[#15](https://github.com/klasolsson81/stena-line-servicelogg/issues/15) driftsätter automatiskt efter grön CI på `main`
genom att anropa deploy hooks, med commiten som CI testade (`ref`). För hand: Render → tjänsten → Manual Deploy →
Deploy latest commit.

- **Push startar ingen driftsättning.** Båda tjänsterna har `autoDeployTrigger: "off"` i `render.yaml`
  ([specen](https://render.com/docs/blueprint-spec)), så en push till `main` driftsätter inte av sig själv. Det är CI
  som anropar hooken, och bara när den är grön.
- **Blueprintens synk är en annan inställning.** *Auto Sync* sitter på Blueprinten `servicelogg` (Settings), inte på tjänsterna, och
  `autoDeployTrigger` styr den inte. Med Auto Sync på (standard) hämtar Render en ändring i `render.yaml` vid push till
  `main` och uppdaterar de resurser som ändrats ([render.com/docs/infrastructure-as-code](https://render.com/docs/infrastructure-as-code)).
  En push som inte rör `render.yaml` startar ingen synk.
- **Oklart i dokumentationen:** om en synk av en ändrad tjänst också bygger om den när `autoDeployTrigger` är `off`.
  Renders dokumentation svarar inte, och det är oprövat. Räkna med att en ändring i `render.yaml` kan starta ett bygge
  av den ändrade tjänsten, utöver driftsättningen från CI. Vill man ha full kontroll sätts *Auto Sync* till *No* på
  Blueprinten, och ändringen hämtas med *Manual sync*.
- **En synk sätter inga nya hemligheter.** Värden med `sync: false` frågas bara efter när en tjänst skapas, så nya
  hemligheter läggs in för hand i tjänsten.
- Dashboard-ändringar av något som `render.yaml` anger skrivs över vid nästa synk.

## Loggar och /health

- **Loggar:** Render → `servicelogg-demo-api` → Logs. Samma logg visas i terminalen med `docker compose logs api` lokalt.
  EF Core loggar varje SQL-sats på nivån Information, så första starten ger cirka 12 000 rader. Sök efter
  `Seed:ResetDemoData` eller `warn` för det viktiga.
- **`/health`:** `GET https://servicelogg-demo-api.onrender.com/health` svarar 200 och texten `Healthy` utan inloggning.
  Det är samma adress som Render använder för att se att tjänsten lever, och som
  [`keep-awake.yml`](../.github/workflows/keep-awake.yml) och monitorn hos UptimeRobot anropar.
- **Status:** Render → tjänsten → Events visar driftsättningar och omstarter.

## Gratisnivåns gränser

Källorna är Renders egna sidor, hämtade 12 dec 2026: [Free](https://render.com/docs/free) (sömn, timmar, databasens
livslängd), [Deploy hooks](https://render.com/docs/deploy-hooks), [villkoren](https://render.com/terms) och
[policyn om godtagbar användning](https://render.com/acceptable-use). Det som saknar källa är markerat som en
uppskattning.

- **API:t somnar** efter 15 minuter utan trafik, och nästa anrop väntar cirka en minut medan det startar
  ([Free](https://render.com/docs/free), hämtad 12 dec 2026). Ett schemalagt workflow,
  [`keep-awake.yml`](../.github/workflows/keep-awake.yml), ska anropa `/health` var 10:e minut. Det har
  `permissions: {}`, har ingen hemlighet och slutar anropa efter 2026-12-31. GitHub kör schemat när det hinner, och
  workflowet har bara körts schemalagt en gång, kl. 08:44 UTC den 13 december 2026
  ([körningen](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49088704347)). Därför är UptimeRobot
  aktiv reserv, se nästa punkt.
- **Reserven är aktiv.** Klas startade den 13 december 2026 en monitor hos UptimeRobot, en gratis tjänst utanför
  GitHub, som anropar `/health` var 5:e minut. Den anropar bara den publika adressen och behöver ingen hemlighet.
  Monitorn pausas efter bedömningen. Förbehållet om Renders policy nedan gäller den också.
- **Timmarna.** Gratisnivån ger 750 timmar per månad och arbetsyta, och bara tjänster som kör räknas
  ([Free](https://render.com/docs/free), hämtad 12 dec 2026). Ett API som aldrig somnar kör alla timmar i en månad (744 i
  en månad på 31 dagar, egen uträkning), så det ryms bara med en enda gratis Web Service i arbetsytan. Frontenden är en
  Static Site och räknas inte som en körande tjänst. Skapa ingen fler gratis Web Service i samma arbetsyta.
- **Render förbjuder inte anropen, men tillåter dem inte uttryckligen heller.** Villkoren och dokumentationen nämner
  varken att hålla en tjänst vaken eller att den som gör det bryter mot något (hämtade 12 dec 2026). Policyn om
  godtagbar användning förbjuder att kringgå begränsningar och att belasta tjänsten oskäligt. Ett anrop var femte
  eller tionde minut är en liten last (uppskattning), men Render avgör själv hur policyn tolkas och kan stänga av ett
  konto. Därför är det en demo-lösning med slutdatum.
- **Databasen** tas bort 30 dagar efter att den skapades, efter ytterligare 14 dagar att uppgradera. Den har 1 GB, ingen
  säkerhetskopia, och bara en gratis databas får finnas i arbetsytan ([Free](https://render.com/docs/free), hämtad 12
  dec 2026). Det räcker för leveransen och presentationen, och datan är påhittad och skapas om av seeden. En ny databas
  skapas genom att köra Blueprinten igen.
- **Disken är tillfällig** ([Free](https://render.com/docs/free)). API:t sparar ingen fil, så det spelar ingen roll.
  ASP.NET Cores DataProtection-nycklar försvinner vid varje omstart, och inloggningens JWT påverkas inte eftersom den
  signeras med `Jwt__Key` (egen slutsats ur koden).

## Kontroll i drift

Mätt den 12 dec 2026 kl. 18:20–18:45 UTC med `curl` och i webbläsaren mot den egna driftsatta appen, som kör
`472a073` (driftsatt av [körningen av `deploy.yml`](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49008118690)
efter mergen av #121). Inloggningarna använder de påhittade demokontona från seeden. Tiderna är totaltid för anropet
från min dator och är enstaka mätningar, inte ett prestandatest.

| Kontroll | Resultat |
|---|---|
| `GET /health` | 200, 0,14–0,20 s (tre anrop). Frontenden svarar 200 på 0,14 s. |
| Inloggning, fyra roller | 200 för Personal ombord (`malin.lind`), Personal i terminal (`patrik.holm`), Skiftledare (`henrik.berg`) och Ruttansvarig (`eva.nyman`), på 0,7–1,5 s. Fel lösenord ger 401. |
| `GET /api/problems` utan token | 401, med `application/problem+json`. |
| Listan över öppna problem | Malin och Henrik får M/S Nordvind (avgången `AVG-261212-N3`, 7 öppna problem). Patrik får Terminal Göteborg (2 öppna). Eva måste välja enhet: utan `shipId` eller `terminalId` ger listan 400, och med `shipId=1` får hon M/S Nordvind (7) och med `terminalId=2` Terminal Frederikshavn (1). Anropen tar 0,13–0,33 s. |
| CORS | Ett preflight-anrop från `https://servicelogg-demo-web.onrender.com` får `access-control-allow-origin` med just den adressen. Från `https://evil.example` blir svaret 204 utan något `access-control-allow-origin`. |
| Frontendens headers | `Content-Security-Policy` med `script-src 'self'` och `connect-src` bara mot API:t, `Strict-Transport-Security`, `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` och `Referrer-Policy: no-referrer`. HTTP omdirigeras med 301 till HTTPS. |
| Djuplänkar | `/archive` och `/problems/abc` svarar 200 `text/html` (rewrite till `index.html`). Utan inloggning visar webbläsaren inloggningssidan, utan fel i konsolen, så CSP:n stoppar inte appen. |
| `keep-awake.yml` | En körning med `workflow_dispatch` blev grön ([49011291429](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49011291429)) och anropade `/health`, så anropet och slutdatumet fungerar. Den schemalagda körningen hade däremot inte kommit: 1,5 timme efter mergen fanns ingen körning med `event: schedule` i repot, fast workflowen är aktiv, cron-uttrycket giltigt och Actions på. Orsaken är inte fastställd. GitHub kallar schemat *best effort* och släpper körningar när det är belastat, särskilt på hela och tiondels minuter, så uttrycket byttes från `*/10` till `4,14,24,34,44,54`. Att det löser det är inte bevisat. Efter bytet har workflowet körts schemalagt en enda gång, kl. 08:44 UTC den 13 december ([körningen](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49088704347)), och ingen gång till fram till kl. 12:25 UTC. Därför är UptimeRobot aktiv reserv, se [Gratisnivåns gränser](#gratisnivåns-gränser). |
| Kallstart | 28,4 s från anropet till svaret (`curl -w`, `/health` 200), en mätning kl. 19:20 UTC. Renders logg visar att den gamla instansen stängdes och att en ny lyssnade 23 s senare. Nästa anrop tog 0,16 s. Gratisnivån anger cirka en minut ([Free](https://render.com/docs/free)). |
| Databasen | Seeden finns i drift: listorna ovan har avgångar och problem. Databasen nås bara internt, så det går inte att mäta utifrån. |

**Det som inte mättes:**

- **Inloggning i webbläsaren.** Jag skrev inte in något lösenord i formuläret. Kombinationen frontend, CSP, CORS och API
  är prövad med preflight-anropet och med att sidan laddar, men inte med en inloggning i webbläsaren.
- **Klientens adress i API:t.** Granskningen i [#17](https://github.com/klasolsson81/stena-line-servicelogg/issues/17)
  visade att en klient inte nådde taket i drift med `X-Forwarded-For` (F-5, orsaken okänd). API:t läser nu
  `CF-Connecting-IP` ([#152](https://github.com/klasolsson81/stena-line-servicelogg/issues/152)). I verifieringen nåddes
  inloggningens tak vid anrop 6 från vår klient, förnyelse och utloggning delade räknaren och fick 429, också med ny
  `X-Forwarded-For`, och en egen `CF-Connecting-IP` gav 403, troligen från Cloudflare, så anropen nådde troligen inte
  API:t. Den publika sidans tak nåddes vid anrop 301, och en ny `X-Forwarded-For` gav inget nytt tak
  ([verifieringen](sakerhet.md#verifieringen-av-152-i-drift)). Adressen som API:t ser är inte mätt direkt, eftersom det
  kräver en tillfällig loggrad.

**Inför en demo:** monitorn hos UptimeRobot håller API:t vaket så länge den är igång, och schemat i
[`keep-awake.yml`](../.github/workflows/keep-awake.yml) är best effort. Ett API som somnar tar nästan en halv minut att
väcka (mätt ovan). Anropa därför `/health` en stund före demon, eller starta körningen av `keep-awake.yml` för hand
(Actions → Keep awake → Run workflow), och kontrollera att svaret är snabbt innan någon tittar.

**Noterat till #17, och inte lagat här:**

- **API:t saknar säkerhetsheaders.** Svaren från API:t har bara `Content-Type` och Cloudflares headers, ingen
  `Strict-Transport-Security`, `X-Content-Type-Options` eller liknande. Headrarna sattes bara för frontenden i `render.yaml`.
- **Data Protection-nycklarna sparas okrypterat.** Loggen i Render visar vid varje start meddelandet *No XML encryptor configured*
  (nivå info): nycklarna för ASP.NET Cores Data Protection ligger okrypterade i containern och försvinner vid varje omstart. JWT:n påverkas inte,
  men det ska bedömas i säkerhetsgenomgången.
- **HSTS:** frontenden skickar `max-age=315360000; includeSubdomains; preload`, inte `max-age=31536000` som `render.yaml`
  anger. Värdet kommer från Render, så vårt värde är inte det som visas.

## Säkerheten i driften

- **Kontona.** Både GitHub och Render har tvåstegsverifiering påslagen (Render: Account Settings → Account Security),
  eftersom kontona kan merga och driftsätta. Renders inställning som *tvingar* tvåstegsverifiering för alla i en arbetsyta
  kräver planen Pro. Den behövs inte, eftersom arbetsytan bara har ett konto.
- **GitHub-appen.** Renders GitHub-app har åtkomst till bara det här repot, så Render kan inte läsa något annat hos
  GitHub. Det går att se och ändra under GitHub → Settings → Applications → Render.
- **Hemligheterna** ligger bara i Renders miljövariabler och i GitHub Secrets, aldrig i repot (`gitleaks` körs före
  varje PR, och secret scanning och push protection är på). `render.yaml` innehåller inga värden, bara `sync: false`.
- **Deploy hook** gäller bara en tjänst var, inte hela kontot.
- **Databasen** går inte att nå från internet.
- **Säkerhetstester** körs bara mot den egna appen, aldrig mot Stena Lines system (#17).
