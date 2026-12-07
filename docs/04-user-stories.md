# 04 User stories

## Epics

- **E1 – Logga och hantera serviceproblem:** registrering, visning, redigering och säkerhetsavgränsning av service- och komfortproblem ombord och i terminalen.
- **E2 – Överlämning och stängning av problem:** stängning och arkivering av problem, överlämning mellan skift samt eskalering av långvariga akuta problem.

## User stories

### E1 – Logga och hantera serviceproblem

Omfattar registrering, visning, redigering och säkerhetsavgränsning av service- och komfortproblem ombord och i terminalen.

#### US-1.1 Logga ett nytt serviceproblem

Som Personal vill jag snabbt kunna registrera ett service- eller komfortproblem på mitt fartyg eller min terminal via mobilen så att felet dokumenteras och inte glöms bort.

- **Prio:** Must · **Size:** M · **Role:** Personal · **Use case:** UC-1.H, UC-1.A2, UC-1.F1, UC-1.F2, UC-1.F3 · **Vy:** V-3 · **Kundfråga:** KF-3, KF-11, 30 nov 2, 30 nov 3, 30 nov 9, 1 dec 1, 1 dec 10
- **Acceptanskriterier:**
  - **AK-1.1.1 (UC-1.H)** Givet att en användare med rollen Personal eller Skiftledare är inloggad och kopplad till fartyg "M/S Nordvind" med aktiv avgång "AVG-101", när användaren skickar in ett problem med kategori "Hytt & Inredning", plats "Hytt 412", svårighetsgrad "Medel" och beskrivning "Trasig läslampa", så sparas problemet med skaparens ID, koppling till fartyget, ursprungsavgång "AVG-101" och skapandetidpunkt i UTC (visas i `Europe/Stockholm`).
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
  - **AK-1.4.1 (UC-1.A3)** Givet att det finns ett öppet problem på "M/S Nordvind" med kategori "Hytt & Inredning" och plats "Hytt 402", när Personal anger kategori "Hytt & Inredning" och plats "  hytt 402 " (normaliserat med Trim och skiftlägesokänsligt) i V-3, så visas en varning om befintligt öppet problem där användaren kan välja att avbryta eller ändå skicka in.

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

- **Prio:** Must · **Size:** M · **Role:** Skiftledare · **Use case:** UC-3.H, UC-3.A2, UC-2.H · **Vy:** V-6, V-2 · **Kundfråga:** KF-1, KF-2, KF-11, 1 dec 2, 4 dec 6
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

## Missbruksberättelser

## Prioritering (MoSCoW)

## Spårbarhet

| Story | Epic | Prio | Size | Role | Use case | Vy | Kundfråga | Issue |
|---|---|---|---|---|---|---|---|---|
| US-1.1 | E1 | Must | M | Personal | UC-1.H, UC-1.A2, UC-1.F1, UC-1.F2, UC-1.F3 | V-3 | KF-3, KF-11, 30 nov 2, 30 nov 3, 30 nov 9, 1 dec 1, 1 dec 10 | |
| US-1.2 | E1 | Must | M | Personal | UC-2.H, UC-1.A1, UC-2.A3, UC-2.F3 | V-2 | KF-2, KF-8, 30 nov 3, 1 dec 1 | |
| US-1.3 | E1 | Must | M | Personal | UC-2.H, UC-2.A1, UC-2.F1, UC-2.F2 | V-4 | KF-6, KF-11, 1 dec 2 | |
| US-1.4 | E1 | Could | S | Personal | UC-1.A3 | V-3 | KF-10, KF-12 | |
| US-2.1 | E2 | Must | M | Skiftledare | UC-3.H, UC-3.A1, UC-3.F1, UC-3.F2 | V-5 | KF-6, KF-13, 30 nov 4, 30 nov 5, 1 dec 2 | |
| US-2.2 | E2 | Must | M | Skiftledare | UC-3.H, UC-3.A2, UC-2.H | V-6, V-2 | KF-1, KF-2, KF-11, 1 dec 2, 4 dec 6 | |
| US-2.3 | E2 | Must | S | Skiftledare | UC-2.A2 | V-2 | KF-8, KF-11, 1 dec 4 | |
| US-2.4 | E2 | Could | S | Skiftledare | UC-3.A3 | V-4 | 1 dec 5 | |
