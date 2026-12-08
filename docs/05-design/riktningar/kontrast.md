# Uppmätt kontrast per riktning

Genererad av [kontrast.py](kontrast.py) ur varje riktnings `tokens.css` med WCAG 2.2:s formel för kontrastförhållande. Krav: 4,5:1 för text och 3:1 för ikoner, fältkanter, fokusring och stor text. Kör om skriptet när en färg ändras.

- A Logg: alla par klarar kraven
- B Fält: alla par klarar kraven
- C Skylt: alla par klarar kraven

## A Logg

| Par | Förgrund | Bakgrund | Kontrast | Krav | Resultat |
|---|---|---|---:|---:|---|
| Brödtext | `--color-text` #172026 | `--color-bg` #ffffff | 16,52:1 | 4,5:1 | Klarar |
| Brödtext på yta | `--color-text` #172026 | `--color-surface` #f3f6f7 | 15,21:1 | 4,5:1 | Klarar |
| Sekundär text | `--color-text-muted` #56636b | `--color-bg` #ffffff | 6,19:1 | 4,5:1 | Klarar |
| Sekundär text på yta | `--color-text-muted` #56636b | `--color-surface` #f3f6f7 | 5,70:1 | 4,5:1 | Klarar |
| Länk | `--color-accent` #0b5c68 | `--color-bg` #ffffff | 7,65:1 | 4,5:1 | Klarar |
| Länk på yta | `--color-accent` #0b5c68 | `--color-surface` #f3f6f7 | 7,04:1 | 4,5:1 | Klarar |
| Text på primärknapp | `--color-on-accent` #ffffff | `--color-accent` #0b5c68 | 7,65:1 | 4,5:1 | Klarar |
| Vald kategori, text | `--color-accent-strong` #084852 | `--color-accent-subtle` #e6f1f2 | 8,85:1 | 4,5:1 | Klarar |
| Hög, text och ikon | `--color-high` #b3261e | `--color-bg` #ffffff | 6,54:1 | 4,5:1 | Klarar |
| Hög, text och ikon på yta | `--color-high` #b3261e | `--color-surface` #f3f6f7 | 6,02:1 | 4,5:1 | Klarar |
| Hög på tonad bakgrund | `--color-high` #b3261e | `--color-high-subtle` #fbeae8 | 5,61:1 | 4,5:1 | Klarar |
| Brödtext i rad som är öppen mer än ett skift | `--color-text` #172026 | `--color-high-subtle` #fbeae8 | 14,19:1 | 4,5:1 | Klarar |
| Sekundär text i rad som är öppen mer än ett skift | `--color-text-muted` #56636b | `--color-high-subtle` #fbeae8 | 5,32:1 | 4,5:1 | Klarar |
| Medel, text och ikon | `--color-medium` #8a5300 | `--color-bg` #ffffff | 6,33:1 | 4,5:1 | Klarar |
| Medel, text och ikon på yta | `--color-medium` #8a5300 | `--color-surface` #f3f6f7 | 5,83:1 | 4,5:1 | Klarar |
| Medel på tonad bakgrund | `--color-medium` #8a5300 | `--color-medium-subtle` #fcf1de | 5,66:1 | 4,5:1 | Klarar |
| Låg, text och ikon | `--color-low` #5b6670 | `--color-bg` #ffffff | 5,87:1 | 4,5:1 | Klarar |
| Låg, text och ikon på yta | `--color-low` #5b6670 | `--color-surface` #f3f6f7 | 5,40:1 | 4,5:1 | Klarar |
| Låg på tonad bakgrund | `--color-low` #5b6670 | `--color-low-subtle` #eef1f3 | 5,17:1 | 4,5:1 | Klarar |
| Fältkant och knappkant | `--color-line-strong` #7a8790 | `--color-bg` #ffffff | 3,69:1 | 3,0:1 | Klarar |
| Fältkant på yta | `--color-line-strong` #7a8790 | `--color-surface` #f3f6f7 | 3,39:1 | 3,0:1 | Klarar |
| Fokusring | `--color-focus` #0b5c68 | `--color-bg` #ffffff | 7,65:1 | 3,0:1 | Klarar |
| Fokusring på yta | `--color-focus` #0b5c68 | `--color-surface` #f3f6f7 | 7,04:1 | 3,0:1 | Klarar |
| Vald kategori, kant | `--color-accent` #0b5c68 | `--color-bg` #ffffff | 7,65:1 | 3,0:1 | Klarar |

## B Fält

| Par | Förgrund | Bakgrund | Kontrast | Krav | Resultat |
|---|---|---|---:|---:|---|
| Brödtext | `--color-text` #1c1e1a | `--color-bg` #f2f2ee | 14,97:1 | 4,5:1 | Klarar |
| Brödtext på yta | `--color-text` #1c1e1a | `--color-surface` #ffffff | 16,80:1 | 4,5:1 | Klarar |
| Sekundär text | `--color-text-muted` #565a50 | `--color-bg` #f2f2ee | 6,29:1 | 4,5:1 | Klarar |
| Sekundär text på yta | `--color-text-muted` #565a50 | `--color-surface` #ffffff | 7,06:1 | 4,5:1 | Klarar |
| Länk | `--color-accent` #4a5d16 | `--color-bg` #f2f2ee | 6,52:1 | 4,5:1 | Klarar |
| Länk på yta | `--color-accent` #4a5d16 | `--color-surface` #ffffff | 7,32:1 | 4,5:1 | Klarar |
| Text på primärknapp | `--color-on-accent` #ffffff | `--color-accent` #4a5d16 | 7,32:1 | 4,5:1 | Klarar |
| Vald kategori, text | `--color-accent-strong` #3a4a10 | `--color-accent-subtle` #eef1e0 | 8,44:1 | 4,5:1 | Klarar |
| Hög, text och ikon | `--color-high` #b3261e | `--color-bg` #f2f2ee | 5,82:1 | 4,5:1 | Klarar |
| Hög, text och ikon på yta | `--color-high` #b3261e | `--color-surface` #ffffff | 6,54:1 | 4,5:1 | Klarar |
| Hög på tonad bakgrund | `--color-high` #b3261e | `--color-high-subtle` #fbeae8 | 5,61:1 | 4,5:1 | Klarar |
| Brödtext i rad som är öppen mer än ett skift | `--color-text` #1c1e1a | `--color-high-subtle` #fbeae8 | 14,43:1 | 4,5:1 | Klarar |
| Sekundär text i rad som är öppen mer än ett skift | `--color-text-muted` #565a50 | `--color-high-subtle` #fbeae8 | 6,06:1 | 4,5:1 | Klarar |
| Medel, text och ikon | `--color-medium` #8a5300 | `--color-bg` #f2f2ee | 5,64:1 | 4,5:1 | Klarar |
| Medel, text och ikon på yta | `--color-medium` #8a5300 | `--color-surface` #ffffff | 6,33:1 | 4,5:1 | Klarar |
| Medel på tonad bakgrund | `--color-medium` #8a5300 | `--color-medium-subtle` #fcf1de | 5,66:1 | 4,5:1 | Klarar |
| Låg, text och ikon | `--color-low` #5e6358 | `--color-bg` #f2f2ee | 5,50:1 | 4,5:1 | Klarar |
| Låg, text och ikon på yta | `--color-low` #5e6358 | `--color-surface` #ffffff | 6,17:1 | 4,5:1 | Klarar |
| Låg på tonad bakgrund | `--color-low` #5e6358 | `--color-low-subtle` #efefea | 5,35:1 | 4,5:1 | Klarar |
| Vit text på Hög | `--color-on-severity` #ffffff | `--color-high` #b3261e | 6,54:1 | 4,5:1 | Klarar |
| Vit text på Medel | `--color-on-severity` #ffffff | `--color-medium` #8a5300 | 6,33:1 | 4,5:1 | Klarar |
| Vit text på Låg | `--color-on-severity` #ffffff | `--color-low` #5e6358 | 6,17:1 | 4,5:1 | Klarar |
| Fältkant och knappkant | `--color-line-strong` #7c7f74 | `--color-bg` #f2f2ee | 3,64:1 | 3,0:1 | Klarar |
| Fältkant på yta | `--color-line-strong` #7c7f74 | `--color-surface` #ffffff | 4,08:1 | 3,0:1 | Klarar |
| Fokusring | `--color-focus` #4a5d16 | `--color-bg` #f2f2ee | 6,52:1 | 3,0:1 | Klarar |
| Fokusring på yta | `--color-focus` #4a5d16 | `--color-surface` #ffffff | 7,32:1 | 3,0:1 | Klarar |
| Vald kategori, kant | `--color-accent` #4a5d16 | `--color-bg` #f2f2ee | 6,52:1 | 3,0:1 | Klarar |

## C Skylt

| Par | Förgrund | Bakgrund | Kontrast | Krav | Resultat |
|---|---|---|---:|---:|---|
| Brödtext | `--color-text` #1d2226 | `--color-bg` #ffffff | 16,04:1 | 4,5:1 | Klarar |
| Brödtext på yta | `--color-text` #1d2226 | `--color-surface` #f4f5f5 | 14,69:1 | 4,5:1 | Klarar |
| Sekundär text | `--color-text-muted` #575f66 | `--color-bg` #ffffff | 6,49:1 | 4,5:1 | Klarar |
| Sekundär text på yta | `--color-text-muted` #575f66 | `--color-surface` #f4f5f5 | 5,95:1 | 4,5:1 | Klarar |
| Länk | `--color-accent` #0e6b3b | `--color-bg` #ffffff | 6,59:1 | 4,5:1 | Klarar |
| Länk på yta | `--color-accent` #0e6b3b | `--color-surface` #f4f5f5 | 6,04:1 | 4,5:1 | Klarar |
| Text på primärknapp | `--color-on-accent` #ffffff | `--color-accent` #0e6b3b | 6,59:1 | 4,5:1 | Klarar |
| Vald kategori, text | `--color-accent-strong` #0a5530 | `--color-accent-subtle` #e5f2ea | 7,74:1 | 4,5:1 | Klarar |
| Hög, text och ikon | `--color-high` #b3261e | `--color-bg` #ffffff | 6,54:1 | 4,5:1 | Klarar |
| Hög, text och ikon på yta | `--color-high` #b3261e | `--color-surface` #f4f5f5 | 5,98:1 | 4,5:1 | Klarar |
| Hög på tonad bakgrund | `--color-high` #b3261e | `--color-high-subtle` #fbeae8 | 5,61:1 | 4,5:1 | Klarar |
| Brödtext i rad som är öppen mer än ett skift | `--color-text` #1d2226 | `--color-high-subtle` #fbeae8 | 13,78:1 | 4,5:1 | Klarar |
| Sekundär text i rad som är öppen mer än ett skift | `--color-text-muted` #575f66 | `--color-high-subtle` #fbeae8 | 5,58:1 | 4,5:1 | Klarar |
| Medel, text och ikon | `--color-medium` #8a5300 | `--color-bg` #ffffff | 6,33:1 | 4,5:1 | Klarar |
| Medel, text och ikon på yta | `--color-medium` #8a5300 | `--color-surface` #f4f5f5 | 5,79:1 | 4,5:1 | Klarar |
| Medel på tonad bakgrund | `--color-medium` #8a5300 | `--color-medium-subtle` #fcf1de | 5,66:1 | 4,5:1 | Klarar |
| Låg, text och ikon | `--color-low` #5b6670 | `--color-bg` #ffffff | 5,87:1 | 4,5:1 | Klarar |
| Låg, text och ikon på yta | `--color-low` #5b6670 | `--color-surface` #f4f5f5 | 5,37:1 | 4,5:1 | Klarar |
| Låg på tonad bakgrund | `--color-low` #5b6670 | `--color-low-subtle` #eef1f3 | 5,17:1 | 4,5:1 | Klarar |
| Vit text på Hög | `--color-on-severity` #ffffff | `--color-high` #b3261e | 6,54:1 | 4,5:1 | Klarar |
| Vit text på Medel | `--color-on-severity` #ffffff | `--color-medium` #8a5300 | 6,33:1 | 4,5:1 | Klarar |
| Vit text på Låg | `--color-on-severity` #ffffff | `--color-low` #5b6670 | 5,87:1 | 4,5:1 | Klarar |
| Text på grafitbandet | `--color-on-band` #ffffff | `--color-band` #23282c | 14,88:1 | 4,5:1 | Klarar |
| Sekundär text på grafitbandet | `--color-on-band-muted` #c9d0d5 | `--color-band` #23282c | 9,54:1 | 4,5:1 | Klarar |
| Fältkant och knappkant | `--color-line-strong` #7d868d | `--color-bg` #ffffff | 3,71:1 | 3,0:1 | Klarar |
| Fältkant på yta | `--color-line-strong` #7d868d | `--color-surface` #f4f5f5 | 3,39:1 | 3,0:1 | Klarar |
| Fokusring | `--color-focus` #0e6b3b | `--color-bg` #ffffff | 6,59:1 | 3,0:1 | Klarar |
| Fokusring på yta | `--color-focus` #0e6b3b | `--color-surface` #f4f5f5 | 6,04:1 | 3,0:1 | Klarar |
| Vald kategori, kant | `--color-accent` #0e6b3b | `--color-bg` #ffffff | 6,59:1 | 3,0:1 | Klarar |
| Fokusring på grafitbandet | `--color-focus-on-band` #ffffff | `--color-band` #23282c | 14,88:1 | 3,0:1 | Klarar |
