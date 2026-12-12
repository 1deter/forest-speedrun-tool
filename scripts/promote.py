"""Promote a release to the stable channel (T-0475, author 2026-12-08).

    python scripts/promote.py 0.24.441            # check, then make v0.24.441 GitHub's latest
    python scripts/promote.py 0.24.441 --check    # check the hashes (and show the grouped changelog if it can be built)
    python scripts/promote.py 0.25.0 --notes      # only the grouped changelog (no network, no writes)
    python scripts/promote.py 0.25.0 --since 0.24.440   # name the last stable release

A milestone is one grouped entry (T-0610, author 2026-12-12): every pre-release section in CHANGELOG.md
after the last stable release, up to this version, is folded into New / Changed / Fixed (the bullets'
tags, bump.py), shown, and then written as the version's CHANGELOG.md section (the pre-release
sections stay below it) and as the GitHub release's notes. The last stable release is the newest
section below the version that is already grouped ("### New" ...); name it with --since when none is.
Commit the CHANGELOG.md change it leaves.

Every tag is published as a pre-release (.github/workflows/build.yml); GitHub's
"latest" release is the stable channel: runners' updaters (UpdateChecker) and the
site's installer (releases/latest/download) take only that one. Only the author
moves it - run this when they say which version.

Before promoting it downloads the release's SHA256SUMS.txt and both DLLs from
their download addresses (github.com, not the API: router rule 4) and refuses
unless every hash matches, so a promoted release is one the updater accepts.
Then `gh release edit vX --prerelease=false --latest` (authenticated, one call)."""
import argparse
import datetime
import hashlib
import os
import re
import subprocess
import sys
import urllib.error
import urllib.request

REPO = "1deter/forest-speedrun-tool"
SUMS = "SHA256SUMS.txt"
DLLS = ("ForestOverlay.dll", "ForestOverlay.Practice.dll")


GROUPS = ("New", "Changed", "Fixed")
CHANGELOG = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "CHANGELOG.md")


def sections(text):
    """[(version, heading line, body)] of CHANGELOG.md, newest first."""
    out = []
    parts = re.split(r"(?m)^(## v(\d+\.\d+\.\d+)[^\n]*)\n", text.replace("\r\n", "\n"))
    for i in range(1, len(parts), 3):
        out.append((parts[i + 1], parts[i], parts[i + 2]))
    return out


def vkey(v):
    return [int(x) for x in v.split(".")]


def grouped_notes(text, version, since=None):
    """(markdown body, versions folded) for one milestone: the bullets of every section after `since`
    up to `version`, by group, oldest first. since None: the newest already-grouped section below
    version. Raises ValueError saying what is missing."""
    secs = sections(text)
    below = [s for s in secs if vkey(s[0]) <= vkey(version)]
    if not any(s[0] == version for s in below):
        raise ValueError("CHANGELOG.md has no section for v%s" % version)
    if since is None:
        for v, _, body in below:
            if v != version and re.search(r"(?m)^### (%s)\s*$" % "|".join(GROUPS), body):
                since = v
                break
        else:
            raise ValueError("no earlier grouped section: name the last stable release with --since")
    folded = [s for s in below if vkey(s[0]) > vkey(since)]
    groups = dict((g, []) for g in GROUPS)
    for v, _, body in reversed(folded):
        grp = None
        last = None  # the group of the bullet just read: a hard-wrapped line continues it
        for ln in body.splitlines():
            h = re.match(r"### (%s)\s*$" % "|".join(GROUPS), ln)
            if h:
                grp = h.group(1)
                last = None
                continue
            m = re.match(r"- (%s):\s*(.+)$" % "|".join(GROUPS), ln)
            if m:  # a bullet from bump.py
                last = m.group(1)
                groups[last].append(m.group(2))
            elif ln.startswith("- "):  # from before the tags: Changed, never dropped
                last = grp or "Changed"
                groups[last].append(ln[2:])
            elif not ln.strip():
                last = None
            elif last:
                groups[last][-1] += " " + ln.strip()
            elif grp:
                groups[grp].append(ln.strip())
    lines = []
    for g in GROUPS:
        seen = []
        for b in groups[g]:
            if b not in seen:
                seen.append(b)
        if seen:
            lines += ["### " + g, ""] + ["- " + b for b in seen] + [""]
    if not lines:
        raise ValueError("no bullets between v%s and v%s" % (since, version))
    return "\n".join(lines).rstrip() + "\n", [s[0] for s in reversed(folded)]


def with_milestone(text, version, notes, date):
    """CHANGELOG.md text with version's section body replaced by the grouped notes."""
    crlf = "\r\n" in text
    t = text.replace("\r\n", "\n")
    m = re.search(r"(?m)^## v%s[^\n]*\n" % re.escape(version), t)
    nxt = re.search(r"(?m)^## v", t[m.end():])
    end = m.end() + nxt.start() if nxt else len(t)
    out = t[:m.start()] + "## v%s - %s\n\n%s\n" % (version, date, notes) + t[end:]
    return out.replace("\n", "\r\n") if crlf else out


def release_body(notes, sums_text):
    """The GitHub release's notes: the grouped changelog, then CI's "### SHA-256" section in the
    form build.yml writes it (gh release edit --notes-file replaces the whole body)."""
    lines = [l.rstrip() for l in sums_text.replace("\r\n", "\n").split("\n") if l.strip()]
    return notes.rstrip("\n") + "\n\n### SHA-256\n\n```\n" + "\n".join(lines) + "\n```\n"


def asset_url(tag, name):
    return "https://github.com/%s/releases/download/%s/%s" % (REPO, tag, name)


def fetch(url):
    req = urllib.request.Request(url, headers={"User-Agent": "forest-promote"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return r.read()


def parse_sums(text):
    """{file: hex} from sha256sum lines ("<hex>  <file>", '*' for binary mode)."""
    out = {}
    for line in text.splitlines():
        line = line.strip()
        if len(line) < 66 or line[64] not in " \t":
            continue
        hexpart = line[:64].lower()
        if any(c not in "0123456789abcdef" for c in hexpart):
            continue
        name = line[65:].strip().lstrip("*")
        if name:
            out[name] = hexpart
    return out


def problems(sums, files):
    """Why the release cannot be promoted: [] when every DLL is listed and matches."""
    out = []
    for name in DLLS:
        if name not in files:
            out.append("%s is not downloadable" % name)
        elif name not in sums:
            out.append("%s has no line in %s" % (name, SUMS))
        elif hashlib.sha256(files[name]).hexdigest() != sums[name]:
            out.append("%s does not match its SHA-256" % name)
    return out


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("version", help="0.24.441 or v0.24.441")
    ap.add_argument("--check", action="store_true", help="check the hashes only, promote nothing")
    ap.add_argument("--since", help="the last stable release (default: the newest grouped section)")
    ap.add_argument("--notes", action="store_true", help="show the grouped changelog only")
    a = ap.parse_args(argv)
    tag = "v" + a.version.lstrip("vV")
    raw = open(CHANGELOG, "rb").read()
    text = (raw[3:] if raw.startswith(b"\xef\xbb\xbf") else raw).decode("utf-8")
    notes = None
    try:
        notes, folded = grouped_notes(text, tag[1:], (a.since or "").lstrip("vV") or None)
    except ValueError as e:
        print("promote: the changelog cannot be grouped: %s" % e)
        if a.notes:
            return 1
        if not a.check:
            print("promote: %s not promoted - name the last stable release with --since" % tag)
            return 1
    if notes:
        print("promote: the milestone's changelog, from %d section(s) (%s):\n\n%s" % (
            len(folded), ", ".join("v" + v for v in folded), notes))
    if a.notes:
        return 0

    try:
        sums_text = fetch(asset_url(tag, SUMS)).decode("utf-8", "replace")
        sums = parse_sums(sums_text)
    except urllib.error.HTTPError as e:
        print("promote: %s has no %s (HTTP %d) - a release from before T-0475 cannot be stable" % (tag, SUMS, e.code))
        return 1
    files = {}
    for name in DLLS:
        try:
            files[name] = fetch(asset_url(tag, name))
        except urllib.error.HTTPError:
            pass
    bad = problems(sums, files)
    if bad:
        print("promote: %s refused - %s" % (tag, "; ".join(bad)))
        return 1
    for name in DLLS:
        print("promote: %s %s ok" % (sums[name], name))
    if a.check:
        print("promote: %s checks out (--check: not promoted)" % tag)
        return 0

    note_file = os.path.join(os.environ.get("TEMP", "/tmp"), "promote-notes-%s.md" % tag)
    with open(note_file, "w", encoding="utf-8", newline="\n") as f:
        f.write(release_body(notes, sums_text))
    r = subprocess.run(["gh", "release", "edit", tag, "--repo", REPO, "--prerelease=false", "--latest",
                        "--notes-file", note_file],
                       capture_output=True, text=True)
    if r.returncode != 0:
        print("promote: gh failed: %s" % (r.stderr.strip() or r.stdout.strip()))
        return 1
    bom = raw.startswith(b"\xef\xbb\xbf")
    with open(CHANGELOG, "wb") as f:
        f.write((b"\xef\xbb\xbf" if bom else b"") +
                with_milestone(text, tag[1:], notes, datetime.date.today().isoformat()).encode("utf-8"))
    print("promote: CHANGELOG.md v%s is now the grouped entry - commit it" % tag[1:])
    print("promote: %s is the stable release - runners' updaters and the site's installer take it from now" % tag)
    return 0


if __name__ == "__main__":
    sys.exit(main())
