from __future__ import annotations

import json
import sys
from pathlib import Path

from pypdf import PdfReader


root = Path(sys.argv[1])
output_path = Path(sys.argv[2]) if len(sys.argv) > 2 else None
files = sorted(root.rglob("*.pdf"))
results = []
failures = []

for path in files:
    try:
        reader = PdfReader(path)
        pages = len(reader.pages)
        if pages < 1:
            raise ValueError("PDF nie zawiera stron")
        page = reader.pages[0]
        width = float(page.mediabox.width)
        height = float(page.mediabox.height)
        text = "\n".join((item.extract_text() or "") for item in reader.pages)
        letter = abs(width - 612) < 2 and abs(height - 792) < 2
        readable = len(text.strip()) >= 80
        if not letter:
            failures.append(f"{path.name}: format {width:.1f}×{height:.1f}, oczekiwano Letter")
        if not readable:
            failures.append(f"{path.name}: zbyt mało odczytywalnego tekstu")
        results.append({
            "file": str(path),
            "pages": pages,
            "width": width,
            "height": height,
            "letter": letter,
            "textCharacters": len(text.strip()),
            "bytes": path.stat().st_size,
        })
    except Exception as exc:
        failures.append(f"{path.name}: {exc}")

report = {
    "pdfCount": len(files),
    "passed": len(files) - len({item.split(":", 1)[0] for item in failures}),
    "failed": len(failures),
    "allLetter": all(item["letter"] for item in results),
    "allReadable": all(item["textCharacters"] >= 80 for item in results),
    "failures": failures,
    "files": results,
}
serialized = json.dumps(report, ensure_ascii=False, indent=2)
if output_path is not None:
    output_path.write_text(serialized, encoding="utf-8")
print(
    f"PDF_SUMMARY|count={report['pdfCount']}|failed={report['failed']}|"
    f"letter={report['allLetter']}|readable={report['allReadable']}"
)
sys.exit(1 if failures else 0)
