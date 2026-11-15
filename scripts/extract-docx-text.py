"""Extract plain text (paragraphs + tables) from a .docx into a UTF-8 text file.

Usage:
    python scripts/extract-docx-text.py <input.docx> <output.txt>

Used by AI Coder agents to read the authoritative PIQ 00-07 Word sources in
docs/overview/ without a word processor. Read-only against the source document.
"""

from __future__ import annotations

import sys
from pathlib import Path

from docx import Document
from docx.table import Table
from docx.text.paragraph import Paragraph


def iter_block_items(document: Document):
    """Yield paragraphs and tables in true document order."""
    body = document.element.body
    for child in body.iterchildren():
        if child.tag.endswith("}p"):
            yield Paragraph(child, document)
        elif child.tag.endswith("}tbl"):
            yield Table(child, document)


def render_table(table: Table) -> str:
    lines: list[str] = []
    for row in table.rows:
        cells = []
        for cell in row.cells:
            text = " ".join(p.text.strip() for p in cell.paragraphs if p.text.strip())
            cells.append(text)
        lines.append("| " + " | ".join(cells) + " |")
    return "\n".join(lines)


def main() -> int:
    if len(sys.argv) != 3:
        print(__doc__)
        return 2

    source = Path(sys.argv[1])
    target = Path(sys.argv[2])

    document = Document(str(source))
    out: list[str] = []
    for block in iter_block_items(document):
        if isinstance(block, Paragraph):
            text = block.text.strip()
            if not text:
                continue
            style = block.style.name if block.style is not None else ""
            if style.startswith("Heading") or style == "Title":
                out.append(f"\n{'#' * max(1, int(style[-1]) if style[-1:].isdigit() else 1)} {text}")
            else:
                out.append(text)
        else:
            out.append(render_table(block))

    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text("\n".join(out), encoding="utf-8")
    print(f"{source.name} -> {target} ({len(out)} blocks)")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
