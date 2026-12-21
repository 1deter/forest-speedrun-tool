#!/usr/bin/env python3
"""Builds docs/mocks/T-1033.html (the speedrun.com follow-ups mock: T-1033,
T-1034, T-1035, T-1037) from mock.src.html, the accepted send mock's styles
(docs/mocks/T-1010.html) and the site's run page (site-run.html, taken from
the T-0961 mock rev 15 with its scripts removed).

    python3 tasks/notes/T-1033-tools/build.py [revision]
"""
import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]


def main():
    rev = sys.argv[1] if len(sys.argv) > 1 else "1"
    base = (ROOT / "docs/mocks/T-1010.html").read_text(encoding="utf-8")
    css = re.search(r"<style>\n(.*?)</style>", base, re.S).group(1).rstrip("\n")
    site = (HERE / "site-run.html").read_text(encoding="utf-8")
    out = (HERE / "mock.src.html").read_text(encoding="utf-8")
    out = out.replace("%%REV%%", rev).replace("%%CSS%%", css)
    out = out.replace("%%SITE%%", json.dumps(site).replace("</", "<\\/"))
    (ROOT / "docs/mocks/T-1033.html").write_text(out, encoding="utf-8", newline="\n")
    print("docs/mocks/T-1033.html", len(out))


if __name__ == "__main__":
    main()
