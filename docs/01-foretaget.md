# 01 Företaget

## Företaget

Stena Line är ett familjeägt färjerederi med huvudkontor i Göteborg och en av världens största färjeoperatörer (Stena Line, "Our company"). Verksamheten startade 1962 i Göteborg och ingår i Stena AB, som har omkring 17 400 anställda. Stena-gruppens rötter går tillbaka till en skrothandel som startade i Göteborg 1939 (Stena Line, "Our company"). Företaget driver passagerar- och frakttrafik med 40 fartyg på 19 linjer och över 35 000 seglingar om året, har drygt 8 750 anställda från cirka 45 nationaliteter och omsätter 20,2 miljarder kronor (Stena Line, "Our company"). Organisationen utgår från linjerna i sju geografiska regioner – Danmark, Tyskland, norra och södra Östersjön, norra och södra Irländska sjön samt Nordsjön – där varje linje ansvarar för sin egen lönsamhet, medan ledningen är delad mellan en koncernledning och linjeledningar (Stena Line, "Our company"). Bolaget lyfter fram kundupplevelse, säkerhet, pålitlighet och minskad miljöpåverkan. Kärnvärdena är passion, hållbarhet och omsorg, och visionen är att knyta samman Europa på ett hållbart sätt (Stena Line, "Our company").

I oktober 2025 rapporterade Shippax att bolaget planerade att i december lansera appen My Trips (i uppdraget kallad Mina Resor), tänkt som ett nav för resenärens digitala resa (Shippax, "Stena Line launches new booking app to improve customer experience"). Appen ska samla bokningshantering, realtidsuppdateringar, vägvisning i hamnen och öppettider ombord, så att resan blir smidig från bokning till ankomst, redan före ombordstigningen (Shippax, "Stena Line launches new booking app to improve customer experience"). Bokningsplattformen uppgraderades under 2024 och utvecklas vidare, och lojalitetsprogrammet StenaMORE har förnyats (Shippax, "Stena Line launches new booking app to improve customer experience").

Stena Line har verksamhet i Skandinavien, runt Storbritannien och i Baltikum, och inom avdelningen Commercial Digital i Göteborg finns ett litet, självgående team som bygger system och appar för incheckning och ombordstigning (Stena Line Scandinavia AB, "Fullstack Developer – Check-in & Boarding"). Teamet arbetar med passagerarinformation, kontroll av resedokument, boardingkort och integrationer mot andra system, för en mer digital resa där passageraren klarar mer själv. Lösningarna är affärskritiska, och Stena Lines digitala lösningar används av tusentals resenärer varje dag (Stena Line Scandinavia AB, "Fullstack Developer – Check-in & Boarding"). Teknikstacken omfattar bland annat React, TypeScript, C#/.NET, REST-API:er, SQL, Git och CI/CD, med OpenShift eller Kubernetes som meriterande, och teamet moderniserar stegvis ett äldre systemlandskap (Stena Line Scandinavia AB, "Fullstack Developer – Check-in & Boarding").

## Källor

- "Our company", Stena Line. https://stenaline.com/about-us/our-company (läst 2026-12-01)
- "Stena Line launches new booking app to improve customer experience", Shippax, 21 oktober 2025. https://www.shippax.com/en/news/stena-line-launches-new-booking-app-to-improve-customer-experience.aspx (läst 2026-12-01)
- "Fullstack Developer – Check-in & Boarding", Stena Line Scandinavia AB via vakanser.se, 29 oktober 2026. https://vakanser.se/jobb/fullstack+developer+-+check-in+o+boarding/ (läst 2026-12-01)

## Intressenter

*Behoven nedan bygger på kundmejlet och kundens svar i tråden 7 december 2026 (se [02 Kundfrågor](02-kundfragor.md)).*

### Användare

- **Personal ombord:** Loggar problem som uppstår ombord och följer upp vad som händer mellan skiften.
- **Personal i hamn:** Loggar problem i terminalen eller vid avgång och påverkas av hur ärenden hanteras inför och under avgången.
- **Skiftledare:** Har överblick vid skiftbytet, tar emot överlämnade problem och samordnar åtgärder, och är den enda som får skriva korta meddelanden till passagerarna.
- **Ruttansvarig:** Följer mönster och återkommande problem över tid inom sin linje, där varje linje ansvarar för sin egen lönsamhet.

### Övriga som berörs eller har intresse

- **Passagerare:** Påverkas av att problem ombord och i terminalen åtgärdas, och av korta meddelanden (till exempel när restaurangen stänger tidigare) på en publik sida för avgången, som de når utan inloggning.
- **Personal som åtgärdar problemen (till exempel underhåll, teknik eller butik):** Behöver tydlig information om vad som är fel för att kunna laga utrustning, rätta skyltning eller hantera stängda ytor.
- **Driftchef ombordservice:** Har intresse av att serviceproblem fångas upp, lämnas över mellan skiften och blir färre när återkommande brister uppmärksammas.
- **Fackliga företrädare och skyddsombud:** Bevakar arbetsmiljön och hur uppföljningen per skift används, så att loggen inte upplevs som kontroll eller övervakning av personalen.
- **Utvecklingsteamet för Check-in & Boarding (Commercial Digital):** Har intresse av hur systemet förhåller sig till den befintliga systemmiljön och till de digitala flödena kring incheckning, ombordstigning och resenärsinformation.
- **Säkerhetsorganisationen:** Har intresse av att säkerhetsrapporteringen till sjöss hålls åtskild från service- och komfortloggen.

## Personas

### Malin Lind – Servicevärd ombord (Role: Personal)

- **Arbetsplats och arbetsdag:** Jobbar ombord på färjan på rutten Göteborg–Frederikshavn (KF-5). Rör sig hela tiden mellan hyttkorridorer, servering och allmänna ytor och tar emot fel från både kollegor och passagerare under pågående avgång (1 dec 10).
- **Mål:** Kunna rapportera ett problem direkt när det dyker upp utan att tappa tempo i det vanliga jobbet, och veta att felet inte glöms bort vid skiftbyte (KF-1, KF-10).
- **Frustrationer i dag:** Muntliga överlämningar och handskrivna lappar försvinner mellan skiften (KF-1). Samma trasiga hytt eller skylt anmäls om och om igen utan att något händer (KF-10), och i dag måste hon ofta leta upp och fråga skiftledaren hur läget ser ut (KF-8).
- **Behov i systemet:** Ett enkelt formulär i mobilen där hon snabbt väljer kategori, svårighetsgrad, skriver en kort beskrivning och anger plats i fritext (KF-3, 30 nov 2). Hon vill bara se det som rör hennes eget fartyg (30 nov 3, 1 dec 1) och slippa ta bilder eller fylla i krångliga fält som tar tid mitt i en avgång (4 dec 2).
- **Teknik och förutsättningar:** Använder sin egen jobbtelefon under skiftet och har uppkoppling ombord (30 nov 2, 30 nov 10). *Antagande: Har bara några sekunder över mellan arbetsuppgifter, arbetar under intensiva pass med korta vändtider i hamn och är van vid vanliga mobilappar men har ingen tid för utbildning i systemet.*
- **Bygger på:** KF-1, KF-3, KF-5, KF-8, KF-10, 30 nov 2, 30 nov 3, 30 nov 10, 1 dec 1, 1 dec 10, 4 dec 2. Antagande: tidspress vid korta vändtider och vana vid mobilappar.

### Patrik Holm – Terminalvärd (Role: Personal)

- **Arbetsplats och arbetsdag:** Jobbar i terminalen i Göteborg med fokus på incheckning, väntehall och skyltning inför avgång (30 nov 3, 1 dec 7). Arbetar i 8-timmarspass i land med tydlig koppling till en specifik terminal (KF-11, 30 nov 3).
- **Mål:** Hålla terminalmiljön fungerande för resenärerna och se till att problem med skyltar, incheckning och väntehall loggas tydligt och blir åtgärdade (1 dec 7).
- **Frustrationer i dag:** *Antagande utifrån hur kunden beskriver överlämningen i stort (KF-1, KF-10):* Fel i terminalen blandas ihop eller glöms bort vid avlösning, och det saknas en samlad bild av vad som redan är rapporterat i terminalen under skiftet.
- **Behov i systemet:** En ren vy som enbart visar problem i den egna terminalen, utan brus från fartygen (30 nov 3, 1 dec 1, 1 dec 7). Behöver snabbt kunna logga nya fel och justera sina egna rapporter under samma 8-timmarsskift (KF-6, KF-11), samt veta vart han ska vända sig om det gäller ett säkerhetsärende (30 nov 9).
- **Teknik och förutsättningar:** Loggar via sin jobbtelefon direkt ute i terminalhallen eller vid incheckningsdisken (30 nov 2, 1 dec 7). *Antagande: Har stabil täckning i terminalbyggnaden och jobbar ofta stående med korta avbrott när passagerarflödet tillåter.*
- **Bygger på:** KF-1, KF-6, KF-10, KF-11 (antagande om 8-timmarsskift i terminal), 30 nov 2, 30 nov 3, 30 nov 9, 1 dec 1, 1 dec 7. Antagande: stabil täckning i terminalen och arbete i stående miljö.

### Henrik Berg – Skiftledare ombord (Role: Skiftledare)

- **Arbetsplats och arbetsdag:** Leder det operativa arbetet under ett skift ombord på ett fartyg (KF-11, 1 dec 2). Samordnar personal och tekniker, tar beslut om prioriteringar och sköter överlämningen till nästa skift (KF-8, 1 dec 2, 1 dec 5). *Antagande: I terminalen finns en motsvarande skiftledare som stänger terminalens problem men inte skriver passagerarmeddelanden, eftersom ett meddelande hör till en avgång (KF-13, KF-7).*
- **Mål:** Ha full koll på alla olösta problem direkt när skiftet startar, se till att de allvarligaste felen åtgärdas först och lämna över en tydlig bild till nästa skiftledare utan att något tappas bort (KF-2, KF-8, KF-10, 4 dec 6).
- **Frustrationer i dag:** Lägger mycket tid på att svara på frågor från personalen och jaga information från föregående skift (KF-1, KF-8). Det är svårt att snabbt se vilka allvarliga fel som har släpat efter över flera skift (1 dec 4).
- **Behov i systemet:** En översikt där olösta problem från föregående skift ligger kvar och problem med hög svårighetsgrad syns tydligt överst, med en extra markering om ett hög-problem har varit öppet mer än ett skift (KF-2, KF-8, 1 dec 4). Behöver kunna stänga problem med en kort kommentar när de är lösta eller inte kan åtgärdas ombord (30 nov 5, 1 dec 2), skriva en överlämningsanteckning (4 dec 6) och publicera korta meddelanden (max 200 tecken) kopplade till en avgång för passagerarna (KF-7, 1 dec 2, 1 dec 9, 4 dec 9).
- **Teknik och förutsättningar:** Använder sin jobbtelefon i farten under skiftet (30 nov 2). *Antagande: Kan även använda en arbetsstation vid skiftbyte och är van vid att fatta snabba beslut under press och kommunicera tydligt till resenärer.*
- **Bygger på:** KF-1, KF-2, KF-7, KF-8, KF-10, KF-11, KF-13, 30 nov 2, 30 nov 5, 1 dec 2, 1 dec 4, 1 dec 5, 1 dec 9, 4 dec 6, 4 dec 9. Antagande: tillgång till arbetsstation vid skiftbyte, vana vid operativ ledning och en motsvarande skiftledare i terminalen.

### Sara Nyman – Ruttansvarig (Role: Ruttansvarig)

- **Arbetsplats och arbetsdag:** Har övergripande ansvar för rutten Göteborg–Frederikshavn (KF-4, KF-5). Deltar inte i den dagliga felavhjälpningen ombord eller i terminalen utan följer upp trender och beställer en riktig lagning när samma fel återkommer (KF-4, 1 dec 1).
- **Mål:** Identifiera återkommande problem på respektive fartyg för att kunna beställa en riktig lagning, så att samma hytt eller utrustning inte behöver felanmälas gång på gång (KF-4, KF-10).
- **Frustrationer i dag:** När fel bara hanteras på muntlig väg och lappar saknas historik och mönster över tid (KF-1). Det går inte att se vilka fel som återkommer oftast per fartyg under den senaste månaden (KF-4).
- **Behov i systemet:** En ren läsvy utan risk att råka ändra eller stänga pågående ärenden (1 dec 1), där hon snabbt ser topp fem återkommande problem per fartyg under de senaste 30 dagarna baserat på samma kategori och plats (KF-4, 30 nov 6). Behöver även kunna söka bakåt i arkivet minst ett år för att följa upp långsiktiga mönster (30 nov 4).
- **Teknik och förutsättningar:** *Antagande: Arbetar främst vid dator på kontoret, tittar in i systemet veckovis eller inför driftmöten och är van vid att tolka enkel driftstatistik.*
- **Bygger på:** KF-1, KF-4, KF-5, KF-10, 30 nov 4, 30 nov 6, 1 dec 1. Antagande: kontorsmiljö med dator, veckovis uppföljning och vana vid driftstatistik.

## Problemet i en mening

När service- och komfortfel ombord och i terminalen i dag lämnas över muntligt eller på lappar, tappas olösta problem bort vid skiftbyte och samma fel anmäls upprepade gånger utan åtgärd, vilket försämrar passagerarupplevelsen och försvårar ruttansvarigs uppföljning av återkommande brister (KF-1, KF-4, KF-10, 30 nov 3).

## Scope

### Med

- **Mobilanpassad loggning per avgång och terminal:** Personal kan snabbt registrera serviceproblem via sin jobbtelefon med kategori, plats i fritext, svårighetsgrad (Låg, Medel, Hög) och beskrivning (KF-3, 30 nov 2, 30 nov 3).
- **Överlämning och prioritering mellan skift:** Olösta problem följer fartyget till nästa avgång (eller ligger kvar i terminalen) och sorteras med Hög överst, inklusive visuell markering när ett Hög-problem varit öppet mer än ett skift. Skiftledaren skriver en kort överlämningsanteckning till nästa skift (KF-2, KF-8, 30 nov 3, 1 dec 2, 1 dec 4, 4 dec 6).
- **Stängning och arkivering utan radering:** Skapare kan rätta sitt ärende under samma skift och skiftledare kan uppdatera och stänga med notering (Åtgärdad eller Kan inte åtgärdas ombord). Inget raderas utan arkiveras och är sökbart minst ett år bakåt (KF-6, 30 nov 4, 30 nov 5).
- **Rollstyrda vyer för tre roller:** Personal ser sitt fartyg eller sin terminal, skiftledaren ser och hanterar alla öppna ärenden på sin enhet, och ruttansvarig har läsbehörighet på allt (1 dec 1, 1 dec 2).
- **En rutt och seedade avgångar:** Lösningen täcker enbart rutten Göteborg–Frederikshavn och utgår från förinlagda avgångar utan integration mot externa system (KF-5).
- **Topp fem återkommande problem:** Dynamisk sammanställning per fartyg över de fem vanligaste problemen (samma kategori och plats) de senaste 30 dagarna för ruttansvarig (KF-4, 30 nov 6, 30 nov 7).
- **Publika passagerarmeddelanden (önskvärt men inte nödvändigt för kärnflödet):** Skiftledare ombord kan publicera korta avgångsmeddelanden (max 200 tecken) på en publik sida utan inloggning (30 nov 7, 30 nov 8, 1 dec 9, 4 dec 9).
- **Tilldela ansvarig person (önskvärt men inte nödvändigt för kärnflödet):** Möjlighet att koppla ett problem till en person i besättningen eller tekniker, klassat av kunden som "bra att ha" (1 dec 5).

### Inte med

- **Säkerhetsrapportering till sjöss:** Strikt reglerad och hanteras i separata rutiner; appen visar i stället en tydlig hänvisning till ordinarie säkerhetssystem (uppdragsbeskrivningen, 30 nov 9, 1 dec 8).
- **Städscheman och reservdelshantering:** Ligger utanför uppdraget som fokuserar på service- och komfortloggning (1 dec 8).
- **Integrationer mot bokningssystem, Mina Resor eller admin-gränssnitt:** Avgångar seedas i v1 och sidan saknar koppling till passagerarnas bokningar eller inloggning via Mina Resor (KF-5, 30 nov 8).
- **Bilduppladdning (foton):** Kunden: foton behövs inte i första versionen (4 dec 2).
- **Offline-läge och lokal synkning:** Krävs inte i version 1 (30 nov 10).
- **E-postnotifieringar och larm utanför appen:** Eskalering av långvariga problem visas enbart direkt i appen, inte via e-post (1 dec 4).
