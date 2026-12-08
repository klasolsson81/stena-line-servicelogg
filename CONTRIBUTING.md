# Arbetsflöde

Så här planeras och levereras arbetet i repot. Planen finns i
[GitHub Project](https://github.com/users/klasolsson81/projects/3), och varje ändring går från issue till mergad PR.
Uppdraget och leveranserna beskrivs i [README](README.md).

## Innehåll

- [Från issue till main](#från-issue-till-main)
- [Issues](#issues)
- [GitHub Project](#github-project)
- [Definition of Done](#definition-of-done)
- [Konventioner](#konventioner)
- [Frontend](#frontend)
- [Sätta upp en ny dator](#sätta-upp-en-ny-dator)

## Från issue till main

```mermaid
flowchart LR
    Issue["Issue<br/>Backlog"] --> Ready["Redo att tas<br/>Ready"]
    Ready --> Branch["Branch från issuet<br/>In progress"]
    Branch --> PR["PR som stänger issuet<br/>In review"]
    PR --> CI["Gröna kontroller"]
    CI --> Merge["Merge commit till main<br/>Done"]
```

1. **Issue först.** Allt arbete börjar som en issue, skriven med någon av [mallarna](#issues). Issuet finns i
   GitHub Project med fälten ifyllda, och är det en del av en epic ligger det som sub-issue till epicen.
2. **En branch per issue**, skapad från issuet så att branchen och issuet hänger ihop i GitHub:

   ```bash
   gh issue develop <nr> --name <prefix>/<nr>-<kort-namn> --checkout
   ```

   Till exempel `gh issue develop 4 --name docs/4-kundfragor --checkout`. Kortet flyttas till In progress när
   arbetet börjar.
3. **Små commits** i formatet `<prefix>: <vad, på svenska>`, till exempel `docs: lägg till intressenter`.
4. **En PR per issue**, med `Closes #<nr>` i beskrivningen. [PR-mallen](.github/pull_request_template.md) har
   avsnitten Vad, Varför och Hur testat och en checklista. När PR:en är länkad till issuet flyttas kortet automatiskt
   till In review. En PR som bara gör en del av issuet har `Refs #<nr>` i stället. Kommer den från en branch som
   skapats med `gh issue develop`, blir den ändå kopplad till issuet under Development och stänger det vid merge, så
   kopplingen tas bort i PR:ens sidofält (Development) före merge.
5. **Merge commit**, inte squash, så att varje commit finns kvar i historiken. Det är där det syns att ett test var
   rött innan det blev grönt. Issuet stängs och kortet flyttas automatiskt till Done.

### Status i GitHub Project

| Status | Betyder | Flyttas |
|---|---|---|
| Backlog | Issuet finns men är inte redo att tas | Automatiskt när issuet läggs till i projektet |
| Ready | Issuet är beskrivet, och det som det beror på är klart | Manuellt |
| In progress | Arbete pågår på en branch | Manuellt, när arbetet börjar |
| In review | En PR är öppen | Automatiskt när PR:en länkas till issuet |
| Done | PR:en är mergad | Automatiskt vid merge |

Korten flyttas när arbetet sker, inte i efterhand, så att boardens historik visar hur arbetet faktiskt gick till.

### `main` och rulesetet

`main` är skyddad av ett ruleset: ändringar går bara via PR med merge commit, och force push och radering av
branchen är blockerade. CI ([`ci.yml`](.github/workflows/ci.yml)) körs på varje PR mot `main` och vid varje push
till `main`. På en PR kontrolleras backend och frontend när ändringen rör `backend/` respektive `frontend/`, sitt
eget workflow eller en fil de delar (`ci.yml`, `.editorconfig` och `.gitattributes`). Vid push till `main`
kontrolleras båda, så att den senaste körningen på `main` täcker hela trädet. Jobbet `ci-status` samlar resultatet,
och rulesetet kräver att `ci-status` är grön före merge.

Rulesetet kräver inget godkännande. Repot har en enda utvecklare och GitHub låter ingen godkänna sin egen PR, så
kravet skulle stoppa varje merge. I stället granskas varje PR före merge mot
[PR-mallen](.github/pull_request_template.md): Vad, Varför och Hur testat är ifyllda, varje punkt i checklistan är
avbockad eller förklarad, och `ci-status` är grön. En PR som ändrar `.github/` säger dessutom varför behörigheter,
triggers eller secrets ändras.

### Prefix

Samma prefix används i branchnamnet och i commit-meddelandet.

| Prefix | Används till |
|---|---|
| `docs` | Dokumentation och planering |
| `feat` | Ny funktion (user story) |
| `fix` | Buggfix eller säkerhetslagning |
| `test` | Tester |
| `chore` | Konfiguration, CI och beroenden |

## Issues

Mallarna finns i [`.github/ISSUE_TEMPLATE/`](.github/ISSUE_TEMPLATE/).

| Mall | Används till | Titel | Etikett | Avsnitt |
|---|---|---|---|---|
| [Epic](.github/ISSUE_TEMPLATE/epic.md) | Ett arbetsområde eller en produktförmåga, med delarna som sub-issues | `Epic: …` | – | Mål, Delar, Underlag och avgränsning, Klart när |
| [User story](.github/ISSUE_TEMPLATE/user-story.md) | En user story med acceptanskriterier | `US-x.y: …` | `story` | Story, Acceptanskriterier, Spårbarhet |
| [Missbruksberättelse](.github/ISSUE_TEMPLATE/missbruksberattelse.md) | Det en obehörig försöker göra och det som ska nekas | `MB-x: …` | `security` | Berättelse, Det här ska nekas, Spårbarhet |
| [Task](.github/ISSUE_TEMPLATE/task.md) | Dokumentation, design, setup och drift | – | – | Bakgrund, Nuläge, Leverans, Underlag och avgränsning, Klart när |

- **Titeln säger vad som ska vara uppnått** när issuet är klart, inte vad som ska göras. Till exempel *Kunden har
  fått frågor om användare, flöden och gränser*, inte *Skriv kundfrågor*.
- **Datum står i milestone och iteration**, aldrig i titeln.
- **Klart när** innehåller bara kriterier som går att kontrollera. På en task är sista raden
  `Mergad via PR med Closes #<nr>`. En epic är klar när alla delar är klara.
- **Beroenden** skrivs under *Underlag och avgränsning* som `Del av #<nr>`, `Beror på #<nr>` och
  `Underlag till #<nr>`. Det som ligger i andra issues står under *Ingår inte*, med nummer.
- **Stora issues delas** när delarna görs vid olika tillfällen, till exempel före och efter kundens svar.

### Etiketter

| Etikett | Används till |
|---|---|
| `story` | User stories |
| `security` | Missbruksberättelser och säkerhetsarbete |
| `use-case` | Use cases |
| `design` | Skisser, wireframes och prototyp |
| `docs` | Dokumentation |
| `bug` | Fel i något som redan är levererat |
| `frontend`, `backend`, `infra` | Vilken del av lösningen ändringen gäller |

## GitHub Project

| Fält | Värden |
|---|---|
| Status | Backlog, Ready, In progress, In review, Done |
| Priority | Must, Should, Could, Won't |
| Size | XS, S, M, L, XL |
| Typ | Epic, Story, Missbruksberättelse, Task, Design, Docs, Bug |
| Role | Personal, Skiftledare, Ruttansvarig, Passagerare |
| Iteration | Del A – v49 (30 nov–6 dec), Del B – v50 (7–13 dec) |

Fältet heter **Typ** eftersom `Type` är ett reserverat namn i GitHub Projects.

| Milestone | Förfaller | Innehåll |
|---|---|---|
| [Del A – Förstå kunden](https://github.com/klasolsson81/stena-line-servicelogg/milestone/1) | 6 dec | Förstudien |
| [Del B – Bygg och leverera](https://github.com/klasolsson81/stena-line-servicelogg/milestone/2) | 13 dec | Bygget och leveransen av version 1.0 |

| Vy | Visar |
|---|---|
| Board | Kolumner per Status |
| Epics | Tabell grupperad per epic med Priority, Size, Role och Iteration |
| Roadmap | Arbetet per iteration |
| Must | Bara Must-stories, per epic |

En skärmdump av varje vy sparas i [`docs/board/`](docs/board/) vid varje leverans
([#11](https://github.com/klasolsson81/stena-line-servicelogg/issues/11),
[#20](https://github.com/klasolsson81/stena-line-servicelogg/issues/20)).

## Definition of Done

Gäller varje issue:

- Det som står under *Klart när* är uppfyllt och avbockat.
- Status, Priority, Size, Typ och Iteration är ifyllda, Role där issuet gäller en användarroll, och milestone är
  satt.
- Mergad via PR med `Closes #<nr>`, med grön `ci-status`.
- Dokumentation som ändringen påverkar är uppdaterad, i `docs/` och README.
- Inga hemligheter och inga riktiga personuppgifter. All data är påhittad.
- AI-hjälp är loggad i [`docs/ai-logg.md`](docs/ai-logg.md).

Dessutom för kod, från byggfasen:

- Varje acceptanskriterium och missbruksberättelse som issuet gäller har ett test, märkt med
  `[Trait("Krav", "AK-x.y.z")]` eller `[Trait("Abuse", "MB-n.k")]`.
- Testet var rött innan det blev grönt, och det syns i commit-historiken.
- `dotnet format --verify-no-changes` och Prettier hittar inget att ändra.

## Konventioner

- Dokumentation, issues, commits och PR:er skrivs på svenska. Kod och identifierare skrivs på engelska.
- [`.editorconfig`](.editorconfig) sätter UTF-8, LF och två blanksteg (fyra i C#, med file-scoped namespaces).
  [`.gitattributes`](.gitattributes) normaliserar radslut till LF.
- Id-konventionerna (KF, E, US, AK, MB, UC, V, M) står i [README](README.md#spårbarhet).
- Säkerhetstester körs bara mot den egna appen, aldrig mot Stena Lines system.

## Frontend

Reglerna gäller allt i [`frontend/`](frontend/). Hur frontenden startas står i
[README](README.md#starta-frontenden-lokalt).

- **Alla anrop till API:t går via `apiFetch`** i `src/lib/apiClient.ts`. Adressen kommer från `VITE_API_URL`.
  Klienten avbryter ett anrop som inte svarar inom tidsgränsen, 15 sekunder om anropet inte anger en annan, och gör
  om ett felsvar till ett `ApiError` med ett begripligt meddelande och valideringsfelen per fält. Ett tomt svar, som
  204, ger `null`, så ett anrop som kan få ett tomt svar typas som `T | null`. ESLint stoppar `fetch`,
  `window.fetch` och `globalThis.fetch` utanför klienten.
- **Varje vy som hämtar data använder `QueryState`** i `src/components/QueryState.tsx`, ovanpå TanStack Query. Medan
  data laddas visas vyns egen skeleton, inte en spinner över hela sidan. Ett fel visas med ett begripligt meddelande
  och knappen Försök igen, och ett tomt resultat eller `null` visas som tomt, inte som ett fel. Medan Försök igen
  hämtar ligger felet kvar och fokus stannar på knappen.
- **Formulär validerar både i klienten och på servern.** Klienten har samma regler som request-DTO:n, så att
  användaren får besked direkt. Servern validerar ändå allt, och varje valideringsfel från API:t
  (`ApiError.fieldErrors`) visas vid sitt fält.
- **Text från API:t visas som text i React.** `dangerouslySetInnerHTML` används inte, så att en sparad `<script>`
  aldrig körs (MB-5.1, MB-5.2). ESLint stoppar det.
- **Utseende enligt riktning B Fält** ([#96](https://github.com/klasolsson81/stena-line-servicelogg/issues/96)).
  Färger, typsnittet Atkinson Hyperlegible Next, textstorlekar, rutnätet på 4 och 8 px och hörnradien kommer från
  tokens i `src/index.css`. Tailwinds standardvärden är borttagna, så bara tokens går att använda. Linjer används i
  stället för skuggor, och accentfärgen bara till primärknappen, länkar och valt läge.
- **Svårighetsgraden** visas alltid med komponenten `Severity`: färg, form och texten Hög, Medel eller Låg, aldrig
  bara färg. Hög är en triangel, Medel en romb och Låg en cirkel.
- **En primärknapp per vy.** I V-2 (Logga problem) och i formulärvyerna V-3, V-5 och V-6 ligger den i
  `BottomActions`, fast längst ner vid tummen i mobilen. Från md och uppåt står den i flödet. `BottomActions` ger
  innehållet en tom yta längst ner med dockans höjd (`--spacing-dock`) plus `env(safe-area-inset-bottom)`, och
  `scroll-padding-bottom` med samma höjd gör att ett fält med fokus aldrig hamnar bakom dockan.
- **Ikonerna** kommer från lucide-react, aldrig emojis. Radix-primitiver läggs till först när en story behöver en
  dialog, en meny eller ett val, och inget UI-kit används.
- **Tillgänglighet enligt WCAG 2.2 AA.** Synligt fokus, en etikett på varje fält och `role="alert"` eller
  `aria-live` för fel och bekräftelser. Rörelser tar 150–200 ms och respekterar `prefers-reduced-motion`.
- **Varje klickbart mål är minst 48 px högt** (`min-h-tap`), även länkar i toppraden som Logga ut och länken för att
  hoppa till innehållet. Undantaget är en länk mitt i en mening.
- **Fokusringen klipps aldrig.** En grupp med `overflow-hidden` klipper ringen på raderna inuti, så en radlänk i en
  sådan grupp, till exempel en problemrad, får klassen `outline-inset`, som lägger ringen innanför kanten.
- **Text som står efter varandra har ett riktigt avgränsartecken**, till exempel kategori och anmälare:
  `{category} <span aria-hidden="true">·</span> {reportedBy}`. Mellanslagen står utanför det dolda elementet,
  eftersom skärmläsaren annars läser *HyttMalin Lind*.
- **Tester** skrivs med Vitest och Testing Library mot mockade API-svar och ligger bredvid koden som
  `*.test.ts` eller `*.test.tsx`. Ett test som bevisar ett acceptanskriterium eller en missbruksberättelse börjar
  med id:t, till exempel `it('AK-1.1.4: sparar inte utan kategori', …)`, så att `npm test -- -t "AK-1.1.4"` kör
  testerna för ett krav.

## Sätta upp en ny dator

Kräver [Git](https://git-scm.com/) och [GitHub CLI](https://cli.github.com/). I byggfasen tillkommer .NET 10 SDK
och Node.js, och README:n beskriver då hur lösningen körs lokalt.

```bash
gh auth login --scopes project
gh repo clone klasolsson81/stena-line-servicelogg
cd stena-line-servicelogg
git config user.name "<namn>"
git config user.email "<e-post>"
```

Använd samma namn och e-post som på övriga datorer, så att alla commits kopplas till samma GitHub-konto. Scopet
`project` behövs för att läsa och ändra GitHub Project från terminalen.

### Ett arbetspass

```bash
git switch main
git pull
gh issue develop <nr> --name <prefix>/<nr>-<kort-namn> --checkout
# arbeta och committa
git push -u origin HEAD
gh pr create
```

När kontrollerna är gröna mergas PR:en med en merge commit, och branchen tas bort:

```bash
gh pr merge --merge --delete-branch
```

### Fortsätta på en befintlig branch

```bash
gh issue develop --list <nr>    # visar branchen som hör till issuet
git fetch
git switch <prefix>/<nr>-<kort-namn>
```
