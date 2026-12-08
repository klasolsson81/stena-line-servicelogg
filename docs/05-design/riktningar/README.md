# Visuella riktningar

B Fält är vald, se [Vald visuell riktning](../README.md#vald-visuell-riktning).

Tre riktningar för hur appen ska se ut, att välja mellan inför Del B (#96). Alla tre är ett lugnt operativt verktyg
för jobbtelefonen och skiljer sig bara i utseende. Vyer, flöden och texter kommer från [prototypen](../prototyp/), som
fortfarande bestämmer vad som finns på varje vy.

Varje riktning visar samma tre vyer med samma påhittade data från prototypen:

- **V-2 Översikt för enheten** i mobil, 390 × 844. Skiftledaren Henrik Berg på M/S Nordvind, sex öppna problem, och
  Hytt 7312 är öppen mer än ett skift.
- **V-3 Logga problem** i mobil, 390 × 844. De sex kategorierna är knappar.
- **V-7 Topp fem återkommande per fartyg** i dator, 1440 × 900. Ruttansvarig ser M/S Nordvind, och Hytt 7312 är
  utfälld med sina senaste förekomster.

Sidorna är statisk HTML och CSS utan JavaScript, CDN eller externa typsnitt. Typsnitten ligger som woff2-filer i varje
riktnings mapp, så sidorna fungerar med appens CSP (`script-src 'self'`). Kategorier och svårighetsgrad är riktiga
radioknappar, så formuläret i V-3 går att klicka och tabba i.

**Öppna sidorna** (adresserna fungerar när PR:en är mergad, eftersom GitHub Pages publicerar `docs/` från `main`):

| Riktning | V-2 | V-3 | V-7 |
|---|---|---|---|
| A Logg | [v-2](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/a-logg/v-2.html) | [v-3](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/a-logg/v-3.html) | [v-7](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/a-logg/v-7.html) |
| B Fält | [v-2](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/b-falt/v-2.html) | [v-3](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/b-falt/v-3.html) | [v-7](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/b-falt/v-7.html) |
| C Skylt | [v-2](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/c-skylt/v-2.html) | [v-3](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/c-skylt/v-3.html) | [v-7](https://klasolsson81.github.io/stena-line-servicelogg/05-design/riktningar/c-skylt/v-7.html) |

Före merge går det att öppna HTML-filerna direkt från repot i webbläsaren.

## Jämförelse

| | A Logg | B Fält | C Skylt |
|---|---|---|---|
| Idé | En tät loggbok. Många rader syns på en gång, och svårighetsgraden står i en egen kolumn till vänster. | Ett fältverktyg för en hand och stressiga lägen. Stor text, stora ytor och primärknappen fast vid tummen. | Skyltar som på ett fartyg. Svårighetsgraden är en fylld skylt på varje rad, och ett mörkt band visar var man är. |
| Accentfärg | Petrol `#0b5c68` | Oliv `#4a5d16` | Grön `#0e6b3b` |
| Typsnitt | IBM Plex Sans 400, 500 och 600 | Atkinson Hyperlegible Next 400 och 700 | Barlow 400 och 500, Barlow Semi Condensed 600 för rubriker, knappar och siffror |
| Textstorlekar | 13, 14, 16, 18 och 22 px | 14, 15, 17, 20 och 26 px | 13, 15, 16, 20 och 28 px |
| Bakgrund | Vit, kall grå yta | Varm ljusgrå, vita grupper | Vit, grafitband `#23282c` överst |
| Hörnradie | 4 px | 12 px | 2 px |
| Klickyta (`--tap`) | 44 px | 48 px | 44 px |
| Ikon för svårighetsgrad | Staplar: tre fyllda för Hög, två för Medel, en för Låg | Former: triangel med utropstecken, romb, cirkel | Vinklar: dubbel uppåt, lika med, nedåt |
| Svårighetsgrad i listan | Ikon och text i en kolumn till vänster | Färgad kant till vänster på raden, ikon och text | Fylld skylt med vit ikon och text |
| Öppen mer än ett skift | Raden tonas röd med röd kant, klockikon och text | Ett tonat rött fält överst i raden, klockikon och text | En grafitskylt med klockikon och text |
| Primärknapp i V-2 och V-3 | I flödet, som i prototypen | Fast längst ner, vid tummen | I flödet, som i prototypen |
| Gör bra | Flest problem på en skärm. Lugnast och mest neutral. V-7 får plats med tabellen och förklaringen bredvid varandra. | Lättast att läsa och träffa. Spara problem nås utan att svepa. Formerna går att skilja åt utan färg. | Svårighetsgraden syns först, även på avstånd. Tydligast skillnad mellan sammanhang (bandet) och innehåll. |
| Gör sämre | Minst text, och klickytor på 44 px eller mindre. Stapelikonerna är små. Plex är ett vanligt typsnitt. | Minst tät: färre rader per skärm och höga rader i V-7. Atkinsons nolla med snedstreck kan likna Ø. Olivgrönt kan uppfattas som trist eller militärt. Den fasta knappen tar cirka 80 px och flyttar knappen från där wireframen har den. | Tyngst: en fylld skylt på varje rad. Bandet tar cirka 140 px överst. Semi Condensed i rubrikerna är mest uttrycksfullt. Vinklarna liknar prioritetsikonerna i Jira. |

## Skärmdumpar

### V-2 Översikt för enheten

| A Logg | B Fält | C Skylt |
|---|---|---|
| <img src="skarmdumpar/a-logg-v-2.jpg" width="260" alt="V-2 i riktning A Logg"> | <img src="skarmdumpar/b-falt-v-2.jpg" width="260" alt="V-2 i riktning B Fält"> | <img src="skarmdumpar/c-skylt-v-2.jpg" width="260" alt="V-2 i riktning C Skylt"> |

### V-3 Logga problem, tomt formulär

| A Logg | B Fält | C Skylt |
|---|---|---|
| <img src="skarmdumpar/a-logg-v-3.jpg" width="260" alt="V-3 tomt i riktning A Logg"> | <img src="skarmdumpar/b-falt-v-3.jpg" width="260" alt="V-3 tomt i riktning B Fält"> | <img src="skarmdumpar/c-skylt-v-3.jpg" width="260" alt="V-3 tomt i riktning C Skylt"> |

### V-3 Logga problem, ifyllt

Hytt, Plats *Hytt 6215*, Hög och en beskrivning är valda, och sidan är svept så att valen syns.

| A Logg | B Fält | C Skylt |
|---|---|---|
| <img src="skarmdumpar/a-logg-v-3-ifylld.jpg" width="260" alt="V-3 ifyllt i riktning A Logg"> | <img src="skarmdumpar/b-falt-v-3-ifylld.jpg" width="260" alt="V-3 ifyllt i riktning B Fält"> | <img src="skarmdumpar/c-skylt-v-3-ifylld.jpg" width="260" alt="V-3 ifyllt i riktning C Skylt"> |

### V-7 Topp fem återkommande per fartyg

A Logg:

<img src="skarmdumpar/a-logg-v-7.png" alt="V-7 i riktning A Logg">

B Fält:

<img src="skarmdumpar/b-falt-v-7.png" alt="V-7 i riktning B Fält">

C Skylt:

<img src="skarmdumpar/c-skylt-v-7.png" alt="V-7 i riktning C Skylt">

## Antal tryck

Ett tryck i ett textfält räknas till texten. Att svepa är inget tryck.

**Logga problem**, från V-2. Kravet är högst 4 tryck plus text, med kategorierna som knappar och inget förvalt.

| Steg | Var | A Logg | B Fält | C Skylt |
|---|---|---|---|---|
| Logga problem | V-2 | 1 | 1 | 1 |
| Kategori, till exempel Hytt | V-3 | 1 | 1 | 1 |
| Plats | V-3 | text | text | text |
| Svårighetsgrad, till exempel Hög | V-3 | 1 | 1 | 1 |
| Beskrivning | V-3 | text | text | text |
| Spara problem | V-3 | 1, efter att ha svept | 1, fast vid tummen | 1, efter att ha svept |
| **Totalt** | | **4 plus text** | **4 plus text** | **4 plus text** |

Ingen kategori och ingen svårighetsgrad är förvald i någon riktning.

**Stäng problem**, från V-2. Kravet är högst 3 tryck plus anteckning, med Åtgärdad förvald.

| Steg | Var | A Logg | B Fält | C Skylt |
|---|---|---|---|---|
| Problemraden (hela raden är en länk) | V-2 | 1 | 1 | 1 |
| Stäng problem | V-4 | 1 | 1 | 1 |
| Anteckning, Åtgärdad är förvald | V-5 | text | text | text |
| Stäng problem | V-5 | 1 | 1 | 1 |
| **Totalt** | | **3 plus anteckning** | **3 plus anteckning** | **3 plus anteckning** |

V-4 och V-5 är inte ritade i riktningarna. Flödet följer prototypen, och vyerna byggs av samma delar som V-2 och V-3:
knappar, val som radioknappar och textfält.

## Gemensamt för alla tre

- **Gemensamma grundnamn.** Varje riktning har en `tokens.css` med CSS-variabler: `--color-*`, `--font-*`,
  `--text-*`, `--weight-*`, `--leading-*`, `--space-1` till `--space-8` (4 och 8 px), `--tap`, `--radius`,
  `--line-width` och `--focus-width`. Grundnamnen är desamma i alla tre, med värden som skiljer. B lägger till
  `--color-on-severity` för vit text på fylld svårighetsfärg. C lägger till `--color-band`, `--color-on-band`,
  `--color-on-band-muted` och `--color-focus-on-band` för grafitbandet, `--color-on-severity` för skyltarna och
  `--font-display` för rubriker, knappar och siffror. `skarm.css` har skärmarnas regler och läser bara tokens.
- **Färg.** Neutrala grå, en accentfärg och tre färger för svårighetsgrad. Accenten används bara till primärknappen,
  länkar och valt läge. Hög är röd `#b3261e` och Medel bärnsten `#8a5300` i alla tre. Låg är grå med avsikt, så att
  den inte tävlar med Hög och Medel. Ingen riktning använder rött och marinblått ihop, och ingen har logotyp.
- **Svårighetsgrad med färg, text och ikon.** Varje nivå har en egen form, så den går att skilja åt utan färg. Texten
  är alltid utskriven: Hög, Medel eller Låg.
- **Öppen mer än ett skift** syns direkt på raden med klockikon och texten *Öppen mer än ett skift*, inte bara med färg.
- **Siffror** står med tabulära siffror (`font-variant-numeric: tabular-nums`), så tider och antal står i linje.
- **Linjer i stället för skuggor**, en hörnradie per riktning och inga övertoningar, glas eller glöd.
- **Tillgänglighet (WCAG 2.2 AA).** B Fält har klickytor på minst 48 px i alla tre vyerna. A och C har mindre mål
  vid Skriv ny i V-2 och i V-7, till exempel Logga ut och Visa detaljer, eftersom de inte byggs. Alla tre har en synlig
  fokusring på 3 px och en etikett på varje fält. Kategori och svårighetsgrad är grupper med `fieldset` och `legend`,
  och ikonerna är dolda för skärmläsare eftersom texten står bredvid. Kontrasten är uppmätt (se [Kontrast](#kontrast)).
- **Mörkt läge är inte gjort.** Det är inte nästan gratis: svårighetsfärgerna och de tonade bakgrunderna behöver egna
  värden och en egen kontrastmätning.

## Avvikelser från prototypen

- Kategorierna i V-3 är knappar i stället för en rullgardinslista, som issuen säger. Prototypen har en lista.
- Fartygsvalet i V-7 är två länkar i stället för en rullgardinslista. Med två fartyg blir det ett tryck, inte två.
- B lägger primärknappen fast längst ner i V-2 och V-3. Wireframen har den i flödet.
- A flyttar förklaringen *Så räknas återkommande* i V-7 till en kolumn bredvid tabellen.

## Typsnitt och licenser

Typsnitten kommer från Fontsource 5.3.1 på npm, latin-uppsättningen som woff2. Den har å, ä och ö. Alla är under SIL
Open Font License 1.1, och licenstexten ligger bredvid filerna.

| Riktning | Typsnitt | Filer | Licens |
|---|---|---|---|
| A Logg | IBM Plex Sans 400, 500, 600 | [a-logg/fonts/](a-logg/fonts/) | [OFL.txt](a-logg/fonts/OFL.txt) |
| B Fält | Atkinson Hyperlegible Next 400, 700 | [b-falt/fonts/](b-falt/fonts/) | [OFL.txt](b-falt/fonts/OFL.txt) |
| C Skylt | Barlow 400, 500 | [c-skylt/fonts/](c-skylt/fonts/) | [OFL-barlow.txt](c-skylt/fonts/OFL-barlow.txt) |
| C Skylt | Barlow Semi Condensed 600 | [c-skylt/fonts/](c-skylt/fonts/) | [OFL-barlow-semi-condensed.txt](c-skylt/fonts/OFL-barlow-semi-condensed.txt) |

## Kontrast

[kontrast.py](kontrast.py) läser färgerna ur varje riktnings `tokens.css`, räknar kontrastförhållandet med WCAG:s
formel för de par som skärmarna använder och skriver resultatet till [kontrast.md](kontrast.md). Kravet är 4,5:1 för
text och 3:1 för ikoner, fältkanter, fokusring och stor text. Kör om skriptet när en färg ändras:

```powershell
python docs/05-design/riktningar/kontrast.py
```

Alla par klarar kraven i alla tre riktningar. Lägst ligger:

| Riktning | Lägst för text (krav 4,5:1) | Lägst för ikoner och kanter (krav 3:1) |
|---|---|---|
| A Logg | Låg på tonad bakgrund, 5,17:1 | Fältkant på yta, 3,39:1 |
| B Fält | Låg på tonad bakgrund, 5,35:1 | Fältkant och knappkant, 3,64:1 |
| C Skylt | Låg på tonad bakgrund, 5,17:1 | Fältkant på yta, 3,39:1 |

## Så togs skärmdumparna

- V-2 och V-3 togs i den inbyggda webbläsaren i Claude Code, med sidorna från en lokal server och fönstret satt till
  390 × 844. Bilderna har den storleken.
- V-3 ifyllt togs efter att ha tryckt på Hytt, skrivit *Hytt 6215* i Plats, tryckt på Hög och skrivit en beskrivning.
- V-7 togs med Chrome utan fönster (`--headless=new --window-size=1440,900 --force-device-scale-factor=1`). Den
  inbyggda webbläsaren skalar ner 1440 × 900 till panelens bredd, så bilden hade inte fått full upplösning.

## Till frontendgrunden

Frontendgrunden (#39) flyttar B Fälts `tokens.css` till `frontend/`. Namnen för färg, typsnitt, textstorlek och
radavstånd följer Tailwind 4:s namnrymder i `@theme`. Där heter `--weight-*` i stället `--font-weight-*`, avstånden
bygger på `--spacing`, och `--font-numeric` är ingen typsnittsfamilj utan motsvarar klassen `tabular-nums`. B:s
ikoner för svårighetsgrad har närmaste motsvarighet i lucide-react: `triangle-alert`, `diamond` och `circle`.
