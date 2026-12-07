# 06 Teknisk plan

## Domänmodell

## Arkitektur

## API-endpoints

## Behörighetsmatris

### Vad varje roll får göra

### Vilken data varje roll ser

## Mätvärden

### M-1 Andel problem som åtgärdas inom ett skift (eller innan nästa avgång)

- **Typ:** Kundnytta
- **Följer upp del av problemet (#30):** Att olösta service- och komfortproblem inte glöms bort och blir liggande obehandlade över flera skift när muntlig överlämning och lappar ersätts (KF-1, KF-2, KF-10, 1 dec 4).
- **Vad som mäts:** Procentuell andel registrerade problem som stängs med status åtgärdad inom samma skift (samma avgång ombord eller inom 8 timmar i terminalen), samt andelen problem som blir liggande öppna över mer än ett skift.
- **Nuläge:** Ingen data än (källa: KF-1 och KF-10 beskriver att lappar tappas bort och att problem blir liggande utan åtgärd, men ingen siffra finns uppmätt). Nuläget tas fram som en första baslinjemätning efter de första 7 dagarnas skarp loggning (vid leveransredovisningen i #16).
- **Mål:** Minst 80 % av inrapporterade problem åtgärdas inom ett skift, och högst 5 % av problem med svårighetsgrad Hög ligger öppna mer än ett skift.
- **Tidsram:** Baslinje mäts efter 7 dagars drift (#16) och målet utvärderas efter 30 och 60 dagars skarp drift i produktionsmiljön.
- **Mätmetod:** Hämtas i produktionsmiljön via den tekniska planens endpoints `GET /api/archive` (stängda problem) och `GET /api/problems` (öppna problem) genom att jämföra problemets skapandetidpunkt och ursprungsavgång (`CreatedAt`, `ReportedDepartureId`) mot stängningstidpunkt och stängningsavgång (`ClosedAt`, `ResolvedDepartureId`). Räknas som $(\text{antal problem stängda med status } \texttt{Fixed} \text{ inom samma avgång eller inom 8 timmar} \div \text{totalt antal registrerade problem under perioden}) \times 100$. Om inga problem har registrerats under perioden (nämnaren $= 0$) redovisas utfallet som `"ingen data än"` i stället för `0 %`, så att avsaknad av registreringar skiljs från 0 % åtgärdsgrad.
- **Krav på domänmodell och endpoints:** Kräver att `Problem` lagrar tidsstämplar för skapande och stängning (`CreatedAt`, `ClosedAt` i UTC), ursprungsavgång och stängningsavgång (`ReportedDepartureId`, `ResolvedDepartureId`) samt status enligt den tekniska planen (inga nya endpoints krävs utöver planens befintliga läs- och arkivendpoints).
- **Uppföljning efter leverans:** Följs upp vid leveransredovisningen (#16) och därefter var 14:e dag av ruttansvarig och skiftledare för att se om bemanning eller överlämningsrutiner behöver justeras.

### M-2 Andel återkommande problemkombinationer per fartyg (30 dagar)

- **Typ:** Kundnytta
- **Följer upp del av problemet (#30):** Att samma fel inte anmäls upprepade gånger utan åtgärd och att ruttansvarigs uppföljning av återkommande brister underlättas (KF-4, KF-10, 30 nov 6).
- **Vad som mäts:** Antal återkommande problemkombinationer (samma `Category` och normaliserad `Location` som förekommit $\ge 2$ gånger under ett rullande 30-dagarsfönster) per fartyg, samt totalt antal anmälningar inom topp fem-listan.
- **Nuläge:** Ingen data än (kunden anger i KF-9 att det i dag sker 5–15 problem per avgång och i KF-10 att samma hytt kan anmälas tio gånger, men saknar digital historik för ett exakt 30-dagarsvärde). Nuläget tas fram som en första baslinjemätning efter de första 7–30 dagarnas skarp loggning (eller vid leveransmätningen i #16) när de första registreringarna samlats in i systemet.
- **Mål:** Minst 50 % minskning av antalet upprepade anmälningar på samma kategori och plats efter att en åtgärd eller landlagning beställts utifrån topp fem-listan.
- **Tidsram:** Baslinje fastställs efter första 30-dagarsperioden (preliminär avläsning vid leverans #16) och utvärderas efter 60 och 90 dagars drift.
- **Mätmetod:** Hämtas i produktionsmiljön via endpointen `GET /api/recurring-problems?shipId={shipId}` (som grupperar problem per fartyg på `Category` och normaliserad `Location` över de senaste 30 dygnen, inklusive stängda med status `CannotBeFixedOnboard`). Föregående 30-dagarsperiod räknas fram på samma sätt med en fråga mot problemen i databasen, eftersom endpointen bara visar de senaste 30 dygnen. Räknas genom att jämföra antalet förekomster per `(Category, Location)`-par under aktuell 30-dagarsperiod mot föregående 30-dagarsperiod: $\frac{\text{antal förekomster period 1} - \text{antal förekomster period 2}}{\text{antal förekomster period 1}} \times 100$. Om inga problem har loggats under perioden (antal loggade problem $= 0$) visas `"ingen data än"` i stället för `0 %` minskning, så att tom historik skiljs från utebliven förbättring.
- **Krav på domänmodell och endpoints:** Kräver att `Problem` lagrar `ShipId`, `Category`, `Location` och `CreatedAt` (UTC) samt stödjer aggregerings-endpointen `GET /api/recurring-problems` (finns redan i planen).
- **Uppföljning efter leverans:** Följs upp vid leveransredovisningen (#16) och därefter månadsvis av ruttansvarig i samband med driftgenomgång och beställning av landunderhåll (KF-4).
