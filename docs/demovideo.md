# Demovideo

En AI-producerad trailer på 3:40 som visar Servicelogg för varje roll och två försök som nekas. Videon ligger olistad
på YouTube och kräver ingen inloggning: [youtu.be/4buzJreChps](https://youtu.be/4buzJreChps). Planen står i issue
[#19](https://github.com/klasolsson81/stena-line-servicelogg/issues/19).

## Innehåll

- [Vad videon visar](#vad-videon-visar)
- [Så gjordes den](#så-gjordes-den)
- [AI-märkning och rättigheter](#ai-märkning-och-rättigheter)
- [Avvikelser från issuen](#avvikelser-från-issuen)

## Vad videon visar

Skärmarna visar den riktiga appen med seedens påhittade data och testkonton. Bilderna runt omkring, speakern och
musiken är AI-genererade. Tidskoderna gäller videon.

| Tid | Roll | Vad som visas |
|---|---|---|
| 0:00–0:54 | | Fartyget, problemet med lappar och radio, och vad Servicelogg är |
| 0:54–1:32 | Personal | Malin loggar in, loggar Hytt 6105 med Hög och ser den i listan. Appen varnar för ett liknande öppet problem |
| 1:32–2:15 | Skiftledare | Henrik ser Hög först och Hytt 7312 som legat kvar, utser en ansvarig, stänger med notering och skriver överlämningen |
| 2:15–2:26 | Skiftledare, passagerare | Henrik publicerar ett meddelande, och den publika avgångssidan visar det utan inloggning |
| 2:26–2:47 | Ruttansvarig | Eva ser topp fem på M/S Nordvind och söker fram historiken för Hytt 7312 i arkivet, i läsläge |
| 2:47–3:13 | | MB-1.1: ett problem på ett annat fartyg ger 404. MB-4.1: sjätte inloggningsförsöket ger 429 |
| 3:13–3:40 | | Passageraren i den åtgärdade hytten, en checklista över funktionerna och slutkortet |

## Så gjordes den

| Del | Verktyg | Vad det gjorde |
|---|---|---|
| Skärminspelning | Playwright | Spelade in appen i mobil- och datorformat mot en lokal körning med färsk seed |
| Bilder och filmklipp | Google Flow (Nano Banana 3, Veo 3.1 Lite, Omni 1.2 Flash) | Fartyget, hamnen och personerna, som stillbilder och korta klipp |
| Speaker, musik och ljud | ElevenLabs | Svensk speaker, instrumental musik och ljudeffekter |
| Montage | Remotion | Klippning, animationer, svenska undertexter och AI-etiketten |

Krediter för alla fyra versionerna:

| Tjänst | Förbrukat |
|---|---|
| Google Flow | 138 krediter (bilderna kostade inget, videoklippen 10–24 krediter styck) |
| ElevenLabs | 9 507 krediter (speaker, röstprov, musik och ljudeffekter) |

Videon gjordes i fyra versioner. Varje version granskades av AI mot reglerna nedan innan jag såg den. Ljudet är
normaliserat till −14 LUFS med true peak −1,7 dBTP. Själva videofilen och projektet som byggde den ligger utanför repot.

## AI-märkning och rättigheter

- **Märkning:** etiketten *AI-genererade bilder och röst* syns i varje ruta, från första till sista. Ett kort i början
  och slutkortet säger att fartyg, hamn, personer och röst är AI-genererade, och att appen är riktig.
- **Personer och fartyg:** alla personer är AI-genererade och påhittade, och liknar inga verkliga personer. Fartyget är
  en egen design utan namn, märkning eller logotyp.
- **Data:** bara seedens påhittade data och testkonton. Lösenordet syns bara som punkter, och inga tokens, nycklar eller
  adresser till servrar syns.
- **Musik:** genererad i ElevenLabs med licens för användningen, inga upphovsrättsskyddade låtar.
- **Varumärken:** inga riktiga varumärken i bild.

## Avvikelser från issuen

Två punkter i *Klart när* uppfylls inte som de står. Jag godtog båda i
[kommentaren i #19](https://github.com/klasolsson81/stena-line-servicelogg/issues/19#issuecomment-7670713898).

1. **Inspelad lokalt, inte i drift.** Skärmarna spelades in mot en lokal körning av `main` (2ec1c6e) med färsk seed.
   Koden i `backend/` och `frontend/` är densamma som i `main`, som driften byggs från.
2. **Några steg i huvudflödena saknas.** Inloggningen visas bara för Personal. Personal redigerar inte sitt problem
   (steg 5–6), och Ruttansvarig visar inte Öppna problem i läsläge (steg 4).
