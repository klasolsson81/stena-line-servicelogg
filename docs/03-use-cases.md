# 03 Use cases

## Use case-diagram

```mermaid
flowchart LR
    P["Personal"] --- UC1(["UC-1 Logga problem"])
    P --- UC2(["UC-2 Visa och uppdatera problem"])
    S["Skiftledare"] --- UC1
    S --- UC2
    S --- UC3(["UC-3 Stänga problem och sköta överlämning"])
    S --- UC5(["UC-5 Publicera avgångsmeddelande"])
    R["Ruttansvarig"] --- UC2
    R --- UC4(["UC-4 Visa topp fem och söka i arkiv"])
    Pass["Passagerare (Oinloggad)"] --- UC6(["UC-6 Läsa publika avgångsmeddelanden"])
```

## Use cases

Varje use case har aktör, förvillkor, huvudflöde, alternativa flöden och felflöden. Beteckningar: H är huvudflödet,
A ett alternativt flöde och F ett felflöde. Flöden märkta med "antagande" vilar på ett antagande i
[02 Kundfrågor](02-kundfragor.md#frågor-som-saknar-svar) tills kunden har svarat.

### UC-1: Logga problem

- **Aktör:** Personal, Skiftledare
- **Förvillkor:** Användaren är inloggad och kopplad till ett fartyg (pågående avgång) eller en terminal.
- **Huvudflöde (UC-1.H):**
  1. Användaren öppnar formuläret för att logga ett nytt problem på sin aktiva enhet (fartyg eller terminal).
  2. Användaren väljer kategori, anger plats i fritext, väljer svårighetsgrad (Låg, Medel, Hög) och skriver en beskrivning.
  3. Användaren skickar in formuläret.
  4. Systemet sparar problemet kopplat till fartyget eller terminalen samt skaparens ID och aktuellt skift (avgången ombord enligt KF-11, eller 8 timmar i terminalen enligt antagande), och visar det i listan.
- **Alternativa flöden:**
  - **UC-1.A1** – Problem med svårighetsgrad Hög: Systemet placerar problemet överst i listan för enheten direkt efter att det sparats.
  - **UC-1.A2** – Passagerarklagomål loggas: Användaren loggar ett klagomål från en passagerare via exakt samma formulär utan någon separat ärendetyp.
  - **UC-1.A3** – Varning om liknande aktivt problem (önskvärt, eget förslag med stöd i KF-10): Om ett öppet problem med samma kategori och normaliserad plats redan finns på enheten visar systemet en varning innan det sparas, så att användaren kan välja att avbryta eller fortsätta.
- **Felflöden:**
  - **UC-1.F1** – Obligatoriskt fält saknas: Om kategori, plats, svårighetsgrad eller beskrivning saknas stoppas registreringen och systemet markerar vilka fält som måste fyllas i.
  - **UC-1.F2** – Säkerhetsärende försöker rapporteras: Formuläret visar en tydlig hänvisning till ordinarie säkerhetsrapportering och saknar kategori för säkerhet så att inga säkerhetsärenden lagras här.
  - **UC-1.F3** – Obehörig roll försöker skapa problem: En användare med rollen Ruttansvarig (endast läsrättighet) nekas åtkomst till skapandevyn och får ett felmeddelande.
- **Bygger på:** KF-3, KF-8, KF-10, KF-11, KF-12, 30 nov 3, 30 nov 9, 1 dec 1, 1 dec 10, Malin Lind, Patrik Holm.

### UC-2: Visa och uppdatera problem

- **Aktör:** Personal, Skiftledare, Ruttansvarig
- **Förvillkor:** Användaren är inloggad i systemet.
- **Huvudflöde (UC-2.H):**
  1. Användaren öppnar översikten för sin enhet (eget fartyg eller egen terminal).
  2. Systemet visar den senaste överlämningsanteckningen från föregående skift överst i översikten.
  3. Systemet visar alla öppna problem på enheten, sorterade med svårighetsgrad Hög överst och därefter Medel och Låg.
  4. Användaren väljer ett av sina egna öppna problem som skapades under pågående skift och väljer att redigera det.
  5. Användaren uppdaterar beskrivning, kategori, plats eller svårighetsgrad och sparar ändringen.
- **Alternativa flöden:**
  - **UC-2.A1** – Skiftledare uppdaterar valfritt öppet problem: Skiftledaren kan redigera alla öppna problem på sin enhet, oavsett vem som skapade dem och vilket skift de skapades.
  - **UC-2.A2** – Hög-problem öppet mer än ett skift (KF-11; i terminalen antagande): Om ett öppet problem med svårighetsgrad Hög har legat öppet längre än skiftet det skapades (ny avgång ombord eller över 8 timmar i terminalen) markeras det visuellt i listan för att uppmärksamma skiftledaren.
  - **UC-2.A3** – Ruttansvarig läser alla enheter: Ruttansvarig kan växla mellan samtliga fartyg och terminaler i läsläge utan redigeringsknappar.
- **Felflöden:**
  - **UC-2.F1** – Personal försöker ändra efter skiftets slut (KF-11; i terminalen antagande): Om skiftet har passerat (ny avgång eller mer än 8 timmar i terminalen) blockeras redigering och systemet meddelar att endast skiftledaren nu får ändra.
  - **UC-2.F2** – Personal försöker ändra kollegas problem: Systemet nekar redigering av problem som skapats av en annan användare.
  - **UC-2.F3** – Åtkomst till annan enhet: Om Personal eller Skiftledare försöker öppna ett annat fartyg eller en annan terminal än sin egen nekas åtkomst.
- **Bygger på:** KF-1, KF-2, KF-6, KF-8, KF-11, 30 nov 3, 1 dec 1, 1 dec 2, 1 dec 4, 4 dec 6, Malin Lind, Patrik Holm, Henrik Berg, Eva Nyman.

### UC-3: Stänga problem och sköta överlämning

- **Aktör:** Skiftledare
- **Förvillkor:** Skiftledaren är inloggad och det finns öppna problem på hens fartyg eller terminal (skiftledare i terminalen, KF-13).
- **Huvudflöde (UC-3.H):**
  1. Skiftledaren väljer ett öppet problem som har åtgärdats.
  2. Skiftledaren väljer statusen "Åtgärdad", skriver en kort stängningsnotering och bekräftar.
  3. Systemet arkiverar problemet med stängningsnotering, tidsstämpel och vem som stängde det, och tar bort det från listan över aktiva problem.
  4. Inför skiftbyte skriver skiftledaren en överlämningsanteckning i fritext för nästa skift och sparar den.
- **Alternativa flöden:**
  - **UC-3.A1** – Problem kan inte åtgärdas ombord (antagande, 30 nov 5): Skiftledaren väljer statusen "Kan inte åtgärdas ombord", skriver en notering och stänger problemet. Det försvinner från den operativa avgångslistan men räknas fortsatt med i 30-dagarsstatistiken för återkommande fel.
  - **UC-3.A2** – Olösta problem vid skiftbyte: Problem som lämnas öppna när avgången avslutas ligger automatiskt kvar på fartyget till nästa avgång utan att skiftledaren behöver flytta dem manuellt.
  - **UC-3.A3** – Tilldela ansvarig person (önskvärt): Skiftledaren kan tilldela ett öppet problem till en person i besättningen eller en tekniker innan det stängs.
- **Felflöden:**
  - **UC-3.F1** – Stängningsnotering saknas: Om skiftledaren försöker stänga ett problem utan att ange en kommentar stoppas stängningen och ett valideringsmeddelande visas.
  - **UC-3.F2** – Personal försöker stänga eller radera problem: Systemet nekar rollen Personal att stänga problem, och ingen roll har möjlighet att permanent radera ett problem.
- **Bygger på:** KF-2, KF-6, KF-11, KF-13, 30 nov 4, 30 nov 5, 1 dec 2, 1 dec 5, 4 dec 6, Henrik Berg.

### UC-4: Visa topp fem och söka i arkiv

- **Aktör:** Ruttansvarig
- **Förvillkor:** Användaren är inloggad med rollen Ruttansvarig.
- **Huvudflöde (UC-4.H):**
  1. Ruttansvarig öppnar analys- och arkivvyn och väljer ett fartyg.
  2. Systemet räknar dynamiskt fram och visar de fem vanligaste återkommande problemen (samma kategori och normaliserad plats, KF-12) för valt fartyg de senaste 30 dagarna.
  3. Ruttansvarig granskar antalet förekomster och detaljerna för respektive återkommande problem.
- **Alternativa flöden:**
  - **UC-4.A1** – Sökning i historiskt arkiv: Ruttansvarig filtrerar eller söker på fritext, kategori eller fartyg i arkivet över stängda problem minst ett år bakåt i tiden.
  - **UC-4.A2** – Färre än fem återkommande problem: Om ett fartyg har färre än fem problemkombinationer som förekommit mer än en gång de senaste 30 dagarna visar listan enbart de som faktiskt återkommit.
  - **UC-4.A3** – Inga återkommande problem under perioden: Om inga dubbletter av kategori och plats finns de senaste 30 dagarna visar systemet ett tydligt tomtillstånd i stället för en tom tabell.
- **Felflöden:**
  - **UC-4.F1** – Försök till ändring i arkivvyn: Eftersom arkivet är skrivskyddat saknas möjligheter att ändra eller återöppna arkiverade ärenden, och direkta anrop mot skriv-endpoints nekas.
- **Bygger på:** KF-4, KF-10, KF-12, 30 nov 4, 30 nov 5, 30 nov 6, 1 dec 1, Eva Nyman.

### UC-5: Publicera avgångsmeddelande (önskvärt)

- **Aktör:** Skiftledare
- **Förvillkor:** Skiftledaren ombord är inloggad och har valt en aktiv avgång på sitt fartyg.
- **Huvudflöde (UC-5.H):**
  1. Skiftledaren öppnar funktionen för avgångsmeddelanden för aktuell avgång.
  2. Skiftledaren skriver en kort informationstext till passagerarna (högst 200 tecken) och publicerar meddelandet.
  3. Systemet sparar meddelandet kopplat till avgången och gör det synligt på den publika avgångssidan.
- **Alternativa flöden:**
  - **UC-5.A1** – Uppdatera eller avpublicera meddelande (eget designval): Skiftledaren kan redigera texten eller dölja ett aktivt avgångsmeddelande om informationen inte längre är aktuell under avgången.
  - **UC-5.A2** – Flera meddelanden på samma avgång (eget designval): Om flera serviceavvikelser behöver kommuniceras kan skiftledaren publicera fler separata meddelanden kopplade till samma avgång.
- **Felflöden:**
  - **UC-5.F1** – Meddelandet överstiger 200 tecken: Systemet blockerar publicering och visar hur många tecken som överskrids.
  - **UC-5.F2** – Terminal-skiftledare eller Personal försöker publicera (KF-7, KF-13): Eftersom meddelanden enbart hör till avgångar nekas både Personal och skiftledare i terminalen att skapa avgångsmeddelanden.
- **Bygger på:** KF-7, KF-13, 30 nov 1, 30 nov 8, 1 dec 2, 1 dec 9, 4 dec 9, Henrik Berg.

### UC-6: Läsa publika avgångsmeddelanden (önskvärt)

- **Aktör:** Passagerare (Oinloggad)
- **Förvillkor:** Passageraren besöker den publika avgångssidan via webbläsare utan att logga in.
- **Huvudflöde (UC-6.H):**
  1. Passageraren öppnar den publika sidan och väljer sin avgång på rutten Göteborg–Frederikshavn.
  2. Systemet hämtar och visar aktiva passagerarmeddelanden kopplade till den valda avgången.
- **Alternativa flöden:**
  - **UC-6.A1** – Inga aktiva meddelanden för avgången: Systemet visar ett lugnande besked om att inga serviceavvikelser har publicerats för avgången.
  - **UC-6.A2** – Byte mellan avgångar (eget designval): Passageraren kan växla mellan dagens avgångar på rutten utan att behöva ange bokningsnummer.
- **Felflöden:**
  - **UC-6.F1** – Ogiltigt avgångs-ID i länken: Om användaren besöker en länk med en avgång som inte finns visar sidan ett tydligt felmeddelande och en länk tillbaka till listan över aktuella avgångar.
  - **UC-6.F2** – Försök att nå interna vyer utan inloggning: Om en oinloggad besökare försöker navigera till problemformulär, intern översikt eller arkiv omdirigeras hen till inloggningssidan (fallback-policy).
- **Bygger på:** KF-5, KF-7, 30 nov 8, 1 dec 9, 4 dec 9.
