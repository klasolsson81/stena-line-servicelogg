# 06 Teknisk plan

## Domänmodell

## Arkitektur

## API-endpoints

## Behörighetsmatris

Matrisen bygger på kundens svar i [02 Kundfrågor](02-kundfragor.md), på [use cases](03-use-cases.md) och på user
stories och missbruksberättelser i [04 User stories](04-user-stories.md). Role-fältet har tre roller: Personal,
Skiftledare och Ruttansvarig (4 dec 1). Personal finns både ombord och i hamn, och Skiftledare även i terminalen
(KF-13). Båda har en kolumn för ombord och en för i hamn, eftersom enhetstypen i token (fartyg eller terminal) ändrar
några regler. Passagerare är ingen roll i Role-fältet utan en besökare utan inloggning (UC-6). Två regler i matrisen
vilar fortfarande på antaganden i [Frågor som saknar svar](02-kundfragor.md#frågor-som-saknar-svar) och gäller tills
kunden svarar: skiftet i terminalen, 8 timmar från att problemet skapades, märkt "(KF-11; i terminalen antagande)",
och att Kan inte åtgärdas ombord är ett stängt läge (svar 30 nov 5, UC-3.A1, AK-2.1.2).

### Vad varje roll får göra

- **Ja, eget fartyg** eller **Ja, egen terminal:** handlingen är tillåten för data på enheten i token. En enskild post
  på en annan enhet ger 404 (MB-1.1, MB-1.2).
- **Nej (401)**, **Nej (403)**, **Nej (404)** eller **Nej (405):** handlingen nekas med det svaret, se
  [Svar när något nekas](#svar-när-något-nekas).
- **Nej, egen enhet (200):** fartyget eller terminalen som anges i anropet ignoreras. Svaret är 200 med datan på
  enheten i token, så data på en annan enhet når aldrig svaret (MB-1.3, AK-1.2.3).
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

Namnen `unit_type` och `unit_id` är förslag. De slutliga namnen bestäms med inloggningen (#41).

| Roll | Ser | Får ändra | Avgörs av |
|---|---|---|---|
| Personal ombord | De öppna problemen på sitt fartyg, oavsett vilken avgång de rapporterades på (KF-2, AK-2.2.1), och fartygets senaste överlämningsanteckning (4 dec 6) | Egna öppna problem, så länge avgången de rapporterades på är fartygets aktiva avgång (KF-6, KF-11, AK-1.3.1, AK-1.3.3) | `role` = Personal, `unit_type` = `Ship` och `unit_id`. Vid rättning även `sub` mot problemets skapare |
| Personal i hamn | De öppna problemen i sin terminal och terminalens senaste överlämningsanteckning (30 nov 3, 1 dec 7; överlämningsanteckningen i terminalen: KF-13, AK-2.2.3) | Egna öppna problem inom 8 timmar från att de skapades (KF-6, AK-1.3.2, KF-11; i terminalen antagande) | `role` = Personal, `unit_type` = `Terminal` och `unit_id`. Vid rättning även `sub` mot problemets skapare |
| Skiftledare ombord | Samma som Personal ombord, och alla avgångsmeddelanden på fartygets aktuella avgång (önskvärt) | Alla öppna problem på fartyget, stängning med notering, överlämningsanteckningen, tilldelning av ansvarig person (önskvärt) och att publicera, redigera och dölja alla avgångsmeddelanden på fartygets aktuella avgång (önskvärt; UC-5.H, UC-5.A1; 30 nov 1, 1 dec 2) | `role` = Skiftledare, `unit_type` = `Ship` och `unit_id` |
| Skiftledare i terminalen (KF-13) | Samma som Personal i hamn | Alla öppna problem i terminalen, stängning med notering, överlämningsanteckningen och tilldelning av ansvarig person (önskvärt). Inga avgångsmeddelanden, eftersom de hör till en avgång (KF-7, KF-13) | `role` = Skiftledare, `unit_type` = `Terminal` och `unit_id` |
| Ruttansvarig | Hela rutten Göteborg–Frederikshavn: alla fartyg och terminaler, öppna problem, överlämningsanteckningar, arkivet minst ett år bakåt och de fem vanligaste återkommande problemen per fartyg (1 dec 1, KF-4, 30 nov 4) | Inget, bara läsning (1 dec 1) | `role` = Ruttansvarig. Tokenen har ingen enhet. Version 1 har en rutt (KF-5), så rollen räcker |
| Passagerare (oinloggad) | Bara den publika avgångssidan: avgångarna på rutten och de aktiva meddelandena för varje avgång (30 nov 8, 1 dec 9). Inga problem, anteckningar eller uppgifter om personalen | Inget | Ingen token. Bara de endpoints som uttryckligen är öppna: `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`, `GET /health` och de publika läs-endpointerna för avgångssidan. Allt annat ligger bakom fallback-policyn |

- **Inget i anropet styr avgränsningen.** Request-DTO:er har inga fält för roll, enhet, skapare, skift eller läge.
  Fält som klienten ändå skickar med, till exempel `role` eller `status`, ignoreras (MB-2.3). Skaparen sätts från
  `sub` och enheten från `unit_type` och `unit_id`. Den aktiva avgången och skiftet räknas ut på servern från de
  seedade avgångarna och aktuell tid (`TimeProvider`).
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
| 404 Not Found | Läsning, ändring, borttagning eller sökning av data som rollen inte får se. 404 i stället för 403, så att svaret inte avslöjar att datan finns | Personal på M/S Nordvind öppnar ett problem på M/S Sydvind eller ändrar ett problem i Terminal Göteborg (UC-2.F3, MB-1.1, MB-1.2). Skiftledaren på M/S Nordvind döljer ett meddelande på en avgång med M/S Sydvind. Personal öppnar ett stängt problem |
| 405 Method Not Allowed | Inloggad, men handlingen finns inte i API:t. Gäller radering av ett problem, eftersom inget raderas (KF-6) | DELETE mot ett problem, oavsett roll (AK-2.1.4) |

API:t kontrollerar i den här ordningen:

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
