# Mätning av M-1 och M-2

Mätvärdena M-1 och M-2 står i [Mätvärden](06-teknisk-plan.md#mätvärden) i den tekniska planen
([#34](https://github.com/klasolsson81/stena-line-servicelogg/issues/34)). Här står hur de mättes i den driftsatta
appen ([#16](https://github.com/klasolsson81/stena-line-servicelogg/issues/16)), vad som kom ut och hur mätningen
upprepas. Resultatet i korthet står i [README](../README.md#mätvärden).

Båda är kundnytta, så appen räknar fram dem själv ur de problem den lagrar. Ingen lasttest behövs. "Ingen data än" är
ett eget svar och redovisas aldrig som 0 %.

## Vad som mättes

- **Appen:** den driftsatta på Render, `https://servicelogg-demo-api.onrender.com`. Versionen var merge-commiten
  `2aecfb2` (#136). Renders deploy av den (`dep-dcerial6e07s73ail09g`) var klar 21:15:04 UTC, och mätningen togs
  21:15:54 UTC. Att #136 var live syns också i svaret: det har M-2-fälten (`recurringProblems`), som bara den
  versionen ger. `deploy.yml` visar bara att anropet till Render lyckades, inte att deployen blev klar.
- **Tid:** 12 december 2026 klockan 21:15 UTC.
- **Dator:** en Windows 11-dator, med Windows PowerShell 5.1 och `curl.exe`.
- **Som vem:** Eva Nyman, Ruttansvarig. Det är den enda rollen som når `GET /api/metrics`. Kontot och lösenordet är
  påhittade och står i repot (`SeedAccounts`).
- **Data:** påhittad demodata (se [docs/drift.md](drift.md#migreringar-och-demodata)) plus ett problem som lades in
  i driften samma kväll, se [Problemet som lades in efter driftsättningen](#problemet-som-lades-in-efter-driftsättningen).
  Perioden var 12 november 21:15 till 12 december 21:15 UTC, och för M-2 också de 30 dygnen före, från 13 oktober.

Mätningen läser bara. Det enda skriptet skriver är en inloggning, som API:t sparar en refresh token för.

## Resultat

| Mått | Täljare | Nämnare | Uppmätt | Mål |
|---|---|---|---|---|
| M-1 problem åtgärdade inom ett skift | 15 | 40 | 37,5 % | Minst 80 % |
| M-1 Hög-problem öppna över ett skift | 6 | 8 | 75,0 % | Högst 5 % |
| M-2 minskning av upprepade anmälningar, hela rutten | 25 före, 18 nu | 25 | 28,0 % | Minst 50 % |
| M-2 M/S Nordvind | 25 före, 18 nu | 25 | 28,0 % | Minst 50 % |
| M-2 M/S Sydvind | 0 före, 0 nu | 0 | ingen data än | Minst 50 % |

Ingen av siffrorna når sitt mål. Det betyder inte att något är fel. Datan är påhittad och skapad för att mätningen ska
ha något att räkna på, så siffrorna visar att mätmetoden fungerar och hur den skiljer ett tomt underlag från 0 %. De
visar inte att lösningen hjälper kunden. Målen bedöms i skarp drift, efter en baslinje: 7 dagar för M-1 och 30 dagar
för M-2 (se tidsramen i planen).

M-2 mäter här skillnaden mellan två perioder, inte effekten av en åtgärd, eftersom ingen åtgärd har beställts i
demodatan. Hela rutten är lika med M/S Nordvind, eftersom M/S Sydvind saknar förekomster före perioden.

*Tolkningen i de två styckena ovan är ett förslag som väntar på Klas godkännande.*

### Per fartyg i M-2

| Fartyg | Återkommande kombinationer före | Återkommande kombinationer nu | Anmälningar i topp fem nu |
|---|---|---|---|
| M/S Nordvind | 4 | 7 | 21 |
| M/S Sydvind | 0 | 2 | 5 |

Talen för Nordvind går att kontrollera mot topp fem-listan: summan av `count` i
`GET /api/recurring-problems?shipId=1` är 21. M/S Sydvind har inga upprepade anmälningar före perioden, så minskningen
är "ingen data än" och inte 0 %.

### Problem som inte är avgjorda än

Av de 40 problemen under perioden var 13 öppna vid mätningen. Tre av dem har ett skift som ännu pågår, så att det inte
går att säga om de blir åtgärdade inom skiftet:

- Hytt 5104 på M/S Nordvind, rapporterat på avgång 3204 som Nordvind går på nu.
- Väntehallen i Terminal Göteborg, skapat 16:27 UTC (4,8 timmar före mätningen).
- Väntehallen i Terminal Frederikshavn, skapat 14:57 UTC (6,3 timmar före).

Nämnaren är alla problem som registrerats under perioden, också de som inte är avgjorda. De tre räknas alltså i
nämnaren men inte i täljaren, så "åtgärdade inom ett skift" är försiktigt: den kan bara stiga när de avgörs. Ingen av
de tre har svårighetsgraden Hög, så de påverkar inte Hög-måttet.

### Problemet som lades in efter driftsättningen

Problemet Hytt 5104 (`01a26be4-5452-755a-8074-fbe6af5347a1`, Låg, öppet) lades in i driften 12 december klockan 20:14 UTC
av den Claude-session som leder bygget, med det påhittade seedkontot Malin Lind. Det gjordes för att kontrollera att
det går att skriva i driften efter driftsättningen. Det är inget en riktig person har rapporterat. Problemet finns kvar
och är med i mätningen ovan. Utan det är M-1 "åtgärdade inom ett skift" 15 av 39 = 38,5 %. Övriga siffror ändras inte: Hög-måttet för att problemet är Lågt, och M-2 för att kombinationen kategori
Hytt och plats `Hytt 5104` inte finns före perioden.

### Problem som är stängda men inte åtgärdade inom skiftet

40 problem minus de 15 som åtgärdades inom skiftet och de 13 som var öppna ger 12 problem. De är stängda, men räknas inte
som åtgärdade inom ett skift: antingen stängdes de efter att skiftet hade slutat, eller stängdes de med statusen
"kan inte åtgärdas ombord" (`CannotBeFixedOnboard`). Svaret från `GET /api/metrics` delar inte upp dem, och skriptet
redovisar dem inte, så fördelningen mellan de två orsakerna är inte uppmätt. Jag gjorde ingen ny läsning mot driften för
den. De 12 ingår i nämnaren, och två av dem är Hög-problem som stängdes efter skiftet (6 av de 8 Hög-problemen är
öppna över ett skift: fyra öppna och två stängda efter skiftet).

### Utdata från mätningen

Det här är skriptets utdata från mätningen i drift 12 december klockan 21:15 UTC. Den sparades inte i en fil då, så den är
kopierad från konsolen. Klockslaget överst är det som skriptet skrev, och `from` och `to` i svaret är anropets tid.

```text
Mätning av M-1 och M-2
Adress:   https://servicelogg-demo-api.onrender.com
Dator:    PAPPAS, Microsoft Windows NT 10.0.26300.0, PowerShell 5.1.26100.10068
Tid:      2026-12-12 21:15:54 UTC

Väcker API:t (GET /health) ...

Perioden: 2026-11-12 21:15 till 2026-12-12 21:15 UTC (30 dygn)

M-1 Åtgärdat inom ett skift
  Åtgärdade inom skiftet:         15 av 40 = 37,5 %, målet nås inte (minst 80 %)
  Hög öppna över ett skift:       6 av 8 = 75,0 %, målet nås inte (högst 5 %)
  Öppna problem under perioden:   13, varav 3 med ett skift som pågår och inte är avgjorda än

M-2 Upprepade anmälningar (föregående period från 2026-10-13 21:15 UTC)
  M/S Nordvind   före  25, nu  18 = 28,0 %, återkommande kombinationer 4 före och 7 nu, 21 anmälningar i topp fem
  M/S Sydvind    före   0, nu   0 = ingen data än, återkommande kombinationer 0 före och 2 nu, 5 anmälningar i topp fem
  Hela rutten:   före 25, nu 18 = 28,0 %, målet nås inte (minst 50 %)

Svaret från GET /api/metrics:
{"from":"2026-11-12T21:15:56.0793085+00:00","to":"2026-12-12T21:15:56.0793085+00:00","fixedWithinShift":{"count":15,"total":40,"noDataYet":false,"percent":37.5},"highOpenOverShift":{"count":6,"total":8,"noDataYet":false,"percent":75},"recurringProblems":{"previousFrom":"2026-10-13T21:15:56.0793085+00:00","reduction":{"before":25,"now":18,"noDataYet":false,"percent":28},"ships":[{"shipId":1,"shipName":"M/S Nordvind","recurringCombinations":4,"reduction":{"before":25,"now":18,"noDataYet":false,"percent":28},"recurringCombinationsNow":7,"topFiveReports":21},{"shipId":2,"shipName":"M/S Sydvind","recurringCombinations":0,"reduction":{"before":0,"now":0,"noDataYet":true,"percent":null},"recurringCombinationsNow":2,"topFiveReports":5}]}}
```

## Metod

Appen räknar fram båda måtten i `GET /api/metrics`, som beskrivs under Mätmetod i
[Mätvärden](06-teknisk-plan.md#mätvärden). Skriptet [`scripts/mata.ps1`](../scripts/mata.ps1) gör anropen och
jämför med målen:

1. Det väcker API:t med `GET /health`. Gratisnivån låter API:t sova efter 15 minuters tystnad, och första anropet kan ta
   en minut.
2. Det loggar in som Eva Nyman och hämtar `GET /api/metrics`.
3. Det hämtar de öppna problemen med `GET /api/problems` för varje fartyg och terminal, för att räkna hur många som
   har ett pågående skift. Ett problem på ett fartyg är inte avgjort så länge avgången det rapporterades på är fartygets
   pågående, och i en terminal i åtta timmar.
4. Det skriver talen, och om målet nås, och till sist det råa svaret från `GET /api/metrics`.

Skriptet är skrivet för PowerShell (Windows PowerShell 5.1 eller PowerShell 7) och anropar `curl.exe`. Från repots rot:

```powershell
.\scripts\mata.ps1
```

Mot en annan adress, till exempel lokalt:

```powershell
.\scripts\mata.ps1 -BaseUrl http://localhost:5080
```

Med `-OutFile` skrivs samma text också till en fil, och mappen skapas. `matning-utdata/` står i `.gitignore`:

```powershell
.\scripts\mata.ps1 -OutFile matning-utdata\mata.txt
```

Skriptet stannar med ett begripligt fel om API:t inte går att nå, om inloggningen ger 401 (fel konto eller lösenord) eller
om `GET /api/metrics` ger 403 (kräver Ruttansvarig). Ger API:t 429 väntar det på `Retry-After` och försöker en gång till.

Skriptet mäter bara vår egen app, aldrig Stena Lines system.

## Att tänka på när siffrorna jämförs

- **Perioden rullar.** Svaret gäller de senaste 30 dygnen från anropet, så en mätning en annan dag ger andra tal, också
  på samma data. Demodatan åldras tills den seedas om (`Seed__ResetDemoData`, se
  [docs/drift.md](drift.md#migreringar-och-demodata)).
- **Mätningen är en ögonblicksbild.** Ett problem som är öppet vid mätningen kan senare bli åtgärdat inom skiftet,
  och då stiger M-1.
- **Skiftet är det som `ShiftRule` säger.** En avgång ombord, eller åtta timmars förfluten tid i en terminal, oavsett
  sommartid.
