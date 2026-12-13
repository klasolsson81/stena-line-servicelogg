# Hotmodell

Hotmodellen beskriver vad i appen som behöver skyddas, var förtroendegränserna går och vilka hot som är störst. Den
bygger på arkitekturen, endpointerna och behörighetsmatrisen i [06 Teknisk plan](06-teknisk-plan.md) och stäms av mot
[missbruksberättelserna](04-user-stories.md#missbruksberättelser). Säkerhetsgenomgången av den driftsatta appen (#17)
använder den för att välja vad som prövas först.

Hotmodellen gäller bara den egna appen: React-appen, API:t, databasen och leveranskedjan på GitHub. Inga riktiga
system, sidor eller appar hos Stena Line ingår, undersöks eller testas. All data i appen är påhittad.

Skydden byggs i andra issues. Ett skydd med issuenummer är planerat där. Ett skydd märkt **Tillagt** saknades i planen
när genomgången gjordes och har sedan lagts till i issuet som står efter det. [Luckor i planen](#luckor-i-planen)
samlar dem. Det som vilar på ett antagande är märkt "antagande", med kundfrågan (KF-x) eller personan som antagandet
kommer från.

## Vad vi skyddar och varför

| Tillgång | Var den finns | Varför den är värdefull | Viktigast att skydda |
|---|---|---|---|
| Öppna problem | `Problem` med läget `Open` | Överlämningen bygger på dem. Ett problem som ändras, stängs av fel person eller försvinner är just det som tappas bort vid skiftbytet i dag (KF-1, KF-2, KF-10). Svårighetsgraden styr vad nästa skift tar först (KF-8), och ett problem med Hög som har varit öppet mer än ett skift markeras för alla på enheten (UC-2.A2) | Riktighet och tillgänglighet |
| Arkivet med stängda problem | Stängda `Problem` med `ClosingNote`, `ClosedById` och `ClosedAt` | Inget raderas (KF-6, 30 nov 4). Arkivet visar vad som gjordes och av vem, och topp fem räknas fram ur problemen. Ändrad historik ger ruttansvarig fel underlag för att beställa en lagning (KF-4) | Riktighet |
| Beskrivningar av brister | `Location` och `Description` i `Problem` | En beskrivning som "hytt 7312 går inte att låsa" säger var något går att utnyttja. Kunden vill att besättningen ser sitt fartyg och hamnpersonalen sin terminal (30 nov 3, 1 dec 1) | Konfidentialitet |
| Överlämningsanteckningen | `HandoverNote` per fartyg eller terminal (skiftledare i terminalen, KF-13) | Det första nästa skift läser (4 dec 6). En falsk anteckning styr nästa skift fel | Riktighet |
| Avgångsmeddelanden (önskvärt) | `PassengerMessage`, visas på den publika sidan | Det enda i appen som når passagerarna, utan inloggning och till alla på avgången (30 nov 8, 1 dec 9). Falsk text eller ett skript skadar passagerarna och förtroendet för rederiet | Riktighet |
| Konton | `AppUser` med e-post och lösenordshash (Identity) | Ett konto bär en roll och en enhet. Den som tar över en skiftledares konto kan stänga problem, skriva överlämningen och, ombord, nå passagerarna. E-post och namn är personuppgifter i en riktig drift | Konfidentialitet och riktighet |
| Uppgifter om enskilda anställda | `CreatedById`, `ClosedById` och skribenten av anteckningar och meddelanden | Behövs för spårbarheten, men skyddsombud och fackliga företrädare bevakar att loggen inte blir en kontroll av personalen ([01 Företaget](01-foretaget.md#intressenter)). Namnen visas bara för inloggade som ser problemet, anteckningen eller meddelandet, aldrig på den publika sidan, och DTO:erna har visningsnamn men inga användar-id:n eller e-postadresser (#9). Statistiken räknas per fartyg, kategori och plats, aldrig per person (KF-4), och det minskar den risken | Konfidentialitet |
| Signeringsnyckeln för JWT | Miljövariabel i driften, och i `dotnet user-secrets` eller en `.env` som inte committas lokalt (#14) | Den som har nyckeln kan skapa en giltig token med vilken roll och enhet som helst. Då faller hela [behörighetsmatrisen](06-teknisk-plan.md#behörighetsmatris) | Konfidentialitet |
| Tokens | Båda tokenerna i minnet i webbläsaren (#43), och refresh token som SHA-256-hash i databasen (#9, #44). Klienten använder refresh token för att förnya access token när API:t svarar 401 (#114) och vid utloggningen (#43) | En stulen access token ger kontots rättigheter i högst 15 minuter (#41). En stulen refresh token ger nya par fram till 7 dagar efter inloggningen, eftersom en refresh token från rotation får samma utgångstid som den den ersätter (#44). Klienten förnyar först när access token har gått ut (#114), så en stulen kopia som används upptäcks när den rätta klienten förnyar nästa gång: då är tokenen redan använd, och kedjan återkallas. Stängs fliken eller lämnas enheten utan att någon förnyar upptäcks stölden inte. Logga ut återkallar kedjan, också den stulna kopian, men stänger användaren bara fliken gäller den i upp till 7 dagar, se [Luckor i planen](#luckor-i-planen) | Konfidentialitet |
| Övriga hemligheter | Connection string i driften, deploy-token i GitHub Secrets | Connection string ger åtkomst till all data förbi API:ts kontroller. Deploy-token låter någon köra egen kod i driften | Konfidentialitet |
| Koden och leveranskedjan | GitHub-repot, GitHub Actions och paket från NuGet och npm | Det som ligger på `main` och klarar CI driftsätts automatiskt (#15). Den som kan ändra koden, ett paket eller ett workflow tar sig förbi alla skydd i koden | Riktighet |
| Appens tillgänglighet | API:t, databasen och den publika sidan | Personalen loggar under avgången, ofta med korta vändtider (antagande i personan Malin Lind). Går appen inte att nå, går loggningen tillbaka till lappar (KF-1) | Tillgänglighet |

Det här finns inte i appen och skyddas därför inte här: säkerhetsärenden (30 nov 9, 1 dec 8), bokningar och
passagerarnas konton (KF-5, 30 nov 8) och foton (4 dec 2). Fritexten kan ändå innehålla personuppgifter, till exempel
om någon skriver passagerarens namn när ett klagomål loggas (UC-1.A2, 1 dec 10). Eftersom inget raderas (KF-6) ligger
de kvar i arkivet, se [Luckor i planen](#luckor-i-planen).

## Bild av systemet

```mermaid
flowchart TB
    subgraph Z1["Opålitlig zon: användarnas webbläsare på internet"]
        PB["Webbläsare (inloggade användare)<br/>jobbtelefon eller dator"]
        PAB["Webbläsare (passagerare)<br/>publik sida, utan inloggning"]
    end
    subgraph Z2["Betrodd zon: driftmiljön"]
        FE["React-app<br/>byggda filer: HTML, JS och CSS"]
        API[".NET 10 Web API<br/>prövar token, roll och avgränsning"]
        subgraph Z3["Betrodd zon: databasen, nås bara av API:t"]
            DB[("Databas")]
        end
    end
    subgraph Z4["Betrodd zon: utvecklingen och leveranskedjan"]
        DEV["Utvecklaren<br/>enda med skrivrätt"]
        REPO["GitHub-repot, publikt<br/>main skyddad av ruleset"]
        GA["GitHub Actions<br/>CI och driftsättning"]
    end
    subgraph Z5["Opålitlig zon: tredje part"]
        EXT["NuGet, npm, actions<br/>och PR:er från forkar"]
    end

    FE -.->|"G-3: HTML, JS och CSS över HTTPS"| PB
    FE -.->|"G-3: samma filer, publika sidan"| PAB
    PB -.->|"G-1: e-post och lösenord, sedan JSON<br/>med Bearer-token. Tillbaka: tokens,<br/>DTO:er och ProblemDetails"| API
    PAB -.->|"G-2: GET publika avgångar utan token.<br/>Tillbaka: avgångar och meddelandetext"| API
    API -.->|"G-4: SQL med parametrar via EF Core.<br/>Tillbaka: rader, filtrerade i databasfrågan"| DB
    DEV -->|"commits och PR:er"| REPO
    REPO -->|"koden på PR:er och main"| GA
    EXT -.->|"G-5: paket enligt lock-filerna,<br/>actions och kod från PR:er"| GA
    GA -.->|"G-6: bygget av main efter grön CI,<br/>med deploy-token"| API
    GA -.->|"G-6: byggda filer och VITE_API_URL"| FE

    classDef grans stroke-dasharray: 6 4
    class Z1,Z2,Z3,Z4,Z5 grans
```

- Rutorna med streckad kant är förtroendezonerna. En streckad pil korsar en förtroendegräns och har ett id (G-1–G-6)
  som används i [Hot per gräns](#hot-per-gräns). En heldragen pil stannar inom en zon.
- G-3 och G-6 har två pilar var: samma flöde till två mottagare. De gås igenom tillsammans, och ett hot som bara
  gäller den ena pilen säger vilken, till exempel `VITE_API_URL` i G-6.
- Rutan React-app är de byggda filerna hos driftplattformen. När de har hämtats körs koden i webbläsaren, på den
  opålitliga sidan av gränsen. Därför fattar React-appen inga behörighetsbeslut, och det är API:t som nekar (#42,
  #43).
- De inloggade användarnas webbläsare är opålitlig. Att användaren är inloggad säger vem som skickar anropet, inte
  att innehållet går att lita på. Det enda i anropet som API:t litar på är tokenens signerade claims.

| Gräns | Pil | Varför det är en gräns |
|---|---|---|
| G-1 | Webbläsare (inloggad) → API | Allt i anropet kan vara ändrat av användaren: body, sökväg, query, headers och tokenens innehåll. Bara signaturen går att lita på |
| G-2 | Webbläsare (passagerare) → API | Vem som helst på internet kan anropa de öppna endpointerna, utan konto |
| G-3 | React-app → webbläsarna | Koden lämnar driftmiljön. I webbläsaren kan användaren läsa och ändra den |
| G-4 | API → databas | Databasen litar på den som har connection string. Det API:t skickar måste redan vara prövat |
| G-5 | Tredje part → GitHub Actions | Paket, actions och PR:er från forkar är kod som någon annan har skrivit, och den körs i CI |
| G-6 | GitHub Actions → API och React-app | Det som driftsätts körs med appens hemligheter och når all data |

## Hot per gräns

Varje pil som korsar en gräns gås igenom kategori för kategori enligt STRIDE: Spoofing (någon utger sig för att vara
någon annan), Tampering (data eller kod ändras), Repudiation (någon kan förneka vad hen gjorde), Information
disclosure (data läcker), Denial of service (tjänsten överbelastas) och Elevation of privilege (någon får mer
behörighet än rollen har). Kolumnen Prövas av anger missbruksberättelsen, acceptanskriteriet eller issuet som visar
att skyddet fungerar. "Accepterad risk" betyder att det som är kvar är medvetet valt, motiverat och godtaget.

### G-1 Webbläsare (inloggad) → API

Över gränsen går e-post och lösenord vid inloggningen, access token i `Authorization`, request-DTO:er, id i sökvägen
och filter i query. Tillbaka går tokens, DTO:er och ProblemDetails.

| STRIDE | Hot | Skydd | Prövas av |
|---|---|---|---|
| Spoofing | Någon gissar lösenord, eller provar lösenord som läckt från andra tjänster, mot `POST /api/auth/login` och loggar in som skiftledare. I den driftsatta demon står testkontonas påhittade lösenord i README (#41, #20). Någon använder en stulen token. En annan webbplats får en inloggad användares webbläsare att skicka ett anrop (CSRF) | Identity hashar lösenorden, kräver minst 12 tecken och låser kontot efter fem fel. Inloggningarna för en e-post prövas en i taget, och ett försök som kommer medan en annan inloggning för samma e-post pågår avvisas med samma 401 utan att räknas, så högst fem lösenord prövas innan kontot låses, hur försöken än kommer (#41). Taket `auth` ger 429 när en klient har gjort fem anrop i samma fönster på en minut mot login, refresh och logout tillsammans, och ett anrop över taket prövar inget lösenord (#45). Fel e-post och fel lösenord ger samma 401 (#41). Access token gäller 15 minuter och hålls i minnet (#41, #43). En refresh token roteras vid varje användning, och en återanvänd token återkallar hela kedjan (#44). Rotationen och återkallelsen av en kedja går en i taget med ett lås för kedjan, så en utloggning eller en upptäckt återanvändning når också en token som en samtidig rotation utfärdar (#44). Access token skickas i en header, och refresh token ligger i bodyn och inte i en cookie, så CSRF fungerar inte (#44). Accepterad risk: två samtidiga förnyelser med samma token, eller ett nytt försök efter ett svar som gick förlorat, räknas som återanvändning och återkallar kedjan, så användaren loggar in igen. **Lucka, delvis stängd i #114:** klienten förnyar med refresh token när API:t svarar 401, så rotationen upptäcker en stulen refresh token som både tjuven och den rätta klienten använder: den som kommer andra gör att kedjan återkallas, och den rätta klienten hamnar i inloggningen. Det återstår att upptäckten bara sker när någon förnyar, så en tjuv som är ensam om kedjan, för att användaren har stängt fliken, upptäcks inte. Logga ut skickar refresh token till logout och återkallar kedjan, också en stulen kopia (#43), men stänger användaren bara fliken gäller kedjan i upp till 7 dagar. I planen gav varje byte en ny token som gällde 7 dagar, så kedjan kunde förnyas hur länge som helst. **Tillagt:** kedjan har en fast längsta livstid, 7 dagar från inloggningen, eftersom en refresh token från rotation får samma utgångstid som den den ersätter (#44). Accepterad risk i demon: lösenorden i README, eftersom all data är påhittad och #20 kräver ett testkonto per roll med påhittat lösenord i README (se Topp fem hot, plats 3) | MB-4.1. Testerna i #41, #44 och #45 |
| Tampering | Användaren ändrar ett claim i sin token, till exempel `role` eller `unit_id`, skickar en token som inte är en JWT, eller lägger till fält som `shipId`, `role` eller `status` i bodyn. Personal eller Skiftledare ändrar ett problem på en annan enhet genom att byta id i sökvägen, eller ändrar eller återöppnar ett stängt problem. En skiftledare ombord ändrar eller döljer ett meddelande på ett annat fartygs avgång | Tokenen är signerad med HS256. En ändrad, osignerad eller trasig token ger 401, aldrig 500 (#41, #42). `CreateProblemRequest` och `UpdateProblemRequest` saknar fält för roll, enhet, skapare, läge och tid. Läget ändras bara via stängningen, som kräver Skiftledare (#9, #42). Okända fält i JSON ignoreras (#9, #37). Servern validerar varje request (400), och en för stor body ger 413 (#37). Ett problem på en annan enhet, eller ett annat fartygs avgång, ger 404, och inget ändras (#33, #42). Skiftledaren ombord ändrar och döljer meddelanden bara på fartygets aktuella avgång (UC-5.A1, #9). Personal och Skiftledare ser bara öppna problem på sin enhet, så ett stängt problem ger 404 och går inte att ändra eller återöppna (UC-4.F1, #9). HTTPS hela vägen (#47) | MB-4.2, MB-2.3, MB-1.2. Stängda problem: testmatrisen i #42 |
| Repudiation | En skiftledare stänger eller ändrar ett problem fel och säger sedan att det inte var hen | Servern sätter `CreatedById`, `CreatedAt`, `ClosedById` och `ClosedAt` från `sub` och `TimeProvider`, och inget raderas (#9, KF-6). Varje skiftledare ombord får ändra eller dölja alla meddelanden på fartygets aktuella avgång, så ett avgångsmeddelande sparar också `ChangedById` och `ChangedAt` för den senaste ändringen eller döljningen (#9). **Lucka:** när ett problem rättas (`PUT /api/problems/{id}`) eller en ansvarig tilldelas sparas inte vem som gjorde det. En skiftledare kan sänka Hög till Låg utan spår, och då försvinner också markeringen (UC-2.A2). **Tillagt:** varje sådan ändring, och varje ändring eller döljning av ett avgångsmeddelande, loggas med vem (`sub`), vad och när, utan lösenord, tokens eller personuppgifter (#17) | MB-8.1, MB-8.2 (`AuditLogTests`, #17) |
| Information disclosure | Personal eller Skiftledare läser en annan enhets problem eller överlämningsanteckning genom att byta id i sökvägen eller ange `shipId` eller `terminalId` i query eller en header. Personal eller Skiftledare läser stängda problem. Felsvar, OpenAPI-dokumentet eller headers avslöjar mer än de ska. Inloggningen avslöjar vilka e-postadresser som finns. En passagerares namn skrivs i fritexten när ett klagomål loggas och ligger kvar i arkivet, eftersom inget raderas (UC-1.A2, KF-6) | Avgränsningen läses ur token och ligger i databasfrågan (#33, #42). Ett enskilt problem på en annan enhet ger 404, samma svar som när posten inte finns (MB-1.1, MB-1.2). Ett fartygs- eller terminal-id i URL:en eller query är bara ett filter för Ruttansvarig. För Personal och Skiftledare ignoreras det, liksom ett id i en header, och svaret är 200 med den egna enhetens data (MB-1.3, AK-1.2.3). Personal och Skiftledare ser bara öppna problem på sin enhet: ett stängt problem ger 404, och arkivet läses bara av Ruttansvarig (UC-4.A1, #9). Problemens id är `Guid` och går inte att räkna upp (#9). ProblemDetails utan stacktrace, och OpenAPI bara i Development (#37). DTO:erna saknar användar-id, e-post och lösenordshash, och tokenen saknar namn och e-post (#9, #41). Ingen `Server`-header (#17). Samma 401 och samma felmeddelande för fel e-post och fel lösenord (#41, #43). Svarstiden kan ändå skilja sig, eftersom Identity bara jämför lösenordet när e-posten finns och kontot inte är låst. **Tillagt:** varje 401 vid inloggningen jämför lösenordet mot en hash, en påhittad när e-posten saknas eller när försöket avvisas för att en annan inloggning för samma e-post pågår, och även när kontot är låst, så att svarstiden blir lika (#41). Accepterad risk (#41), uppmätt lokalt med en pool av anslutningar, i median jämfört med en okänd e-post: ett låst konto tar lika lång tid (ungefär +0,0 ms). Ett fel lösenord på ett konto som finns ger tre rundturer till databasen som en okänd e-post inte ger (Identity läser användaren två gånger när den validerar, och felet räknas med en UPDATE), ungefär +2,7 ms. Ett avvisat försök ger en rundtur mindre, ungefär −1,1 ms, men avvisas på samma sätt när e-posten inte finns, så det avslöjar bara att en annan inloggning för samma e-post pågår, inte om kontot finns. Spärren efter fem fel och taket per klient (#45) begränsar hur många svarstider någon hinner mäta. Förnyelsen ger samma 401 för en okänd, utgången, använd och återkallad refresh token, och utloggningen svarar 204 även för en okänd, så svaret avslöjar inte om tokenen finns (#44). Accepterad risk (#44), uppmätt lokalt med en pool av anslutningar, i median jämfört med en okänd token: vid förnyelsen tar en använd eller återkallad token ungefär +3,7 ms, eftersom rotationen prövar den och kedjan återkallas, och vid utloggningen tar en lagrad token ungefär +1,8 ms. Svarstiden kan alltså avslöja att en token finns, men värdet för en angripare är litet: 32 slumpade byte går inte att räkna upp, och den som prövar en lagrad token återkallar dess kedja, om den inte redan är återkallad. **Tillagt:** en kort hänvisning i formuläret om att inte skriva passagerarens namn (#8, V-3) | MB-1.1, MB-1.3, MB-7.1, MB-7.2, AK-1.2.3. Testet för hashen i #41 |
| Denial of service | Någon belastar inloggningen, skickar stora bodies eller låser medvetet skiftledarnas konton med fem fel lösenord var inför ett skiftbyte | Taket `auth`, fem anrop per klient i ett fast fönster på en minut, med 429 och `Retry-After` (#45), gränsen för body med 413 (#37) och `pageSize` högst 50 i arkivet (#9). `POST /api/auth/refresh` och `POST /api/auth/logout` går att anropa utan konto. **Tillagt:** taket `auth` gäller också dem (#45). `GET /health` lämnas utan tak, eftersom anropet är litet. Räknas taket gemensamt för alla kan en enda klient stänga inloggningen för hela personalen. **Tillagt:** taket räknas per klient (#45, se G-2). En inloggning håller en anslutning till databasen medan lösenordet jämförs, så många samtidiga inloggningar mot olika e-postadresser, också sådana som inte finns, kan ta slut på anslutningarna, vilket taket per klient (#45) begränsar. Ett anrop över taket stoppas före `AuthService` och tar ingen anslutning (#45). Ett försök som väntade på låset för sin e-post skulle också hålla en anslutning, så det väntar inte utan får 401 (#41). En förnyelse eller utloggning väntar däremot på kedjans lås och håller en anslutning medan den väntar, men den som håller låset hashar inget lösenord och är klar på några millisekunder. Bara den som har en token från kedjan kommer så långt, och en okänd token tar inget lås (#44). Lockout i Identity gäller en begränsad tid (standard 5 minuter), så kontot öppnas igen av sig självt. Accepterad risk: utlåsningen går inte att förhindra utan att skyddet mot gissning blir svagare, och att rätt lösenord får 401 medan en annan inloggning för samma e-post pågår går inte att förhindra utan att försöken väntar och håller anslutningar (#41). Accepterad risk (#45): fönstret är fast, så taket håller fem anrop per minut i genomsnitt. En klient som gör fem anrop sist i ett fönster och fem först i nästa hinner göra tio anrop på några sekunder och låsa två konton. Accepterad risk (#45): personal som delar en publik adress, till exempel alla telefoner på ett fartygs nät, delar också taket och kan få vänta en minut vid ett skiftbyte. Gränsen kan höjas med en miljövariabel utan ny kod. Accepterad risk (#45): taket räknas per adress, och varje IPv6-adress räknas för sig, så den som har ett helt IPv6-nät kan få ett nytt tak för varje adress och pröva ett lösenord mot många konton. Adresserna under onrender.com har i dag bara IPv4, eftersom de saknar AAAA-post, så risken godtas. Får appen IPv6 behöver beslutet prövas igen | MB-4.1, MB-6.1, MB-6.2, MB-6.3. Testerna i #45 |
| Elevation of privilege | Personal stänger ett problem, skriver överlämningen eller publicerar ett avgångsmeddelande. Skiftledaren i terminalen publicerar ett avgångsmeddelande (KF-7, KF-13). Ruttansvarig skriver något. Personal rättar en kollegas problem eller ett eget efter skiftets slut | Namngivna rollpolicyer ger 403 (#42). För avgångsmeddelanden krävs också `unit_type` = `Ship` i token. Det prövas innan någon data läses, så skiftledaren i terminalen får 403 även när terminalens id är samma som ett fartygs (#33, #9). Regeln för skaparen och skiftet prövas i servicen: ombord är skiftet en avgång, och det slutar när fartygets nästa avgång är aktiv. I terminalen är skiftet 8 timmar från att problemet skapades (KF-11; i terminalen antagande). Servicen räknar ut det med `TimeProvider` och de seedade avgångarna, och klienten kan inte skicka tiden, skiftet eller avgången (#9). En refresh token som skickas som Bearer-token ger 401 (#44) | MB-2.1, MB-2.2, MB-2.3, MB-4.2, AK-1.1.6, AK-1.3.2–AK-1.3.4, AK-3.2.2 |

### G-2 Webbläsare (passagerare) → API

Över gränsen går `GET /api/public/departures` och `GET /api/public/departures/{departureId}` utan token, och allt
annat en angripare lägger till: andra metoder, andra sökvägar och headers som `X-Forwarded-For`. Tillbaka går
avgångar och meddelandetext. Vem som helst på internet kan anropa, inte bara passagerare. Endpointerna hör till den
önskvärda publika sidan (US-3.4) och finns bara om den byggs.

| STRIDE | Hot | Skydd | Prövas av |
|---|---|---|---|
| Spoofing | Det finns ingen identitet att förfalska, eftersom alla får samma svar. Det som går att förfalska är var anropet kommer ifrån: en angripare skickar en ny `X-Forwarded-For` i varje anrop för att se ut som många klienter och komma runt taket | **Tillagt:** taket räknas per klient på den adress som plattformens proxy har lagt till. `UseForwardedHeaders` läser bara de adresser som plattformens proxyer lade till sist i headern, aldrig en `X-Forwarded-For` som klienten har skickat (#57, #45). Hos Render ligger Cloudflare framför Renders proxy, så de två sista adresserna kommer från plattformen (`ForwardedHeaders:ForwardLimit` 2, #45). Antalet bygger på en artikel och en kommentar med uppmätta headers, inte på Renders dokumentation (se [06 Teknisk plan](06-teknisk-plan.md#taket-för-antal-anrop)), och prövas därför i drift i #17. `ASPNETCORE_FORWARDEDHEADERS_ENABLED` får inte sättas, eftersom hosten då läser headern en gång före `Program.cs`, så att `Program.cs` läser klientens egen adress. API:t stoppar vid start om den är `true` (#45). **Lucka, hittad i #17 (F-5):** i drift räknades taken inte per klient med `X-Forwarded-For` och `ForwardLimit` 2. **Tillagt (#152):** i drift läses klientens adress från Cloudflares `CF-Connecting-IP`, som Cloudflare alltid skriver med en enda adress och skriver över om klienten har skickat den. En egen `X-Forwarded-For` läses då inte alls, varken för den publika sidan eller för inloggningen. Accepterad risk (#152): når någon API:t utan att gå genom Cloudflare kan klienten sätta `CF-Connecting-IP` själv och få ett nytt tak för varje anrop. Hos Render nås API:t bara genom Cloudflare | MB-3.3 (#68), MB-4.1. Testerna i #152. Testerna i #57 och #45. Mot den driftsatta appen i #17, åt båda hållen: anrop med en ny `X-Forwarded-For` i varje ger ändå 429 efter taket (`ForwardLimit` inte för högt), och en annan klient får samtidigt 401 och inte 429 (`ForwardLimit` inte för lågt). Den andra kontrollen bevisar bara något om båda klienterna går via samma Cloudflare-adress, så #17 jämför också adressen som API:t ser för ett anrop (`RemoteIpAddress`, till exempel i en tillfällig loggrad) med testarens publika adress |
| Tampering | En angripare ändrar avgångens id eller skickar skrivande anrop mot de publika sökvägarna. Ett skript som har sparats i ett avgångsmeddelande (G-1) skickas vidare till passagerarnas webbläsare | Bara `GET` finns på de publika sökvägarna, så ett skrivande anrop sparar inget och ger 401 enligt fallback-policyn. En avgång som inte finns ger 404, och ett id som inte är ett heltal ger 400 (#9). Meddelandet skickas som en JSON-sträng och visas som text, aldrig som HTML (#9, #39). `X-Content-Type-Options: nosniff` (#17). HTTPS (#47) | MB-5.1, MB-5.2, AK-3.4.3 |
| Repudiation | Läsningarna är anonyma, så det finns ingen handling att förneka här. Vem som publicerade ett meddelande hör till G-1 | `PassengerMessage.CreatedById` och `ChangedById` sparas, men den publika sidan visar inte vem som skrev eller ändrade (#9). Plattformens åtkomstlogg räcker för att se en överbelastning i efterhand | – |
| Information disclosure | Den publika sidan visar mer än den ska: dolda meddelanden, interna id:n, namn på personalen eller problem. Felsvar avslöjar tekniken | Egna DTO:er för den publika sidan med fartygets namn, tider och text i meddelanden som inte är dolda, utan id:n för meddelanden och utan uppgifter om personalen (#9). Den interna listan `GET /api/departures`, som även visar dolda meddelanden, kräver Skiftledare ombord (#9). ProblemDetails utan stacktrace (#37). Accepterad risk: avgångarnas id är heltal och går att räkna upp, men avgångar och publicerade meddelanden är publika ändå | AK-3.3.2 |
| Denial of service | Ett skript anropar de öppna endpointerna så ofta att API:t och databasen blir långsamma. De delas med personalen, så loggningen under avgången drabbas | Ett eget tak för de publika endpointerna med 429 och `Retry-After` (#57). Frågan är liten: dagens avgångar på en rutt (#9). Accepterad risk: ett tak per klient stoppar inte många klienter samtidigt. Ett sådant skydd kan bara driftplattformen ge, och det tas upp när plattformen väljs (#47). Accepterad risk (#57): passagerarna ombord delar troligen fartygets publika adress, så en enda passagerare eller ett skript på fartygets nät kan använda upp taket och stänga V-10 för alla ombord i upp till en minut. Gränsen kan höjas med `RateLimit__Public__PermitLimit` utan ny kod, och personalens inloggning har ett eget tak. Accepterad risk (#57): taket räknas per adress, och varje IPv6-adress räknas för sig, så den som har ett helt IPv6-nät kan få ett nytt tak för varje adress. Adresserna under onrender.com har i dag bara IPv4, eftersom de saknar AAAA-post, så risken godtas. Får appen IPv6 behöver beslutet prövas igen | MB-3.2 |
| Elevation of privilege | En oinloggad når en intern endpoint, till exempel för att en controller har fått `[AllowAnonymous]` av misstag | Fallback-policyn kräver inloggning för allt som inte uttryckligen är öppet, och ett test visar att bara de listade endpointerna går att anropa utan token (#42) | MB-3.1, AK-3.4.4 |

### G-3 React-app → webbläsarna

Över gränsen går HTML, JavaScript och CSS, byggda i GitHub Actions och hämtade över HTTPS. Samma filer går till
de inloggade användarna och till passagerarna. När koden körs i webbläsaren kan användaren läsa och ändra den.

| STRIDE | Hot | Skydd | Prövas av |
|---|---|---|---|
| Spoofing | En falsk sida som ser ut som appen lurar personalen att skriva in sitt lösenord | Appen har en egen adress över HTTPS (#47). Accepterad risk: personalen behöver känna igen adressen, och det går inte att lösa i koden | – |
| Tampering | Filerna ändras på vägen. En annan webbplats lägger appen i en `iframe` och lurar en skiftledare att klicka på Stäng (clickjacking). Ett skript som Personal har skrivit i ett problems plats eller beskrivning körs hos skiftledaren eller ruttansvarig när de läser det | HTTPS (#47). HSTS finns på API:t (#17). Filerna byggs bara i Actions från `main` (G-6). Vite paketerar skripten med appen, så inga skript behöver hämtas från andra servrar. React visar text som text, och appen använder inte `dangerouslySetInnerHTML` (#39). **Tillagt:** frontendens filer skickas med `Strict-Transport-Security`, `X-Frame-Options: DENY` och en Content-Security-Policy med `script-src 'self'` (#47) | MB-5.2. `<script>` i fritext i #17 |
| Repudiation | Det går inte att säga vilken version av appen som kördes när något hände | Varje driftsättning är en körning i Actions med commitens SHA (#15). Merge commits och rulesetet håller historiken intakt (#13) | – |
| Information disclosure | Allt i filerna är publikt: en hemlighet i en `VITE_`-variabel eller i koden går att läsa av vem som helst. En token i `localStorage` kan läsas av ett skript | Bara `VITE_API_URL` sätts, och den är publik (#47). Token hålls i minnet, inte i `localStorage` eller `sessionStorage` (#43). Secret scanning och push protection (#46). Repot är publikt, så källkoden är ingen hemlighet, och inget skydd får bygga på att den är det | MB-7.1, MB-7.2. Testet i #43 |
| Denial of service | Frontendens filer går inte att nå, och appen går inte att öppna | Frontendens filer hos driftplattformen (#47). Accepterad risk: inget eget skydd utöver plattformens | – |
| Elevation of privilege | Användaren ändrar koden i sin webbläsare, visar dolda knappar och anropar endpoints som rollen saknar | Dolda knappar är en bekvämlighet, inte ett skydd. API:t nekar (#42, #43) | MB-2.1, MB-2.2 |

### G-4 API → databas

Över gränsen går SQL från EF Core med parametrar, och connection string med användare och lösenord. Tillbaka går
rader. Databasen litar på allt som kommer med rätt connection string, så API:t måste ha prövat indata och avgränsning
innan frågan skickas.

| STRIDE | Hot | Skydd | Prövas av |
|---|---|---|---|
| Spoofing | Någon annan än API:t ansluter till databasen med en läckt connection string | Connection string bara som miljövariabel i driften (#47) och i user-secrets eller en `.env` som inte committas lokalt (#14, [README](../README.md#kvalitet-och-säkerhet)), aldrig i repot eller i en image (#14). Gitleaks på hela historiken (#41, #17). Push protection (#46) känner inte igen en PostgreSQL connection string, eftersom den inte hör till en viss tjänst och sådana mönster inte är påslagna i repot. **Tillagt:** databasen går bara att nå från API:t, inte från internet (#47) | gitleaks i #41 och #17 |
| Tampering | Indata från G-1 blir en del av SQL-texten (SQL-injektion), till exempel `' OR 1=1 --` i arkivets sökning. En ändring som skriver flera rader avbryts halvvägs | LINQ och parametrar, aldrig `FromSqlRaw` med värden från anropet (#37). En ändring sparas med ett `SaveChangesAsync` eller i en transaktion (#37). En check constraint kräver att precis ett av `ShipId` och `TerminalId` är satt (#9) | Injektion i sökningen i #17 |
| Repudiation | Någon ändrar data direkt i databasen, förbi API:t, och inget i appen visar det | Bara API:t har kontot, och data läggs in med migreringar och seed (#38), inte för hand. Accepterad risk: bara utvecklaren har åtkomst, och all data är påhittad | – |
| Information disclosure | En fråga saknar avgränsningsfiltret och hämtar en annan enhets rader, eller stängda problem till Personal och Skiftledare. En fråga jämför `unit_id` med fel kolumn, så att personal i en terminal får problemen på fartyget med samma id. En kopia av databasen läcker | Filtret ligger i databasfrågan, och ett test blir rött om det tas bort (#42). `unit_type` i token avgör om `ShipId` eller `TerminalId` jämförs med `unit_id`, eftersom fartyg och terminaler har var sin id-serie och samma id kan finnas i båda (#9). Avgångsmeddelanden kräver dessutom enhetstypen `Ship` innan någon data läses (#33). Lösenord sparas som hash (PBKDF2) och refresh tokens som SHA-256 (#41, #44), så en läckt databas ger inga lösenord och inga tokens som går att använda | MB-1.1, MB-1.2, MB-1.3 |
| Denial of service | Tunga frågor, som fritextsökning i arkivet över ett år eller topp fem, gör databasen långsam för alla | `pageSize` högst 50 (#9). `CancellationToken` avbryter frågan när anropet avbryts (#37). Arkivet och topp fem kräver Ruttansvarig, och datamängden är liten: 5–15 problem per avgång på en rutt (KF-9, KF-5). Därför behövs inget eget tak för sökningen nu (jämför #45). Prövas igen i #17 | – |
| Elevation of privilege | API:ts konto i databasen har fler rättigheter än det behöver, så ett fel i API:t kan ändra tabeller eller läsa allt | SQL-injektion stoppas med parametrar (Tampering ovan). **Tillagt:** om plattformen gör det enkelt har API:ts konto bara läs- och skrivrätt, och migreringarna körs med ett annat konto (#47). Annars är det en accepterad risk i version 1: körs migreringarna med appens konto (#14, #47), behöver kontot rätt att ändra tabeller | – |

### G-5 Tredje part → GitHub Actions

Över gränsen går paket från NuGet och npm enligt lock-filerna, actions från tredje part, PR:er från Dependabot och,
eftersom repot är publikt, PR:er från forkar. Koden körs i CI och, om den mergas, i driften.

| STRIDE | Hot | Skydd | Prövas av |
|---|---|---|---|
| Spoofing | Ett paket med ett namn som liknar ett känt paket, eller en ny version av ett känt paket från en kapad utgivare. En action vars tagg har flyttats till annan kod | Lock-filerna låser exakta versioner, och `npm ci` installerar bara det som står i dem (#13). Dependabot föreslår uppdateringar som PR:er som granskas (#46). GitHubs egna actions, som `actions/checkout` (#13). **Tillagt:** actions från tredje part låses till en commit-SHA i stället för en tagg (#13). Dependabot kan uppdatera dem | – |
| Tampering | En PR från en fork eller ett paket kör egen kod i CI. Ett branchnamn körs som kommando i ett workflow | CI har `permissions: contents: read` och inga hemligheter (#13). Användarstyrd input går via `env:`, aldrig direkt i `run:` (#13). Kod når `main` bara via PR med grön CI (#13). CodeQL, som också analyserar workflowerna (språket `actions`) och hittar till exempel indata från en PR som körs som kommando (#46). **Tillagt:** inget workflow använder `pull_request_target`, som körs med repots hemligheter även för en PR från en fork (#15) | – |
| Repudiation | Det går inte att se vem som ändrade ett workflow eller ett beroende | All ändring går via PR med merge commit, och force push och radering av `main` är blockerade (#13). En PR som ändrar `.github/` säger varför (#13) | – |
| Information disclosure | En action eller ett paket läser hemligheter och skickar ut dem, eller skriver dem i loggen | CI-jobben har inga hemligheter. Bara driftsättningen har deploy-token, och den körs bara för `main` (#15). Hemligheten går via `env:` och skrivs aldrig ut (#15). Secret scanning och push protection (#46) | – |
| Denial of service | Ett paket tas bort eller paketregistret ligger nere, så bygget stoppas | Utan grön CI ingen driftsättning (#15), så driften fortsätter med förra versionen. Accepterad risk | – |
| Elevation of privilege | Kod från en PR får skrivrätt i repot eller startar driftsättningen | `permissions: contents: read` (#13). Driftsättningen startar med `workflow_run` och körs bara för en push till `main` med grön CI och den commit som CI testade (#15). **Tillagt:** deploy-jobbet kontrollerar uttryckligen `github.event.workflow_run.event == 'push'` och `head_branch == 'main'`, eftersom `workflow_run` också startar efter CI på en PR från en fork och då körs med repots hemligheter (#15) | Körningarna i #15 |

### G-6 GitHub Actions → API och React-app

Över gränsen går bygget av `main` efter grön CI, till API:t och till frontendens filer, och deploy-token från GitHub
Secrets. I frontendens filer är `VITE_API_URL` inbyggd: adressen som appen skickar alla anrop till, även e-post och
lösenord (#47). Appens egna hemligheter går inte över gränsen: JWT-nyckeln och connection string ligger kvar i
driftmiljön (#15, #47).

| STRIDE | Hot | Skydd | Prövas av |
|---|---|---|---|
| Spoofing | Någon som har deploy-token, eller som tar över utvecklarens konto på GitHub eller hos driftplattformen, driftsätter egen kod | Deploy-token bara som GitHub Secret, eller OIDC utan långlivad token om plattformen stöder det (#15). **Tillagt:** tvåstegsverifiering på GitHub och hos driftplattformen (#47), och en deploy-token som bara gäller den här appen (#15) | – |
| Tampering | Kod som inte har klarat CI, eller en annan commit än den som testades, driftsätts. Bara frontendens pil: bygget får en annan `VITE_API_URL`, så att appen skickar e-post och lösenord till en annan server | Driftsättningen körs bara när CI är grön (`conclusion == 'success'`) och för den commit som CI testade (`head_sha`) (#15). `VITE_API_URL` sätts bara i driftsättningen från `main` och pekar på det driftsatta API:t (#15, #47), och en ändring når `main` bara via PR med grön CI (#13). CORS tillåter bara den egna frontendens origin (#37, #47), men skyddar inte mot en ändrad `VITE_API_URL`, eftersom det är den andra servern som avgör vad den tar emot | Körningarna i #15 |
| Repudiation | Det går inte att säga vem som driftsatte vad | Varje driftsättning är en körning i Actions med commit och PR (#15). En misslyckad driftsättning syns som en röd körning (#15) | – |
| Information disclosure | Deploy-token eller en av appens hemligheter hamnar i loggen eller i en image | Hemligheten går via `env:` och skrivs aldrig ut (#15). Inga hemligheter i `Dockerfile`, `docker-compose.yml` eller en image, och `.dockerignore` utesluter `.env` (#14). Appens hemligheter passerar inte Actions (#15, #47) | – |
| Denial of service | En trasig driftsättning tar ner appen | Bara grön CI driftsätts (#15). En felaktig version rättas med en ny PR till `main`, som driftsätts på samma sätt. Accepterad risk: appen kan vara nere tills dess | – |
| Elevation of privilege | Workflowet har fler rättigheter än driftsättningen behöver | `permissions: contents: read` och bara de extra behörigheter plattformen kräver, med en kommentar om varför (#15) | – |

### Luckor i planen

Genomgången hittade luckor som ingen issue täckte. Skydden mot dem är tillagda i issuet i kolumnen Infört i och märkta
**Tillagt** i tabellerna ovan.

| Lucka | Gräns | Skydd | Infört i |
|---|---|---|---|
| När ett problem rättas eller en ansvarig tilldelas sparas inte vem som gjorde det. Ett avgångsmeddelande sparar vem som ändrade eller dolde det senast (`ChangedById`, `ChangedAt`), men inte tidigare ändringar | G-1 Repudiation | Logga varje sådan ändring med vem (`sub`), vad och när, utan lösenord, tokens eller personuppgifter | #17, som också loggar försök att läsa annans data |
| En stulen refresh token kan förnyas hur länge som helst: varje byte ger 7 dagar till, och återanvändningen upptäcks bara när den rätta klienten förnyar, vilket den gör först när access token har gått ut (#44, #114) | G-1 Spoofing | En fast längsta livstid för hela kedjan (`FamilyId`): 7 dagar från inloggningen. Klienten förnyar vid 401 (#114), så en stulen kopia som används upptäcks vid nästa förnyelse. Logga ut återkallar kedjan, också en stulen kopia, men stänger användaren bara fliken gäller den i upp till 7 dagar | #44, och Logga ut i #43 |
| Taket för antal anrop kan räknas gemensamt för alla, eller på en adress som klienten själv sätter | G-1 och G-2, Denial of service och Spoofing | Räkna taket per klient, och låt `UseForwardedHeaders` bara lita på plattformens proxy. I drift läses `CF-Connecting-IP`, eftersom taken inte räknades per klient med `X-Forwarded-For` (F-5) | #45, #57. Prövat i drift i #17, lagat i #152 |
| Förnyelsen av token och utloggningen går att anropa utan konto men har inget tak | G-1 Denial of service | Ett tak med 429 och `Retry-After` även för `POST /api/auth/refresh` och `POST /api/auth/logout` | #45 |
| Svarstiden vid inloggningen kan avslöja om e-posten finns | G-1 Information disclosure | Jämför lösenordet mot en hash vid varje 401: en påhittad när e-posten saknas eller försöket avvisas, och även när kontot är låst. Accepterad risk, i median jämfört med en okänd e-post: ett fel lösenord ger tre rundturer till databasen till, ungefär +2,7 ms, ett låst konto ungefär +0,0 ms och ett avvisat försök ungefär −1,1 ms, lika för konton som finns och inte finns. Spärren och taket (#45) begränsar mätningarna | #41 |
| Ingen missbruksberättelse täcker att taket kringgås med en ny `X-Forwarded-For` i varje anrop | G-2 Spoofing och Denial of service | Kriteriet MB-3.3 i MB-3: API:t svarar ändå 429 när en klient byter `X-Forwarded-For` mellan anropen | #68 (MB-3.3), som #57 testar |
| Frontendens filer saknar säkerhetsheaders | G-3 Tampering | `Strict-Transport-Security`, `X-Frame-Options: DENY` och en Content-Security-Policy med `script-src 'self'` | #47 |
| Databasen kan gå att nå från internet | G-4 Spoofing | Databasen nås bara från API:t | #47 |
| API:ts konto i databasen kan ändra tabeller | G-4 Elevation of privilege | Ett konto med bara läs- och skrivrätt, om plattformen gör det enkelt | #47 |
| Actions från tredje part låses med en tagg | G-5 Spoofing | Lås dem till en commit-SHA | #13 |
| `workflow_run` startar också efter CI på en PR från en fork | G-5 Tampering och Elevation of privilege | Kontrollera `event == 'push'` och `head_branch == 'main'`, och använd aldrig `pull_request_target` | #15 |
| Kontona som kan merga och driftsätta | G-6 Spoofing | Tvåstegsverifiering på GitHub och hos driftplattformen. En deploy-token som bara gäller appen | #47 (tvåstegsverifiering), #15 (deploy-token) |
| Fritext kan innehålla personuppgifter om passagerare, och inget raderas | G-1 Information disclosure | En kort hänvisning i formuläret om att inte skriva passagerarens namn | #8 (V-3), som prototypen (#32) och frontenden (#39) följer |

## Topp fem hot

Hoten är valda bland dem ovan efter hur troliga och hur skadliga de är. Hur troligt gäller hur lätt det är att
försöka och hur många som kan, alltså det som skyddet måste stoppa. Skyddet står under varje hot. Hur skadligt beror
på vad det kostar kunden om det lyckas. Båda bedöms som Låg, Medel eller Hög. Topp fem visar därför vilka skydd som
måste fungera, och säkerhetsgenomgången (#17) prövar dem först.

| Plats | Hot | Gräns | Hur troligt | Hur skadligt | Missbruksberättelse |
|---|---|---|---|---|---|
| 1 | Läsa eller ändra en annan enhets problem genom att byta id | G-1 | Hög | Hög | MB-1 |
| 2 | Personal gör skiftledarens handlingar eller höjer sin roll | G-1, G-3 | Hög | Hög | MB-2, MB-4.2 |
| 3 | Någon tar över ett skiftledarkonto och når passagerarna | G-1, G-2 | Hög | Hög | MB-4.1 och MB-5, utom falsk text |
| 4 | En hemlighet läcker, främst signeringsnyckeln för JWT | Det publika repot, G-5, G-6, följder i G-1 | Medel | Hög, värst i modellen | Ingen, se motiveringen |
| 5 | De öppna endpointerna överbelastas | G-2, G-1 | Hög | Medel | MB-3.2, MB-3.3, MB-4.1 |

### 1. Läsa eller ändra en annan enhets problem genom att byta id

- **Hur troligt: Hög.** Alla med ett konto kan försöka, och det räcker att byta ett id i sökvägen eller lägga till
  `shipId` i query med webbläsarens utvecklarverktyg. Endpointerna står i den publika koden. Det är den vanligaste
  bristen i API:er (Broken Object Level Authorization, först i OWASP API Security Top 10 2023).
- **Hur skadligt: Hög.** Det bryter kundens grundregel att besättningen ser sitt fartyg och hamnpersonalen sin
  terminal (30 nov 3, 1 dec 1). Beskrivningarna säger var det finns brister, och ett problem som ändras på en annan
  enhet förstör den enhetens överlämning.
- **Skydd:** avgränsningen läses ur token och ligger i databasfrågan (#33, #42). Ett enskilt problem på en annan enhet
  ger 404, samma svar som när posten inte finns (MB-1.1, MB-1.2). Ett fartygs- eller terminal-id i URL:en eller query
  är bara ett filter för Ruttansvarig. För Personal och Skiftledare ignoreras det, liksom ett id i en header, och
  svaret är 200 med den egna enhetens data (MB-1.3, AK-1.2.3). Problemens id är `Guid` (#9). **Tillagt:**
  integrationstesterna blir röda om enheten eller läget tas bort ur databasfrågan, eller om en terminals id jämförs
  med fartygens, och [`scripts/sakerhetstest.ps1`](../scripts/sakerhetstest.ps1) kör samma anrop mot API:t, lokalt
  eller i driften ([sakerhet.md](sakerhet.md), #42).
- **Missbruksberättelse:** MB-1 täcker hotet: läsning (MB-1.1), ändring (MB-1.2) och en annan enhet i query eller
  header (MB-1.3). Stängning, överlämningsanteckningar och avgångsmeddelanden på en annan enhet har ingen egen rad i
  MB-1. De prövas per endpoint i testmatrisen i #42.

### 2. Personal gör skiftledarens handlingar eller höjer sin roll

- **Hur troligt: Hög.** Varje inloggad Personal kan försöka. Knapparna är dolda i appen, men koden körs i användarens
  webbläsare, och endpointerna står i den publika koden och i [06 Teknisk plan](06-teknisk-plan.md#api-endpoints).
- **Hur skadligt: Hög.** Ett problem som stängs av fel person försvinner från listan, och kunden vill just att inget
  olöst problem försvinner vid skiftbytet (KF-10). En falsk överlämningsanteckning styr nästa skift fel, och ett
  avgångsmeddelande når passagerarna.
- **Skydd:** namngivna rollpolicyer ger 403 (#42), och för avgångsmeddelanden krävs också `unit_type` = `Ship` i
  token, så skiftledaren i terminalen får 403 (#33). `CreateProblemRequest` och `UpdateProblemRequest` saknar fält för
  roll, enhet och läge, och läget ändras bara via stängningen, som kräver Skiftledare (#9, #42). Tokenen är signerad
  (#41). Regeln för skaparen och skiftet prövas i servicen, och klienten kan inte skicka tiden, skiftet eller avgången
  (#9).
- **Missbruksberättelse:** MB-2 täcker hotet: stänga och skriva överlämningen (MB-2.1), publicera avgångsmeddelanden,
  även som skiftledare i terminalen (MB-2.2; KF-7, KF-13), och extra fält i bodyn (MB-2.3). MB-4.2 täcker en ändrad
  roll i token. Att Personal rättar en kollegas problem eller ett eget efter skiftets slut täcks inte av MB-2. Det
  prövas med AK-1.3.2–AK-1.3.4 och i testmatrisen i #42.

### 3. Någon tar över ett skiftledarkonto och når passagerarna

- **Hur troligt: Hög.** Inloggningen går att nå från hela internet, och vem som helst kan prova lösenord med ett
  enkelt skript, även lösenord som har läckt från andra tjänster. E-postadresser är ofta lätta att gissa. I den
  driftsatta demon behövs ingen gissning: testkontonas påhittade lösenord står i README (#41, #20), så vem som helst
  kan logga in som skiftledare.
- **Hur skadligt: Hög.** Skiftledaren har flest rättigheter. Hen kan stänga alla öppna problem på enheten, skriva
  överlämningen och, ombord, publicera text som alla passagerare på avgången ser utan inloggning (KF-7, KF-13,
  1 dec 9). Ombord kan hen också ändra eller dölja alla meddelanden på fartygets aktuella avgång, även de som andra
  skiftledare har skrivit (UC-5.A1).
- **Skydd:** mot att kontot tas över: lösenord på minst 12 tecken och lockout efter fem fel (#41), taket för antal
  försök (#45) och en access token som gäller högst 15 minuter och hålls i minnet (#41, #43). En stulen refresh token
  kan däremot förnyas fram till 7 dagar efter inloggningen utan att det upptäcks (#44), se G-1 Spoofing. Logga ut
  återkallar kedjan, också en stulen kopia, men stänger användaren bara fliken gäller den i upp till 7 dagar (#43).
  Mot skadan: högst 200 tecken (30 nov 8, 4 dec 9), och texten visas som text så att ett skript inte körs och en länk
  inte blir klickbar (#39). Varje skiftledare ombord får ändra eller dölja alla meddelanden på fartygets aktuella avgång
  (UC-5.A1), så en annan skiftledare kan dölja ett falskt meddelande. `CreatedById` visar vem som skrev meddelandet
  och `ChangedById` vem som senast ändrade eller dolde det (#9). Accepterad risk i demon: skydden mot gissning hjälper
  inte när lösenorden står i README, men all data är påhittad och #20 kräver ett testkonto per roll med påhittat
  lösenord i README.
- **Missbruksberättelse:** MB-4.1 täcker gissningen av lösenord (429). MB-5 täcker ett skript i ett meddelande
  (MB-5.1, MB-5.2). Ingen berättelse täcker falsk text, till exempel en adress till en falsk sida, i ett meddelande
  från ett kapat konto, och ingen kan göra det: anropet har rätt token och rätt roll, så API:t har inget att neka.
  Skyddet är att begränsa skadan som ovan.

### 4. En hemlighet läcker, främst signeringsnyckeln för JWT

- **Hur troligt: Medel.** Det kräver först ett misstag av utvecklaren: en nyckel i `appsettings.json` eller i en
  commit. Det är ett vanligt misstag i nya projekt, och eftersom repot är publikt kan vem som helst som söker efter
  nycklar på GitHub sedan hitta nyckeln snabbt.
- **Hur skadligt: Hög, det värsta i modellen.** Med nyckeln kan vem som helst skapa en giltig token med vilken roll
  och enhet som helst, och hela behörighetsmatrisen faller. Med connection string når man databasen förbi API:t, och
  med deploy-token kan man köra egen kod i driften.
- **Skydd:** nyckeln ligger i user-secrets eller en `.env` som inte committas lokalt (#14) och som miljövariabel i
  driften, är minst 32 byte, och appen startar inte utan den (#41). Secret scanning och push protection (#46) känner
  bara igen hemligheter med kända format och stoppar inte en slumpad JWT-nyckel, så nyckeln söks med gitleaks på hela
  historiken (#41, #17). Deploy-token bara som GitHub Secret, och appens hemligheter passerar inte Actions (#15). En
  läckt nyckel byts, och då slutar alla tokens som är signerade med den gamla att gälla.
- **Missbruksberättelse:** ingen, och ingen kan täcka hotet. En token som är signerad med en läckt nyckel går inte att
  skilja från en äkta, så API:t har inget att neka. MB-4.2 täcker motsatsen: en token som ändras utan nyckeln. Skyddet
  ligger i hur nyckeln hanteras, och det prövas med gitleaks på hela historiken i stället för med ett test mot API:t.

### 5. De öppna endpointerna överbelastas

- **Hur troligt: Hög.** Inloggningen, förnyelsen av token, utloggningen, `/health` och den publika sidan går att
  anropa utan konto, och ett enkelt skript räcker.
- **Hur skadligt: Medel.** Ingen data läcker eller ändras. Men API:t och databasen delas mellan den publika sidan och
  personalen, och blir API:t långsamt under en avgång går loggningen tillbaka till lappar (KF-1).
- **Skydd:** tak med 429 och `Retry-After` för inloggningen (#45) och för den publika sidan (#57), gränsen för body
  (#37) och `pageSize` (#9). **Tillagt:** förnyelsen av token och utloggningen har samma tak som inloggningen, och
  taken räknas per klient (#45, #57). `GET /health` lämnas utan tak, eftersom anropet är litet.
- **Missbruksberättelse:** MB-4.1 (inloggningen) och MB-3.2 (den publika sidan) täcker hotet. Att taket kringgås med
  en ny `X-Forwarded-For` i varje anrop täcks av MB-3.3 (#68): API:t svarar ändå 429
  när en klient byter `X-Forwarded-For` mellan anropen. Att någon medvetet låser ett konto täcks inte, eftersom
  lockout är ett avvägt val: skyddet mot gissning väger tyngre än att ett konto är låst i några minuter.
