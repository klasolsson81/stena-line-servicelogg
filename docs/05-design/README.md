# 05 Design

## Klickbar prototyp

Prototypen är en klickbar HTML-sida i stället för en Figma-fil. Då öppnas den utan konto i något verktyg, versioneras
i repot tillsammans med wireframes och har samma V-id och namn som dem. Den bygger på vyerna under
[Wireframes](#wireframes) och publiceras med GitHub Pages från mappen `docs/` på `main`.

**Öppna prototypen:**
[klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/)

Källan är [prototyp/index.html](prototyp/index.html), en enda fil med HTML, CSS och JavaScript utan externa bibliotek,
typsnitt eller CDN.

- Startsidan *Välj roll* är ingen vy i appen. Där väljer man vilken roll man vill klicka igenom prototypen som, och
  *Byt roll* i bannern leder alltid tillbaka dit.
- Varje vy visar sitt V-id och namn överst, samma som i vylistan under Wireframes.
- Raden *Huvudflöde* under bannern visar rollens vyer i ordning, markerar steget man står på och ger en ledtråd om
  nästa steg.
- Allt är simulerat och inget skickas till någon server. Det man loggar, ändrar, stänger eller publicerar finns kvar i
  webbläsarens minne tills sidan laddas om, också när man byter roll. Ett problem som skiftledaren stänger går därför
  att söka fram i ruttansvarigs arkiv. Knappen *Återställ den påhittade datan* på startsidan börjar om.
- Inloggningen är simulerad. E-posten är ifylld för rollens persona, och inget lösenord behövs.
- Formulären i V-3 och V-4 påminner om att inte skriva passagerarens namn eller andra personuppgifter i
  beskrivningen, som i wireframes ([hotmodellen](../hotmodell.md), G-1).
- Prototypen följer kundens svar på [följdfrågorna](../02-kundfragor.md#följdfrågor): ett skift ombord är en avgång
  (KF-11), samma plats är samma text utan hänsyn till stora och små bokstäver och mellanslag i början och slutet
  (KF-12), skiftledaren i terminalen stänger terminalens problem (KF-13), och kategorierna är Hytt, Restaurang/butik,
  Städ, Skyltning/hitta, Teknik/wifi och Övrigt (KF-14). Skiftet i terminalen, 8 timmar från att problemet loggades,
  är fortfarande ett antagande ([Frågor som saknar svar](../02-kundfragor.md#frågor-som-saknar-svar)) och är märkt så.
  Att Kan inte åtgärdas ombord stänger problemet är också ett antagande, om svaret 30 nov 5, och är märkt så i
  ledtråden till V-5. Ledtrådarna i raden Huvudflöde är märkta med samma KF-id.
- En avgång är avslutad och överlämnad när fartygets nästa avgång är aktiv. Då slutar skiftet för problemen från den
  avgången: skaparen kan inte längre rätta dem, och de med Hög markeras som öppna mer än ett skift (KF-11, AK-1.3.3,
  AK-2.3.1). Markeringen syns för alla på enheten, inte bara för skiftledaren.
- Bara påhittad data: fartygen M/S Nordvind och M/S Sydvind, Terminal Göteborg och Terminal Frederikshavn, hytterna
  och personerna. Ingen logotyp. Varje sida är märkt *Prototyp – påhittad data*.
- Personal och skiftledare får mobilvyer, eftersom de använder jobbtelefonen. Ruttansvarig får V-7, V-8 och läsläget
  av V-2 i datorformat, som i wireframes. Även de vyerna fungerar i mobilen.

### Startvy per roll

Startvyn är vyn som rollen kommer till efter inloggningen, som under [Wireframes](#wireframes). Ingången är vyn där
rollens flöde börjar i prototypen.

| Roll | Roll i appen | Persona och enhet | Ingång | Startvy |
|---|---|---|---|---|
| Personal ombord | Personal | Malin Lind, M/S Nordvind | V-1 Inloggning | V-2 Översikt för enheten |
| Personal i hamn | Personal | Patrik Holm, Terminal Göteborg | V-1 Inloggning | V-2 Översikt för enheten |
| Skiftledare ombord | Skiftledare | Henrik Berg, M/S Nordvind | V-1 Inloggning | V-2 Översikt för enheten |
| Ruttansvarig | Ruttansvarig | Eva Nyman, hela rutten Göteborg–Frederikshavn | V-1 Inloggning | V-7 Topp fem återkommande per fartyg |
| Passagerare (oinloggad) | Ingen roll | Ingen inloggning | V-10 Publik avgångssida | V-10 Publik avgångssida, utan inloggning |

Skiftledaren i terminalen har ingen egen ingång i prototypen. Hen använder samma vyer som skiftledaren ombord, utom
V-9 Avgångsmeddelanden, eftersom ett meddelande hör till en avgång (KF-7, KF-13).

### Länk till varje vy

Varje vy har en egen adress som story-issues kan länka till: prototypens länk följd av `#/<roll>/<vy>`. Några vyer
tar också en tredje del, `#/<roll>/<vy>/<id>`: problemets id i V-4 och V-5, fartyget i V-7, avgångens id i V-10 och
enheten i V-2 (se nedan). Rollerna i adressen är `personal-ombord`, `personal-hamn`, `skiftledare-ombord`,
`ruttansvarig` och `passagerare`. Id:na i den påhittade datan ändras inte, eftersom datan återställs när sidan laddas
om.

Personal och Skiftledare ser bara de öppna problemen på sin enhet. Ett problem på en annan enhet eller ett stängt
problem ger *Problemet hittades inte*, som motsvarar 404 i API:t (MB-1.1, MB-1.2). Stängda problem läser Ruttansvarig
i arkivet (UC-4.A1), så ett problem som stängs i prototypen visas inte längre i V-4 och V-5 förrän sidan laddas om.
En enhet i adressen, som `#/ruttansvarig/v-2/gbg`, är bara ett filter för Ruttansvarig. För Personal och Skiftledare
bortser prototypen från den och visar den egna enheten, på samma sätt som API:t läser enheten ur token och svarar 200
med den egna enhetens data (MB-1.3, AK-1.2.3).

| Vy | Roll och innehåll | Länk |
|---|---|---|
| V-1 Inloggning | Personal ombord | [#/personal-ombord/v-1](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-1) |
| V-2 Översikt för enheten | Personal ombord, M/S Nordvind | [#/personal-ombord/v-2](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-2) |
| V-2 Översikt för enheten, läsläge | Ruttansvarig, Terminal Göteborg | [#/ruttansvarig/v-2/gbg](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/ruttansvarig/v-2/gbg) |
| V-3 Logga problem | Personal ombord | [#/personal-ombord/v-3](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-3) |
| V-4 Problemdetalj och redigera | Personal ombord, eget problem Toalett däck 8 akter som går att redigera | [#/personal-ombord/v-4/2](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-4/2) |
| V-4 Problemdetalj och redigera | Skiftledare ombord, Butik däck 7 | [#/skiftledare-ombord/v-4/4](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/skiftledare-ombord/v-4/4) |
| V-5 Stäng problem | Skiftledare ombord, Butik däck 7 | [#/skiftledare-ombord/v-5/4](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/skiftledare-ombord/v-5/4) |
| V-6 Skriv överlämningsanteckning | Skiftledare ombord | [#/skiftledare-ombord/v-6](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/skiftledare-ombord/v-6) |
| V-7 Topp fem återkommande per fartyg | Ruttansvarig, M/S Nordvind | [#/ruttansvarig/v-7](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/ruttansvarig/v-7) |
| V-7 Topp fem återkommande per fartyg | Ruttansvarig, M/S Sydvind med färre än fem | [#/ruttansvarig/v-7/sydvind](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/ruttansvarig/v-7/sydvind) |
| V-8 Arkiv och sök | Ruttansvarig | [#/ruttansvarig/v-8](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/ruttansvarig/v-8) |
| V-9 Avgångsmeddelanden | Skiftledare ombord | [#/skiftledare-ombord/v-9](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/skiftledare-ombord/v-9) |
| V-10 Publik avgångssida | Passagerare, avgången 8 dec 14:00 | [#/passagerare/v-10/nordvind-1208-1400](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/passagerare/v-10/nordvind-1208-1400) |

## Huvudflöden per roll

Varje flöde går att klicka igenom från ingången, via startvyn, till ett avslutat flöde. Varje vy har en väg framåt och
en väg tillbaka, och *Byt roll* leder alltid till startsidan.

### Personal ombord

Flöde: V-1 → V-2 → V-3 → V-2 → V-4 → V-2. Följer UC-1 och UC-2.

| Steg | Vy | Vad användaren gör | Use case |
|---|---|---|---|
| 1 | V-1 Inloggning | Loggar in. Roll och fartyg följer med kontot. | Förvillkoret i UC-1 och UC-2 |
| 2 | V-2 Översikt för enheten | Läser överlämningsanteckningen överst och ser de öppna problemen på M/S Nordvind, Hög först. Hytt 7312 har följt med från en tidigare avgång och är markerad som öppen mer än ett skift, också för Personal (KF-11). | UC-2.H steg 1–3, UC-2.A2 |
| 3 | V-3 Logga problem | Trycker på + Logga problem, väljer en av de sex kategorierna (KF-14), skriver plats, väljer svårighetsgrad, beskriver problemet och sparar. | UC-1.H steg 1–3 |
| 4 | V-2 Översikt för enheten | Ser det nya problemet direkt i listan. Ett nytt problem med Hög hamnar bland problemen med Hög överst i listan. | UC-1.H steg 4, UC-1.A1 |
| 5 | V-4 Problemdetalj och redigera | Öppnar sitt problem, väljer Redigera, ändrar och sparar. Det går tills avgången är avslutad och överlämnad, alltså tills fartygets nästa avgång är aktiv (KF-11, AK-1.3.1). | UC-2.H steg 4–5 |
| 6 | V-2 Översikt för enheten | Går tillbaka till översikten. Flödet är klart. | UC-2.H |

Prova också: spara ett tomt formulär (UC-1.F1), logga Städ på Toalett däck 8 akter och få varningen om ett liknande
öppet problem (UC-1.A3, önskvärt; KF-12), öppna Hytt 7312, som du loggade på en tidigare avgång (7 dec 20:00) och inte
längre kan rätta (UC-2.F1, KF-11, AK-1.3.3), och Butik däck 7, som en kollega loggade (UC-2.F2). Byt enhet i adressen
med
[#/personal-ombord/v-2/sydvind](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-2/sydvind),
som ändå visar M/S Nordvind (MB-1.3). Ett problem på M/S Sydvind,
[#/personal-ombord/v-4/7](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-4/7),
ger *Problemet hittades inte* (MB-1.1), och det gör också ett stängt problem,
[#/personal-ombord/v-4/13](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/personal-ombord/v-4/13),
eftersom arkivet läses av Ruttansvarig (UC-4.A1).

### Personal i hamn

Flöde: V-1 → V-2 → V-3 → V-2 → V-4 → V-2. Följer UC-1 och UC-2.

| Steg | Vy | Vad användaren gör | Use case |
|---|---|---|---|
| 1 | V-1 Inloggning | Loggar in. Roll och terminal följer med kontot. | Förvillkoret i UC-1 och UC-2 |
| 2 | V-2 Översikt för enheten | Läser överlämningsanteckningen överst, skriven av skiftledaren i terminalen (KF-13, AK-2.2.3), och ser de öppna problemen i Terminal Göteborg, Hög först. | UC-2.H steg 1–3 |
| 3 | V-3 Logga problem | Loggar ett problem på terminalen med kategori (KF-14), plats, svårighetsgrad och beskrivning. | UC-1.H steg 1–3 |
| 4 | V-2 Översikt för enheten | Ser det nya problemet direkt i listan. | UC-1.H steg 4 |
| 5 | V-4 Problemdetalj och redigera | Rättar sitt problem, vilket går att göra i 8 timmar efter att det loggades (KF-11; i terminalen antagande). | UC-2.H steg 4–5 |
| 6 | V-2 Översikt för enheten | Går tillbaka till översikten. Flödet är klart. | UC-2.H |

Prova också: Väntehall gate 2 har svårighetsgraden Hög och har varit öppen mer än 8 timmar. Den är markerad i listan,
som alla i terminalen ser (UC-2.A2), och Personal kan inte längre rätta den (UC-2.F1, KF-11; i terminalen antagande).

### Skiftledare ombord

Flöde: V-1 → V-2 → V-4 → V-5 → V-2 → V-6 → V-2 → V-9 → V-10. Följer UC-2, UC-3 och UC-5. Steg 8 och 9 hör till de
önskvärda passagerarmeddelandena.

| Steg | Vy | Vad användaren gör | Use case |
|---|---|---|---|
| 1 | V-1 Inloggning | Loggar in. Roll och fartyg följer med kontot. | Förvillkoret i UC-2 och UC-3 |
| 2 | V-2 Översikt för enheten | Läser överlämningsanteckningen och ser de öppna problemen med Hög först. Hytt 7312 loggades på en tidigare avgång (7 dec 20:00), har följt med till fler avgångar och är markerad som öppen mer än ett skift (KF-11, AK-2.3.1). | UC-2.H steg 1–3, UC-2.A2, UC-3.A2 |
| 3 | V-4 Problemdetalj och redigera | Öppnar ett problem som har åtgärdats, till exempel Butik däck 7. Skiftledaren kan redigera alla öppna problem på fartyget. | UC-3.H steg 1, UC-2.A1 |
| 4 | V-5 Stäng problem | Väljer Åtgärdad eller Kan inte åtgärdas ombord, skriver en stängningsnotering och stänger. | UC-3.H steg 2, UC-3.A1 |
| 5 | V-2 Översikt för enheten | Ser att problemet är borta ur listan. Det är arkiverat och går att söka fram i ruttansvarigs arkiv. | UC-3.H steg 3 |
| 6 | V-6 Skriv överlämningsanteckning | Trycker på Skriv ny, skriver en anteckning till nästa skift och sparar. | UC-3.H steg 4 |
| 7 | V-2 Översikt för enheten | Ser anteckningen överst i översikten. | UC-2.H steg 2 |
| 8 | V-9 Avgångsmeddelanden | Väljer Meddelanden till passagerare i menyn, skriver högst 200 tecken (30 nov 8, 4 dec 9) och publicerar på den pågående avgången. | UC-5.H steg 1–2, UC-5.A2 |
| 9 | V-10 Publik avgångssida | Trycker på Visa publika sidan och ser meddelandet som passagerarna ser det. Flödet är klart. | UC-5.H steg 3 |

Prova också: stäng utan notering (UC-3.F1), tilldela en ansvarig person i fritext i V-4 (UC-3.A3, önskvärt), skriv mer
än 200 tecken (UC-5.F1) och ändra eller dölj ett meddelande (UC-5.A1). Skiftledaren ombord får ändra och dölja alla
meddelanden på fartygets pågående avgång, oavsett vem som skrev dem. Skiftledaren loggar också problem med + Logga
problem i V-2 och V-3 (UC-1).

### Ruttansvarig

Flöde: V-1 → V-7 → V-8 → V-2. Följer UC-4 och UC-2. Efter inloggningen är allt i läsläge, utan knappar för att
logga, ändra eller stänga.

| Steg | Vy | Vad användaren gör | Use case |
|---|---|---|---|
| 1 | V-1 Inloggning | Loggar in. Ruttansvarig har ingen egen enhet och ser hela rutten. | Förvillkoret i UC-4 |
| 2 | V-7 Topp fem återkommande per fartyg | Ser de fem vanligaste återkommande problemen på M/S Nordvind de senaste 30 dagarna, byter fartyg och fäller ut förekomsterna med Visa detaljer. Platsen jämförs normaliserat (KF-12). | UC-4.H steg 1–3 |
| 3 | V-8 Arkiv och sök | Går till fliken Arkiv, söker i fritext, till exempel hytt 7312, och filtrerar på enhet, kategori, läge och period. Inget går att ändra. | UC-4.A1, UC-4.F1 |
| 4 | V-2 Översikt för enheten | Går till fliken Öppna problem, som visar V-2 i läsläge vid dator, och växlar mellan fartyg och terminaler. Ser överlämningen, de öppna problemen med Hög först och vem som är ansvarig. Flödet är klart. | UC-2.H steg 1–3, UC-2.A2, UC-2.A3 |

Prova också: välj M/S Sydvind i V-7, som bara har två återkommande problem (UC-4.A2), och visa tomtillståndet med
länken märkt *Prototyp* överst i vyn (UC-4.A3). Sök med perioden Hela arkivet och sök fram ett problem som
skiftledaren just har stängt. Adressen till V-3 ger Ingen behörighet för Ruttansvarig (UC-1.F3).

### Passagerare (oinloggad)

Flöde: V-10. Följer UC-6 och hör till de önskvärda passagerarmeddelandena. Passagerare är ingen roll i appen.

| Steg | Vy | Vad användaren gör | Use case |
|---|---|---|---|
| 1 | V-10 Publik avgångssida | Öppnar den publika sidan och väljer sin avgång bland dagens avgångar, utan inloggning och utan bokningsnummer. | UC-6.H steg 1, UC-6.A2 |
| 2 | V-10 Publik avgångssida | Läser de aktiva meddelandena för avgången, senaste först. Flödet är klart. | UC-6.H steg 2 |

Prova också: välj avgången 08:00, som saknar meddelanden (UC-6.A1), öppna en avgång som inte finns med
[#/passagerare/v-10/finns-inte](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/passagerare/v-10/finns-inte)
(UC-6.F1) och en intern vy med
[#/passagerare/v-2](https://klasolsson81.github.io/stena-line-servicelogg/05-design/prototyp/#/passagerare/v-2), som
skickar till V-1 Inloggning (UC-6.F2).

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

## Vald visuell riktning

Appen följer riktning **A Logg** bland de tre [visuella riktningarna](riktningar/README.md), med en sak från **B Fält**:
primärknappen ligger fast längst ner i formulärvyerna V-3 Logga problem, V-5 Stäng problem och V-6 Skriv
överlämningsanteckning. I V-2 Översikt för enheten står Logga problem kvar i flödet, som i A. Valet och motiveringen
är underlag till reflektionen (#18).

- **Från A Logg** kommer allt utom knappens plats i formulären: accentfärgen petrol `#0b5c68`, IBM Plex Sans 400, 500
  och 600, hörnradie 4 px, klickytor på 44 px, staplar som ikon för svårighetsgrad och en tonad röd rad för problem
  som är öppna mer än ett skift. Värdena står i [a-logg/tokens.css](riktningar/a-logg/tokens.css).
- **Från B Fält** kommer den fasta primärknappen i formulären, som B visar i
  [jämförelsen](riktningar/README.md#jämförelse).
- **Riktningarnas skärmar ändras inte.** De visar förslagen som de presenterades, så kombinationen av A och B:s knapp
  är inte ritad.
- **Frontendgrunden (#39)** lägger in A:s tokens i `frontend/`. Den fasta knappen behöver inga egna tokens, men
  formuläret behöver luft under sista fältet så att inget hamnar under knappen, som `main.mobile` i
  [b-falt/skarm.css](riktningar/b-falt/skarm.css).

### Motivering

**Varför A Logg:**
- Skiftledaren ser flest öppna problem på en skärm i V-2, och ett problem som har legat öppet mer än ett skift syns
  överst med röd ton, klockikon och text.
- Ruttansvarig får den tydligaste tabellen i V-7, med förklaringen av hur återkommande räknas bredvid tabellen.
- Riktningen är lugnast och mest neutral, så appen känns som ett arbetsverktyg under en hel avgång.

**Från B Fält:** den fasta primärknappen längst ner i formulärvyerna (V-3, V-5 och V-6), så att Spara nås vid tummen
utan att svepa förbi formuläret. I V-2 står Logga problem kvar i flödet, eftersom den redan syns utan att svepa.

Skälen kommer från AI:s rekommendation, som Klas ställde sig bakom (se [AI-loggen](../ai-logg.md)).
