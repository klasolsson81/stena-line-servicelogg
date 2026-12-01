---
name: Missbruksberättelse
about: Vad någon obehörig försöker göra och vad som ska nekas
title: "MB-x: "
labels: security
---

## Berättelse

Som <angripare eller obehörig roll> vill jag <missbruk> så att <skada>.

**STRIDE:** <kategori>

## Det här ska nekas

<!-- Varje kriterium anger det exakta svaret. Antingen en statuskod: 401, 403 eller 404 enligt behörighetsmatrisen
(annans data ger 404, inte 403), 429 för tak för antal försök, eller 400, 413 eller 415 för indata som avvisas.
Eller, när anropet lyckas, vad som inte får hända. Använd den rad som passar och ta bort den andra. -->

- [ ] MB-x.1 Givet <läge>, när <försök>, så svarar API:t <statuskod> och <ingen data visas eller ändras>.
- [ ] MB-x.2 Givet <läge>, när <försök>, så lyckas anropet, men <det som inte får hända, t.ex. att ett extra fält för roll används> händer inte.

## Spårbarhet

- Use case: [UC-x](https://github.com/klasolsson81/stena-line-servicelogg/blob/main/docs/03-use-cases.md)
- Behörighetsmatris: [06 Teknisk plan](https://github.com/klasolsson81/stena-line-servicelogg/blob/main/docs/06-teknisk-plan.md#behörighetsmatris)
