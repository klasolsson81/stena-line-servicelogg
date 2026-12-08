"""Measures the WCAG contrast of the colour pairs in each direction's tokens.css and writes kontrast.md.

Run from the repository root: python docs/05-design/riktningar/kontrast.py
"""

import re
import sys
from pathlib import Path

ROOT = Path(__file__).parent
DIRECTIONS = [("a-logg", "A Logg"), ("b-falt", "B Fält"), ("c-skylt", "C Skylt")]
TEXT, NON_TEXT = 4.5, 3.0

# (label, foreground, background, required ratio). A pair whose token a direction lacks is skipped.
PAIRS = [
    ("Brödtext", "text", "bg", TEXT),
    ("Brödtext på yta", "text", "surface", TEXT),
    ("Sekundär text", "text-muted", "bg", TEXT),
    ("Sekundär text på yta", "text-muted", "surface", TEXT),
    ("Länk", "accent", "bg", TEXT),
    ("Länk på yta", "accent", "surface", TEXT),
    ("Text på primärknapp", "on-accent", "accent", TEXT),
    ("Vald kategori, text", "accent-strong", "accent-subtle", TEXT),
    ("Hög, text och ikon", "high", "bg", TEXT),
    ("Hög, text och ikon på yta", "high", "surface", TEXT),
    ("Hög på tonad bakgrund", "high", "high-subtle", TEXT),
    ("Brödtext i rad som är öppen mer än ett skift", "text", "high-subtle", TEXT),
    ("Sekundär text i rad som är öppen mer än ett skift", "text-muted", "high-subtle", TEXT),
    ("Medel, text och ikon", "medium", "bg", TEXT),
    ("Medel, text och ikon på yta", "medium", "surface", TEXT),
    ("Medel på tonad bakgrund", "medium", "medium-subtle", TEXT),
    ("Låg, text och ikon", "low", "bg", TEXT),
    ("Låg, text och ikon på yta", "low", "surface", TEXT),
    ("Låg på tonad bakgrund", "low", "low-subtle", TEXT),
    ("Vit text på Hög", "on-severity", "high", TEXT),
    ("Vit text på Medel", "on-severity", "medium", TEXT),
    ("Vit text på Låg", "on-severity", "low", TEXT),
    ("Text på grafitbandet", "on-band", "band", TEXT),
    ("Sekundär text på grafitbandet", "on-band-muted", "band", TEXT),
    ("Fältkant och knappkant", "line-strong", "bg", NON_TEXT),
    ("Fältkant på yta", "line-strong", "surface", NON_TEXT),
    ("Fokusring", "focus", "bg", NON_TEXT),
    ("Fokusring på yta", "focus", "surface", NON_TEXT),
    ("Vald kategori, kant", "accent", "bg", NON_TEXT),
    ("Fokusring på grafitbandet", "focus-on-band", "band", NON_TEXT),
]


def read_colors(tokens_css: Path) -> dict[str, str]:
    text = tokens_css.read_text(encoding="utf-8")
    return dict(re.findall(r"--color-([a-z-]+):\s*(#[0-9a-fA-F]{6})", text))


def relative_luminance(hex_color: str) -> float:
    channels = [int(hex_color[i:i + 2], 16) / 255 for i in (1, 3, 5)]
    linear = [c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in channels]
    return 0.2126 * linear[0] + 0.7152 * linear[1] + 0.0722 * linear[2]


def contrast(foreground: str, background: str) -> float:
    lighter, darker = sorted((relative_luminance(foreground), relative_luminance(background)), reverse=True)
    return (lighter + 0.05) / (darker + 0.05)


def swedish(number: float, decimals: int = 2) -> str:
    return f"{number:.{decimals}f}".replace(".", ",")


def table_for(folder: str, name: str) -> tuple[str, bool]:
    colors = read_colors(ROOT / folder / "tokens.css")
    rows = [f"## {name}", "", "| Par | Förgrund | Bakgrund | Kontrast | Krav | Resultat |", "|---|---|---|---:|---:|---|"]
    all_pass = True
    for label, fg, bg, required in PAIRS:
        if fg not in colors or bg not in colors:
            continue
        ratio = contrast(colors[fg], colors[bg])
        passed = ratio >= required
        all_pass &= passed
        rows.append(
            f"| {label} | `--color-{fg}` {colors[fg]} | `--color-{bg}` {colors[bg]} "
            f"| {swedish(ratio)}:1 | {swedish(required, 1)}:1 | {'Klarar' if passed else 'Klarar inte'} |"
        )
    return "\n".join(rows), all_pass


def main() -> None:
    sys.stdout.reconfigure(encoding="utf-8")
    sections, results = [], []
    for folder, name in DIRECTIONS:
        section, all_pass = table_for(folder, name)
        sections.append(section)
        results.append(f"{name}: {'alla par klarar kraven' if all_pass else 'minst ett par klarar inte kravet'}")
    header = (
        "# Uppmätt kontrast per riktning\n\n"
        "Genererad av [kontrast.py](kontrast.py) ur varje riktnings `tokens.css` med WCAG 2.2:s formel för "
        "kontrastförhållande. Krav: 4,5:1 för text och 3:1 för ikoner, fältkanter, fokusring och stor text. "
        "Kör om skriptet när en färg ändras.\n\n"
        + "\n".join(f"- {line}" for line in results)
    )
    output = header + "\n\n" + "\n\n".join(sections) + "\n"
    (ROOT / "kontrast.md").write_text(output, encoding="utf-8", newline="\n")
    print("\n".join(results))


if __name__ == "__main__":
    main()
