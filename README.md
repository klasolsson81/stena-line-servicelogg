# Servicelogg per avgång

Ett enkelt sätt att logga serviceproblem per avgång, lämna över dem mellan skift och se vad som återkommer.

> Fiktivt case i kursen OOP avancerad (NBI/Handelsakademin), inspirerat av Stena Line och byggt på offentlig
> information. Stena Line har inte beställt något, och caset påstår inte att företaget har just det här problemet.
> Ingen logotyp används och all data är påhittad.

## Länkar

| Del | Innehåll |
|---|---|
| [GitHub Project](https://github.com/users/klasolsson81/projects/3) | Board, Epics, Roadmap och Must |
| [Klickbar prototyp](docs/05-design/README.md#klickbar-prototyp) | Huvudflödet för varje roll |
| [01 Företaget](docs/01-foretaget.md) | Företaget, källor, intressenter, personas, problemet och scope |
| [02 Kundfrågor](docs/02-kundfragor.md) | Frågor, svar och vad svaren ändrade |
| [03 Use cases](docs/03-use-cases.md) | Use case-diagram och use cases |
| [04 User stories](docs/04-user-stories.md) | User stories, MoSCoW, missbruksberättelser och spårbarhet |
| [05 Design](docs/05-design/README.md) | Skisser, wireframes och prototyp |
| [06 Teknisk plan](docs/06-teknisk-plan.md) | Domänmodell, arkitektur, endpoints, behörighetsmatris och mätvärden |
| [AI-logg](docs/ai-logg.md) | Vad AI användes till och vad jag ändrade |
| [Board](docs/board/) | Skärmdumpar av varje vy vid varje inlämning |

## Tidslinje

| Datum | Vad |
|---|---|
| Mån 30 nov | Företag valt. Repo och GitHub Project på plats. |
| Ons 2 dec 23:59 | Sista dag för kundfrågor |
| Tor 3 dec | Kunden svarar |
| Fre 4 dec | Frågestund med följdfrågor |
| Sön 6 dec 23:59 | Inlämning Del A: Förstå kunden |
| Mån 7 dec | Besked på Del A |
| Sön 13 dec 23:59 | Inlämning Del B: Bygg och leverera (tagg `v1.0`) |

## Arbetssätt

1. **Issue först.** Allt arbete börjar som en issue i GitHub Project och hamnar automatiskt i Backlog.
2. **En branch per issue**, skapad med `gh issue develop`. Kortet flyttas till In progress.
3. **Små commits:** `<prefix>: <vad, på svenska>`, t.ex. `docs: lägg till personas`.
4. **En PR per issue** med `Closes #<nr>`. Kortet flyttas automatiskt till In review.
5. **Merge** med merge commit, så att varje commit syns i historiken. Kortet hamnar automatiskt i Done.

`main` är skyddad med ett ruleset: allt går via PR, och force push och radering är blockerade.

| Prefix | Till |
|---|---|
| `docs` | Dokumentation och planering |
| `feat` | Ny funktion (user story) |
| `fix` | Buggfix eller säkerhetslagning |
| `test` | Tester |
| `chore` | Konfiguration, CI och beroenden |

### GitHub Project

| Fält | Värden |
|---|---|
| Status | Backlog, Ready, In progress, In review, Done |
| Priority | Must, Should, Could, Won't |
| Size | XS, S, M, L, XL |
| Typ | Epic, Story, Missbruksberättelse, Task, Design, Docs, Bug |
| Role | Användarrollen som storyn gäller |
| Iteration | Del A – v49, Del B – v50 |

Fältet heter **Typ** eftersom `Type` är ett reserverat namn i GitHub Projects.

### Id:n och spårbarhet

| Id | Vad | Exempel |
|---|---|---|
| `KF-n` | Kundfråga | KF-3 |
| `E<n>` | Epic | E2 |
| `US-<epic>.<n>` | User story | US-2.3 |
| `AK-<epic>.<n>.<k>` | Acceptanskriterium, blir `[Trait("Krav", "AK-2.3.1")]` | AK-2.3.1 |
| `MB-<n>` / `MB-<n>.<k>` | Missbruksberättelse och dess kriterium, blir `[Trait("Abuse", "MB-1.1")]` | MB-1.1 |
| `UC-<n>` | Use case | UC-2 |
| `V-<n>` | Vy i prototyp och wireframe | V-3 |
| `M-<n>` | Mätvärde | M-1 |

Varje user story går att spåra till ett use case, en vy i prototypen och en issue
([spårbarhetstabellen](docs/04-user-stories.md#spårbarhet)).

## Fortsätt på en annan dator

Kräver [Git](https://git-scm.com/) och [GitHub CLI](https://cli.github.com/). Första gången:

```bash
gh auth login --scopes project
gh repo clone klasolsson81/stena-line-servicelogg
cd stena-line-servicelogg
git config user.name   # samma namn och e-post som på den andra datorn
git config user.email
```

Varje gång:

```bash
git switch main
git pull
gh issue develop <nr> --name <prefix>/<nr>-<kort-namn> --checkout
```

Ta nästa kort från Ready på boarden. När du är klar:

```bash
git push -u origin HEAD
gh pr create
```

## Teknik (planerad för Del B)

| Del | Teknik |
|---|---|
| Backend | .NET 10 Web API med lager, DTO:er, validering och felhantering |
| Databas | EF Core med migreringar och påhittad testdata |
| Frontend | React, Vite och TypeScript |
| Inloggning | ASP.NET Core Identity, JWT och roller |
| Tester | xUnit, enhetstester och integrationstester med WebApplicationFactory |
| CI/CD | GitHub Actions |
| Drift | Docker och docker compose |

## Del B

Läggs till under vecka 50:

- Kör lokalt
- Testkonton per roll (påhittade lösenord)
- Länk till den driftsatta appen
- Mätvärdena, uppmätta på riktigt
- Säkerhetsgenomgång (`docs/sakerhet.md`) och reflektion (`docs/reflektion.md`)
- Demovideo
