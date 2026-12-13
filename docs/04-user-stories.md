# 04 User stories

## Epics

- **E1 – Logga och hantera serviceproblem:** registrering, visning, redigering och säkerhetsavgränsning av service- och komfortproblem ombord och i terminalen.
- **E2 – Överlämning och stängning av problem:** stängning och arkivering av problem, överlämning mellan skift samt eskalering av långvariga akuta problem.
- **E3 – Analys, arkiv och passagerarmeddelanden:** uppföljning av återkommande problem per fartyg, sökning i det historiska arkivet samt publicering och läsning av avgångsmeddelanden för passagerare.

## User stories

### E1 – Logga och hantera serviceproblem

Omfattar registrering, visning, redigering och säkerhetsavgränsning av service- och komfortproblem ombord och i terminalen.

#### US-1.1 Logga ett nytt serviceproblem

Som Personal vill jag snabbt kunna registrera ett service- eller komfortproblem på mitt fartyg eller min terminal via mobilen så att felet dokumenteras och inte glöms bort.

- **Prio:** Must · **Size:** M · **Role:** Personal · **Use case:** UC-1.H, UC-1.A2, UC-1.F1, UC-1.F2, UC-1.F3 · **Vy:** V-3 · **Kundfråga:** KF-3, KF-11, KF-14, 30 nov 2, 30 nov 3, 30 nov 9, 1 dec 1, 1 dec 10
- **Acceptanskriterier:**
  - **AK-1.1.1 (UC-1.H)** Givet att en användare med rollen Personal eller Skiftledare är inloggad och kopplad till fartyg "M/S Nordvind" med aktiv avgång "AVG-101", när användaren skickar in ett problem med kategori "Hytt", plats "Hytt 412", svårighetsgrad "Medel" och beskrivning "Trasig läslampa", så sparas problemet med skaparens ID, koppling till fartyget, ursprungsavgång "AVG-101" och skapandetidpunkt i UTC (visas i `Europe/Stockholm`).
  - **AK-1.1.2 (UC-1.H – Terminal)** Givet att en användare med rollen Personal är inloggad och kopplad till "Terminal Göteborg", när användaren skickar in ett giltigt problem, så sparas problemet kopplat till "Terminal Göteborg" utan avgångs-ID.
  - **AK-1.1.3 (UC-1.A2)** Givet att Personal tar emot ett passagerarklagomål om kaffeautomaten, när användaren loggar detta via samma problemformulär med kategori "Övrigt", plats "Café däck 7", svårighetsgrad "Låg" och beskrivning "Passagerare påpekar att mjölken är slut", så sparas det som ett vanligt problem utan separat ärendetyp.
  - **AK-1.1.4 (UC-1.F1)** Givet att användaren försöker skicka in formuläret när något av fälten kategori, plats (tomt eller enbart blanksteg), svårighetsgrad eller beskrivning saknas, så nekas registreringen med HTTP 400 och de saknade fälten markeras i gränssnittet.
  - **AK-1.1.5 (UC-1.F2)** Givet att användaren öppnar formuläret för att logga ett problem, så finns ingen kategori för säkerhetsärenden och en tydlig hänvisningstext till ordinarie säkerhetsrapportering visas.
  - **AK-1.1.6 (UC-1.F3)** Givet att en användare med rollen Ruttansvarig anropar endpointen för att skapa problem eller försöker navigera till V-3, så nekas anropet med HTTP 403 och skapandeknappen är dold i gränssnittet.

#### US-1.2 Visa öppna problem sorterade efter svårighetsgrad

Som Personal vill jag se alla öppna problem på mitt eget fartyg eller min egen terminal med de allvarligaste felen överst så att jag direkt ser vad som är mest akut och slipper fråga skiftledaren.

- **Prio:** Must · **Size:** M · **Role:** Personal · **Use case:** UC-2.H, UC-1.A1, UC-2.A3, UC-2.F3 · **Vy:** V-2 · **Kundfråga:** KF-2, KF-8, 30 nov 3, 1 dec 1
- **Acceptanskriterier:**
  - **AK-1.2.1 (UC-2.H, UC-1.A1)** Givet att fartyg "M/S Nordvind" har ett öppet problem med svårighetsgrad "Låg" skapat 08:00 `Europe/Stockholm`, ett med "Hög" skapat 09:00 `Europe/Stockholm` och ett med "Medel" skapat 08:30 `Europe/Stockholm`, när Personal kopplad till "M/S Nordvind" öppnar V-2, så listas problemen i ordningen: "Hög" överst, därefter "Medel" och sist "Låg" (vid samma svårighetsgrad sorteras äldst först).
  - **AK-1.2.2 (UC-2.A3)** Givet att en användare med rollen Ruttansvarig är inloggad, när hen öppnar V-2, så kan hen växla mellan samtliga fartyg och terminaler i läsläge utan att några knappar för att skapa, redigera eller stänga problem visas.
  - **AK-1.2.3 (UC-2.F3)** Givet att Personal kopplad till "M/S Nordvind" är inloggad, när hen hämtar problemlistan, så innehåller listan bara problem på "M/S Nordvind", eftersom enheten läses ur token och inte ur anropet. Begär hen ett enskilt problem som tillhör "M/S Sydvind" eller "Terminal Göteborg" svarar API:t med HTTP 404 och ingen data.

#### US-1.3 Redigera problem under rätt behörighetsfönster

Som Personal vill jag kunna rätta mina egna loggade problem under samma skift (och som Skiftledare alla öppna problem) så att felaktiga uppgifter kan korrigeras utan att historiken raderas.

- **Prio:** Must · **Size:** M · **Role:** Personal · **Use case:** UC-2.H, UC-2.A1, UC-2.F1, UC-2.F2 · **Vy:** V-4 · **Kundfråga:** KF-6, KF-11, 1 dec 2
- **Acceptanskriterier:**
  - **AK-1.3.1 (UC-2.H – Ombord)** Givet att Personal skapade ett problem under avgång "AVG-101" och avgång "AVG-101" fortfarande är aktiv, när skaparen uppdaterar beskrivning, kategori, plats eller svårighetsgrad på V-4, så sparas ändringen med HTTP 200.
  - **AK-1.3.2 (UC-2.H, UC-2.F1 – Terminalens 8-timmarsgräns)** Givet att Personal i "Terminal Göteborg" skapade ett problem kl. 08:00:00 `Europe/Stockholm`, när skaparen sparar en ändring kl. 15:59:59 `Europe/Stockholm` (inom 8 timmar) så godkänns ändringen med HTTP 200, men om ändringen skickas kl. 16:00:00 `Europe/Stockholm` (exakt 8 timmar eller senare) så nekas den med HTTP 403 och meddelandet att endast skiftledaren nu får ändra.
  - **AK-1.3.3 (UC-2.F1 – Ombord efter skiftbyte)** Givet att Personal skapade ett problem under avgång "AVG-101" och fartyget nu befinner sig på avgång "AVG-102", när skaparen försöker spara en ändring på problemet, så nekas ändringen med HTTP 403.
  - **AK-1.3.4 (UC-2.F2)** Givet att Personal A försöker redigera ett öppet problem skapat av Personal B under samma skift, så nekas ändringen med HTTP 403 och redigeringsformuläret är skrivskyddat i V-4.
  - **AK-1.3.5 (UC-2.A1)** Givet att en Skiftledare på "M/S Nordvind" öppnar ett öppet problem skapat av Personal B under en tidigare avgång, när Skiftledaren uppdaterar fälten och sparar, så uppdateras problemet med HTTP 200.

#### US-1.4 Varna vid liknande öppet problem (önskvärt)

Som Personal vill jag få en varning om det redan finns ett öppet problem med samma kategori och plats på min enhet så att jag undviker att registrera dubbletter i onödan.

- **Prio:** Could · **Size:** S · **Role:** Personal · **Use case:** UC-1.A3 · **Vy:** V-3 · **Kundfråga:** KF-10, KF-12
- **Acceptanskriterier:**
  - **AK-1.4.1 (UC-1.A3)** Givet att det finns ett öppet problem på "M/S Nordvind" med kategori "Hytt" och plats "Hytt 402", när Personal anger kategori "Hytt" och plats "  hytt 402 " (normaliserat med Trim och skiftlägesokänsligt) i V-3, så visas en varning om befintligt öppet problem där användaren kan välja att avbryta eller ändå skicka in.

### E2 – Överlämning och stängning av problem

Omfattar stängning och arkivering av problem, överlämning mellan skift samt eskalering av långvariga akuta problem.

#### US-2.1 Stänga ett problem med notering och arkivering

Som Skiftledare vill jag kunna stänga ett problem med statusen "Åtgärdad" eller "Kan inte åtgärdas ombord" samt en obligatorisk notering så att aktiva listan hålls aktuell samtidigt som all historik bevaras i arkivet.

- **Prio:** Must · **Size:** M · **Role:** Skiftledare · **Use case:** UC-3.H, UC-3.A1, UC-3.F1, UC-3.F2 · **Vy:** V-5 · **Kundfråga:** KF-6, KF-13, 30 nov 4, 30 nov 5, 1 dec 2
- **Acceptanskriterier:**
  - **AK-2.1.1 (UC-3.H)** Givet att en Skiftledare på "M/S Nordvind" öppnar ett öppet problem på sitt eget fartyg i V-5, när Skiftledaren väljer status "Åtgärdad", anger stängningsnoteringen "Bytt trasig säkring" och bekräftar, så sparas problemet som stängt med notering, stängningstidpunkt i UTC och Skiftledarens ID (HTTP 200) och försvinner från listan över aktiva problem i V-2.
  - **AK-2.1.2 (UC-3.A1)** Givet att en Skiftledare på "M/S Nordvind" väljer status "Kan inte åtgärdas ombord" och anger noteringen "Kräver extern elektriker", när Skiftledaren bekräftar, så stängs problemet från den operativa listan i V-2 men inkluderas fortfarande i beräkningen av återkommande problem på fartyget de senaste 30 dagarna. Problem i terminalen använder samma status.
  - **AK-2.1.3 (UC-3.F1)** Givet att en Skiftledare försöker stänga ett problem i V-5 när stängningsnoteringen är tom eller enbart innehåller blanksteg, så blockeras stängningen med HTTP 400 och ett valideringsfel visas.
  - **AK-2.1.4 (UC-3.F2)** Givet att en användare med rollen Personal försöker anropa stängnings-endpointen för ett problem på sin egen enhet så nekas anropet med HTTP 403. Ett DELETE-anrop mot ett problem ger HTTP 405 för alla roller, och problemet finns kvar.

#### US-2.2 Skriva och ta emot överlämning mellan skift

Som Skiftledare vill jag att olösta problem automatiskt följer med till nästa skift och att jag kan skriva en överlämningsanteckning som syns överst för nästa skift så att ingen viktig information tappas bort vid skiftbyte.

- **Prio:** Must · **Size:** M · **Role:** Skiftledare · **Use case:** UC-3.H, UC-3.A2, UC-2.H · **Vy:** V-6, V-2 · **Kundfråga:** KF-1, KF-2, KF-11, KF-13, 1 dec 2, 4 dec 6
- **Acceptanskriterier:**
  - **AK-2.2.1 (UC-3.A2)** Givet att ett problem på "M/S Nordvind" skapades under avgång "AVG-101" och fortfarande har status "Öppen" när avgång "AVG-102" blir aktiv, när en inloggad användare på "M/S Nordvind" öppnar V-2 under "AVG-102", så visas problemet fortsatt utan att ha kopierats eller flyttats manuellt.
  - **AK-2.2.2 (UC-3.H, UC-2.H steg 2)** Givet att en Skiftledare på "M/S Nordvind" sparar överlämningsanteckningen "Tekniker bokad till hamnuppehållet kl. 14:00" i V-6, när nästa skift öppnar översikten V-2 för "M/S Nordvind", så visas den senaste överlämningsanteckningen tydligt överst ovanför problemlistan.
  - **AK-2.2.3 (UC-3.H – Terminal)** Givet att en Skiftledare i "Terminal Göteborg" sparar en överlämningsanteckning i V-6, när personal eller nästa skiftledare i "Terminal Göteborg" öppnar V-2, så visas den senaste överlämningsanteckningen överst i terminalvyn.
  - **AK-2.2.4 (UC-3.H – behörighet)** Givet att en användare med rollen Personal på "M/S Nordvind" är inloggad, när hen försöker spara en överlämningsanteckning, så nekas anropet med HTTP 403 och ingen anteckning sparas.

#### US-2.3 Eskalera Hög-problem som varit öppet mer än ett skift

Som Skiftledare vill jag att problem med svårighetsgrad Hög som legat öppna längre än ett skift markeras tydligt i listan så att jag direkt ser vilka allvarliga fel som släpar efter.

- **Prio:** Must · **Size:** S · **Role:** Skiftledare · **Use case:** UC-2.A2 · **Vy:** V-2 · **Kundfråga:** KF-8, KF-11, 1 dec 4
- **Acceptanskriterier:**
  - **AK-2.3.1 (UC-2.A2 – Ombord)** Givet att ett öppet problem med svårighetsgrad "Hög" på "M/S Nordvind" skapades under avgång "AVG-101", när "AVG-101" fortfarande är aktiv visas ingen eskaleringsmarkering, men när "AVG-102" är aktiv visas en tydlig visuell markering på raden i V-2.
  - **AK-2.3.2 (UC-2.A2 – Terminalens 8-timmarsgräns)** Givet att ett öppet problem med svårighetsgrad "Hög" i "Terminal Göteborg" skapades kl. 08:00:00 `Europe/Stockholm`, när V-2 läses in kl. 15:59:59 `Europe/Stockholm` visas ingen eskaleringsmarkering, men kl. 16:00:00 `Europe/Stockholm` eller senare visas eskaleringsmarkeringen på raden.

#### US-2.4 Tilldela ansvarig person till ett problem (önskvärt)

Som Skiftledare vill jag kunna tilldela ett öppet problem till en person i besättningen eller en tekniker så att det blir tydligt vem som arbetar med åtgärden.

- **Prio:** Could · **Size:** S · **Role:** Skiftledare · **Use case:** UC-3.A3 · **Vy:** V-4 · **Kundfråga:** 1 dec 5
- **Acceptanskriterier:**
  - **AK-2.4.1 (UC-3.A3)** Givet att en Skiftledare öppnar ett öppet problem på sin egen enhet i V-4, när Skiftledaren anger en ansvarig person i fritext (t.ex. "Tekniker – Jonas") och sparar, så visas den tilldelade personen på problemet i V-2 och V-4 utan att problemets status ändras.

### E3 – Analys, arkiv och passagerarmeddelanden

Omfattar uppföljning av återkommande problem per fartyg, sökning i det historiska arkivet samt publicering och läsning av avgångsmeddelanden för passagerare.

#### US-3.1 Visa topp fem återkommande problem per fartyg

Som Ruttansvarig vill jag se de fem vanligaste återkommande problemen per fartyg under de senaste 30 dagarna så att jag kan upptäcka mönster och beställa en riktig lagning i tid.

- **Prio:** Must · **Size:** M · **Role:** Ruttansvarig · **Use case:** UC-4.H, UC-4.A2, UC-4.A3 · **Vy:** V-7 · **Kundfråga:** KF-4, KF-10, KF-12, 30 nov 6, 30 nov 7
- **Motivering till prio:** Kunden satte mönster efter loggning och överlämning i 30 nov 7, men topp fem är satt som Must enligt beslutet i #30 för att hela problemmeningen (ruttansvarigs uppföljning av återkommande brister) ska lösas i första leveransen.
- **Acceptanskriterier:**
  - **AK-3.1.1 (UC-4.H – 30-dagarsfönster och gruppering)** Givet att "M/S Nordvind" har fyra registrerade problem med kategori "Hytt" och plats "Hytt 402" skapade inom de senaste 30 dygnen (inklusive stängda med "Kan inte åtgärdas ombord"), samt ett äldre problem med samma kategori och plats skapat 31 dygn före aktuell tidpunkt i UTC, när Ruttansvarig öppnar V-7 och väljer "M/S Nordvind", så räknas enbart de fyra problemen inom 30-dagarsfönstret och kombinationen sorteras efter högst antal förekomster.
  - **AK-3.1.2 (UC-4.H, UC-4.A2 – Max fem och färre än fem)** Givet att "M/S Nordvind" har sju problemkombinationer som vardera förekommit minst två gånger de senaste 30 dagarna, när Ruttansvarig öppnar V-7, så visas enbart de fem vanligaste, och vid lika antal förekomster visas den kombination som senast förekom först; om "M/S Sydvind" bara har två kombinationer som förekommit minst två gånger visas enbart de två.
  - **AK-3.1.3 (UC-4.A3)** Givet att "M/S Nordvind" inte har några problemkombinationer (samma kategori och normaliserad plats) som förekommit mer än en gång de senaste 30 dagarna, när Ruttansvarig öppnar V-7, så visas ett tydligt tomtillstånd i stället för en tom tabell.

#### US-3.2 Söka i det historiska arkivet

Som Ruttansvarig vill jag kunna söka och filtrera bland arkiverade problem minst ett år bakåt i tiden i skrivskyddat läge så att jag kan följa upp långsiktig historik utan risk att ändra avslutade ärenden.

- **Prio:** Must · **Size:** M · **Role:** Ruttansvarig · **Use case:** UC-4.A1, UC-4.F1 · **Vy:** V-8 · **Kundfråga:** KF-6, 30 nov 4, 1 dec 1
- **Acceptanskriterier:**
  - **AK-3.2.1 (UC-4.A1)** Givet att det finns arkiverade problem på "M/S Nordvind" skapade för 364 dagar sedan respektive 10 dagar sedan i UTC, när Ruttansvarig öppnar V-8 och filtrerar på "M/S Nordvind", kategori eller fritext, så returneras båda problemen med ursprungsdata och stängningsnotering.
  - **AK-3.2.2 (UC-4.F1)** Givet att Ruttansvarig öppnar V-8, så visas inga kontroller för att redigera, radera eller återöppna problem, och anrop från Ruttansvarig mot PUT/POST-endpoints för problem nekas med HTTP 403.

#### US-3.3 Publicera och hantera avgångsmeddelanden (önskvärt)

Som Skiftledare vill jag kunna publicera, uppdatera och avpublicera korta meddelanden (max 200 tecken) för en avgång på mitt fartyg så att passagerarna snabbt får information om serviceavvikelser.

- **Prio:** Could · **Size:** S · **Role:** Skiftledare · **Use case:** UC-5.H, UC-5.A1, UC-5.A2, UC-5.F1, UC-5.F2 · **Vy:** V-9 · **Kundfråga:** KF-7, KF-13, 30 nov 1, 30 nov 7, 1 dec 2, 4 dec 9
- **Acceptanskriterier:**
  - **AK-3.3.1 (UC-5.H, UC-5.A2)** Givet att en Skiftledare på "M/S Nordvind" har valt aktiv avgång "AVG-101" i V-9, när Skiftledaren skickar in två separata meddelanden på vardera högst 200 tecken (t.ex. exakt 200 tecken), så sparas båda kopplade till avgång "AVG-101" (HTTP 201) och visas på V-10.
  - **AK-3.3.2 (UC-5.A1)** Givet att det finns ett publicerat meddelande på avgång "AVG-101", när Skiftledaren på "M/S Nordvind" uppdaterar texten eller avpublicerar meddelandet i V-9, så uppdateras ändringen omedelbart och ett avpublicerat meddelande visas inte längre på V-10.
  - **AK-3.3.3 (UC-5.F1)** Givet att Skiftledaren försöker publicera ett avgångsmeddelande som innehåller 201 tecken eller fler (eller 0 tecken), så blockeras publiceringen med HTTP 400 och ett valideringsfel visas.
  - **AK-3.3.4 (UC-5.F2)** Givet att en användare med rollen Personal (ombord eller i terminal) eller en Skiftledare kopplad till "Terminal Göteborg" försöker anropa endpointen för att skapa avgångsmeddelande, så nekas anropet med HTTP 403.

#### US-3.4 Läsa publika avgångsmeddelanden utan inloggning (önskvärt)

Som Passagerare vill jag kunna läsa publicerade service- och komfortmeddelanden för min avgång på en publik sida utan inloggning så att jag vet vad som gäller ombord under resan.

- **Prio:** Could · **Size:** S · **Role:** Passagerare · **Use case:** UC-6.H, UC-6.A1, UC-6.A2, UC-6.F1, UC-6.F2 · **Vy:** V-10 · **Kundfråga:** KF-5, KF-7, 30 nov 8, 1 dec 9, 4 dec 9
- **Acceptanskriterier:**
  - **AK-3.4.1 (UC-6.H, UC-6.A2)** Givet att en oinloggad besökare öppnar V-10, när besökaren väljer en avgång på rutten Göteborg–Frederikshavn och sedan växlar till en annan avgång samma dag i `Europe/Stockholm`, så hämtas och visas aktiva meddelanden för respektive vald avgång med HTTP 200 utan krav på inloggning eller bokningsnummer.
  - **AK-3.4.2 (UC-6.A1)** Givet att vald avgång saknar aktiva publicerade meddelanden, när V-10 läses in, så visas texten att inga serviceavvikelser har publicerats för avgången.
  - **AK-3.4.3 (UC-6.F1)** Givet att en besökare anropar V-10 eller den publika meddelande-endpointen med ett avgångs-ID som inte existerar, så returneras HTTP 404 och sidan visar ett felmeddelande med länk till aktuella avgångar.
  - **AK-3.4.4 (UC-6.F2)** Givet att en oinloggad besökare försöker öppna någon av vyerna V-2 till V-9 eller anropa skyddade API-endpoints, så svarar API:t med HTTP 401 och appen skickar besökaren till inloggningen i V-1 enligt fallback-policyn.

## Missbruksberättelser

### MB-1 Läsa eller ändra problem på ett annat fartyg eller i en annan terminal

Som Personal kopplad till M/S Nordvind vill jag hämta eller uppdatera problem som tillhör M/S Sydvind eller Terminal Göteborg så att jag kan snoka i eller sabotera andra enheters driftdata.

- **STRIDE:** Information Disclosure / Tampering · **Angriper:** E1, UC-2.F3 · **Nekas av:** behörighetsmatrisen (#33)
- **Det här ska nekas:**
  - **MB-1.1** Givet att Personal med giltig token för "M/S Nordvind" anropar endpointen för att hämta ett enskilt problem som tillhör "M/S Sydvind", när anropet skickas, så svarar API:t HTTP 404 och returnerar ingen problemdata så att svaret inte avslöjar att ärendet existerar.
  - **MB-1.2** Givet att Personal med giltig token för "M/S Nordvind" anropar endpointen för att uppdatera ett problem som tillhör "Terminal Göteborg", när anropet skickas, så svarar API:t HTTP 404 och problemet förblir oförändrat.
  - **MB-1.3** Givet att Personal med giltig token för "M/S Nordvind" skickar med ett manuellt angivet enhets-ID för "M/S Sydvind" i en query-parameter eller header vid listning av problem, när anropet skickas, så lyckas anropet med HTTP 200 men API:t läser enheten ur token och returnerar enbart problem för "M/S Nordvind".

### MB-2 Eskalera egna rättigheter för att stänga ärenden eller publicera meddelanden

Som Personal ombord vill jag stänga öppna problem, skicka med förhöjd roll i anropet eller publicera avgångsmeddelanden så att jag kan dölja fel eller skicka ut obehörig information till passagerarna.

- **STRIDE:** Elevation of Privilege · **Angriper:** E2, E3, UC-3.F2, UC-5.F2 · **Nekas av:** behörighetsmatrisen (#33), validering och request-DTO:er (#37)
- **Det här ska nekas:**
  - **MB-2.1** Givet att en användare med rollen Personal på "M/S Nordvind" skickar ett anrop för att stänga ett öppet problem eller spara en överlämningsanteckning, när anropet behandlas, så svarar API:t HTTP 403 och problemets status och överlämningsanteckningen ändras inte.
  - **MB-2.2** Givet att en användare med rollen Personal på "M/S Nordvind" eller Skiftledare i "Terminal Göteborg" anropar endpointen för att skapa ett avgångsmeddelande, när anropet skickas, så svarar API:t HTTP 403 och inget meddelande sparas.
  - **MB-2.3** Givet att Personal på "M/S Nordvind" skapar ett nytt problem och lägger till extra fält i JSON-bodyn som `"role": "Skiftledare"` eller `"status": "Closed"`, när anropet skickas, så lyckas skapandet med HTTP 201 men request-DTO:n ignorerar de otillåtna fälten så att problemet sparas med status "Öppen" och användarens roll inte höjs.

### MB-3 Nå skyddade endpoints utan inloggning eller överbelasta den publika avgångssidan

Som oinloggad angripare vill jag anropa skyddade endpoints utan token eller spamma den publika avgångssidan så att jag kan komma åt intern data eller slå ut tjänsten.

- **STRIDE:** Information Disclosure / Denial of Service · **Angriper:** E3, UC-6.F2 · **Nekas av:** behörighetsmatrisen (#33), taket för antal anrop på den publika avgångssidan (#57)
- **Det här ska nekas:**
  - **MB-3.1** Givet att en oinloggad användare anropar en skyddad endpoint för att läsa eller skapa problem utan token, när anropet skickas, så svarar API:t HTTP 401 och ingen data returneras eller sparas.
  - **MB-3.2** Givet att en klient överskrider taket för antal anrop per minut mot den publika avgångs-endpointen, när nästa anrop skickas inom samma tidsfönster, så svarar API:t HTTP 429 och returnerar ingen avgångsdata.
  - **MB-3.3** Givet att en klient har överskridit taket för antal anrop per minut mot den publika avgångs-endpointen och skickar en ny `X-Forwarded-For` i varje anrop, när nästa anrop skickas inom samma tidsfönster, så svarar API:t ändå HTTP 429 med headern `Retry-After` och returnerar ingen avgångsdata, eftersom taket räknas på den adress som driftplattformens proxy har lagt till och inte på en `X-Forwarded-For` som klienten har skickat. Testas med ett integrationstest.

### MB-4 Gissa inloggningsuppgifter eller förfalska en JWT-token

Som obehörig angripare vill jag automatiskt testa mängder av lösenord vid inloggningen eller ändra rollen i en JWT-token till Ruttansvarig så att jag får obehörig åtkomst till samtliga fartygs och terminalers data.

- **STRIDE:** Spoofing / Elevation of Privilege · **Angriper:** E1, E3, UC-2.A3, UC-4.H · **Nekas av:** behörighetsmatrisen (#33), taket för antal försök vid inloggning (#45)
- **Det här ska nekas:**
  - **MB-4.1** Givet att en klient överskrider det tillåtna antalet misslyckade inloggningsförsök mot inloggnings-endpointen, när nästa inloggningsförsök skickas, så svarar API:t HTTP 429 och ingen token utfärdas.
  - **MB-4.2** Givet att en angripare tar en giltig JWT-token för rollen Personal och ändrar roll-claimet till `"Ruttansvarig"` utan att ha serverns signeringsnyckel, när anropet skickas mot endpointen för topp fem återkommande problem, så svarar API:t HTTP 401 och ingen statistik returneras.

### MB-5 Injicera skript via ett avgångsmeddelande

Som skiftledare med ett kapat konto vill jag publicera ett avgångsmeddelande med skadlig skriptkod så att skriptet körs i passagerarnas webbläsare på den publika avgångssidan.

- **STRIDE:** Tampering · **Angriper:** E3, UC-5.H, UC-6.H · **Nekas av:** validering och request-DTO:er (#37), frontendens rendering som text (#39)
- **Det här ska nekas:**
  - **MB-5.1** Givet att en Skiftledare på "M/S Nordvind" har publicerat meddelandet `<script>alert(1)</script>` (inom 200 tecken) på avgång "AVG-101", när meddelandet hämtas via den publika meddelande-endpointen, så svarar API:t HTTP 200 och returnerar texten oförändrad som en JSON-sträng, utan att tolka den som HTML. Testas med ett integrationstest.
  - **MB-5.2** Givet att den publika meddelande-endpointen returnerar texten `<script>alert(1)</script>`, när V-10 renderar meddelandet, så visas texten som vanlig text och inget skript körs. Testas med ett komponenttest i frontend.

MB-6–MB-8 kom till under säkerhetsgranskningen i drift (#17), för fynd och luckor som MB-1–MB-5 inte täckte. Issuena är #138 (MB-6), #139 (MB-7) och #140 (MB-8).

### MB-6 Krascha anrop med kontrolltecken i fritext

Som inloggad användare, angripare med ett kapat konto eller angripare utan konto vill jag skicka ett NUL-tecken eller ett annat kontrolltecken i ett fritextfält, eller i e-posten vid inloggningen, så att anropet kraschar med ett serverfel i stället för att valideras, och felloggen fylls med fel som döljer andra.

- **STRIDE:** Denial of Service · **Angriper:** E1, E2, E3, UC-1.H, UC-2.A1, UC-3.H, UC-3.A2, UC-5.H · **Nekas av:** validering och request-DTO:er (#37, #17)
- **Det här ska nekas:**
  - **MB-6.1** Givet att en inloggad användare skickar ett kontrolltecken, till exempel NUL (`\u0000`), i `location` eller `description` när ett problem loggas eller rättas, i `closingNote` när ett problem stängs, i `assigneeName` när en ansvarig tilldelas eller i `text` i en överlämningsanteckning, när anropet skickas, så svarar API:t HTTP 400 med ProblemDetails och felet vid fältet, och inget sparas. Radbrytning och tabb räknas inte som kontrolltecken här, eftersom de hör till en text med flera rader.
  - **MB-6.2** Givet att någon utan token skickar ett kontrolltecken, till exempel NUL (`\u0000`), i `email` vid inloggningen, när anropet skickas, så svarar API:t HTTP 400 med ProblemDetails och felet vid fältet, och ingen token utfärdas.
  - **MB-6.3** Givet att en skiftledare på ett fartyg skickar ett kontrolltecken, till exempel NUL (`\u0000`), i `text` när ett avgångsmeddelande publiceras eller ändras, när anropet skickas, så svarar API:t HTTP 400 med ProblemDetails och felet vid fältet, och inget sparas.

### MB-7 Kartlägga API:t och utnyttja svar utan säkerhetsheaders

Som angripare på internet vill jag läsa av vilken server API:t kör och utnyttja svar som saknar säkerhetsheaders så att jag kan välja kända sårbarheter för teknikstacken, få webbläsaren att tolka ett svar som något annat än JSON, lägga API:t i en `iframe` eller nå det över okrypterad HTTP.

- **STRIDE:** Information Disclosure / Tampering · **Angriper:** E1, E2, E3 · **Nekas av:** säkerhetsheaders på API:t (#17)
- **Det här ska nekas:**
  - **MB-7.1** Givet att någon anropar API:t, med eller utan token, när svaret skickas, så lyckas eller nekas anropet som vanligt, men svaret saknar inte `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY` och `Referrer-Policy: no-referrer`, och i drift inte heller `Strict-Transport-Security`.
  - **MB-7.2** Givet att någon anropar API:t, när svaret skickas, så lyckas eller nekas anropet som vanligt, men svaret har varken `Server` eller `X-Powered-By`, så att det inte avslöjar teknikstacken.

### MB-8 Förneka vad jag har gjort i appen

Som anställd som rättar ett problem fel, eller som försöker läsa ett annat fartygs eller en annan terminals problem, vill jag att ingen kan se att det var jag så att jag kan förneka det i efterhand.

- **STRIDE:** Repudiation · **Angriper:** E1, E2, UC-2.A1, UC-2.F3 · **Nekas av:** loggningen i API:t (#17, hotmodellen G-1)
- **Det här ska nekas:**
  - **MB-8.1** Givet att Personal på "M/S Nordvind" försöker läsa, rätta, stänga eller tilldela ett problem som inte finns bland de problem användaren får se, eller Skiftledare försöker publicera, ändra eller dölja ett avgångsmeddelande på en avgång eller med ett meddelande som inte finns bland dem användaren får se, när API:t svarar HTTP 404, så skrivs en loggrad med användarens id (`sub`), problemets eller avgångens och meddelandets id, vad som försöktes och när, utan lösenord, tokens eller personuppgifter.
  - **MB-8.2** Givet att Personal eller Skiftledare rättar ett öppet problem, eller att Skiftledare tilldelar det en ansvarig, eller publicerar, ändrar eller döljer ett avgångsmeddelande, när API:t svarar med 2xx, så skrivs en loggrad med användarens id (`sub`), problemets eller avgångens och meddelandets id, vad som gjordes och när, utan meddelandets text, eftersom databasen inte sparar vem som rättade problemet eller tilldelade det, eller varje ändring av ett meddelande.

## Prioritering (MoSCoW)

Prioriteringen följer kundens ordning i 30 nov 7 och avgränsningen i #30 så att alla Must-stories löser kundens huvudproblem och går att bygga och testa under byggfasens vecka:

| Story | Namn | Prio | Size | Motivering |
|---|---|---|---|---|
| US-1.1 | Logga ett nytt serviceproblem | Must | M | Grunden för att fånga servicefel i mobilen i stället för på lappar (KF-3, 30 nov 2). |
| US-1.2 | Visa öppna problem sorterade efter svårighetsgrad | Must | M | Visar aktiva problem per enhet med Hög överst (KF-2, KF-8). |
| US-1.3 | Redigera problem under rätt behörighetsfönster | Must | M | Säkrar datakvalitet och behörighetsgränser mellan Personal och Skiftledare (KF-6). |
| US-2.1 | Stänga ett problem med notering och arkivering | Must | M | Stänger avklarade ärenden utan att radera historik (KF-6, 30 nov 5). |
| US-2.2 | Skriva och ta emot överlämning mellan skift | Must | M | Löser kärnproblemet med borttappad information vid skiftbyte (KF-1, KF-2, 4 dec 6). |
| US-2.3 | Eskalera Hög-problem som varit öppet mer än ett skift | Must | S | Synliggör släpande allvarliga problem för skiftledaren (1 dec 4). |
| US-3.1 | Visa topp fem återkommande problem per fartyg | Must | M | Täcker ruttansvarigs uppföljning i problemmeningen (KF-4, #30). |
| US-3.2 | Söka i det historiska arkivet | Must | M | Ger ruttansvarig ett års sökbar historik utan ändringsrisk (30 nov 4). |
| US-1.4 | Varna vid liknande öppet problem | Could | S | Eget förslag för att minska dubbletter (KF-10), ej nödvändigt för v1-kärnan. |
| US-2.4 | Tilldela ansvarig person till ett problem | Could | S | Klassat av kunden som "bra att ha" (1 dec 5). |
| US-3.3 | Publicera och hantera avgångsmeddelanden | Could | S | Kunden satte meddelanden sist i 30 nov 7; önskvärt i #30. |
| US-3.4 | Läsa publika avgångsmeddelanden utan inloggning | Could | S | Hänger ihop med US-3.3 och byggs sist om tid finns (30 nov 7, 30 nov 8). |

## Spårbarhet

| Story | Epic | Prio | Size | Role | Use case | Vy | Kundfråga | Issue |
|---|---|---|---|---|---|---|---|---|
| US-1.1 | E1 | Must | M | Personal | UC-1.H, UC-1.A2, UC-1.F1, UC-1.F2, UC-1.F3 | V-3 | KF-3, KF-11, KF-14, 30 nov 2, 30 nov 3, 30 nov 9, 1 dec 1, 1 dec 10 | [#74](https://github.com/klasolsson81/stena-line-servicelogg/issues/74) |
| US-1.2 | E1 | Must | M | Personal | UC-2.H, UC-1.A1, UC-2.A3, UC-2.F3 | V-2 | KF-2, KF-8, 30 nov 3, 1 dec 1 | [#75](https://github.com/klasolsson81/stena-line-servicelogg/issues/75) |
| US-1.3 | E1 | Must | M | Personal | UC-2.H, UC-2.A1, UC-2.F1, UC-2.F2 | V-4 | KF-6, KF-11, 1 dec 2 | [#76](https://github.com/klasolsson81/stena-line-servicelogg/issues/76) |
| US-1.4 | E1 | Could | S | Personal | UC-1.A3 | V-3 | KF-10, KF-12 | [#77](https://github.com/klasolsson81/stena-line-servicelogg/issues/77) |
| US-2.1 | E2 | Must | M | Skiftledare | UC-3.H, UC-3.A1, UC-3.F1, UC-3.F2 | V-5 | KF-6, KF-13, 30 nov 4, 30 nov 5, 1 dec 2 | [#78](https://github.com/klasolsson81/stena-line-servicelogg/issues/78) |
| US-2.2 | E2 | Must | M | Skiftledare | UC-3.H, UC-3.A2, UC-2.H | V-6, V-2 | KF-1, KF-2, KF-11, KF-13, 1 dec 2, 4 dec 6 | [#79](https://github.com/klasolsson81/stena-line-servicelogg/issues/79) |
| US-2.3 | E2 | Must | S | Skiftledare | UC-2.A2 | V-2 | KF-8, KF-11, 1 dec 4 | [#80](https://github.com/klasolsson81/stena-line-servicelogg/issues/80) |
| US-2.4 | E2 | Could | S | Skiftledare | UC-3.A3 | V-4 | 1 dec 5 | [#81](https://github.com/klasolsson81/stena-line-servicelogg/issues/81) |
| US-3.1 | E3 | Must | M | Ruttansvarig | UC-4.H, UC-4.A2, UC-4.A3 | V-7 | KF-4, KF-10, KF-12, 30 nov 6, 30 nov 7 | [#82](https://github.com/klasolsson81/stena-line-servicelogg/issues/82) |
| US-3.2 | E3 | Must | M | Ruttansvarig | UC-4.A1, UC-4.F1 | V-8 | KF-6, 30 nov 4, 1 dec 1 | [#83](https://github.com/klasolsson81/stena-line-servicelogg/issues/83) |
| US-3.3 | E3 | Could | S | Skiftledare | UC-5.H, UC-5.A1, UC-5.A2, UC-5.F1, UC-5.F2 | V-9 | KF-7, KF-13, 30 nov 1, 30 nov 7, 1 dec 2, 4 dec 9 | [#84](https://github.com/klasolsson81/stena-line-servicelogg/issues/84) |
| US-3.4 | E3 | Could | S | Passagerare | UC-6.H, UC-6.A1, UC-6.A2, UC-6.F1, UC-6.F2 | V-10 | KF-5, KF-7, 30 nov 8, 1 dec 9, 4 dec 9 | [#85](https://github.com/klasolsson81/stena-line-servicelogg/issues/85) |
