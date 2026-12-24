"""Pack the @mdi/svg npm package into Assets/Mdi/mdi.tsv.gz (name<TAB>path data).

Usage: python scripts/build-mdi.py <folder with the package's svg files>
"""
import gzip
import re
import sys
from pathlib import Path

out = Path(__file__).resolve().parent.parent / "HomeAssistantCommandPalette/Assets/Mdi/mdi.tsv.gz"
lines = []
for svg in sorted(Path(sys.argv[1]).glob("*.svg")):
    paths = re.findall(r'<path d="([^"]+)" ?/>', svg.read_text(encoding="utf-8"))
    if len(paths) != 1:
        sys.exit(f"{svg.name}: expected one path, found {len(paths)}")
    lines.append(f"{svg.stem}\t{paths[0]}\n")
out.write_bytes(gzip.compress("".join(lines).encode("ascii"), 9, mtime=0))
print(f"{len(lines)} icons, {out.stat().st_size} bytes")
