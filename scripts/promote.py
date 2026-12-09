"""Promote a release to the stable channel (T-0475, author 2026-12-08).

    python scripts/promote.py 0.24.441            # check, then make v0.24.441 GitHub's latest
    python scripts/promote.py 0.24.441 --check    # check only

Every tag is published as a pre-release (.github/workflows/build.yml); GitHub's
"latest" release is the stable channel: runners' updaters (UpdateChecker) and the
site's installer (releases/latest/download) take only that one. Only the author
moves it - run this when they say which version.

Before promoting it downloads the release's SHA256SUMS.txt and both DLLs from
their download addresses (github.com, not the API: router rule 4) and refuses
unless every hash matches, so a promoted release is one the updater accepts.
Then `gh release edit vX --prerelease=false --latest` (authenticated, one call)."""
import argparse
import hashlib
import subprocess
import sys
import urllib.error
import urllib.request

REPO = "1deter/forest-speedrun-tool"
SUMS = "SHA256SUMS.txt"
DLLS = ("ForestOverlay.dll", "ForestOverlay.Practice.dll")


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
    a = ap.parse_args(argv)
    tag = "v" + a.version.lstrip("vV")

    try:
        sums = parse_sums(fetch(asset_url(tag, SUMS)).decode("utf-8", "replace"))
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

    r = subprocess.run(["gh", "release", "edit", tag, "--repo", REPO, "--prerelease=false", "--latest"],
                       capture_output=True, text=True)
    if r.returncode != 0:
        print("promote: gh failed: %s" % (r.stderr.strip() or r.stdout.strip()))
        return 1
    print("promote: %s is the stable release - runners' updaters and the site's installer take it from now" % tag)
    return 0


if __name__ == "__main__":
    sys.exit(main())
