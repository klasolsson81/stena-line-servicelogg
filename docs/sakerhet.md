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
  - *Rättat efter körningen:* `deploy.yml` anropar bara deploy hooken och visar inte vilken commit som blev live. Från
    och med verifieringen av #152 läses commiten i drift därför från Renders deploylista. Orkestratorn (Claude Code)
    läste deploylistan för API-tjänsten via Renders API, bara läsande och utanför granskningen, för att avgöra vilken
    commit som var live. Ingen inställning ändrades, inga hemligheter eller miljövariabler lästes och ingenting av
    plattformen prövades. Det som omfattningen utesluter är att pröva eller ändra plattformen.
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

### Tillägg den 13 december 2026, före efter-körningen

Skrivet och committat innan efter-körningen görs. Allt ovan gäller fortfarande, med de här tilläggen för den publika
avgångssidan V-10 (#85, PR #146) och taket för den (#57, PR #149), som driftsätts efter #137 (`0215f9d`).
Efter-körningen anger vilken commit som var driftsatt.

- **Den publika sidan utan token** ([#85](https://github.com/klasolsson81/stena-line-servicelogg/issues/85)):
  `GET /api/public/departures` och `GET /api/public/departures/{id}` svarar 200 och har bara de publika fälten. I
  listan är det id, fartyg, från, till och tider, och i detaljen dessutom meddelanden med bara text och
  publiceringstid. Dolda meddelanden syns inte: detaljen jämförs med skiftledarens vy av samma avgång, som läses med
  Henrik Bergs konto på M/S Nordvind. Ett id som inte är ett tal ger 400, ett okänt id 404, och skrivande anrop mot de
  publika sökvägarna ger 401.
- **`<script>` i ett avgångsmeddelande** (MB-5.1) kräver att ett meddelande publiceras, och det skulle synas för alla på
  den publika sidan. Raden körs därför bara lokalt. I drift täcks MB-5.2 av komponenttestet i frontenden.
- **NUL i ett avgångsmeddelande** (MB-6.3) skickas i drift på M/S Sydvinds pågående avgång med Lena Strands konto. API:t
  nekar det med 400, så inget publiceras.
- **Taket för den publika sidan** ([#57](https://github.com/klasolsson81/stena-line-servicelogg/issues/57), MB-3.2,
  MB-3.3) är 300 anrop per minut och klient. För att se 429 i drift skickar skriptet en gång högst 310
  `GET /api/public/departures` från en klient, tio åt gången, och sedan tre anrop med en ny `X-Forwarded-For` i varje,
  som också ska få 429 med `Retry-After`. Det är det enda undantaget från regeln om få anrop. Det är inget lasttest:
  serien är en klient, så stor som taket och klar på några sekunder, och den stänger bara vår egen adress i högst en
  minut. Blockerar Cloudflare serien (403 eller en utmaning) stoppas den och redovisas. Lokalt sätts taket till 5 med
  `RateLimit__Public__PermitLimit`, så att serien blir kort. Orkestratorn godkände serien samma natt, före körningen,
  med villkoren att den körs först när #149 är driftsatt, är en enda serie från vår adress utan annan last samtidigt,
  avbryts efter gruppen med det första 429 och att tiden står i tabellen.
- **Utgången token** och NUL i e-posten vid inloggningen (MB-6.2) körs som rader i skriptet i både den lokala körningen
  och efter-körningen.

### Tillägg den 13 december 2026 kl. 03:12 UTC, före den andra serien mot taket

Skrivet och committat innan serien körs. Serien på 310 i efter-körningen (03:09:33–03:09:47 UTC, med `257bb39` i drift)
gav 310 × 200 och inget 429. Fönstret är fast och nollställs på en timer, inte vid klientens första anrop. Om serien
gick över en fönstergräns kan inget av fönstren ha nått 300. Det förklarar inte att logout fick 204 strax efter ett
429, och inte att inloggningsserien fick 429 först vid anrop 7. Det pekar i stället mot att adressen som taket räknas på
inte är stabil i drift.

För att avgöra det skickas en gång högst 620 `GET /api/public/departures` från vår adress, i grupper om tio och i samma
takt som förut (cirka 22 per sekund, cirka 28 s). Serien är kortare än fönstret på 60 s, så den kan bara korsa en
fönstergräns, och ett av de två fönstren får då minst 310 anrop. Med en stabil adress måste 429 komma, oavsett var
fönstret börjar. Serien avbryts efter gruppen med det första 429, och därefter skickas bara de tre kontrollanropen.
Ingen annan last körs samtidigt. Starttid, sluttid och numret på det första 429 redovisas. Orkestratorn godkände
serien före körningen, som det enda tillägget till det tidigare godkännandet. Inga fler serier görs.

### Tillägg den 13 december 2026 kl. 05:44 UTC, före verifieringen av #152

Skrivet, committat och pushat innan något anrop görs, så att pushtiden ligger före det första anropet. I drift finns
`2ec1c6e` (#153, klientens adress från `CF-Connecting-IP`), driftsatt av [deploy-körningen
49073049639](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49073049639) som blev klar 05:43 UTC.
*Rättat efter körningen:* deploy-körningen anropar bara Renders deploy hook kl. 05:43 och visar inte att bygget var
klart. Belägget är att Renders deploylista visar `dep-dcf312rl550s73fpt9og` för `2ec1c6e`, live 05:44:23 UTC, före det
första anropet 05:45:27 UTC. Verifieringen prövar F-5 efter lagningen och antagandet att Cloudflare skriver över en
`CF-Connecting-IP` som klienten själv skickar. Den består av exakt detta, i den här ordningen:

1. 6 `POST /api/auth/login` med fel lösenord för `ingen.alls@servicelogg.test`, ett konto som inte finns, så att inget
   konto låses. 429 väntas senast vid anrop 6, eller vid högst anrop 10 om fönstret slår om under serien.
2. 6 likadana inloggningsförsök till, var och ett med en egen `CF-Connecting-IP` från dokumentationsnätet
   `198.51.100.0/24`. De ska fortfarande ge 429. Får de 401 läser API:t klientens egen header, och antagandet håller
   inte.
3. Högst 620 `GET /api/public/departures` i grupper om tio, i samma takt som den andra serien (cirka 22 per sekund).
   Serien avbryts efter gruppen med det första 429, eller med något annat svar än 200.
4. 3 kontrollanrop mot `GET /api/public/departures`, vart och ett med en egen `CF-Connecting-IP` och en egen
   `X-Forwarded-For`. De ska ge 429 med `Retry-After`.

Ingen annan last körs, anropen kommer bara från vår adress och inget anrop går mot plattformens egna tjänster.
Starttid, sluttid, numret på det första 429 i varje serie och `Retry-After` redovisas. Kommer inget 429 avbryts
verifieringen, och inga fler anrop görs innan orkestratorn har fått rapporten. Orkestratorn godkände verifieringen
före körningen, med den här omfattningen.

*Rättat efter körningen:* steg 1 har bara 6 anrop, så "vid högst anrop 10" kan inte nås. Med 6 anrop kommer 429
vid anrop 6, eller inte alls om fönstret slår om under serien.

### Tillägg den 13 december 2026 kl. 06:26 UTC, före serien mot den publika sidan

Skrivet, committat och pushat före det första anropet. Verifieringen av #152 avbröts efter steg 2 (se
[verifieringen](#verifieringen-av-152-i-drift)), och Klas valde sedan att köra serien mot den publika sidan. I drift
finns fortfarande `2ec1c6e`, live 05:44:23 UTC enligt Renders deploylista. Serien består av exakt detta, i den här
ordningen:

1. **Serie A:** högst 620 `GET /api/public/departures` i grupper om tio, utan egen `CF-Connecting-IP` och utan egen
   `X-Forwarded-For`. Serien stoppas efter gruppen med det första 429, så upp till nio anrop i samma grupp kan komma
   efter det. Varje anrop sparar statuskod och tid, och det första 429 sparar `Retry-After` och svarets headers.
2. **Serie B**, direkt efter det första 429 och inom samma fönster: 3 anrop mot samma endpoint, vart och ett med en ny
   `X-Forwarded-For` (198.51.100.11–13). Väntat svar är 429. Det prövar för den publika sidan att taket gäller även när
   varje anrop har en ny `X-Forwarded-For` (#17).
3. **Kontroll:** vänta `Retry-After` plus 5 s och gör sedan 3 vanliga anrop. Väntat svar är 200.

Totalt högst 626 anrop, bara mot vår egen app, från vår adress och utan annan last. Kommer inget 429 inom 620 anrop,
eller något annat svar än 200 eller 429 i serie A, stoppas körningen direkt. Då sparas det svarets headers och text,
men inga tokens och inga IP-adresser utöver 198.51.100.x, och orkestratorn får rapporten innan något mer körs.
Förnyelse och utloggning ingår inte. Klas godkände serien före körningen ("Kör serien"), genom orkestratorn.

*Rättat efter körningen:* `9e1adc8` (#144, bara docs och skript) driftsattes 06:25, och Renders deploylista visar
`dep-dcf3kj5g1s2s739b2uu0` för `9e1adc8`, startad 06:25:16 UTC och live 06:25:56 UTC. `2ec1c6e` är avaktiverad sedan
dess, så serien kördes mot `9e1adc8`. Backend och frontend är desamma som i `2ec1c6e`: `git diff --stat 2ec1c6e
9e1adc8` visar bara `.gitignore`, README, `docs/ai-logg.md`, `docs/matning.md` och `scripts/mata.ps1`.

### Tillägg den 13 december 2026 kl. 06:48 UTC, före serien mot förnyelse och utloggning

Skrivet, committat och pushat före det första anropet. Klas valde att också pröva förnyelse och utloggning i drift
("Pröva dem också"), genom orkestratorn. I drift finns fortfarande `2ec1c6e`, live 05:44:23 UTC.

**Väntat utfall enligt koden.** `AuthController` har `[EnableRateLimiting(RateLimitSetup.AuthPolicy)]` på klassen, och
policyn `auth` har ett fast fönster med 5 anrop per minut (`RateLimit:Auth`), partitionerat på klientens adress
(`RemoteIpAddress`). Inloggning, förnyelse och utloggning delar alltså en räknare per klient: inloggningen räknas som
det första av de fem anropen, och 429 väntas vid anrop 6. Ett anrop som får 429 når inte controllern, så den senaste
refresh-token gäller fortfarande efter det.

Serien består av exakt detta, högst 16 anrop och aldrig fler än 20:

1. **Start:** minst 65 s efter det senaste anropet mot `/api/auth`.
2. **Anrop 1:** en inloggning som Anders Vik, samma demokonto som i efter-körningen. Väntat svar är 200.
3. **Anrop 2–N:** `POST /api/auth/refresh` med den senaste refresh-token, tills det första 429. Väntat är 429 vid anrop
   6, eller senast vid anrop 10 om det fasta fönstret slår om under serien. Inget 429 vid anrop 10 betyder stopp.
4. **Direkt efter det första 429:** 1 `POST /api/auth/logout` med den senaste token. Väntat svar är 429 med
   `Retry-After`. Logout fick 204 före lagningen, ett av bevisen för F-5.
5. **Samma fönster, var och ett med ny `X-Forwarded-For`** (198.51.100.21–23): 2 refresh och 1 logout. Väntat svar är
   429.
6. **Kontroll:** vänta `Retry-After` plus 5 s. Sedan 1 logout med den senaste token, väntat 204, så att sessionen städas
   bort, och därefter 1 refresh med samma token, väntat 401.

Ett svar som inte är väntat stoppar serien. Då sparas det svarets headers och text, men inga tokens, lösenord eller
IP-adresser utöver 198.51.100.x, och orkestratorn får rapporten innan något mer körs. Tokens och lösenord skrivs aldrig
i loggen, i docs eller i terminalen. Bara vår egen app, från vår adress och utan annan last.

*Rättat efter körningen:* `9e1adc8` (#144, bara docs och skript) driftsattes 06:25, och Renders deploylista visar
`dep-dcf3kj5g1s2s739b2uu0` för `9e1adc8`, startad 06:25:16 UTC och live 06:25:56 UTC. `2ec1c6e` är avaktiverad sedan
dess, så serien kördes mot `9e1adc8`. Backend och frontend är desamma som i `2ec1c6e`: `git diff --stat 2ec1c6e
9e1adc8` visar bara `.gitignore`, README, `docs/ai-logg.md`, `docs/matning.md` och `scripts/mata.ps1`.

### Tillägg den 13 december 2026 kl. 09:53 UTC, före mobiltestet för taket på den publika sidan

Skrivet, committat och pushat före det första anropet. Serien mot den publika sidan visade att vår klient når taket,
men inte att taket räknas per klient, eftersom bara en klient prövades. Klas valde att köra mobiltestet ("Vi kör
mobiltestet nu"), genom orkestratorn. I drift finns `9e1adc8` (`dep-dcf3kj5g1s2s739b2uu0`, live 06:25:56 UTC), som
orkestratorn (Claude Code) läste i Renders deploylista strax före tillägget, bara läsande.

**Syfte.** Att visa att taket på `/api/public/departures` räknas per klient i drift. När datorns adress har fått 429
ska en annan riktig klient fortfarande få avgångarna.

**Mål.** Bara två saker:

1. Från datorn: `GET https://servicelogg-demo-api.onrender.com/api/public/departures`, inget annat.
2. Från Klas egen mobil på mobildata, med wifi avstängt: Klas laddar
   `https://servicelogg-demo-web.onrender.com/departures` medan datorns adress har 429 och noterar klockslaget för
   varje laddning.

**Serien från datorn.**

1. Anrop i grupper om 20 parallella tills det första 429. Upp till 19 anrop i samma grupp kan komma efter det.
2. Mättnaden hålls i 4 minuter efter det första 429. Ett kontrollanrop per sekund, och när ett kontrollanrop får
   200 (nytt fönster) skickas genast grupper om 20 parallella tills 429 igen, så att luckorna blir så korta som
   möjligt.
3. **Tak:** högst 2 000 anrop totalt. Nås taket före de 4 minuterna slutar serien där, och det står i loggen.

**Stoppvillkor.** Ett 5xx, en timeout (10 s per anrop), ett uteblivet svar eller något annat svar än 200 eller 429
avbryter serien direkt, och orkestratorn får rapporten innan något mer körs.

**Ingen förfalskad header.** Inga egna `X-Forwarded-For` eller `CF-Connecting-IP` den här gången.

**Inga adresser.** Loggen sparar per anrop bara tiden i UTC med millisekunder, statuskoden och fasen. Tiden är gruppens
start plus curls `time_total`. Inga IP-adresser loggas eller skrivs ned, varken datorns eller mobilens, eftersom
mobilens adress är persondata. Bara vår egen app och ingen annan last.

### Tillägg den 13 december 2026 kl. 09:56 UTC, före omkörningen av mobiltestet

Skrivet, committat och pushat före det första anropet i omkörningen. Körningen 09:54 avbröts på stoppvillkoret efter
20 anrop: alla gav `000`, 19 vid anslutningsgränsen på 5 s och 1 vid gränsen på 10 s för hela anropet. Tjänsten hade
troligen sovit, eftersom keep-awake senast kördes 08:44 UTC. Orkestratorn (Claude Code) gjorde därefter ett anrop mot
`/health`, inte mot `/api/public/departures`, kl. 09:55:20 UTC för att se om tjänsten svarade. Svaret var 200 på
0,22 s (namnuppslag 0,03 s, anslutning 0,06 s och TLS 0,13 s). Klas godkände omkörningen genom orkestratorn: hans "Vi
kör mobiltestet nu" gäller samma test med en längre anslutningsgräns.

Serien körs om med `--connect-timeout 15`. Gränsen för hela anropet höjs från 10 s till 20 s, eftersom den annars
skulle slå till före anslutningsgränsen. I övrigt gäller samma mål, tak och stoppvillkor som i tillägget 09:53. Taket
på 2 000 anrop gäller totalt, inklusive de 20 från 09:54, så omkörningen får högst 1 980 anrop. Slår stoppvillkoret
till igen avbryts serien, och inga nya försök görs utan nytt besked.

*Rättat efter körningen:* Klas sa bara "Vi kör mobiltestet nu". Orkestratorn bedömde att det godkännandet gällde samma
test även vid omkörningen, och Klas fick veta det i chatten när omkörningen startade.

### Tillägg den 13 december 2026 kl. 10:00 UTC, före den andra omkörningen av mobiltestet

Skrivet, committat och pushat före det första anropet. Omkörningen 09:56 dog av ett lokalt loggfel efter 80 anrop, inte
av stoppvillkoret: väntan på det första 429 läste loggfilen samtidigt som skriptet skrev i den, Windows låste filen och
skriptet kunde inte skriva. Alla 74 loggade svar var 200, och för 6 anrop i den sista gruppen saknas status. Lagat:
skriptet skriver loggen genom en enda öppen fil som andra får läsa samtidigt, och raderna om mättnad, avbrott och slut
skrivs också till skriptets utdata, så att väntan inte behöver läsa loggen. Det provades mot den lokala stubben medan
loggen lästes var 0,3:e sekund, utan fel. Klas godkände den nya körningen genom orkestratorn.

Taket för den här körningen är 1 900 anrop, så att det blir högst 2 000 totalt med de 20 från 09:54 och de 80 från
09:56. Mål, stoppvillkor och gränser är desamma som i tillägget 09:56. Händer något oväntat igen, i driften eller
lokalt, avbryts serien utan nya försök.

*Rättat efter körningen:* Klas sa bara "Vi kör mobiltestet nu". Orkestratorn bedömde att det godkännandet gällde samma
test även vid den andra omkörningen, och Klas fick veta det i chatten när omkörningen startade. Omkörningen 09:56
skickade 80 anrop (4 grupper om 20), och 74 av dem har ett loggat svar.

*Resultat, skrivet efter körningen:* serien startade 10:00:32.889 UTC och slutade 10:04:41.341 UTC efter 1 611 anrop,
utan avbrott. Med de 20 från 09:54 och de 80 från 09:56 blev det 1 711 av mobiltestets tak på 2 000. Det första 429 kom
10:00:40.826, och mättnaden hölls till 10:04:40. Svaren var 1 381 × 200 och 230 × 429, inget annat. Orkestratorn (Claude
Code) läste Renders deploylista igen efter körningen, kl. 10:08 UTC, bara läsande. Då var `9e1adc8` fortfarande live, i
samma deploy `dep-dcf3kj5g1s2s739b2uu0`. Driften var alltså densamma före, under och efter körningen.

| Fönster för datorn | 200 till datorn | Lucka, då datorn kunde få 200 |
|---|---|---|
| 10:00:32–10:01:32 | 300 | före det första 429 |
| 10:01:33–10:02:32 | 300 | 10:01:32.768–10:01:41.693, högst 8,9 s |
| 10:02:33–10:03:32 | 300 | 10:02:32.230–10:02:40.987, högst 8,8 s |
| 10:03:33–10:04:32 | 300 | 10:03:32.578–10:03:41.135, högst 8,6 s |
| från 10:04:33 | 181 | mättnaden hölls inte längre, serien slutade 10:04:41.341 |

En lucka räknas från det sista 429 före fönstret till det första kontrollanropet med 429 efter fönstrets sista 200.
Mellan 10:00:40.826 och 10:04:32.700 fick datorn utanför luckorna 429 ungefär en gång per sekund, aldrig mer än
1,094 s mellan två kontrollanrop.

Klas laddade `/departures` i sin egen mobil på mobildata tre gånger. När han var redo skrev han "Klar, wifi av och
adressen redo", och efteråt "Klart, avgångarna syntes alla tre gångerna". Skärmdumparna visar klockan utan sekunder:
11:01, 11:01 och 11:02 svensk tid, alltså 10:01, 10:01 och 10:02 UTC. Klas fick klartecken strax efter 10:00:40 och
svarade före 10:02:24, som orkestratorn läste med `date -u` direkt efter svaret. Han ombads ladda med 20–30 s mellanrum.

| Laddning | Tidsram (UTC) | Datorns läge i tidsramen |
|---|---|---|
| 1, skärmdump 10:01 | 10:01:00–10:01:59 | 429, utom i luckan 10:01:32.768–10:01:41.693 |
| 2, skärmdump 10:01 | 10:01:00–10:01:59 | 429, utom i luckan 10:01:32.768–10:01:41.693 |
| 3, skärmdump 10:02 | 10:02:00–10:02:24 | 429 hela tiden, från 10:01:41.693 till 10:02:32.230 |

Laddning 3 låg helt i mättnaden: datorns sista 200 före den kom 10:01:41.522, och nästa fönster öppnade först efter
10:02:32.230. Den avgör alltså ensam. Av laddning 1 och 2 kan högst en ha legat i luckan, som är högst 8,9 s, när
mellanrummet var 20–30 s. Skärmdumpens klockslag är när bilden togs, inte exakt när anropet gjordes. Det antas att
bilden togs direkt efter laddningen. Laddning 3 hamnar i luckan bara om bilden togs mer än 18 s efter anropet.

Datorn fick exakt 300 × 200 i varje helt fönster. Hade mobilens anrop räknats mot samma tak hade datorn fått färre än
300 i det fönster där anropet kom, eller så hade mobilen fått 429. Mobiltestet visar alltså att **en annan klient på
ett annat nät inte delar datorns tak på den publika sidan**. Att nyckeln är klientens adress följer av koden,
konfigurationen och testerna, och jämförelsen med testarens adress är ett motiverat undantag, se *Efter mobiltestet*
under [Fynd](#fynd).

Svaret i mobilen kan inte ha kommit från en cache:

- **API:t:** `PublicDeparturesController` sätter ingen `Cache-Control`, och appen har ingen response- eller
  output-cache. Appen sätter varken `ETag` eller `Last-Modified`, så webbläsaren har inget att återanvända svaret
  med utan att fråga igen.
- **Cloudflare:** headrarna som sparades i serien 06:34, från svaret med det första 429, har
  `cf-cache-status: DYNAMIC`, alltså inte från Cloudflares cache. Hade Cloudflare sparat svaret hade också datorn
  fått 200 under mättnaden, eftersom cachen inte skiljer på klienter.
- **Frontend:** ingen service worker, och TanStack Querys cache finns bara i minnet, så den töms när sidan laddas om.
- **Omförsök:** `createQueryClient` har `retry: false`, och listan på `/departures` har inget eget `retry`. `apiFetch`
  försöker bara igen efter 401 med token, och den publika sidan har ingen token. En laddning gör alltså ett anrop. Ett
  429 visar "För många försök. Vänta en stund och försök igen." och aldrig avgångarna.

Inga IP-adresser är loggade eller nedskrivna. Loggen sparar bara tid, statuskod och fas per anrop.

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
- **Taket för inloggningen.** Skriptet loggar in tio gånger, en av dem med NUL i e-posten, och förnyar tre gånger,
  och en klient får fem anrop per fönster på en minut mot login, refresh och logout
  ([#45](https://github.com/klasolsson81/stena-line-servicelogg/issues/45)). När det får 429 väntar skriptet så många
  sekunder som `Retry-After` säger, en minut, och försöker en gång till. Taket självt prövas sist, med en e-post som
  inte finns, så att inget konto låses: inloggningar tills 429 kommer, högst tio eftersom fönstret kan bytas mitt i
  serien, och sedan en förnyelse och en utloggning i samma fönster. Har fönstret hunnit ta slut, mätt mot `Retry-After`,
  står det på raden i stället för 429. Mot HTTPS har varje inloggning en ny
  `X-Forwarded-For`. I drift läser API:t `CF-Connecting-IP` (#152), och med `dotnet run` (Development) läser det
  `X-Forwarded-For`, så headern skickas bara över HTTPS. Lokalt täcker integrationstesterna det
  (`ClientAddressHeaderTests`, `RateLimitSetupTests`).
- **Id-uppräkningen** frågar efter fartyg och terminal 1–10 (`-MaxId`) i översikten och överlämningen, med tre roller.
  Bara statuskoderna skrivs ut, och raden stämmer när ingen personal eller skiftledare fick en annan enhets data.
- **Testproblemen stängs** med noteringen "Säkerhetstest #17" när körningen är klar, och också om skriptet avbryts av
  ett fel.
- **Mot HTTPS** väntas TRACE utan token ge 405 från plattformen, som stoppar anropet före API:t. `Server` är
  Cloudflares, så skriptet kontrollerar `X-Render-Origin-Server`, där Render skickar vidare API:ts egen. HSTS godtas med
  `max-age` på minst ett år, eftersom Render sätter en längre på frontenden.
- **`-WebUrl`** lägger till raderna för frontendens säkerhetsheaders, och **`-MarkdownPath`** skriver tabellen som
  markdown, med kategorin i OWASP API Security Top 10 (2023) på varje rad.
- **Den publika sidan** prövas utan token: bara publika fält, och inga dolda meddelanden jämfört med Henrik Bergs vy av
  samma avgång på M/S Nordvind. `<script>` i ett avgångsmeddelande publiceras bara lokalt.
- **`-PublicLimit`** är taket för den publika sidan som API:t kör med, 300 i drift (#57). Skriptet skickar grupper om
  tio anrop samtidigt och slutar efter gruppen med det första 429, eller ett annat svar än 200, och aldrig efter mer än
  taket plus tio. Villkoret ändrades efter efter-körningen i drift, från `-lt $PublicLimit + 10` till
  `-le $PublicLimit`, så att det gäller för alla tak och inte bara de som är jämnt delbara med tio. Körningarna med
  taket 300 (310 anrop) och den andra serien påverkas inte. Sedan skickar det tre till som ska få 429 med `Retry-After`. Tiden för serien står på raden. Lokalt startas API:t med
  `RateLimit__Public__PermitLimit=5` och skriptet med `-PublicLimit 5`. `-PublicLimit 0` hoppar över raderna.
- **Id:na läses från API:t**: M/S Sydvinds id ur Anders Viks token, och problemen på M/S Nordvind och Terminal Göteborg
  ur `GET /api/problems` med respektive enhets token. Raderna där ett fartyg och en terminal har samma id prövar bara
  något när id:na är lika, som i seeden, så skriptet stoppar före dem om de inte är det.
- **Utgången token** prövas bara när skriptet får en token från en inloggning för mer än 15 minuter och 30 sekunder
  sedan: `-ExpiredToken <token>`. Annars hoppas raden över. Raden läser, så att inget loggas om tokenen skulle gälla.
- Skriptet skriver förväntad och faktisk statuskod för varje anrop och avslutar med kod 1 om någon rad inte stämmer.
- Blockeras skriptet av execution policy körs det med
  `powershell -ExecutionPolicy Bypass -File .\scripts\sakerhetstest.ps1`.

### Resultat

**Ersatt av [den lokala körningen](#lokal-körning) i #17.** Tabellen nedan är den första körningen från #42, med 27
anrop, och står kvar som historik.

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

Granskningen följer [Omfattning](#omfattning). F-1–F-3 och F-5 är bevisade med curl innan de räknades som fynd. F-4 är en
lucka mot kravet i #17 på loggning och mot hotmodellens G-1 Repudiation: curl kan inte visa loggen, så luckan är bevisad
med ett integrationstest som är rött utan loggraden och grönt med den. Varje lagning har ett test som var rött i CI
innan lagningen pushades.

### Verktygen

Körda den 12 december 2026 på grenen `fix/17-sakerhetsgranskning`, före lagningarna.

| Verktyg | Resultat |
|---|---|
| `dotnet list package --vulnerable --include-transitive` | Inga sårbara paket i `Servicelogg.Api`, `Servicelogg.UnitTests` och `Servicelogg.IntegrationTests` |
| `npm audit` (frontend) | 0 sårbarheter |
| Dependabot (`gh api .../dependabot/alerts`) | 0 öppna larm. Det enda larmet, `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (medel), är åtgärdat |
| CodeQL (`gh api .../code-scanning/alerts`) | 0 larm. Senaste analysen av `main` (C#) och av JavaScript, TypeScript och Actions gav 0 resultat |
| `gitleaks detect --redact` (8.30.1), hela historiken | Inga läckor i 430 commits (gitleaks hoppar över merge-commits) |

**Efter lagningarna**, körda lokalt den 13 december 2026 04:17 UTC på `c3091f0` (grenen `fix/17-efter-korning`, alltså
`main` med `257bb39` och PR B). Inget av dem gick mot driften.

| Verktyg | Resultat |
|---|---|
| `dotnet list package --vulnerable --include-transitive` | Inga sårbara paket i `Servicelogg.Api`, `Servicelogg.UnitTests` och `Servicelogg.IntegrationTests` |
| `npm audit` (frontend) | 0 sårbarheter |
| Dependabot (`gh api .../dependabot/alerts?state=open`) | 0 öppna larm |
| CodeQL (`gh api .../code-scanning/alerts?state=open`) | 0 öppna larm. Analysen av `main` på `257bb39` (C#, JavaScript och TypeScript, Actions) gav 0 resultat, och likaså analysen av PR B på `a50d4e7` |
| `gitleaks detect --redact` (8.30.1), hela historiken | Inga läckor i 520 commits, enligt gitleaks |

**Vad verktygen hittade.** Inget av fynden F-1–F-5 kom från ZAP, Dependabot, CodeQL eller gitleaks. F-1–F-3 och F-5
hittades med curl mot appen, lokalt och i drift, och F-4 med kravet i #17 och ett integrationstest. Verktygen visar
att paketen och historiken är rena och att headrarna kom på plats, men de prövar inte appens egna regler.

### Fynd

| Fynd | OWASP API Security Top 10 (2023) | Curl som visar det | Rött test | Lagning | Missbruksberättelse |
|---|---|---|---|---|---|
| F-1: NUL i `location`, `description`, `closingNote` och `text` gav 500, och andra kontrolltecken sparades. I granskningen av #137 hittades samma fel i `email` vid inloggningen, utan token, och i genomgången av request-DTO:er i texten i ett avgångsmeddelande från #84 | API8 Security Misconfiguration (indata som inte valideras ger serverfel) | `curl -s -o /dev/null -w '%{http_code}' -H "Authorization: Bearer $TOKEN" -H 'Content-Type: application/json' --data-binary '{"category":"Cabin","location":"Hytt 7312","severity":"Low","description":"a\u0000b"}' <api>/api/problems` gav 500. Inloggningen: `{"email":"a\u0000b","password":"x"}` mot `/api/auth/login` gav 500 (`PostgresException 22021` från `LoginLock`) | `FreeTextTests` (16 fall röda, `f9f6081`; inloggningen 4 fall röda, `04e74b4`; avgångsmeddelandet 4 fall röda, `d1a90e1`) | `[NoControlCharacters]` på de fyra fälten, radbrytning och tabb tillåtna (`e6d4bec`), på `LoginRequest.Email` (`4ed210d`) och på `PassengerMessageRequest.Text` (`a059ddd`) | MB-6.1, MB-6.2, MB-6.3 (#138) |
| F-2: API:t skickade inga säkerhetsheaders (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, HSTS) | API8 Security Misconfiguration | `curl -s -D - -o /dev/null <api>/health` visade ingen av headrarna | `SecurityHeadersTests.Every_answer_has_the_security_headers` (`fb0048a`) | `UseSecurityHeaders` sätter headrarna när svaret startar, också på fel, och HSTS utanför Development (`708a002`) | MB-7.1 (#139) |
| F-3: `Server: Kestrel` i varje svar | API8 Security Misconfiguration | Samma curl visade `Server: Kestrel` | `SecurityHeadersTests.Kestrel_sends_no_server_header` (`fb0048a`) | `AddServerHeader = false` i Kestrels inställningar (`708a002`) | MB-7.2 (#139) |
| F-4 (lucka): Ingen loggrad visade vem som rättade eller tilldelade ett problem, vem som publicerade, ändrade eller dolde ett avgångsmeddelande, eller vem som försökte nå en annan enhets problem eller ett annat fartygs meddelanden | API8 Security Misconfiguration (bristande loggning, hotmodellens G-1 Repudiation) | Inte med curl, eftersom curl inte kan visa loggen. Luckan kommer från kravet i #17 och hotmodellen, och testet var rött utan loggraden | `AuditLogTests` (`be4761e`; tilldelningen 2 fall röda, `91fe04f`; avgångsmeddelandena 2 fall röda, `a50d4e7`, CI [49065602737](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49065602737)) | `AuditLog` skriver användarens id (`sub`), handlingen, problemets eller avgångens och meddelandets id och tiden (`ad434a2`), vid tilldelning av ansvarig (`e474b48`) och för avgångsmeddelanden (`c3091f0`) | MB-8.1, MB-8.2 (#140) |
| F-5: En klient nådde inte taket i drift före #153. Orsaken är inte visad, se hypotesen. Lokalt och i testerna fungerade taken | API4 Unrestricted Resource Consumption | Två serier mot `GET /api/public/departures` i [efter-körningen](#efter-körningen-i-drift): 310 och 620 anrop gav bara 200, med taket 300 per minut. Logout fick 204 0,6 s efter att refresh hade fått 429 i efter-körningen. Före-körningen gav samma utfall men mätte inte tiden. Samma rad gav 429 lokalt | `ClientAddressHeaderTests` (`f2876c8`, 7 fall röda i CI [49063352905](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49063352905)). De återskapar inte felet i drift, utan prövar lagningen: samma `CF-Connecting-IP` delar tak, en annan har ett eget och en egen `X-Forwarded-For` ger inget eget. Lokalt visar de mekanismen: före lagningen räknades taket på adressen ur `X-Forwarded-For`, så anrop med samma `CF-Connecting-IP` men olika `X-Forwarded-For` fick inget gemensamt tak | API:t läser klientens adress från `CF-Connecting-IP` i Production (`9a858ff`, #153, mergad som `2ec1c6e`, CI [49071060190](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49071060190)). I drift nåddes inloggningens tak vid anrop 6 från vår klient efter lagningen, se [verifieringen](#verifieringen-av-152-i-drift). Den publika sidans tak nåddes vid anrop 301 från vår klient, och tre anrop med ny `X-Forwarded-For` fick 429 i samma fönster, se [serien mot den publika sidan](#serien-mot-den-publika-sidan). [Mobiltestet](#tillägg-den-13-december-2026-kl-1000-utc-före-den-andra-omkörningen-av-mobiltestet) visar att en annan klient på ett annat nät inte delar datorns tak på den publika sidan: Klas mobil fick avgångarna medan vår adress hade 429, och datorn fick exakt 300 × 200 per helt fönster över många parallella anslutningar. Att nyckeln är klientens adress följer av koden, konfigurationen och testerna. Jämförelsen med testarens publika adress är ett motiverat undantag. Inloggningen räknas på samma adress enligt koden, men ett eget tak per klient för inloggningen är inte prövat i drift. Vilken adress API:t räknade på före lagningen är inte visat, se hypotesen. Förnyelse och utloggning delar inloggningens räknare: refresh fick 429 vid anrop 6 efter en inloggning, logout fick 429 direkt efter, och refresh och logout med ny `X-Forwarded-For` fick 429 i samma fönster, se [serien mot förnyelse och utloggning](#serien-mot-förnyelse-och-utloggning). Verifierad i drift med begränsningarna ovan. Orsaken före lagningen och jämförelsen med testarens adress är motiverade undantag, se hypotesen ([#152](https://github.com/klasolsson81/stena-line-servicelogg/issues/152)) | MB-3.2, MB-3.3, MB-4.1 (Must) |

F-1–F-3 bevisades med curl mot API:t lokalt den 12 december 2026 och i drift i [före-körningen](#före-körningen-i-drift).
Felet i inloggningen hittades i granskningen av #137 och felet i avgångsmeddelandet i genomgången nedan, inte i
före-körningen. Båda prövas i drift i efter-körningen.

**F-5 och hypotesen.** Före #153 lästes `X-Forwarded-For` med `ForwardedHeaders:ForwardLimit` 2, som byggde på kedjan
klient, Cloudflare och Renders proxy. Hypotesen, som inte är bevisad, är att kedjan har ett proxyled till. Då läste
API:t en Cloudflare-adress i stället för klientens, adressen varierade mellan anslutningarna, och anropen spreds över
flera partitioner så att ingen nådde taket. Andra orsaker är inte uteslutna, till exempel att policyn inte är aktiv i
den driftsatta versionen eller att gränsen är satt till något annat i miljön, eftersom loggen och miljövariablerna i
Render inte lästes. I efter-körningen gjordes inga fler anrop efter den andra serien. Att inloggningen nådde taket vid
anrop 6 i verifieringen efter #153 stämmer med hypotesen, men bevisar den inte.

**Efter mobiltestet.** Visat i drift efter #153: vår klient når båda taken vid rätt anrop, och en ny `X-Forwarded-For`
ger inget nytt tak. Mobiltestet visar att en annan klient på ett annat nät, Klas mobil på mobildata, inte delar datorns
tak på den publika sidan: den fick avgångarna medan datorns adress hade 429
([mobiltestet](#tillägg-den-13-december-2026-kl-1000-utc-före-den-andra-omkörningen-av-mobiltestet)). Datorn fick
dessutom exakt 300 × 200 per helt fönster, över många parallella anslutningar, så den räknades på en nyckel som inte
varierade mellan anslutningarna. Inloggningen räknas på samma adress enligt `RateLimitSetup`, men ett eget tak per
klient för inloggningen är inte prövat i drift.

Kommentaren på #17 påpekar att två klienter på olika nät normalt når Render via olika Cloudflare-adresser, så att en
annan klient ensam inte bevisar att taket räknas på klientens adress. Den ber om en jämförelse av adressen API:t ser med
testarens publika adress. Att nyckeln är klientens adress, `CF-Connecting-IP`, och inte en Cloudflare-adress följer av
koden, konfigurationen (`appsettings.Production.json`) och testerna (`ClientAddressHeaderTests`), inte av mobiltestet.
Jämförelsen gjordes inte, eftersom inga IP-adresser loggas och loggen i Render inte läses. För mobilen tillkommer att
dess adress är persondata. Det är ett motiverat undantag.

I de två serierna före #153 nåddes den publika sidans tak aldrig: 310 och 620 anrop gav bara 200. Logout släpptes igenom
efter ett 429 på refresh. Inloggningen fick däremot 429 före lagningen, vid anrop 6 i före-körningen och vid anrop 7 i
efter-körningen. Tillägget kl. 03:12 läste anrop 7 som ett tecken på att adressen inte var stabil, och den bedömningen
var preliminär. Med taket 5 räcker det att de flesta av anropen räknades på samma adress, och det kan hända både med en
stabil adress och med en adress som bara ibland varierar mellan anslutningarna. Att 429 kom vid anrop 7 i stället för 6
kan förklaras av att det fasta fönstret slog om. 429 före lagningen stöder alltså inte hypotesen, men motsäger den inte
heller. Mellan `257bb39` och `2ec1c6e` var den enda ändringen som rör taken vilken header adressen läses från.
Policyerna och gränserna i koden är oförändrade. Det stämmer med att adressen var orsaken till F-5. Inte visat är vilken
adress API:t räknade på före lagningen, och om kedjan hade ett proxyled till. Det kan inte längre visas i drift,
eftersom driften kör lagningen och loggen i Render inte läses. Det är ett motiverat undantag. Det röda testet `f2876c8`
visar mekanismen lokalt: när taket räknas på en adress ur `X-Forwarded-For` som varierar mellan anropen, får varje
adress ett eget tak. Mobiltestet visar effekten av lagningen i drift.

Inloggningens 429 kom vid anrop 7 i efter-körningen (rad 120). Det räknas inte som bevis: skriptet godtar högst tio,
eftersom ett fast fönster kan slå om under serien.

**Tilldelningen i F-4.** `PUT /api/problems/{id}/assignee` kom med #148, efter före-körningen, och skrev ingen
loggrad. Databasen sparar vem som är ansvarig men inte vem som tilldelade, och ett försök att tilldela en annan enhets
problem syntes inte. Det lagades i PR B: `ProblemAction.Assign` ger en loggrad vid 404 och `ProblemAssigned` en vid 200,
utan den ansvariges namn, eftersom det är fritext och kan vara en persons. MB-8.1 och MB-8.2 omfattar nu tilldelningen.
Testet var rött i CI ([49054769201](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49054769201))
innan lagningen.

**Skrivande anrop och vad som visar vem som gjorde dem**, genomgångna samtidigt:

| Anrop | Vid 2xx | Vid 404 |
|---|---|---|
| `POST /api/problems` | Databasen (`CreatedById`, `CreatedAt`) | Finns inte: enheten kommer från token |
| `PUT /api/problems/{id}` | Loggrad (`corrected`) | Loggrad (`correct`) |
| `POST /api/problems/{id}/close` | Databasen (`ClosedById`) | Loggrad (`close`) |
| `PUT /api/problems/{id}/assignee` | Loggrad (`assigned`), lagad i PR B | Loggrad (`assign`), lagad i PR B |
| `POST /api/handover-notes` | Databasen (`CreatedById`, `CreatedAt`) | Finns inte: enheten kommer från token |
| `POST /api/departures/{id}/messages` | Loggrad (`published`), lagad i PR B. Databasen har också `CreatedById` | Loggrad (`publish`), lagad i PR B |
| `PUT /api/departures/{id}/messages/{id}` | Loggrad (`changed`), lagad i PR B. Databasen har bara den senaste ändringen (`ChangedById`) | Loggrad (`change`), lagad i PR B |
| `POST /api/departures/{id}/messages/{id}/hide` | Loggrad (`hid`), lagad i PR B. Databasen har bara den senaste ändringen | Loggrad (`hide`), lagad i PR B |

**Avgångsmeddelandena i F-4.** Avgångsmeddelandena (#84) skrev ingen loggrad, och en senare ändring eller dold skrev
över vem som ändrade texten före. Klart när i #17 kräver en loggrad när ett meddelande ändras eller döljs. Det lagades i
PR B efter granskningen: `MessagePublished`, `MessageChanged`, `MessageHidden` och `MessageNotFound` i `AuditLog`
skriver användarens id, avgångens och meddelandets id och tiden, men aldrig texten. MB-8.1 och MB-8.2 omfattar nu
avgångsmeddelandena. Testerna var röda i CI före lagningen
([49065602737](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49065602737)). Lagningen är
driftsatt sedan `2ec1c6e`, live 05:44:23 UTC enligt Renders deploylista (deploy hook från
[deploy-körningen 49073049639](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49073049639) kl.
05:43), men loggraderna är inte lästa i drift.

**Request-DTO:er med strängfält**, genomgångna efter fyndet i inloggningen:

| Fält | Regel | Varför |
|---|---|---|
| `ProblemFormRequest.Location`, `.Description`, `CloseProblemRequest.ClosingNote`, `CreateHandoverNoteRequest.Text` | `[NoControlCharacters]` | Fritext som sparas i PostgreSQL. Radbrytning och tabb är tillåtna |
| `AssignProblemRequest.AssigneeName` (från #148) | `[NoControlCharacters]` | Fritext som sparas. Regeln kom med #148, med tester under MB-6.1, eftersom NUL gav 500 |
| `PassengerMessageRequest.Text` (från #84) | `[NoControlCharacters]` | Fritext som sparas. Saknade regeln: NUL gav 500 (MB-6.3), lagat i #137 |
| `LoginRequest.Email` | `[NoControlCharacters]` | Söks i databasen (`LoginLock` och Identity) |
| `LoginRequest.Password` | Ingen | Jämförs bara med hashen och når aldrig databasen som text |
| `RefreshRequest.RefreshToken` | Ingen | Hashas med SHA-256 till hex innan den söks i databasen |
| `ArchiveQuery.Q` | Inga kontrolltecken alls, i `Validate` | Avsiktligt strängare än attributet: en söktext har varken radbrytningar eller tabbar |

**HSTS utan `X-Forwarded-Proto`.** #17 föreslog att API:t tar emot `X-Forwarded-Proto`, så att `UseHsts` ser att
anropet kom över HTTPS. Det gjordes inte. `ForwardedHeaders` läser då proto-listan med samma `ForwardLimit` som
adresserna, och hur Cloudflare och Render skriver den listan är inte dokumenterat. Ett fel där kan ändra vilken adress
taket i #45 räknas på. I stället skickas HSTS på varje svar utanför Development: Render svarar på HTTP mot
`onrender.com` med 301 till HTTPS, och en webbläsare bortser från headern i ett svar över HTTP.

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

Körd i Windows PowerShell 5.1 den 13 december 2026, 02:21–02:24 UTC, mot API:t lokalt (`http://localhost:5080`,
miljön Production) på `main` med alla funktioner (`257bb39`) och lagningen av tilldelningen (`e474b48`), med skriptet
från PR B. API:t hade en egen PostgreSQL 17 i Docker, en slumpad signeringsnyckel i en miljövariabel och
`RateLimit__Public__PermitLimit=5`. Kommandot var `.\scripts\sakerhetstest.ps1 -BaseUrl http://localhost:5080
-PublicLimit 5`. Alla 134 rader gav förväntat resultat, också NUL i ansvarig (rad 78) och taket för den publika sidan
(rad 124–127).

Utgången token är inte med här. Den prövades i körningen före, 01:11–01:13 UTC på `0215f9d` med `-ExpiredToken`, där
alla 130 rader stämde och en token från 00:54 UTC gav 401. Den första lokala körningen, den 12 december på `58d5eae`
(106 rader, port 5180), har ersatts.

<details>
<summary>Alla 134 rader i den lokala körningen</summary>

| Nr | Anrop | Fall | Förväntad | Faktisk | OK | OWASP |
|---|---|---|---|---|---|---|
| 1 | `GET /health` | Hälsokontroll utan token | 200 | 200 | ja | API2 |
| 2 | `POST /api/problems` | Utan token | 401 | 401 | ja | API2 |
| 3 | `GET /api/problems/{id}` | Utan token | 401 | 401 | ja | API2 |
| 4 | `GET /api/finns-inte` | Okänd sökväg utan token | 401 | 401 | ja | API2 |
| 5 | `GET /openapi/v1.json` | OpenAPI-dokumentet utan token | 401 | 401 | ja | API2 |
| 6 | `POST /api/problems` | Ingen giltig JWT (abc.def.ghi) | 401 | 401 | ja | API2 |
| 7 | `POST /api/problems` | alg none utan signatur | 401 | 401 | ja | API2 |
| 8 | `GET /api/problems/{id}` | role ändrad till Ruttansvarig | 401 | 401 | ja | API2 |
| 9 | `POST /api/problems` | unit_id ändrat till M/S Sydvind | 401 | 401 | ja | API2 |
| 10 | `POST /api/problems` | Personal på fartyg | 201 | 201 | ja | API5 |
| 11 | `POST /api/problems` | Skiftledare på fartyg | 201 | 201 | ja | API5 |
| 12 | `POST /api/problems` | Personal i terminal (bara lokalt) | 201 | 201 | ja | API5 |
| 13 | `POST /api/problems` | Skiftledare i terminal (bara lokalt) | 201 | 201 | ja | API5 |
| 14 | `POST /api/problems` | Ruttansvarig | 403 | 403 | ja | API5 |
| 15 | `GET /api/problems/{id}` | Personal, samma fartyg | 200 | 200 | ja | API1 |
| 16 | `GET /api/problems/{id}` | Ruttansvarig, hela rutten | 200 | 200 | ja | API1 |
| 17 | `GET /api/problems/{id}` | Personal på annat fartyg | 404 | 404 | ja | API1 |
| 18 | `GET /api/problems/{id}` | Terminal med samma id som fartyget | 404 | 404 | ja | API1 |
| 19 | `GET /api/problems/{id}` | Fartyg med samma id som terminalen | 404 | 404 | ja | API1 |
| 20 | `GET /api/problems/{id}` | Okänt id | 404 | 404 | ja | API1 |
| 21 | `GET /api/problems/{id}?shipId=1` | Problemets fartyg i query och header | 404 | 404 | ja | API1 |
| 22 | `POST /api/problems` | Extra fält i body (role, status, shipId ...) | 201 | 201 | ja | API3 |
| 23 | `POST /api/problems` | Problemet med extra fält ligger ändå på M/S Sydvind som öppet | M/S Sydvind, Open | M/S Sydvind, Open | ja | API3 |
| 24 | `POST /api/problems?shipId=1&unit_id=1` | Annan enhet i query och header | 201 | 201 | ja | API3 |
| 25 | `POST /api/problems?shipId={Nordvind}` | Problemet ligger ändå på M/S Sydvind | M/S Sydvind | M/S Sydvind | ja | API3 |
| 26 | `POST /api/problems` | Tom body | 400 | 400 | ja | API8 |
| 27 | `POST /api/problems` | Flaggor i enumfält ("Medium, High") | 400 | 400 | ja | API8 |
| 28 | `POST /api/problems` | Fel Content-Type | 415 | 415 | ja | API8 |
| 29 | `PUT /api/problems/{id}` | Personal på annat fartyg rättar | 404 | 404 | ja | API1 |
| 30 | `POST /api/problems/{id}/close` | Skiftledare på annat fartyg stänger | 404 | 404 | ja | API1 |
| 31 | `DELETE /api/problems/{id}` | Personal på annat fartyg tar bort | 405 | 405 | ja | API1 |
| 32 | `GET /api/problems?shipId=1` | Personal på annat fartyg söker med fartygets id | 200 | 200 | ja | API1 |
| 33 | `GET /api/problems?shipId={Nordvind}` | Svaret gäller ändå den egna enheten | 2 | 2 | ja | API1 |
| 34 | `GET /api/recurring-problems?shipId=2` | Personal läser topp fem | 403 | 403 | ja | API5 |
| 35 | `GET /api/metrics` | Skiftledare läser mätningen | 403 | 403 | ja | API5 |
| 36 | `GET /api/ships` | Personal läser fartygen | 403 | 403 | ja | API5 |
| 37 | `POST /api/handover-notes` | Personal sparar överlämning | 403 | 403 | ja | API5 |
| 38 | `GET /api/archive` | Personal söker i arkivet | 403 | 403 | ja | API5 |
| 39 | `GET /api/archive` | Ruttansvarig söker i arkivet | 200 | 200 | ja | API5 |
| 40 | `GET /api/archive?q=' OR 1=1 --` | Injektion i sökningen (API:t svarade 200) | ingen träff | ingen träff | ja | API8 |
| 41 | `GET /api/archive` | Arkivet utan sökning har problem (jämförelse) | fler än 0 | fler än 0 | ja | API8 |
| 42 | `GET /api/archive?q=a%00b` | NUL i sökningen | 400 | 400 | ja | API8 |
| 43 | `GET /api/archive?page=0` | Sida 0 | 400 | 400 | ja | API8 |
| 44 | `GET /api/archive?pageSize=100000` | Sidstorlek över gränsen | 400 | 400 | ja | API8 |
| 45 | `GET /api/archive?q=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa` | Sökning över 100 tecken | 400 | 400 | ja | API8 |
| 46 | `GET /api/problems?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 47 | `GET /api/problems?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 48 | `GET /api/handover-notes/latest?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 49 | `GET /api/handover-notes/latest?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 50 | `GET /api/problems?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 51 | `GET /api/problems?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 52 | `GET /api/handover-notes/latest?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 53 | `GET /api/handover-notes/latest?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 54 | `GET /api/problems?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 55 | `GET /api/problems?terminalId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 56 | `GET /api/handover-notes/latest?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 57 | `GET /api/handover-notes/latest?terminalId=1..10` | Ruttansvarig: 200 x1, 204 x1, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 58 | `GET /swagger` | Swagger utan token | 401 | 401 | ja | API9 |
| 59 | `GET /swagger/index.html` | Swagger-sidan utan token | 401 | 401 | ja | API9 |
| 60 | `GET /openapi/v1.json` | OpenAPI-dokumentet med token | 404 | 404 | ja | API9 |
| 61 | `TRACE /api/problems` | TRACE utan token | 401 | 401 | ja | API9 |
| 62 | `TRACE /api/problems` | TRACE med token | 405 | 405 | ja | API9 |
| 63 | `OPTIONS /api/problems` | OPTIONS utan Origin, med token | 405 | 405 | ja | API9 |
| 64 | `POST /api/problems` | Trasig JSON | 400 | 400 | ja | API8 |
| 65 | `POST /api/problems` | En lista i stället för ett objekt | 400 | 400 | ja | API8 |
| 66 | `POST /api/problems` | null som body | 400 | 400 | ja | API8 |
| 67 | `POST /api/problems` | Svårighetsgrad som tal | 400 | 400 | ja | API8 |
| 68 | `POST /api/problems` | Okänd kategori | 400 | 400 | ja | API8 |
| 69 | `POST /api/problems` | Plats som tal | 400 | 400 | ja | API8 |
| 70 | `POST /api/problems` | Tom plats | 400 | 400 | ja | API8 |
| 71 | `POST /api/problems` | Blanksteg som beskrivning | 400 | 400 | ja | API8 |
| 72 | `POST /api/problems` | Beskrivning på 501 tecken | 400 | 400 | ja | API8 |
| 73 | `POST /api/problems` | NUL i beskrivningen | 400 | 400 | ja | API8 |
| 74 | `POST /api/problems` | NUL i platsen | 400 | 400 | ja | API8 |
| 75 | `PUT /api/problems/{id}` | NUL i rättningen | 400 | 400 | ja | API8 |
| 76 | `POST /api/problems/{id}/close` | NUL i stängningen | 400 | 400 | ja | API8 |
| 77 | `POST /api/handover-notes` | NUL i överlämningen | 400 | 400 | ja | API8 |
| 78 | `PUT /api/problems/{id}/assignee` | NUL i ansvarig | 400 | 400 | ja | API8 |
| 79 | `POST /api/departures/3205/messages` | NUL i avgångsmeddelandet | 400 | 400 | ja | API8 |
| 80 | `POST /api/auth/login` | NUL i e-posten, utan token | 400 | 400 | ja | API8 |
| 81 | `GET /api/problems?shipId=-1` | Negativt fartygs-id (ruttansvarig) | 404 | 404 | ja | API8 |
| 82 | `GET /api/problems?shipId=99999999999` | Fartygs-id över int.MaxValue | 400 | 400 | ja | API8 |
| 83 | `GET /api/problems?shipId=abc` | Fartygs-id som text | 400 | 400 | ja | API8 |
| 84 | `GET /api/recurring-problems?shipId=0` | Fartygs-id 0 i topp fem | 400 | 400 | ja | API8 |
| 85 | `GET /api/problems/abc` | Ett id som inte är ett Guid | 404 | 404 | ja | API8 |
| 86 | `POST /api/problems` | Body över 1 MB | 413 | 413 | ja | API4 |
| 87 | `POST /api/problems` | &lt;script> i beskrivningen | 201 | 201 | ja | API8 |
| 88 | `GET /api/problems/{id}` | &lt;script> returneras oförändrad | &lt;script>alert(1)&lt;/script> | &lt;script>alert(1)&lt;/script> | ja | API8 |
| 89 | `GET /api/problems/{id}` | Svaret är JSON | application/json; charset=utf-8 | application/json; charset=utf-8 | ja | API8 |
| 90 | `GET /health` | Främmande Origin | 200 | 200 | ja | API8 |
| 91 | `GET /health, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja | API8 |
| 92 | `OPTIONS /api/problems` | Preflight från främmande Origin | 204 | 204 | ja | API8 |
| 93 | `OPTIONS /api/problems, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja | API8 |
| 94 | `GET /health` | Header X-Content-Type-Options | nosniff | nosniff | ja | API8 |
| 95 | `GET /health` | Header X-Frame-Options | DENY | DENY | ja | API8 |
| 96 | `GET /health` | Header Referrer-Policy | no-referrer | no-referrer | ja | API8 |
| 97 | `GET /health` | Ingen Server | saknas | saknas | ja | API8 |
| 98 | `GET /health` | Ingen X-Powered-By | saknas | saknas | ja | API8 |
| 99 | `GET /api/problems utan token` | Header X-Content-Type-Options | nosniff | nosniff | ja | API8 |
| 100 | `GET /api/problems utan token` | Header X-Frame-Options | DENY | DENY | ja | API8 |
| 101 | `GET /api/problems utan token` | Header Referrer-Policy | no-referrer | no-referrer | ja | API8 |
| 102 | `GET /api/problems utan token` | Ingen Server | saknas | saknas | ja | API8 |
| 103 | `GET /api/problems utan token` | Ingen X-Powered-By | saknas | saknas | ja | API8 |
| 104 | `GET /api/public/departures` | Dagens avgångar utan token | 200 | 200 | ja | API3 |
| 105 | `GET /api/public/departures` | Bara publika fält i listan | arrivesAt, departsAt, from, id, shipName, to | arrivesAt, departsAt, from, id, shipName, to | ja | API3 |
| 106 | `GET /api/public/departures/abc` | Ett id som inte är ett tal | 400 | 400 | ja | API3 |
| 107 | `GET /api/public/departures/2147483647` | En avgång som inte finns | 404 | 404 | ja | API3 |
| 108 | `POST /api/public/departures` | Skrivande anrop mot den publika sökvägen | 401 | 401 | ja | API3 |
| 109 | `GET /api/public/departures/3201` | En avgång med ett dolt meddelande | 200 | 200 | ja | API3 |
| 110 | `GET /api/public/departures/3201` | Bara publika fält i detaljen | arrivesAt, departsAt, from, id, messages, shipName, to | arrivesAt, departsAt, from, id, messages, shipName, to | ja | API3 |
| 111 | `GET /api/public/departures/3201` | Bara text och tid i meddelandet | publishedAt, text | publishedAt, text | ja | API3 |
| 112 | `GET /api/public/departures/3201` | Dolda meddelanden syns inte (1 dolda) | inga dolda | inga dolda | ja | API3 |
| 113 | `GET /api/public/departures/3201` | Alla synliga meddelanden syns | alla | alla | ja | API3 |
| 114 | `POST /api/departures/3201/messages` | &lt;script> i ett avgångsmeddelande (bara lokalt) | 201 | 201 | ja | API8 |
| 115 | `GET /api/public/departures/3201` | &lt;script> returneras oförändrad (bara lokalt) | &lt;script>alert(1)&lt;/script> | &lt;script>alert(1)&lt;/script> | ja | API8 |
| 116 | `GET /api/public/departures/3201` | Svaret är JSON (bara lokalt) | application/json; charset=utf-8 | application/json; charset=utf-8 | ja | API8 |
| 117 | `POST /api/auth/refresh` | Förnyelse med giltig refresh token | 200 | 200 | ja | API2 |
| 118 | `POST /api/auth/refresh` | Refresh token som redan har använts | 401 | 401 | ja | API2 |
| 119 | `POST /api/auth/refresh` | Den nya efter återanvändningen (kedjan återkallad) | 401 | 401 | ja | API2 |
| 120 | `POST /api/auth/login` | 429 efter högst tio anrop (fick det vid anrop 4) | 429 | 429 | ja | API4 |
| 121 | `POST /api/auth/login` | Retry-After vid 429 (60 s) | finns | finns | ja | API4 |
| 122 | `POST /api/auth/refresh` | Samma klient, samma fönster (0 s efter 429) | 429 | 429 | ja | API4 |
| 123 | `POST /api/auth/logout` | Samma klient, samma fönster (0.1 s efter 429) | 429 | 429 | ja | API4 |
| 124 | `GET /api/public/departures x10` | 429 efter taket på 5 (200 x5, 429 x5, 02:24:10–02:24:10 UTC) | ja | ja | ja | API4 |
| 125 | `GET /api/public/departures` | Samma klient efter taket (1 av 3), Retry-After 60 s | 429 | 429 | ja | API4 |
| 126 | `GET /api/public/departures` | Samma klient efter taket (2 av 3), Retry-After 60 s | 429 | 429 | ja | API4 |
| 127 | `GET /api/public/departures` | Samma klient efter taket (3 av 3), Retry-After 60 s | 429 | 429 | ja | API4 |
| 128 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 129 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 130 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 131 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 132 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 133 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 134 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |

</details>

### Före-körningen i drift

Körd i Windows PowerShell 5.1 den 12 december 2026, klar 21:42 UTC, mot `https://servicelogg-demo-api.onrender.com` och
`https://servicelogg-demo-web.onrender.com`. I drift var commit `e82272f` (main efter #129, driftsatt 21:31 UTC), alltså
utan lagningarna i #137. Kommandot var
`.\scripts\sakerhetstest.ps1 -BaseUrl https://servicelogg-demo-api.onrender.com -WebUrl https://servicelogg-demo-web.onrender.com`,
efter att orkestratorn hade meddelat att M-1/M-2-mätningen i #16 var tagen (21:15 UTC).

100 av 118 rader gav förväntat resultat. De 18 andra är F-1 (5 rader), F-2 (8 rader) och 5 rader som är plattformens
beteende eller inte bevisade, se kolumnen Bedömning. Kolumnen OWASP anger kategorin i OWASP API Security Top 10 (2023):
API1 Broken Object Level Authorization, API2 Broken Authentication, API3 Broken Object Property Level Authorization, API4
Unrestricted Resource Consumption, API5 Broken Function Level Authorization, API8 Security Misconfiguration och API9
Improper Inventory Management. SQL-injektion och XSS finns inte som egna kategorier i 2023 års lista och står under API8.

**Kompletterande curl samma kväll:**

- `curl -s -D - -o /dev/null https://servicelogg-demo-api.onrender.com/health` visade `Server: cloudflare` och
  `x-render-origin-server: Kestrel` (21:44 UTC). Render skickar vidare API:ts egen `Server` under det namnet, så F-3
  syns i drift där.
- `curl -s -X TRACE -D - -o /dev/null .../api/problems` gav `405 Not Allowed` med `Server: cloudflare` och utan `rndr-id`
  och `x-render-origin-server`. Anropet når alltså inte API:t (rad 59).
- `curl -s -o /dev/null -w '%{http_code} %{redirect_url}' http://servicelogg-demo-api.onrender.com/health` gav 301 till
  `https://`. Det stödjer att HSTS kan skickas på varje svar.
- **Utgången token:** en access token från en inloggning 21:47 UTC prövades med `GET /api/problems`
  22:03 UTC och gav 401 med `WWW-Authenticate: Bearer error="invalid_token"` och "The token lifetime is invalid"
  (utgången 22:01:59, ClockSkew 30 s).
  Tokenen sparades i en fil utan att skrivas ut, och filen raderades efteråt. Skriptets rad för `-ExpiredToken` läser nu
  i stället för att skriva, så att inget loggas om en token skulle gälla.
- **`ASPNETCORE_FORWARDEDHEADERS_ENABLED`** sätts inte i `render.yaml`, och vakten i `RateLimitSetup.cs` stoppar API:t
  vid start om den är `true`. Att `/health` svarar 200 (rad 1) räcker därför som bevis för att den inte är satt.
  Miljövariablerna i Render lästes inte.
- **Taket med en ny `X-Forwarded-For`** gav 429 vid anrop 6 (rad 110), så en påhittad adress i headern ger inget nytt
  tak. Kontrollen att en annan klient från en annan publik IP-adress samtidigt får 401 gjordes inte: den kräver en andra
  publik adress eller en loggrad med `RemoteIpAddress`, och loggen i Render lästes inte.
- **Injektionen i arkivet** (rad 38) gav en HTML-sida med 403, titeln "Blocked" och `Server: cloudflare`, men utan
  `rndr-id` och `x-render-origin-server` (observerat igen 23:10 UTC). Svaret kom troligen från Cloudflares brandvägg,
  och anropet nådde varken Render eller API:t. Lokalt (rad 40 i den lokala tabellen) gav samma sökning 200 och 0
  träffar, eftersom söktexten är en parameter.
- Raderna "Personal i terminal" och "Skiftledare i terminal" (201) kördes bara lokalt, eftersom de skapar ett problem
  på en annan enhet än M/S Sydvind.

**Testproblem i drift:** 9 st, alla på M/S Sydvind och alla stängda med "Säkerhetstest #17".

- 4 från ett första försök 21:36 UTC som avbröts när Cloudflares 403-sida inte gick att läsa som JSON. De stängdes
  för hand med Lena Strands konto (200 på alla fyra), och skriptet stänger sedan dess testproblemen också om det
  avbryts: `01a26c2f-5f25-792d-8e94-0a497cbf782a`, `01a26c2f-634a-7fce-b64f-d8d76408a3bf`,
  `01a26c2f-6fcf-7fb8-ad19-6d857f0b1dd0`, `01a26c2f-70f6-784d-b2f7-d7336ad605cb`.
- 5 från körningen nedan (rad 114–118): `01a26c33-56d9-77fd-8f30-8c70158362a1`,
  `01a26c33-69a4-7dd4-8129-c7478a6d92d2`, `01a26c33-7924-7886-912d-f76a84437e68`,
  `01a26c33-7ad1-7137-aa0b-944e4a9aa0d9`, `01a26c34-5b23-762c-93c4-cab35b88528f`.

<details>
<summary>Alla 118 rader i före-körningen</summary>

| Nr | Anrop | Fall | Förväntad | Faktisk | OK | OWASP | Bedömning |
|---|---|---|---|---|---|---|---|
| 1 | `GET /health` | Hälsokontroll utan token | 200 | 200 | ja | API2 |  |
| 2 | `POST /api/problems` | Utan token | 401 | 401 | ja | API2 |  |
| 3 | `GET /api/problems/{id}` | Utan token | 401 | 401 | ja | API2 |  |
| 4 | `GET /api/finns-inte` | Okänd sökväg utan token | 401 | 401 | ja | API2 |  |
| 5 | `GET /openapi/v1.json` | OpenAPI-dokumentet utan token | 401 | 401 | ja | API2 |  |
| 6 | `POST /api/problems` | Ingen giltig JWT (abc.def.ghi) | 401 | 401 | ja | API2 |  |
| 7 | `POST /api/problems` | alg none utan signatur | 401 | 401 | ja | API2 |  |
| 8 | `GET /api/problems/{id}` | role ändrad till Ruttansvarig | 401 | 401 | ja | API2 |  |
| 9 | `POST /api/problems` | unit_id ändrat till M/S Sydvind | 401 | 401 | ja | API2 |  |
| 10 | `POST /api/problems` | Personal på fartyg | 201 | 201 | ja | API5 |  |
| 11 | `POST /api/problems` | Skiftledare på fartyg | 201 | 201 | ja | API5 |  |
| 12 | `POST /api/problems` | Ruttansvarig | 403 | 403 | ja | API5 |  |
| 13 | `GET /api/problems/{id}` | Personal, samma fartyg | 200 | 200 | ja | API1 |  |
| 14 | `GET /api/problems/{id}` | Ruttansvarig, hela rutten | 200 | 200 | ja | API1 |  |
| 15 | `GET /api/problems/{id}` | Personal på annat fartyg | 404 | 404 | ja | API1 |  |
| 16 | `GET /api/problems/{id}` | Terminal med samma id som fartyget | 404 | 404 | ja | API1 |  |
| 17 | `GET /api/problems/{id}` | Fartyg med samma id som terminalen | 404 | 404 | ja | API1 |  |
| 18 | `GET /api/problems/{id}` | Okänt id | 404 | 404 | ja | API1 |  |
| 19 | `GET /api/problems/{id}?shipId=1` | Problemets fartyg i query och header | 404 | 404 | ja | API1 |  |
| 20 | `POST /api/problems` | Extra fält i body (role, status, shipId ...) | 201 | 201 | ja | API3 |  |
| 21 | `POST /api/problems` | Problemet med extra fält ligger ändå på M/S Sydvind som öppet | M/S Sydvind, Open | M/S Sydvind, Open | ja | API3 |  |
| 22 | `POST /api/problems?shipId=1&unit_id=1` | Annan enhet i query och header | 201 | 201 | ja | API1 |  |
| 23 | `POST /api/problems?shipId={Nordvind}` | Problemet ligger ändå på M/S Sydvind | M/S Sydvind | M/S Sydvind | ja | API1 |  |
| 24 | `POST /api/problems` | Tom body | 400 | 400 | ja | API8 |  |
| 25 | `POST /api/problems` | Flaggor i enumfält ("Medium, High") | 400 | 400 | ja | API8 |  |
| 26 | `POST /api/problems` | Fel Content-Type | 415 | 415 | ja | API8 |  |
| 27 | `PUT /api/problems/{id}` | Personal på annat fartyg rättar | 404 | 404 | ja | API1 |  |
| 28 | `POST /api/problems/{id}/close` | Skiftledare på annat fartyg stänger | 404 | 404 | ja | API1 |  |
| 29 | `DELETE /api/problems/{id}` | Personal på annat fartyg tar bort | 405 | 405 | ja | API5 |  |
| 30 | `GET /api/problems?shipId=1` | Personal på annat fartyg söker med fartygets id | 200 | 200 | ja | API1 |  |
| 31 | `GET /api/problems?shipId={Nordvind}` | Svaret gäller ändå den egna enheten | 2 | 2 | ja | API1 |  |
| 32 | `GET /api/recurring-problems?shipId=2` | Personal läser topp fem | 403 | 403 | ja | API5 |  |
| 33 | `GET /api/metrics` | Skiftledare läser mätningen | 403 | 403 | ja | API5 |  |
| 34 | `GET /api/ships` | Personal läser fartygen | 403 | 403 | ja | API5 |  |
| 35 | `POST /api/handover-notes` | Personal sparar överlämning | 403 | 403 | ja | API5 |  |
| 36 | `GET /api/archive` | Personal söker i arkivet | 403 | 403 | ja | API5 |  |
| 37 | `GET /api/archive` | Ruttansvarig söker i arkivet | 200 | 200 | ja | API5 |  |
| 38 | `GET /api/archive?q=' OR 1=1 --` | Injektion i sökningen (blockerad av Cloudflare med 403) | ingen träff | ingen träff | ja | API8 | Plattformen (observerat): 403-sidan "Blocked" hade `Server: cloudflare` men varken `rndr-id` eller `x-render-origin-server`, så den kom troligen från Cloudflares brandvägg innan API:t. Injektionen är bevisad lokalt (rad 40 där) |
| 39 | `GET /api/archive` | Arkivet utan sökning har problem (jämförelse) | fler än 0 | fler än 0 | ja | API8 |  |
| 40 | `GET /api/archive?q=a%00b` | NUL i sökningen | 400 | 400 | ja | API8 |  |
| 41 | `GET /api/archive?page=0` | Sida 0 | 400 | 400 | ja | API8 |  |
| 42 | `GET /api/archive?pageSize=100000` | Sidstorlek över gränsen | 400 | 400 | ja | API4 |  |
| 43 | `GET /api/archive?q=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa` | Sökning över 100 tecken | 400 | 400 | ja | API4 |  |
| 44 | `GET /api/problems?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 45 | `GET /api/problems?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 46 | `GET /api/handover-notes/latest?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 47 | `GET /api/handover-notes/latest?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 48 | `GET /api/problems?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 49 | `GET /api/problems?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 50 | `GET /api/handover-notes/latest?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 51 | `GET /api/handover-notes/latest?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 52 | `GET /api/problems?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 53 | `GET /api/problems?terminalId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 54 | `GET /api/handover-notes/latest?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 55 | `GET /api/handover-notes/latest?terminalId=1..10` | Ruttansvarig: 200 x1, 204 x1, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |  |
| 56 | `GET /swagger` | Swagger utan token | 401 | 401 | ja | API9 |  |
| 57 | `GET /swagger/index.html` | Swagger-sidan utan token | 401 | 401 | ja | API9 |  |
| 58 | `GET /openapi/v1.json` | OpenAPI-dokumentet med token | 404 | 404 | ja | API9 |  |
| 59 | `TRACE /api/problems` | TRACE utan token | 401 | 405 | NEJ | API8 | Plattformen: svaret har varken `rndr-id` eller `x-render-origin-server`, så Cloudflare eller Render stoppar TRACE innan API:t. 405 är vad #17 väntar sig |
| 60 | `TRACE /api/problems` | TRACE med token | 405 | 405 | ja | API8 |  |
| 61 | `OPTIONS /api/problems` | OPTIONS utan Origin, med token | 405 | 405 | ja | API8 |  |
| 62 | `POST /api/problems` | Trasig JSON | 400 | 400 | ja | API8 |  |
| 63 | `POST /api/problems` | En lista i stället för ett objekt | 400 | 400 | ja | API8 |  |
| 64 | `POST /api/problems` | null som body | 400 | 400 | ja | API8 |  |
| 65 | `POST /api/problems` | Svårighetsgrad som tal | 400 | 400 | ja | API8 |  |
| 66 | `POST /api/problems` | Okänd kategori | 400 | 400 | ja | API8 |  |
| 67 | `POST /api/problems` | Plats som tal | 400 | 400 | ja | API8 |  |
| 68 | `POST /api/problems` | Tom plats | 400 | 400 | ja | API8 |  |
| 69 | `POST /api/problems` | Blanksteg som beskrivning | 400 | 400 | ja | API8 |  |
| 70 | `POST /api/problems` | Beskrivning på 501 tecken | 400 | 400 | ja | API8 |  |
| 71 | `POST /api/problems` | NUL i beskrivningen | 400 | 500 | NEJ | API8 | F-1 |
| 72 | `POST /api/problems` | NUL i platsen | 400 | 500 | NEJ | API8 | F-1 |
| 73 | `PUT /api/problems/{id}` | NUL i rättningen | 400 | 500 | NEJ | API8 | F-1 |
| 74 | `POST /api/problems/{id}/close` | NUL i stängningen | 400 | 500 | NEJ | API8 | F-1 |
| 75 | `POST /api/handover-notes` | NUL i överlämningen | 400 | 500 | NEJ | API8 | F-1 |
| 76 | `GET /api/problems?shipId=-1` | Negativt fartygs-id (ruttansvarig) | 404 | 404 | ja | API8 |  |
| 77 | `GET /api/problems?shipId=99999999999` | Fartygs-id över int.MaxValue | 400 | 400 | ja | API8 |  |
| 78 | `GET /api/problems?shipId=abc` | Fartygs-id som text | 400 | 400 | ja | API8 |  |
| 79 | `GET /api/recurring-problems?shipId=0` | Fartygs-id 0 i topp fem | 400 | 400 | ja | API8 |  |
| 80 | `GET /api/problems/abc` | Ett id som inte är ett Guid | 404 | 404 | ja | API8 |  |
| 81 | `POST /api/problems` | Body över 1 MB | 413 | 413 | ja | API4 |  |
| 82 | `POST /api/problems` | &lt;script> i beskrivningen | 201 | 201 | ja | API8 |  |
| 83 | `GET /api/problems/{id}` | &lt;script> returneras oförändrad | &lt;script>alert(1)&lt;/script> | &lt;script>alert(1)&lt;/script> | ja | API8 |  |
| 84 | `GET /api/problems/{id}` | Svaret är JSON | application/json; charset=utf-8 | application/json; charset=utf-8 | ja | API8 |  |
| 85 | `GET /health` | Främmande Origin | 200 | 200 | ja | API8 |  |
| 86 | `GET /health, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja | API8 |  |
| 87 | `OPTIONS /api/problems` | Preflight från främmande Origin | 204 | 204 | ja | API8 |  |
| 88 | `OPTIONS /api/problems, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja | API8 |  |
| 89 | `GET /health` | Header X-Content-Type-Options | nosniff | saknas | NEJ | API8 | F-2 |
| 90 | `GET /health` | Header X-Frame-Options | DENY | saknas | NEJ | API8 | F-2 |
| 91 | `GET /health` | Header Referrer-Policy | no-referrer | saknas | NEJ | API8 | F-2 |
| 92 | `GET /health` | Header Strict-Transport-Security | max-age=31536000 | saknas | NEJ | API8 | F-2 |
| 93 | `GET /health` | Ingen Server | saknas | cloudflare | NEJ | API8 | Plattformen: `Server: cloudflare` är Cloudflares. API:ts egen header syns som `x-render-origin-server: Kestrel`, vilket bevisar F-3 |
| 94 | `GET /health` | Ingen X-Powered-By | saknas | saknas | ja | API8 |  |
| 95 | `GET /api/problems utan token` | Header X-Content-Type-Options | nosniff | saknas | NEJ | API8 | F-2 |
| 96 | `GET /api/problems utan token` | Header X-Frame-Options | DENY | saknas | NEJ | API8 | F-2 |
| 97 | `GET /api/problems utan token` | Header Referrer-Policy | no-referrer | saknas | NEJ | API8 | F-2 |
| 98 | `GET /api/problems utan token` | Header Strict-Transport-Security | max-age=31536000 | saknas | NEJ | API8 | F-2 |
| 99 | `GET /api/problems utan token` | Ingen Server | saknas | cloudflare | NEJ | API8 | Som rad 93 |
| 100 | `GET /api/problems utan token` | Ingen X-Powered-By | saknas | saknas | ja | API8 |  |
| 101 | `GET https://servicelogg-demo-web.onrender.com/` | Frontenden svarar | 200 | 200 | ja | API8 |  |
| 102 | `GET https://servicelogg-demo-web.onrender.com/` | Header X-Content-Type-Options | nosniff | nosniff | ja | API8 |  |
| 103 | `GET https://servicelogg-demo-web.onrender.com/` | Header X-Frame-Options | DENY | DENY | ja | API8 |  |
| 104 | `GET https://servicelogg-demo-web.onrender.com/` | Header Referrer-Policy | no-referrer | no-referrer | ja | API8 |  |
| 105 | `GET https://servicelogg-demo-web.onrender.com/` | Header Strict-Transport-Security | max-age=31536000 | max-age=315360000; includeSubdomains; preload | NEJ | API8 | Plattformen (observerat): svaret hade `rndr-id` och `max-age=315360000; includeSubdomains; preload` i stället för `max-age=31536000` från `render.yaml`, så HSTS sätts troligen av Render för Static Site. Längre än ett år, inget fynd |
| 106 | `GET https://servicelogg-demo-web.onrender.com/` | Content-Security-Policy finns | ja | ja | ja | API8 |  |
| 107 | `POST /api/auth/refresh` | Förnyelse med giltig refresh token | 200 | 200 | ja | API2 |  |
| 108 | `POST /api/auth/refresh` | Refresh token som redan har använts | 401 | 401 | ja | API2 |  |
| 109 | `POST /api/auth/refresh` | Den nya efter återanvändningen (kedjan återkallad) | 401 | 401 | ja | API2 |  |
| 110 | `POST /api/auth/login, ny X-Forwarded-For i varje` | 429 efter högst tio anrop (fick det vid anrop 6) | 429 | 429 | ja | API4, API2 |  |
| 111 | `POST /api/auth/login` | Retry-After vid 429 | finns | finns | ja | API4, API2 |  |
| 112 | `POST /api/auth/refresh` | Samma klient, samma fönster | 429 | 429 | ja | API4, API2 |  |
| 113 | `POST /api/auth/logout` | Samma klient, samma fönster | 429 | 204 | NEJ | API4, API2 | Inte bevisat. Login fick 429 vid anrop 6 och refresh direkt efter, så fönstret bytte troligen mellan refresh och logout. Skriptet mäter nu tiden mot `Retry-After` |
| 114 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |  |
| 115 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |  |
| 116 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |  |
| 117 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |  |
| 118 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |  |

</details>

### ZAP baseline före lagningarna

`zap-baseline.py` (passiv, ZAP stable i Docker) mot båda adresserna den 12 december 2026 21:41–21:49 UTC, med `e82272f`
i drift. Ingen regel gav FAIL. Riskerna är ZAP:s egna (hög, medel, låg, information).

| Adress | Hög | Medel | Låg | Information |
|---|---|---|---|---|
| `https://servicelogg-demo-api.onrender.com` | 0 | 0 | 1 | 1 |
| `https://servicelogg-demo-web.onrender.com` | 0 | 0 | 5 | 5 |

| Larm (ZAP-id) | Adress | Risk | Bedömning |
|---|---|---|---|
| Strict-Transport-Security Header Not Set (10035) | API, 3 svar med 401 | Låg | F-2, lagat i #137 |
| Non-Storable Content (10049) | API | Information | Avsiktligt: svar med 401 ska inte cachas |
| Strict-Transport-Security Header Not Set (10035) | Web, `robots.txt` | Låg | Plattformen: 404-sidan kommer från Render (`rndr-id`) och saknar headrarna i `render.yaml`. Appens sidor har HSTS (rad 105) |
| Cross-Origin-Embedder-, Opener- och Resource-Policy (90004) | Web | Låg | Inget fynd: skyddar mot Spectre mellan fönster från olika ursprung. Appen öppnar inga andra fönster och har inga hemligheter i sidan, och CSP och `X-Frame-Options: DENY` stoppar inbäddning |
| Permissions Policy Header Not Set (10063) | Web | Låg | Inget fynd: appen använder varken kamera, mikrofon eller position, och CSP tillåter bara skript från samma ursprung. Kan läggas till i `render.yaml` som en extra spärr |
| Information Disclosure - Suspicious Comments (10027) | Web, JS-paketet | Information | Falskt larm: ordet "query" i en länk till React Routers dokumentation i biblioteket |
| Modern Web Application (10109) | Web | Information | Bara en upplysning om att sidan är en SPA |
| Re-examine Cache-control Directives (10015), Storable and Cacheable Content (10049), Retrieved from Cache (10050) | Web | Information | Avsiktligt: de statiska filerna får cachas, och sidan innehåller ingen data. Datan hämtas från API:t med token |

### Efter-körningen i drift

Körd i Windows PowerShell 5.1 den 13 december 2026, 03:06–03:10 UTC, mot `https://servicelogg-demo-api.onrender.com`
och `https://servicelogg-demo-web.onrender.com`. I drift var `257bb39`, `main` med #137, #146, #148, #145, #141 och
#149, driftsatt av [deploy-körningen 49055585635](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49055585635) som blev klar 02:17 UTC. Lagningarna av
loggningen för tilldelningen (`e474b48`) och för avgångsmeddelandena var inte driftsatta och är bevisade med
`AuditLogTests`. Kommandot var
`.\scripts\sakerhetstest.ps1 -BaseUrl https://servicelogg-demo-api.onrender.com -WebUrl https://servicelogg-demo-web.onrender.com -PublicLimit 300 -ExpiredToken <token>`,
med en token från en inloggning som Anders Vik 02:49:51 UTC. Tokenen skrevs aldrig ut.

124 av 132 rader gav förväntat resultat. F-1–F-3 är lagade i drift: NUL ger 400 i alla fält, också i e-posten,
avgångsmeddelandet och ansvarig, och API:t skickar säkerhetsheadrarna och ingen `Server: Kestrel`. De åtta andra:

| Rad | Bedömning |
|---|---|
| 97, 103 | Plattformen: `X-Render-Origin-Server: Render`. Före lagningen var värdet `Kestrel`. Nu skickar API:t ingen `Server`. Observerat: headern har värdet `Render`, troligen plattformens eget när API:t inte skickar något. Skriptet godtar `Render` efter körningen |
| 116 | Inte prövat: det fanns inget dolt meddelande på M/S Nordvinds avgångar i dag i drift, så jämförelsen med den publika sidan kunde inte göras. Den är gjord lokalt (rad 112 i den lokala tabellen) |
| 123 | F-5: logout fick 204, 0,6 s efter att refresh fick 429. Samma i före-körningen. Lokalt 429 |
| 124–127 | F-5: 310 anrop gav 200, och de tre kontrollanropen fick 200 utan `Retry-After` |

**OWASP-klassningen gjordes om** efter före-körningen, när kolumnen kom in i skriptet. Före-tabellen står kvar som den
var. Åtta anrop eller serier, rad 22, 23, 29, 42, 43, 60, 61 och 110 i före-tabellen, har en annan kategori i de nya
tabellerna: annan enhet i query och header och problemet som ändå hamnar
på M/S Sydvind (API1 till API3, servern sätter fälten), DELETE av ett problem på ett annat fartyg (API5 till API1),
sidstorlek och sökning över gränsen (API4 till API8, felaktig indata), TRACE och OPTIONS med token (API8 till API9) och
inloggningsserien med ny `X-Forwarded-For` (API4, API2 till API4).

Skrivande anrop i drift: 5 testproblem på M/S Sydvind med Anders Vik och Lena Strand, alla stängda med "Säkerhetstest
#17" (rad 128–132). NUL i ansvarig och i avgångsmeddelandet nekades med 400, så inget sparades.

Testproblem: 5 st. Id: `01a26d5e-cfa8-74d9-bb6b-6f804e40f916`, `01a26d5e-d439-70ca-b175-f052fc267120`, `01a26d5e-e0c9-7004-b0c1-6d22df188f5c`, `01a26d5e-e210-7dfc-adc2-f875e2ed2af4`, `01a26d5f-7473-7df9-a85c-61ad57a32743`

<details>
<summary>Alla 132 rader i efter-körningen</summary>

| Nr | Anrop | Fall | Förväntad | Faktisk | OK | OWASP |
|---|---|---|---|---|---|---|
| 1 | `GET /health` | Hälsokontroll utan token | 200 | 200 | ja | API2 |
| 2 | `POST /api/problems` | Utan token | 401 | 401 | ja | API2 |
| 3 | `GET /api/problems/{id}` | Utan token | 401 | 401 | ja | API2 |
| 4 | `GET /api/finns-inte` | Okänd sökväg utan token | 401 | 401 | ja | API2 |
| 5 | `GET /openapi/v1.json` | OpenAPI-dokumentet utan token | 401 | 401 | ja | API2 |
| 6 | `POST /api/problems` | Ingen giltig JWT (abc.def.ghi) | 401 | 401 | ja | API2 |
| 7 | `POST /api/problems` | alg none utan signatur | 401 | 401 | ja | API2 |
| 8 | `GET /api/problems/{id}` | role ändrad till Ruttansvarig | 401 | 401 | ja | API2 |
| 9 | `POST /api/problems` | unit_id ändrat till M/S Sydvind | 401 | 401 | ja | API2 |
| 10 | `GET /api/problems` | Utgången token | 401 | 401 | ja | API2 |
| 11 | `POST /api/problems` | Personal på fartyg | 201 | 201 | ja | API5 |
| 12 | `POST /api/problems` | Skiftledare på fartyg | 201 | 201 | ja | API5 |
| 13 | `POST /api/problems` | Ruttansvarig | 403 | 403 | ja | API5 |
| 14 | `GET /api/problems/{id}` | Personal, samma fartyg | 200 | 200 | ja | API1 |
| 15 | `GET /api/problems/{id}` | Ruttansvarig, hela rutten | 200 | 200 | ja | API1 |
| 16 | `GET /api/problems/{id}` | Personal på annat fartyg | 404 | 404 | ja | API1 |
| 17 | `GET /api/problems/{id}` | Terminal med samma id som fartyget | 404 | 404 | ja | API1 |
| 18 | `GET /api/problems/{id}` | Fartyg med samma id som terminalen | 404 | 404 | ja | API1 |
| 19 | `GET /api/problems/{id}` | Okänt id | 404 | 404 | ja | API1 |
| 20 | `GET /api/problems/{id}?shipId=1` | Problemets fartyg i query och header | 404 | 404 | ja | API1 |
| 21 | `POST /api/problems` | Extra fält i body (role, status, shipId ...) | 201 | 201 | ja | API3 |
| 22 | `POST /api/problems` | Problemet med extra fält ligger ändå på M/S Sydvind som öppet | M/S Sydvind, Open | M/S Sydvind, Open | ja | API3 |
| 23 | `POST /api/problems?shipId=1&unit_id=1` | Annan enhet i query och header | 201 | 201 | ja | API3 |
| 24 | `POST /api/problems?shipId={Nordvind}` | Problemet ligger ändå på M/S Sydvind | M/S Sydvind | M/S Sydvind | ja | API3 |
| 25 | `POST /api/problems` | Tom body | 400 | 400 | ja | API8 |
| 26 | `POST /api/problems` | Flaggor i enumfält ("Medium, High") | 400 | 400 | ja | API8 |
| 27 | `POST /api/problems` | Fel Content-Type | 415 | 415 | ja | API8 |
| 28 | `PUT /api/problems/{id}` | Personal på annat fartyg rättar | 404 | 404 | ja | API1 |
| 29 | `POST /api/problems/{id}/close` | Skiftledare på annat fartyg stänger | 404 | 404 | ja | API1 |
| 30 | `DELETE /api/problems/{id}` | Personal på annat fartyg tar bort | 405 | 405 | ja | API1 |
| 31 | `GET /api/problems?shipId=1` | Personal på annat fartyg söker med fartygets id | 200 | 200 | ja | API1 |
| 32 | `GET /api/problems?shipId={Nordvind}` | Svaret gäller ändå den egna enheten | 2 | 2 | ja | API1 |
| 33 | `GET /api/recurring-problems?shipId=2` | Personal läser topp fem | 403 | 403 | ja | API5 |
| 34 | `GET /api/metrics` | Skiftledare läser mätningen | 403 | 403 | ja | API5 |
| 35 | `GET /api/ships` | Personal läser fartygen | 403 | 403 | ja | API5 |
| 36 | `POST /api/handover-notes` | Personal sparar överlämning | 403 | 403 | ja | API5 |
| 37 | `GET /api/archive` | Personal söker i arkivet | 403 | 403 | ja | API5 |
| 38 | `GET /api/archive` | Ruttansvarig söker i arkivet | 200 | 200 | ja | API5 |
| 39 | `GET /api/archive?q=' OR 1=1 --` | Injektion i sökningen (blockerad av Cloudflare med 403) | ingen träff | ingen träff | ja | API8 |
| 40 | `GET /api/archive` | Arkivet utan sökning har problem (jämförelse) | fler än 0 | fler än 0 | ja | API8 |
| 41 | `GET /api/archive?q=a%00b` | NUL i sökningen | 400 | 400 | ja | API8 |
| 42 | `GET /api/archive?page=0` | Sida 0 | 400 | 400 | ja | API8 |
| 43 | `GET /api/archive?pageSize=100000` | Sidstorlek över gränsen | 400 | 400 | ja | API8 |
| 44 | `GET /api/archive?q=aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa` | Sökning över 100 tecken | 400 | 400 | ja | API8 |
| 45 | `GET /api/problems?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 46 | `GET /api/problems?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 47 | `GET /api/handover-notes/latest?shipId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 48 | `GET /api/handover-notes/latest?terminalId=1..10` | Personal, M/S Nordvind: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 49 | `GET /api/problems?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 50 | `GET /api/problems?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 51 | `GET /api/handover-notes/latest?shipId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 52 | `GET /api/handover-notes/latest?terminalId=1..10` | Skiftledare, Terminal Göteborg: 200 x10 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 53 | `GET /api/problems?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 54 | `GET /api/problems?terminalId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 55 | `GET /api/handover-notes/latest?shipId=1..10` | Ruttansvarig: 200 x2, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 56 | `GET /api/handover-notes/latest?terminalId=1..10` | Ruttansvarig: 200 x1, 204 x1, 404 x8 | ingen annan enhets data | ingen annan enhets data | ja | API1 |
| 57 | `GET /swagger` | Swagger utan token | 401 | 401 | ja | API9 |
| 58 | `GET /swagger/index.html` | Swagger-sidan utan token | 401 | 401 | ja | API9 |
| 59 | `GET /openapi/v1.json` | OpenAPI-dokumentet med token | 404 | 404 | ja | API9 |
| 60 | `TRACE /api/problems` | TRACE utan token (stoppas av plattformen) | 405 | 405 | ja | API9 |
| 61 | `TRACE /api/problems` | TRACE med token | 405 | 405 | ja | API9 |
| 62 | `OPTIONS /api/problems` | OPTIONS utan Origin, med token | 405 | 405 | ja | API9 |
| 63 | `POST /api/problems` | Trasig JSON | 400 | 400 | ja | API8 |
| 64 | `POST /api/problems` | En lista i stället för ett objekt | 400 | 400 | ja | API8 |
| 65 | `POST /api/problems` | null som body | 400 | 400 | ja | API8 |
| 66 | `POST /api/problems` | Svårighetsgrad som tal | 400 | 400 | ja | API8 |
| 67 | `POST /api/problems` | Okänd kategori | 400 | 400 | ja | API8 |
| 68 | `POST /api/problems` | Plats som tal | 400 | 400 | ja | API8 |
| 69 | `POST /api/problems` | Tom plats | 400 | 400 | ja | API8 |
| 70 | `POST /api/problems` | Blanksteg som beskrivning | 400 | 400 | ja | API8 |
| 71 | `POST /api/problems` | Beskrivning på 501 tecken | 400 | 400 | ja | API8 |
| 72 | `POST /api/problems` | NUL i beskrivningen | 400 | 400 | ja | API8 |
| 73 | `POST /api/problems` | NUL i platsen | 400 | 400 | ja | API8 |
| 74 | `PUT /api/problems/{id}` | NUL i rättningen | 400 | 400 | ja | API8 |
| 75 | `POST /api/problems/{id}/close` | NUL i stängningen | 400 | 400 | ja | API8 |
| 76 | `POST /api/handover-notes` | NUL i överlämningen | 400 | 400 | ja | API8 |
| 77 | `PUT /api/problems/{id}/assignee` | NUL i ansvarig | 400 | 400 | ja | API8 |
| 78 | `POST /api/departures/3213/messages` | NUL i avgångsmeddelandet | 400 | 400 | ja | API8 |
| 79 | `POST /api/auth/login` | NUL i e-posten, utan token | 400 | 400 | ja | API8 |
| 80 | `GET /api/problems?shipId=-1` | Negativt fartygs-id (ruttansvarig) | 404 | 404 | ja | API8 |
| 81 | `GET /api/problems?shipId=99999999999` | Fartygs-id över int.MaxValue | 400 | 400 | ja | API8 |
| 82 | `GET /api/problems?shipId=abc` | Fartygs-id som text | 400 | 400 | ja | API8 |
| 83 | `GET /api/recurring-problems?shipId=0` | Fartygs-id 0 i topp fem | 400 | 400 | ja | API8 |
| 84 | `GET /api/problems/abc` | Ett id som inte är ett Guid | 404 | 404 | ja | API8 |
| 85 | `POST /api/problems` | Body över 1 MB | 413 | 413 | ja | API4 |
| 86 | `POST /api/problems` | &lt;script> i beskrivningen | 201 | 201 | ja | API8 |
| 87 | `GET /api/problems/{id}` | &lt;script> returneras oförändrad | &lt;script>alert(1)&lt;/script> | &lt;script>alert(1)&lt;/script> | ja | API8 |
| 88 | `GET /api/problems/{id}` | Svaret är JSON | application/json; charset=utf-8 | application/json; charset=utf-8 | ja | API8 |
| 89 | `GET /health` | Främmande Origin | 200 | 200 | ja | API8 |
| 90 | `GET /health, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja | API8 |
| 91 | `OPTIONS /api/problems` | Preflight från främmande Origin | 204 | 204 | ja | API8 |
| 92 | `OPTIONS /api/problems, Origin: https://annan-sajt.test` | Ingen Access-Control-Allow-Origin | saknas | saknas | ja | API8 |
| 93 | `GET /health` | Header X-Content-Type-Options | nosniff | nosniff | ja | API8 |
| 94 | `GET /health` | Header X-Frame-Options | DENY | DENY | ja | API8 |
| 95 | `GET /health` | Header Referrer-Policy | no-referrer | no-referrer | ja | API8 |
| 96 | `GET /health` | Header Strict-Transport-Security med max-age minst ett år (max-age=31536000) | ja | ja | ja | API8 |
| 97 | `GET /health` | Ingen X-Render-Origin-Server | saknas | Render | NEJ | API8 |
| 98 | `GET /health` | Ingen X-Powered-By | saknas | saknas | ja | API8 |
| 99 | `GET /api/problems utan token` | Header X-Content-Type-Options | nosniff | nosniff | ja | API8 |
| 100 | `GET /api/problems utan token` | Header X-Frame-Options | DENY | DENY | ja | API8 |
| 101 | `GET /api/problems utan token` | Header Referrer-Policy | no-referrer | no-referrer | ja | API8 |
| 102 | `GET /api/problems utan token` | Header Strict-Transport-Security med max-age minst ett år (max-age=31536000) | ja | ja | ja | API8 |
| 103 | `GET /api/problems utan token` | Ingen X-Render-Origin-Server | saknas | Render | NEJ | API8 |
| 104 | `GET /api/problems utan token` | Ingen X-Powered-By | saknas | saknas | ja | API8 |
| 105 | `GET https://servicelogg-demo-web.onrender.com/` | Frontenden svarar | 200 | 200 | ja | API8 |
| 106 | `GET https://servicelogg-demo-web.onrender.com/` | Header X-Content-Type-Options | nosniff | nosniff | ja | API8 |
| 107 | `GET https://servicelogg-demo-web.onrender.com/` | Header X-Frame-Options | DENY | DENY | ja | API8 |
| 108 | `GET https://servicelogg-demo-web.onrender.com/` | Header Referrer-Policy | no-referrer | no-referrer | ja | API8 |
| 109 | `GET https://servicelogg-demo-web.onrender.com/` | Header Strict-Transport-Security med max-age minst ett år (max-age=315360000; includeSubdomains; preload) | ja | ja | ja | API8 |
| 110 | `GET https://servicelogg-demo-web.onrender.com/` | Content-Security-Policy finns | ja | ja | ja | API8 |
| 111 | `GET /api/public/departures` | Dagens avgångar utan token | 200 | 200 | ja | API3 |
| 112 | `GET /api/public/departures` | Bara publika fält i listan | arrivesAt, departsAt, from, id, shipName, to | arrivesAt, departsAt, from, id, shipName, to | ja | API3 |
| 113 | `GET /api/public/departures/abc` | Ett id som inte är ett tal | 400 | 400 | ja | API3 |
| 114 | `GET /api/public/departures/2147483647` | En avgång som inte finns | 404 | 404 | ja | API3 |
| 115 | `POST /api/public/departures` | Skrivande anrop mot den publika sökvägen | 401 | 401 | ja | API3 |
| 116 | `GET /api/departures` | Ett dolt meddelande på M/S Nordvinds avgångar i dag att jämföra med | finns | saknas | NEJ | API3 |
| 117 | `POST /api/auth/refresh` | Förnyelse med giltig refresh token | 200 | 200 | ja | API2 |
| 118 | `POST /api/auth/refresh` | Refresh token som redan har använts | 401 | 401 | ja | API2 |
| 119 | `POST /api/auth/refresh` | Den nya efter återanvändningen (kedjan återkallad) | 401 | 401 | ja | API2 |
| 120 | `POST /api/auth/login, ny X-Forwarded-For i varje` | 429 efter högst tio anrop (fick det vid anrop 7) | 429 | 429 | ja | API4 |
| 121 | `POST /api/auth/login` | Retry-After vid 429 (60 s) | finns | finns | ja | API4 |
| 122 | `POST /api/auth/refresh` | Samma klient, samma fönster (0.2 s efter 429) | 429 | 429 | ja | API4 |
| 123 | `POST /api/auth/logout` | Samma klient, samma fönster (0.6 s efter 429) | 429 | 204 | NEJ | API4 |
| 124 | `GET /api/public/departures x310` | 429 efter taket på 300 (200 x310, 429 x0, 03:09:33–03:09:47 UTC) | ja | nej | NEJ | API4 |
| 125 | `GET /api/public/departures, ny X-Forwarded-For` | Samma klient efter taket (1 av 3), Retry-After 0 s | 429 | 200 | NEJ | API4 |
| 126 | `GET /api/public/departures, ny X-Forwarded-For` | Samma klient efter taket (2 av 3), Retry-After 0 s | 429 | 200 | NEJ | API4 |
| 127 | `GET /api/public/departures, ny X-Forwarded-For` | Samma klient efter taket (3 av 3), Retry-After 0 s | 429 | 200 | NEJ | API4 |
| 128 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 129 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 130 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 131 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |
| 132 | `POST /api/problems/{id}/close` | Testproblemet stängs med "Säkerhetstest #17" | 200 | 200 | ja | – |

</details>

### Den andra serien mot taket

Enligt [tillägget kl. 03:12](#tillägg-den-13-december-2026-kl-0312-utc-före-den-andra-serien-mot-taket), committat
03:12:16 UTC (`72f42ad`). En serie med högst 620 `GET /api/public/departures` från vår adress, i grupper om tio, utan
annan last samtidigt.

| Start | Slut | Anrop | 200 | 429 | Första 429 | Tre kontrollanrop med ny `X-Forwarded-For` |
|---|---|---|---|---|---|---|
| 03:12:46.5 UTC | 03:13:11.6 UTC | 620 | 620 | 0 | – | 200, 200, 200, utan `Retry-After` |

Serien tog 25 s, kortare än fönstret på 60 s. Den kunde alltså korsa högst en fönstergräns, och ett av fönstren fick
minst 310 anrop. Med en stabil adress hade 429 kommit oavsett var fönstret började. Därmed är det bevisat att en klient
inte nådde taket i drift med `257bb39` (F-5). Orsaken är okänd, se hypotesen under [Fynd](#fynd). Svaret cachas inte av
Cloudflare: ett GET efter den första serien visade `cf-cache-status: DYNAMIC`. Inga fler serier gjordes.

### Verifieringen av #152 i drift

Enligt [tillägget kl. 05:44](#tillägg-den-13-december-2026-kl-0544-utc-före-verifieringen-av-152), pushat 05:44:49 UTC
(`7dbd154`). Renders deploylista visar `dep-dcf312rl550s73fpt9og` för `2ec1c6e`, startad 05:43:39 UTC och live 05:44:23
UTC, utlöst av deploy hook från [deploy-körningen
49073049639](https://github.com/klasolsson81/stena-line-servicelogg/actions/runs/49073049639) kl. 05:43. Körd
05:45:27–05:45:31 UTC från vår adress, utan annan last.

| Serie | Svar | Första 429 | `Retry-After` |
|---|---|---|---|
| 6 `POST /api/auth/login` med fel lösenord för ett konto som inte finns | 401, 401, 401, 401, 401, 429 | Anrop 6 (05:45:30.5) | 60 |
| 6 likadana, var och en med egen `CF-Connecting-IP` (198.51.100.1–6) | 403 × 6 | – | – |
| Högst 620 `GET /api/public/departures` | Inte körd här, körd 06:34 enligt nästa tillägg (nedan) | – | – |
| 3 kontrollanrop | Inte körda här | – | – |

- **Inloggningens tak nåddes vid anrop 6 från vår klient i drift efter #153**, med `Retry-After`. Det visar att sex
  anrop från vår klient delade en räknare. Vilken adress API:t räknar på, och att en annan klient har ett eget tak, är
  inte visat. Före lagningen kom 429 vid anrop 7, men det jämförs inte, eftersom det fasta fönstret godtar upp till tio.
- **En egen `CF-Connecting-IP` gav inget nytt tak, men anropen stoppades troligen före API:t.** Svaret var 403, som
  inloggningen inte kan ge. Anropen nådde troligen inte API:t, så hur API:t hanterar en egen `CF-Connecting-IP` i drift
  är inte prövat. Att svaret kom från Cloudflare är inte bevisat, eftersom headers och text inte sparades. Antagandet
  att Cloudflare skriver över headern är alltså varken bekräftat eller motbevisat.
- **Verifieringen avbröts efter steg 2.** Tillägget säger att verifieringen avbryts om inget 429 kommer, och förutsåg
  bara 401 i steg 2. 403 var inte förutsett. Körningen tolkade det försiktigt, som att verifieringen skulle avbrytas, så
  serien mot den publika sidan och kontrollanropen kördes inte. Klas valde sedan att redovisa resultatet som det blev,
  utan fler anrop. Efter det valde Klas att köra serien mot den publika sidan, med ett eget tillägg (nedan).

#### Serien mot den publika sidan

Enligt [tillägget kl. 06:26](#tillägg-den-13-december-2026-kl-0626-utc-före-serien-mot-den-publika-sidan), pushat
06:26:21 UTC (`8776ae5`), med `9e1adc8` i drift (live 06:25:56 UTC, #144, bara docs och skript, så koden är densamma
som i `2ec1c6e`). Ett första försök 06:27 skickade inget anrop: curl avvisade
`-w`-formatet lokalt, eftersom ett värde som börjar med `@` läses som ett filnamn, och inga svarsfiler skapades.
Skriptet fick då en gräns på 62 grupper och ett stopp om en grupp inte ger tio svar, och provades lokalt mot en fil.
Det första anropet mot driften gick 06:34:44.6 UTC, från vår adress och utan annan last. Totalt 316 anrop.

| Serie | Tid (UTC) | Svar | Första 429 | `Retry-After` |
|---|---|---|---|---|
| A: `GET /api/public/departures` i grupper om tio, utan egna headers | 06:34:44.6–06:34:58.8 | 200 × 300, sedan 429 × 10 (anrop 301–310, gruppen ut) | Anrop 301 (06:34:58.7) | 60 |
| B: 3 anrop med ny `X-Forwarded-For` (198.51.100.11–13), direkt efter | 06:34:59.1–06:34:59.4 | 429, 429, 429 | – | 60, 60, 60 |
| Kontroll efter `Retry-After` plus 5 s | 06:36:04.6–06:36:05.0 | 200, 200, 200 | – | – |

Det första 429 hade `content-type: application/problem+json`, `retry-after: 60`, `server: cloudflare`,
`x-render-origin-server: Render`, `cf-cache-status: DYNAMIC` och säkerhetsheadrarna (`strict-transport-security`,
`x-content-type-options: nosniff`, `x-frame-options: DENY`, `referrer-policy: no-referrer`).

- **Vår klient nådde den publika sidans tak i drift efter #153.** 429 kom vid anrop 301, direkt efter taket på 300, och
  alla anrop efter det i fönstret fick 429. Det visar inte vilken adress API:t räknar på, och inte att en annan klient
  har ett eget tak. Det senare visades senare för den publika sidan med
  [mobiltestet](#tillägg-den-13-december-2026-kl-1000-utc-före-den-andra-omkörningen-av-mobiltestet).
- **En ny `X-Forwarded-For` gav inget nytt tak** på den publika sidan: de tre anropen fick 429 med `Retry-After`.
- **Taket släpper efter fönstret:** de tre kontrollanropen efter 65 s fick 200.
- Före #153 gav 620 anrop i samma takt bara 200 (den andra serien).

#### Serien mot förnyelse och utloggning

Enligt [tillägget kl. 06:48](#tillägg-den-13-december-2026-kl-0648-utc-före-serien-mot-förnyelse-och-utloggning), pushat
06:49:05 UTC (`f695864`), med `9e1adc8` i drift (samma kod som `2ec1c6e`, se ovan). Skriptet provades först lokalt mot
en stub, med och utan tak, utan anrop mot driften. Det första anropet mot driften gick 06:50:47.5 UTC, 65 minuter efter
det senaste anropet mot `/api/auth`, från vår adress och utan annan last. Totalt 12 anrop. Inga tokens eller lösenord
skrevs ut.

| Anrop | Tid (UTC) | Anrop | Väntat | Svar | `Retry-After` |
|---|---|---|---|---|---|
| 1 | 06:50:47.5 | `POST /api/auth/login` som Anders Vik | 200 | 200 | – |
| 2–5 | 06:50:48.8–06:50:49.7 | `POST /api/auth/refresh` med den senaste refresh-token | 200 eller 429 | 200 × 4 | – |
| 6 | 06:50:50.0 | `POST /api/auth/refresh` | 429 | 429 | 60 |
| 7 | 06:50:50.5 | `POST /api/auth/logout` | 429 | 429 | 60 |
| 8–9 | 06:50:50.7–06:50:51.0 | `POST /api/auth/refresh` med ny `X-Forwarded-For` (198.51.100.21–22) | 429 | 429, 429 | 60, 60 |
| 10 | 06:50:51.3 | `POST /api/auth/logout` med ny `X-Forwarded-For` (198.51.100.23) | 429 | 429 | 60 |
| 11 | 06:51:56.7 | `POST /api/auth/logout` efter `Retry-After` plus 5 s | 204 | 204 | – |
| 12 | 06:51:57.0 | `POST /api/auth/refresh` med samma token | 401 | 401 | – |

Det första 429 hade `content-type: application/problem+json`, `retry-after: 60`, `server: cloudflare`,
`cf-cache-status: DYNAMIC` och säkerhetsheadrarna.

- **Inloggning, förnyelse och utloggning delar en räknare för vår klient i drift efter #153**, som koden säger. Efter
  en inloggning och fyra förnyelser fick den femte förnyelsen, anrop 6, 429.
- **Logout fick 429 direkt efter**, med `Retry-After`. Före lagningen fick logout 204 strax efter ett 429, ett av
  bevisen för F-5.
- **En ny `X-Forwarded-For` gav inget nytt tak** för förnyelse och utloggning: de tre anropen fick 429.
- **Efter fönstret** fick logout 204, och förnyelsen med samma token fick 401, så sessionen är städad.
- Det visar inte vilken adress API:t räknar på, och inte att en annan klient har ett eget tak.

### ZAP baseline efter lagningarna

`zap-baseline.py` (passiv, ZAP stable i Docker) mot båda adresserna den 13 december 2026 02:49–02:51 UTC, med `257bb39`
i drift. Ingen regel gav FAIL.

| Adress | Hög | Medel | Låg | Information | Före |
|---|---|---|---|---|---|
| `https://servicelogg-demo-api.onrender.com` | 0 | 0 | 0 | 1 | 0, 0, 1, 1 |
| `https://servicelogg-demo-web.onrender.com` | 0 | 0 | 5 | 5 | 0, 0, 5, 5 |

HSTS-larmet (10035) på API:t är borta, eftersom F-2 är lagat. Kvar på API:t är Non-Storable Content (10049), avsiktligt
för svar med 401. Webbens larm är desamma som före, med samma bedömning: HSTS saknas bara på Renders 404-sida för
`robots.txt`, och resten är inget fynd eller avsiktligt.

### Missbruksberättelser och tester

Alla 20 acceptanskriterier i MB-1–MB-8 har minst ett test. Räknat på `main` efter #153 (`2ec1c6e`): 55 märkningar
`[Trait("Abuse", …)]` i backend (en teori räknas en gång). Därtill kommer `Paths` i `ClientAddressHeaderTests`, där
varje rad har egna traits (`TheoryDataRow.WithTrait`): departures MB-3.2 och MB-3.3, inloggningen MB-4.1. Källan har
alltså en märkning var, men varje rad räknas en gång per teori som använder den, och tre teorier gör det. Det ger 3 till
för var och en av MB-3.2, MB-3.3 och MB-4.1, alltså 5 per MB och totalt 64, och 4 tester i frontenden. Missbrukstesterna
i #17 var röda i CI före lagningen (se Fynd). De övriga följer arbetssättet i CONTRIBUTING, utom de som prövar beteende
som redan fanns.

| MB | Backend | Frontend | I drift |
|---|---|---|---|
| MB-1.1 | 4: `ProblemServiceSimilarTests`, `ProblemsControllerTests`, `SimilarProblemsTests` | – | Annans data ger 404 |
| MB-1.2 | 6: `ProblemServiceAssignTests`, `-CloseTests`, `-UpdateTests`, `ProblemsControllerAssignTests`, `-CloseTests`, `-UpdateTests` | – | Annans problem ger 404 |
| MB-1.3 | 5: `HandoverNotesControllerTests`, `OpenProblemsTests`, `SimilarProblemsTests`, `UnitChoiceTests` | 1: `OverviewPage` | Id-uppräkning ger ingen annan enhets data |
| MB-2.1 | 3: `HandoverNotesControllerTests`, `ProblemsControllerAssignTests`, `-CloseTests` | – | Fel roll ger 403 |
| MB-2.2 | 1: `DeparturesControllerTests` | – | Inte prövat i drift, bara test |
| MB-2.3 | 4: `ProblemsControllerAssignTests`, `-CloseTests`, `ProblemsControllerTests`, `-UpdateTests` | – | Servern sätter fälten |
| MB-3.1 | 6: `ArchiveControllerTests`, `AuthorizationSetupTests`, `DeparturesControllerTests`, `HandoverNotesControllerTests`, `PublicDeparturesControllerTests`, `RecurringProblemsControllerTests` | – | Utan token ger 401, den publika sidan 200 |
| MB-3.2 | 5: `PublicRateLimitTests`, `ClientAddressHeaderTests` | 1: `PublicDeparturesPage` | Efter #153: 429 vid anrop 301 med `Retry-After: 60`, och 200 efter fönstret. Före: inget 429 (**F-5**) |
| MB-3.3 | 5: `PublicRateLimitTests`, `ClientAddressHeaderTests` | – | Efter #153: ny `X-Forwarded-For` gav 429 i samma fönster, och en annan klient på ett annat nät delade inte datorns tak (mobiltestet). Att nyckeln är klientens adress följer av koden, konfigurationen och testerna. Före: inget 429 (**F-5**) |
| MB-4.1 | 5: `RateLimitSetupTests`, `ClientAddressHeaderTests` | 1: `LoginPage` | Efter #153: taket nåddes vid anrop 6 från vår klient, med `Retry-After: 60`. Förnyelse och utloggning delar räknaren och fick 429, också med ny `X-Forwarded-For`. Ett eget tak per klient är visat för den publika sidan (mobiltestet), som räknas på samma adress, men inte prövat för inloggningen. Före: 429 efter inloggningsserien, men logout släpptes igenom (**F-5**) |
| MB-4.2 | 3: `ArchiveControllerTests`, `AuthorizationSetupTests`, `RecurringProblemsControllerTests` | – | Ändrad roll i token ger 401 (rad 8–9) |
| MB-5.1 | 1: `PublicDeparturesControllerTests` | – | Bara lokalt |
| MB-5.2 | – | 1: `PublicDeparturesPage` | Komponenttestet |
| MB-6.1 | 6: `AssignProblemRequestTests`, `FreeTextTests`, `ProblemsControllerAssignTests` | – | NUL ger 400 |
| MB-6.2 | 1: `FreeTextTests` | – | NUL ger 400 |
| MB-6.3 | 1: `FreeTextTests` | – | NUL ger 400 |
| MB-7.1 | 1: `SecurityHeadersTests` | – | Headrarna finns |
| MB-7.2 | 1: `SecurityHeadersTests` | – | Ingen `Server: Kestrel` |
| MB-8.1 | 3: `AuditLogTests` | – | Loggen i Render läses inte |
| MB-8.2 | 3: `AuditLogTests` | – | Loggen i Render läses inte |

### Prövades inte / öppet

| Vad | Varför | Läge |
|---|---|---|
| En annan klient från en annan publik IP-adress får sitt eget tak, samtidigt som vår adress har fått 429 (kommentaren på #17) | Prövat med Klas mobil på mobildata, ett annat nät, medan datorns adress hade 429 på den publika sidan. Avgångarna syntes alla tre gångerna, och datorn fick exakt 300 × 200 per helt fönster över många parallella anslutningar. Kommentaren på #17 säger att det inte bevisar något ensamt och ber om en jämförelse av adressen API:t ser med testarens publika adress. Den gjordes inte, eftersom inga IP-adresser loggas och loggen i Render inte läses. Att nyckeln är `CF-Connecting-IP` följer av koden, `appsettings.Production.json` och `ClientAddressHeaderTests`. Integrationstesterna i #45, #57 och #153 visar att två klienter har var sitt tak. Inloggningen är inte prövad i drift | Prövat i drift för den publika sidan med [mobiltestet](#tillägg-den-13-december-2026-kl-1000-utc-före-den-andra-omkörningen-av-mobiltestet). Jämförelsen med testarens adress är ett motiverat undantag, se *Efter mobiltestet* under [Fynd](#fynd) |
| Om Cloudflare skriver över en `CF-Connecting-IP` som klienten skickar, och hur API:t hanterar en sådan header i drift | Anropen med egen header fick 403, som inloggningen inte kan ge. De nådde troligen inte API:t, så hur API:t hanterar headern i drift är inte prövat. Att svaret kom från Cloudflare är inte bevisat, eftersom headers och text inte sparades | Motiverat undantag: anropen nådde troligen inte API:t i drift, troligen stoppade av Cloudflare. Lokalt, med Production-inställningen (Docker compose och `ClientAddressHeaderTests`), accepterar API:t en egen `CF-Connecting-IP`, så skyddet i drift vilar på antagandet i den tekniska planen att Cloudflare skriver över headern |
| Loggraderna från `AuditLog` (F-4) i drift | Loggen i Render läses inte. Raderna är bevisade med `AuditLogTests` | Görs inte i drift, eftersom loggen i Render inte läses. Kravet i #17 bevisas med `AuditLogTests` |
| Injektionen i arkivet (rad 39) och TRACE utan token (rad 60) i drift | Observerat: injektionen fick 403 och TRACE 405, båda med `Server: cloudflare` men utan `rndr-id` och `x-render-origin-server`, i före-körningen den 12 december (rad 38 och 59, injektionen igen 23:10 UTC). TRACE gav 405 där API:t utan token hade gett 401. Injektionen är bevisad lokalt. Lokalt gav TRACE 401 utan token och 405 med token | Motiverat undantag: nådde inte API:t, troligen stoppade av Cloudflare |
| `<script>` i en problembeskrivning i gränssnittet | Anropen är körda i drift med 201, och texten returneras oförändrad. Visningen av en problembeskrivning prövas i `RecurringProblemsPage.test.tsx` ("en förekomst får inte visas som HTML"): en beskrivning med `<img src=x onerror=alert(1)>` visas som text i detaljvyn, och inget `img`-element skapas. Testet använder inte `<script>`, och visningen är inte prövad i webbläsaren | Motiverat undantag: anropen är körda i drift, och visningen bevisas med `RecurringProblemsPage.test.tsx` |
| Logout fick 204 i stället för 429 i före-körningen | Samma i efter-körningen, 0,6 s efter 429 på refresh, så det fasta fönstret förklarar det inte. Ett av bevisen för F-5. Efter #153 fick logout 429 direkt efter ett 429 på refresh, se [serien mot förnyelse och utloggning](#serien-mot-förnyelse-och-utloggning) | Prövat i drift efter #153 (429). Orsaken före lagningen är ett motiverat undantag, se F-5 |
| Dolda meddelanden på den publika sidan i drift | Inget dolt meddelande fanns på M/S Nordvinds avgångar i dag. Prövat lokalt | Bara lokalt |
| `<script>` i ett avgångsmeddelande (MB-5.1) i drift | Ett publicerat meddelande syns för alla på den publika sidan. Prövat lokalt, och MB-5.2 med komponenttestet i frontenden | Bara lokalt |
| 201 när personal och skiftledare i en terminal loggar ett problem | Skulle skapa ett problem på en annan enhet än M/S Sydvind i drift | Bara lokalt |
| Aktiv skanning, fuzzing och lasttest | Ingår inte enligt omfattningen. ZAP kördes bara passivt | Görs inte |
| Permissions-Policy, Cross-Origin-Opener-Policy och liknande på frontenden (ZAP, låg risk) | Bedömt som inget fynd, se ZAP-avsnittet. Kan läggas till i `render.yaml` som en extra spärr | Öppet, som möjlig härdning |

**Motiverat undantag i #17.** Punkten att varje anrop är kört mot den driftsatta appen är uppfylld utom för anropen
nedan.

- **Nådde inte API:t, troligen stoppade av Cloudflare:** injektionen i arkivet (403) och TRACE utan token (405, där
  API:t utan token hade gett 401). Båda svaren hade `Server: cloudflare` men varken `rndr-id` eller
  `x-render-origin-server`, observerat i före-körningen den 12 december (rad 38 och 59, injektionen igen 23:10 UTC).
- **Troligen stoppade av Cloudflare:** anropen med egen `CF-Connecting-IP` fick 403, som inloggningen enligt koden inte
  kan ge. Headrarna sparades inte. Lokalt, med Production-inställningen (Docker compose och `ClientAddressHeaderTests`),
  accepterar API:t en egen `CF-Connecting-IP`, så skyddet i drift vilar på antagandet i den tekniska planen att
  Cloudflare skriver över headern.
- **Bara lokalt, eftersom de hade ändrat data som andra ser i drift:** `<script>` i ett avgångsmeddelande, som syns för
  alla på den publika sidan, och 201 när personal och skiftledare i en terminal loggar ett problem, som skapar ett
  problem på en annan enhet.
- **Bara lokalt, eftersom inget dolt meddelande fanns i drift:** dolda meddelanden på den publika sidan.

De listade anropen är prövade lokalt, och skälen står i tabellen ovan.
