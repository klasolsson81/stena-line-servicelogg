# 02 Kundfrågor

## Frågor och svar

Ställda i kundens tråd på casesidan på Learnpoint 1 december 2026. Numreringen är densamma som i tråden. Kunden
svarade i tråden 7 december 2026.

| Id | Fråga | Svar | Vad svaret ändrade |
|---|---|---|---|
| KF-1 | Hur går skiftöverlämningen till i dag och var i flödet brukar informationen tappas bort? | Överlämningen sker muntligt och på papperslappar. Det som tappas bort är det som inte hann åtgärdas: nästa skift vet inte om det. || Problemet i en mening (`docs/01`, #30); personas (`docs/01`, #29). Beskriver grundproblemet i dagens arbetssätt: muntlig överlämning och lappar som försvinner. Ger också sammanhang för personalens vardag i personas. |
| KF-2 | Vad händer med olösta problem när en avgång är klar och fartyget går vidare? | Ett olöst problem följer med fartyget till nästa avgång tills det är åtgärdat. Det ska synas överst för nästa skift. || User stories (`docs/04`, #6); use cases (`docs/03`, #5), MoSCoW (`docs/04`, #6), design (`docs/05-design`, #8, #32), domänmodell (`docs/06`, #9). Ett konkret beteende med affärsvärde: olösta problem följer med mellan avgångar och visas överst. Must have, och styr hur listvyn designas. Ett problem ägs av fartyget, med referens till avgången där det rapporterades och där det löstes, så att alla öppna problem på fartyget visas på aktuell avgång utan att flyttas. |
| KF-3 | Vilka uppgifter måste alltid fyllas i för att ett problem ska få sparas? | Kategori, plats (fritext, t.ex. däck 7 eller hytt 7312), svårighetsgrad (Låg, Medel, Hög) och en kort beskrivning. || Domänmodell (`docs/06`, #9); API-endpoints (`docs/06`, #9), design (`docs/05-design`, #8, #32). Definierar entiteten Problem och dess obligatoriska fält: svårighetsgrad som fast lista (Låg, Medel, Hög) och plats som fritext. Styr valideringen i DTO:er och endpoints och fälten i formuläret. |
| KF-4 | Vad vill den ruttansvariga kunna avgöra eller göra utifrån de mönster som syns över tid? | Ruttansvarig vill se de fem vanligaste återkommande problemen per fartyg senaste 30 dagarna, för att kunna beställa en riktig lagning. || User stories (`docs/04`, #6); use cases (`docs/03`, #5), API-endpoints (`docs/06`, #9), personas (`docs/01`, #29), mätvärden (`docs/06`, #34). Ett konkret behov för ruttansvarig som kräver en aggregerad vy och endpoint. Topp fem-listan är verktyget för att följa upp målet i KF-10. Återkommande lagras inte i domänen utan räknas fram över fartyg, plats och kategori de senaste 30 dagarna (designbeslut i `docs/06`). |
| KF-5 | Hur kommer avgångarna in i systemet, läggs de in manuellt eller hämtas de automatiskt? | Avgångarna kan läggas in i förväg av en admin eller seedas. Ingen koppling till vårt bokningssystem. En rutt räcker: Göteborg–Frederikshavn. || Scope (`docs/01`, #30); domänmodell (`docs/06`, #9). Avgränsning för första versionen: ingen integration mot bokningssystemet och bara rutten Göteborg–Frederikshavn. Avgångarna seedas, så ingen admin-roll och inget admin-gränssnitt behövs. |
| KF-6 | Vem får redigera eller ta bort ett problem i efterhand och i vilka situationer händer det? | Den som skapade problemet får rätta det samma skift. Skiftledaren får ändra. Ingen tar bort, man arkiverar. || Behörighetsmatris (`docs/06`, #33); domänmodell (`docs/06`, #9), missbruksberättelser (`docs/04`, #31), hotmodell (`docs/hotmodell.md`, #35). Styr roll- och tidsbaserad åtkomst (skaparen samma skift, skiftledaren alltid) och arkivering i stället för radering, för spårbarhet och skydd mot oavsiktlig eller illvillig radering. |
| KF-7 | Hör ett meddelande till passagerarna alltid ihop med ett specifikt problem? | Nej. Ett meddelande hör till en avgång, inte till ett problem. || Domänmodell (`docs/06`, #9); API-endpoints (`docs/06`, #9). Ett meddelande hör till en avgång, inte till ett problem, och har därför en främmande nyckel till avgången. Styr också API-strukturen, med meddelanden under avgången. |
| KF-8 | Hur avgör personalen i dag vilka problem som är mest bråttom att ta tag i? | Personalen frågar skiftledaren. Svårighetsgraden Hög ska därför synas tydligt överst. || Design (`docs/05-design`, #8, #32); personas (`docs/01`, #29), use cases (`docs/03`, #5), user stories (`docs/04`, #6). Visar att besluten i praktiken fattas av skiftledaren. Ställer krav på visuell hierarki så att problem med Hög syns överst, och blir ett testbart acceptanskriterium för sorteringen. |
| KF-9 | Ungefär hur många problem uppstår per avgång i dag och hur ofta kommer samma problem tillbaka? | Ungefär 5–15 per avgång. Hytter och skyltar kommer tillbaka oftast. || Mätvärden (`docs/06`, #34); domänmodell (`docs/06`, #9), design (`docs/05-design`, #8, #32). Ger en baslinje: 5–15 problem per avgång, där hytter och skyltar dominerar. Underlag för nuläget i mätvärdena, för kategorierna och för prioriteringen i gränssnittet. |
| KF-10 | Vad behöver ha förändrats om en månad för att ni ska känna att det nya arbetssättet fungerar bättre? | Att inget olöst problem försvinner vid skiftbytet, och att samma hytt inte anmäls tio gånger utan att någon gör något. || Mätvärden (`docs/06`, #34); problemet i en mening (`docs/01`, #30), MoSCoW (`docs/04`, #6). Definierar vad som räknas som framgång: inga olösta problem tappas vid skiftbytet, och samma hytt anmäls inte gång på gång utan åtgärd. |

## Andra svar i tråden

Kundens svar 7 december 2026 på de andra frågelistorna i tråden. Frågorna är kortade. Källan anges som tråden, datum
för frågelistan och frågans nummer i den. Svaren på frågelistan från 4 december gavs på engelska och är översatta.

| Källa | Fråga (kortad) | Svar | Vad svaret ändrade |
|---|---|---|---|
| Tråden, frågor 30 nov, nr 1 | Vem får markera ett problem som åtgärdat, och vem får skicka meddelanden till passagerarna? | Skiftledaren markerar ett problem som åtgärdat. Bara skiftledaren får skriva ett meddelande till passagerarna. || `docs/01-foretaget.md`, Intressenter: Skiftledare är den enda som får skriva meddelanden till passagerarna. |
| Tråden, frågor 30 nov, nr 2 | Har all personal en egen jobbtelefon, eller delar de enheter? | All personal har en egen jobbtelefon. Det viktigaste flödet, att logga ett problem, måste fungera i mobilen. | |
| Tråden, frågor 30 nov, nr 3 | Hur loggas problem som inte hör till en avgång, t.ex. en skylt i terminalen, och vem ser dem? | Problem i terminalen loggas på terminalen, inte på en avgång. Hamnpersonalen ser sin terminal, besättningen sitt fartyg. | |
| Tråden, frågor 30 nov, nr 4 | Hur länge sparas ett loggat problem, och ska gamla problem gå att söka fram? | Inget raderas. Lösta problem arkiveras och ska gå att söka fram, minst ett år bakåt. | |
| Tråden, frågor 30 nov, nr 5 | Vilka lägen kan ett problem ha, och måste man skriva vad som gjordes när det åtgärdas? | Tre lägen räcker: Öppen, Åtgärdad, Kan inte åtgärdas ombord. När man stänger ett problem skriver man kort vad som gjordes. | |
| Tråden, frågor 30 nov, nr 6 | När räknas två problem som samma problem, och vad vill ni göra när ett problem kommer tillbaka? | Samma problem = samma kategori och samma plats (t.ex. hytt 7312) inom 30 dagar. Då vill vi att det markeras "återkommande" och syns för ruttansvarig. | |
| Tråden, frågor 30 nov, nr 7 | Vad är viktigast att systemet kan från start? | Logga och lämna över problem mellan skift. Mönster kommer i andra hand, passagerarmeddelanden sist. | |
| Tråden, frågor 30 nov, nr 8 | Var ska passagerarna se meddelandena? | På en publik sida för avgången, utan inloggning. Kort text, max 200 tecken. Ingen koppling till Mina Resor i första versionen. || `docs/01-foretaget.md`, Intressenter: Passagerare ser meddelandena på en publik sida för avgången i stället för i appen My Trips. |
| Tråden, frågor 30 nov, nr 9 | Vad ska hända om någon loggar något som egentligen är en säkerhetsfråga? | Säkerhet ska inte loggas här. Appen ska visa en tydlig hänvisning till säkerhetsrapporteringen när man väljer kategori, och kategorin "säkerhet" ska inte finnas. | |
| Tråden, frågor 30 nov, nr 10 | Måste systemet fungera utan internet ombord? | Det är inte viktigt i första versionen. Vi utgår från att det finns uppkoppling. | |
| Tråden, frågor 1 dec, nr 1 | Var går gränsen för vem som får se och ändra loggade problem? | Per fartyg för besättningen och per terminal för hamnpersonalen. Ruttansvarig ser allt men kan bara läsa. | |
| Tråden, frågor 1 dec, nr 2 | Vad gör skiftledaren konkret, och vad behöver skiftledaren se eller göra som övrig personal inte behöver? | Skiftledaren ser alla öppna problem på sitt fartyg, stänger dem, skriver överlämningen och passagerarmeddelanden. Övrig personal loggar och ser listan. | |
| Tråden, frågor 1 dec, nr 3 | Vad behöver den som börjar ett nytt skift veta först, och vad händer när något missas? | Öppna problem med svårighetsgrad Hög först, sedan resten. Missas något ska det fortfarande synas som öppet, därför försvinner inget förrän det stängs. | |
| Tråden, frågor 1 dec, nr 4 | Vem behöver få veta när ett problem har legat olöst länge, och efter hur lång tid? | Skiftledaren, om ett problem med Hög har varit öppet mer än ett skift. En markering i appen räcker, ingen e-post. | |
| Tråden, frågor 1 dec, nr 5 | Vem åtgärdar problemen i praktiken, och hur får de veta att något behöver göras? | Oftast besättningen själv, ibland tekniker. Det räcker i första versionen att problemet syns i listan. Att tilldela en person är en "bra att ha". | |
| Tråden, frågor 1 dec, nr 6 | Hur beskriver personalen i dag var ett problem finns? | Däck och hyttnummer, eller ett område (restaurang, butik, bildäck). Fritext räcker. | |
| Tråden, frågor 1 dec, nr 7 | Hur skiljer sig behoven hos personalen i hamn från personalen ombord? | Hamnpersonalen har skyltar, incheckning och väntehall. De behöver bara se sin terminal. | |
| Tråden, frågor 1 dec, nr 8 | Vilka delar av arbetet ska inte ingå? | Säkerhet, städscheman och beställningar av reservdelar ingår inte. | |
| Tråden, frågor 1 dec, nr 9 | Vilka passagerare ska få ett meddelande, och hur avgörs det? | Alla som reser på avgången ser meddelandet på avgångens publika sida. Vi väljer inte ut passagerare. | |
| Tråden, frågor 1 dec, nr 10 | Hur tar personalen i dag emot problem som passagerare påpekar? | Personalen skriver ner det, eller glömmer det. Det är det vi vill ändra: passagerarens klagomål loggas som vilket problem som helst. | |
| Tråden, frågor 4 dec, nr 1 | Vilka roller ska systemet ha, och vad får varje roll göra? | Personal (loggar och ser problem på sitt fartyg eller sin terminal), skiftledare (stänger problem, skriver överlämningen och passagerarmeddelanden), ruttansvarig (läser statistik). | |
| Tråden, frågor 4 dec, nr 2 | Vilken information ska personalen kunna ange, t.ex. beskrivning, plats, kategori eller foto? | Kategori, plats (fritext), svårighetsgrad (Låg, Medel, Hög) och en kort beskrivning. Foton behövs inte i första versionen. | |
| Tråden, frågor 4 dec, nr 3 | Ska problem ha olika prioritetsnivåer? | Ja: Låg, Medel, Hög. Hög visas först. | |
| Tråden, frågor 4 dec, nr 4 | Vem ansvarar för att problem åtgärdas, och ska de tilldelas personer eller avdelningar? | Skiftledaren ser till att problem åtgärdas. Att tilldela en person är bra att ha, inget måste. | |
| Tråden, frågor 4 dec, nr 5 | Vilka statusar ska ett problem ha? | Öppen, Åtgärdad, Kan inte åtgärdas ombord. När man stänger skriver man vad som gjordes. | |
| Tråden, frågor 4 dec, nr 6 | Hur ska information om olösta problem delas mellan skift? | Olösta problem följer fartyget till nästa avgång och visas först för nästa skift. En kort överlämningsanteckning från skiftledaren är välkommen. | |
| Tråden, frågor 4 dec, nr 7 | Ska varje problem kopplas till en avgång, ett fartyg och en rutt? | Ja: fartyg, datum och tid, rutt. Problem i terminalen hör i stället till terminalen. | |
| Tråden, frågor 4 dec, nr 8 | Vilken statistik vill ruttansvariga se? | De fem vanligaste återkommande problemen per fartyg de senaste 30 dagarna. | |
| Tråden, frågor 4 dec, nr 9 | Hur ska personalen skicka korta meddelanden till passagerarna? | På en publik sida för avgången, utan inloggning, max 200 tecken. Ingen koppling till Mina Resor i första versionen. | |
| Tråden, frågor 4 dec, nr 10 | Finns det särskilda säkerhetskrav eller begränsningar? | Ingen säkerhetsrapportering alls. Appen visar i stället en tydlig hänvisning till säkerhetsrapporteringssystemet. | |

## Följdfrågor

Ställda i kundens tråd på casesidan på Learnpoint 7 december 2026, efter kundens svar. Numreringen fortsätter efter
KF-10 och är densamma som i tråden.

| Id | Fråga | Svar | Vad svaret ändrade |
|---|---|---|---|
| KF-11 | Vad menas med ett skift i systemet, när ni säger "rätta samma skift" och "öppet mer än ett skift"? | | |
| KF-12 | Hur ska systemet veta att två eller fler problem gäller samma plats, när platsen skrivs i fritext? | | |
| KF-13 | Vem är ansvarig för att stänga problem i terminalen? | | |
| KF-14 | Vilka kategorier behövs när man loggar ett problem? | | |

## Frågor som saknar svar

KF-1–KF-10 besvarades i tråden 7 december 2026. KF-11–KF-14 väntar på svar.
