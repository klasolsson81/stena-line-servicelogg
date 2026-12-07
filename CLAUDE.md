# CLAUDE.md

Inlämningsuppgift 1 i kursen OOP avancerad (NBI/Handelsakademin): fiktivt case inspirerat av Stena Line,
"logg för serviceproblem per avgång". Läraren Nemanja spelar kunden och följer all aktivitet på GitHub.
Läs [README](README.md) för länkar, tidslinje, arbetssätt och id-konventioner.

## Spelregler

- Analysen av kunden och kundfrågorna är Klas eget arbete. Claude får strukturera, granska och ställa motfrågor, men
  skriver inte innehållet.
- Allt annat, som kod, tester, workflows och dokumentation, får Claude skriva på Klas begäran. Klas granskar det i
  PR:en och ska kunna förklara allt som lämnas in, eftersom Inlämningsuppgift 3 är en kodintervju.
- All AI-hjälp loggas i `docs/ai-logg.md`: vad den användes till och vad som ändrades.
- Ingen logotyp, bara påhittad data (inga riktiga personer, adresser eller personnummer).
- Testa aldrig Stena Lines riktiga system, sidor eller appar. Säkerhetstester bara mot vår egen app.

## Kod och dokumentation

- Dokumentation på svenska, kod och identifierare på engelska.
- Clean Code. Kommentarer bara när koden inte kan säga det själv. Ingen överdesign: enklaste lösningen som
  uppfyller kraven.
- Del B: .NET 10 Web API (controllers → services → repositories → EF Core), DTO:er och validering, ProblemDetails,
  `TimeProvider` i stället för `DateTime.Now`, React + Vite + TypeScript.
- Säkerhet: fallback-policy som kräver inloggning, roll och dataavgränsning (enligt behörighetsmatrisen) kommer från
  token (aldrig från anropet), annans data ger 404, request-DTO:er utan fält som klienten inte får sätta, hemligheter
  i user-secrets.
- Tester: `[Trait("Krav", "AK-x.y.z")]` för acceptanskriterier och `[Trait("Abuse", "MB-n.k")]` för
  missbruksberättelser. Testet ska ha varit rött innan det blev grönt.

## Arbetsflöde

- Issue → `gh issue develop <nr> --name <prefix>/<nr>-<kort-namn> --checkout` → commits `<prefix>: <svenska>` →
  PR med `Closes #<nr>` → merge commit. Aldrig direkt till `main` (ruleset).
- Flytta korten när arbetet sker, inte i efterhand. Boardens historik bedöms.
- GitHub Project 3: fältet heter `Typ` (inte `Type`, reserverat namn). Status-värden: Backlog, Ready, In progress,
  In review, Done.
