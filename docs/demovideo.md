# Demovideo

En AI-producerad trailer på 3:49 som följer ett problem, en kall hytt, genom alla roller i Servicelogg och visar två
missbruksförsök som stoppas. Videon ligger olistad på YouTube och kräver ingen inloggning:
[youtu.be/sSdlaPJuk5E](https://youtu.be/sSdlaPJuk5E). Planen står i issue
[#19](https://github.com/klasolsson81/stena-line-servicelogg/issues/19).

## Innehåll

- [Vad videon visar](#vad-videon-visar)
- [Så gjordes den](#så-gjordes-den)
- [Granskning](#granskning)
- [AI-märkning och rättigheter](#ai-märkning-och-rättigheter)
- [Kända brister](#kända-brister)
- [Avvikelser från issuen](#avvikelser-från-issuen)

## Vad videon visar

Skärmarna visar den riktiga appen med seedens påhittade data och testkonton. Bilderna runt omkring, speakern, musiken
och ljudeffekterna är AI-genererade. Ett kort med problemet (Hytt 6105, Hög) följer med från scen till scen, och en rad
överst visar vilken roll som är i tur. Tidskoderna gäller videon.

| Tid | Roll | Vad som visas |
|---|---|---|
| 0:00–0:30 | | En passagerare fryser i dörren till sin hytt, fartyget i Göteborg och Servicelogg som logg per avgång |
| 0:30–0:47 | | Utan en gemensam logg hamnar felen på lappar, i radion och i någons minne |
| 0:47–0:56 | Personal | Malin stoppas av passageraren: det är iskallt i Hytt 6105 |
| 0:56–1:15 | Personal | Malin loggar in, loggar Hytt 6105 med Hög och sparar. Problemet hamnar bland det mest akuta |
| 1:15–1:21 | Personal | Malin rättar beskrivningen av ett problem hon har loggat |
| 1:21–1:33 | Personal | Appen varnar för ett liknande öppet problem (nätet på däck 8), och Malin avbryter |
| 1:33–1:53 | Skiftledare | Henrik ser det mest akuta först och Hytt 7312, som legat kvar längre än ett skift. Han gör Jonas ansvarig för Hytt 6105 |
| 1:53–2:07 | Skiftledare | Henrik stänger problemet med en notering. Det arkiveras med namn och tid |
| 2:07–2:17 | Skiftledare | Henrik skriver en överlämning som nästa skift ser överst |
| 2:17–2:31 | Skiftledare, passagerare | Henrik publicerar ett meddelande, och passageraren läser det på avgångens sida utan inloggning |
| 2:31–2:57 | Ruttansvarig | Eva ser båda fartygen i läsläge, topp fem på M/S Nordvind och arkivet för Hytt 7312: samma lås sex gånger på 30 dagar |
| 2:57–3:24 | | MB-1.1: en länk till ett problem på systerfartyget visar ingenting. MB-4.1: den som gissar lösenord stoppas efter fem försök (illustration) |
| 3:24–3:41 | | Hytten är varm igen. Kortets väg genom alla roller och vad Servicelogg löser |
| 3:41–3:49 | | Slutkortet med adressen till demon och vad som är AI-genererat |

## Så gjordes den

| Del | Verktyg | Vad det gjorde |
|---|---|---|
| Skärminspelning | Playwright | Spelade in appen i mobil- och datorformat mot en lokal körning med färsk seed, aldrig mot den driftsatta appen |
| Bilder och filmklipp | Google Flow | Fartyget, hamnen och personerna, som stillbilder och korta klipp |
| Speaker, musik och ljud | ElevenLabs | Svensk speaker, instrumental musik och ljudeffekter |
| Montage | Remotion | Klippning, rörelsegrafik, svenska undertexter och AI-etiketten |

Skärmklippen kommer från två inspelningar, båda med seedens påhittade konton:

- `2ec1c6e`: de flesta klippen.
- `dbf3828` (lokal körning med `docker compose`): Malin som rättar sitt problem och Eva som byter fartyg i topp fem.

Krediter för hela arbetet, version 1–9:

| Tjänst | Förbrukat |
|---|---|
| Google Flow | 248 av 1 050 krediter |
| ElevenLabs | Cirka 13 800 av 50 000 krediter (speaker, röstprov, musik och ljudeffekter) |

Ljudet är normaliserat till −14 LUFS, uppmätt −14,0 LUFS med true peak −2,4 dBTP. Själva videofilen och projektet som
byggde den ligger utanför repot.

## Granskning

Videon gjordes i nio versioner. Klas gav fem synpunkter på version 4: uttalet, ingen jargong, ett trovärdigt möte, inga
overkliga AI-scener och en röd tråd genom hela videon, och påpekade ett uttal i version 5. Version 4–8 granskades var och
en av en panel med sju AI-kritiker, som satte betyg från 1 till 10.

| Kritiker | V4 | V5 | V6 | V7 | V8 |
|---|---|---|---|---|---|
| Röd tråd | 5 | 6,5 | 7,5 | 8 | 8,5 |
| Realism | 4,5 | 7 | 7,5 | 8 | 8 |
| Kunden | 5,5 | 7 | 7,5 | 8 | 8,5 |
| Ljud | 5 | 6,5 | 7 | 7 | 7,5 |
| Appen som den är | 7 | 7 | 7,5 | 8 | 8 |
| Regler och #19 | 6 | 7 | 7,5 | 8 | 8,5 |
| Finish | 5,5 | 6,5 | 7 | 7 | 7 |
| **Medel** | **5,5** | **6,8** | **7,4** | **7,7** | **8,0** |

Version 9 rättar det mesta som panelen krävde av version 8 och fick ingen egen panelrunda. Den kontrollerades i stället
med stillbilder vid de ändrade ställena, jämförda med version 8, med mätning av ljudet och en OCR-sökning efter text som
inte får synas. Klas valde version 9.

## AI-märkning och rättigheter

- **Märkning:** etiketten *AI-genererade bilder och ljud* syns i varje ruta, från första till sista, enligt
  AI-förordningen art. 50.4. Slutkortet säger att appen är riktig och att fartyg, hamn, personer, röst, musik och
  ljudeffekter är AI-genererade. Där grafik visar något som appen inte visar i bild står det *Illustration*.
- **Personer och fartyg:** alla personer är AI-genererade och påhittade. Fartyget är en generisk Ro-Pax-färja med egen
  neutral bemålning, utan märkning eller logotyp. Rederiet och fartygen är fiktiva.
- **Data:** bara seedens påhittade data och testkonton. OCR-sökningen i den färdiga videon hittade inga lösenord, tokens
  eller nycklar. Den enda adressen i bild är demons publika adress på slutkortet.
- **Musik:** genererad i ElevenLabs med licens för användningen, inga upphovsrättsskyddade låtar.
- **Varumärken:** inga riktiga varumärken i bild.

## Kända brister

- Fören på fartyget hänger ut över kajen i öppningsbilden (0:02–0:11).
- Måsarna i öppningsbilden är utsmetade (0:05–0:09).
- Handen som lyfter radion hackar (0:37–0:45).
- Arkivet visar fyra rader för Hytt 7312, medan kortet säger *6 gånger på 30 dagar* (2:43–2:54). Texten ovanför
  rubriken säger att det finns fler rader nedanför.
- Den sista knappa sekunden är svart, med bara AI-etiketten kvar.
- Några påhittade klockslag går att halvläsa vid kanten av en suddning (1:15–1:16).
- I reprisen är hjässan lite beskuren på två av porträtten (3:30–3:40).
- Speakerns nivå stiger stegvis i 2:42–2:47, där en replik är skarvad.

## Avvikelser från issuen

En punkt i *Klart när*, att huvudflödet för varje roll visas i den driftsatta appen, uppfylls med två avvikelser. Klas
godtog båda i [kommentaren i #19](https://github.com/klasolsson81/stena-line-servicelogg/issues/19#issuecomment-7670713898).

1. **Inspelad lokalt, inte i drift.** Skärmarna spelades in mot lokala körningar av `main` med färsk seed, se
   [Så gjordes den](#så-gjordes-den). Mellan `2ec1c6e` och `dbf3828` ändrades bara översiktens bredd
   ([#150](https://github.com/klasolsson81/stena-line-servicelogg/issues/150)) i `backend/`, `frontend/` och
   `render.yaml`. `dbf3828` driftsattes den 13 december.
2. **Några steg i huvudflödena saknas.** Inloggningen visas bara för Personal, och Ruttansvarig visar inte Öppna problem
   i läsläge (steg 4).
