# 05 Design

## Klickbar prototyp

Läggs till med prototypen i #32.

## Huvudflöden per roll

Läggs till med prototypen i #32.

## Skisser

Grova skisser av huvudvyerna, gjorda före wireframes. Skisserna är digitala och ritade med AI på min begäran, inte för
hand (se [AI-loggen](../ai-logg.md)). De visar vilka vyer varje roll behöver och hur vyerna hänger ihop, inte hur de
ska se ut i detalj. Blå penna är anteckningar och idéer som valdes bort, till exempel att välja fartyg vid
inloggningen och att bifoga foton. Rubrikerna pekar på vyernas V-id i vylistan under Wireframes. All data i skisserna
är påhittad, och ingen logotyp används.

### Skiss 1 Personal i mobilen

Personal loggar in, ser de öppna problemen på sin enhet med Hög överst, loggar ett nytt problem och öppnar ett problem
för att rätta det.

![Skiss 1 Personal i mobilen](skisser/skiss-1-personal-mobil.svg)

### Skiss 2 Skiftledaren i mobilen

Skiftledaren stänger ett problem med en notering, skriver överlämningsanteckningen till nästa skift och publicerar ett
meddelande som passagerarna läser på den publika avgångssidan.

![Skiss 2 Skiftledaren i mobilen](skisser/skiss-2-skiftledare-mobil.svg)

### Skiss 3 Ruttansvarig vid dator

Ruttansvarig läser de öppna problemen på alla enheter i läsläge, följer topp fem återkommande problem per fartyg och
söker i arkivet.

![Skiss 3 Ruttansvarig vid dator](skisser/skiss-3-ruttansvarig-dator.svg)

## Wireframes

| V-id | Namn | Bildfil | Roll | Use case-flöden |
|---|---|---|---|---|
| V-1 | Inloggning | [V-1-inloggning.svg](wireframes/V-1-inloggning.svg) | Personal, Skiftledare, Ruttansvarig | Ingången till alla inloggade flöden, UC-6.F2 |
| V-2 | Översikt för enheten | [V-2-oversikt-enhet.svg](wireframes/V-2-oversikt-enhet.svg) | Personal, Skiftledare, Ruttansvarig | UC-1.H steg 1 och 4, UC-2.H steg 1–3, UC-3.H steg 3, UC-1.A1, UC-2.A2, UC-2.A3, UC-2.F3, UC-3.A2 |
| V-3 | Logga problem | [V-3-logga-problem.svg](wireframes/V-3-logga-problem.svg) | Personal, Skiftledare | UC-1.H steg 1–3, UC-1.A2, UC-1.A3, UC-1.F1, UC-1.F2, UC-1.F3 |
| V-4 | Problemdetalj och redigera | [V-4-problemdetalj-redigera.svg](wireframes/V-4-problemdetalj-redigera.svg) | Personal, Skiftledare | UC-2.H steg 4–5, UC-3.H steg 1, UC-2.A1, UC-2.F1, UC-2.F2, UC-2.F3, UC-3.A3 |
| V-5 | Stäng problem | [V-5-stang-problem.svg](wireframes/V-5-stang-problem.svg) | Skiftledare | UC-3.H steg 1–3, UC-3.A1, UC-3.F1, UC-3.F2 |
| V-6 | Skriv överlämningsanteckning | [V-6-overlamningsanteckning.svg](wireframes/V-6-overlamningsanteckning.svg) | Skiftledare | UC-3.H steg 4, UC-2.H steg 2, UC-3.A2 |
| V-7 | Topp fem återkommande per fartyg | [V-7-topp-fem.svg](wireframes/V-7-topp-fem.svg) | Ruttansvarig | UC-4.H steg 1–3, UC-4.A2, UC-4.A3 |
| V-8 | Arkiv och sök | [V-8-arkiv-sok.svg](wireframes/V-8-arkiv-sok.svg) | Ruttansvarig | UC-4.A1, UC-4.F1 |
| V-9 | Avgångsmeddelanden | [V-9-avgangsmeddelanden.svg](wireframes/V-9-avgangsmeddelanden.svg) | Skiftledare ombord | UC-5.H steg 1–3, UC-5.A1, UC-5.A2, UC-5.F1, UC-5.F2 |
| V-10 | Publik avgångssida | [V-10-publik-avgangssida.svg](wireframes/V-10-publik-avgangssida.svg) | Passagerare (oinloggad) | UC-6.H steg 1–2, UC-5.H steg 3, UC-6.A1, UC-6.A2, UC-6.F1 |

Ett V-id byter aldrig betydelse när det väl har använts. En vy som tas bort lämnar sitt id oanvänt, och en ny vy får
nästa lediga nummer.

Varje steg i huvudflödena UC-1.H–UC-6.H visas i minst en vy, för varje roll som utför steget. Kolumnen Use
case-flöden visar var. V-9 och V-10 hör till de önskvärda passagerarmeddelandena i scope.

Wireframes i låg upplösning och gråskala för huvudvyerna, byggda på [03 Use cases](../03-use-cases.md). Personal och
skiftledare använder appen i sin jobbtelefon (30 nov 2), så deras vyer är ritade för mobil (390 × 844). Ruttansvarig
antas arbeta främst vid dator (antagande i personan Eva Nyman, [01 Företaget](../01-foretaget.md#personas)), så
rollens vyer är ritade för dator. V-2 visar båda: mobilen för personal och skiftledare och läsläget vid dator för
ruttansvarig. All data i bilderna är påhittad, och ingen logotyp används.

Så läses bilderna: de numrerade ringarna hör till anteckningarna bredvid eller under vyn. En streckad ram med
etiketten *Önskvärt* är en funktion som är önskvärd men inte nödvändig för kärnflödet. Etiketten *Bara skiftledare*
visar ett element som bara syns för den rollen. Rutorna märkta *Tillstånd* visar fel- och tomtillstånd. Av
följdfrågorna KF-11–KF-14 vilar bara skiftet i terminalen fortfarande på ett antagande, märkt *KF-11; i terminalen
antagande*. Att Kan inte åtgärdas ombord är ett stängt läge vilar också på ett antagande, om svaret 30 nov 5, och är
märkt så i V-5.

### V-1 Inloggning

Inloggningen är gemensam för alla inloggade roller, och roll och enhet följer med kontot i stället för att väljas.

![V-1 Inloggning, wireframe](wireframes/V-1-inloggning.svg)

### V-2 Översikt för enheten

Startvyn för personal och skiftledare visar överlämningsanteckningen överst och alla öppna problem på fartyget eller
terminalen, sorterade med Hög först. Ett problem med Hög som har varit öppet mer än ett skift markeras för alla på
enheten. Ruttansvarig öppnar samma vy vid dator i läsläge och växlar mellan alla fartyg och terminaler på rutten.

![V-2 Översikt för enheten, wireframe](wireframes/V-2-oversikt-enhet.svg)

### V-3 Logga problem

I formuläret loggar personal och skiftledare ett problem på sin enhet med en av kundens sex kategorier (KF-14), plats,
svårighetsgrad och beskrivning. Vid kategorin står en hänvisning till säkerhetsrapporteringen, och under
beskrivningen en påminnelse om att inte skriva passagerarens namn eller andra personuppgifter, eftersom fritexten
sparas och inget raderas ([hotmodellen](../hotmodell.md), G-1).

![V-3 Logga problem, wireframe](wireframes/V-3-logga-problem.svg)

### V-4 Problemdetalj och redigera

Vyn visar ett öppet problem i detalj och låter skaparen rätta det under samma skift, det vill säga innan avgången är
avslutad och överlämnad (KF-11), och skiftledaren ändra alla öppna problem på enheten.

![V-4 Problemdetalj och redigera, wireframe](wireframes/V-4-problemdetalj-redigera.svg)

### V-5 Stäng problem

Här stänger skiftledaren ett problem som Åtgärdad eller Kan inte åtgärdas ombord, med en obligatorisk notering, och
problemet arkiveras.

![V-5 Stäng problem, wireframe](wireframes/V-5-stang-problem.svg)

### V-6 Skriv överlämningsanteckning

Här skriver skiftledaren den anteckning i fritext som visas överst i översikten för nästa skift.

![V-6 Skriv överlämningsanteckning, wireframe](wireframes/V-6-overlamningsanteckning.svg)

### V-7 Topp fem återkommande per fartyg

Ruttansvarigs startvy efter inloggningen visar de fem vanligaste återkommande problemen per fartyg de senaste 30
dagarna, i läsläge.

![V-7 Topp fem återkommande per fartyg, wireframe](wireframes/V-7-topp-fem.svg)

### V-8 Arkiv och sök

I det skrivskyddade arkivet söker ruttansvarig bland stängda problem minst ett år bakåt. Personal och skiftledare ser
bara öppna problem på sin enhet och når inte arkivet.

![V-8 Arkiv och sök, wireframe](wireframes/V-8-arkiv-sok.svg)

### V-9 Avgångsmeddelanden

Här publicerar skiftledaren ombord korta meddelanden på högst 200 tecken (30 nov 8, 4 dec 9) till passagerarna på
fartygets pågående avgång och ändrar eller döljer dem, en önskvärd funktion.

![V-9 Avgångsmeddelanden, wireframe](wireframes/V-9-avgangsmeddelanden.svg)

### V-10 Publik avgångssida

På den publika sidan väljer passagerare utan inloggning sin avgång och läser meddelandena för den, en önskvärd
funktion.

![V-10 Publik avgångssida, wireframe](wireframes/V-10-publik-avgangssida.svg)
