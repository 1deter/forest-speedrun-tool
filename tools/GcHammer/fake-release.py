"""T-0612 arm U (T-0864): a local stand-in for the release the update check
reads, so the rig can run the startup check on every launch without polling
api.github.com (CLAUDE.md rule 4). The Dev build's cfg points at it:

    [Network]
    CheckAtStartup = true
    DevUpdateBaseUrl = http://127.0.0.1:8765

It answers GitHub's layout (src/Data/UpdateUrls.cs):
    /releases/latest            the release, an object
    /releases?per_page=1        the same, in an array of one
    /releases/download/v<v>/... 404 (the rig never downloads: the release is
                                the installed version, so the check says
                                "up to date"; a practice-file catch-up gets
                                a 404 and logs it, as an unpublished file)
Every request is one JSON line in the log, so the arm can count one check a
launch against rig.py's launches.

    python tools/GcHammer/fake-release.py --version 0.24.475 [--port 8765] [--log fake-release.jsonl]

--version is the installed plugin's version (Plugin.PluginVersion), so the
check finds nothing newer. Stdlib only; Ctrl+C stops it.
"""
import argparse
import json
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

_lock = threading.Lock()


def release(base, version):
    """A release object shaped like GitHub's (the fields Data/ReleaseJson reads)."""
    def asset(name, size):
        return {
            "name": name,
            "state": "uploaded",
            "size": size,
            "browser_download_url": "%s/releases/download/v%s/%s" % (base, version, name),
        }
    return {
        "tag_name": "v" + version,
        "name": "v" + version,
        "prerelease": True,
        "body": "## v%s\n\n- Changed: fake release for the T-0612 rig (tools/GcHammer/fake-release.py).\n" % version,
        "assets": [
            asset("ForestOverlay.dll", 1000000),
            asset("ForestOverlay.Practice.dll", 1000000),
            asset("SHA256SUMS.txt", 200),
        ],
    }


def make_handler(base, version, log_path):
    obj = json.dumps(release(base, version)).encode("utf-8")
    arr = json.dumps([release(base, version)]).encode("utf-8")

    class Handler(BaseHTTPRequestHandler):
        def do_GET(self):
            path = self.path
            if path == "/releases/latest":
                code, body = 200, obj
            elif path.startswith("/releases?"):
                code, body = 200, arr
            else:
                code, body = 404, b"Not Found"
            # Logged before the answer, so a client that has its answer
            # finds the request in the log (no race with the reader).
            line = {"t": time.strftime("%Y-%m-%d %H:%M:%S"), "path": path, "code": code,
                    "ua": self.headers.get("User-Agent", "")}
            with _lock, open(log_path, "a", encoding="utf-8") as f:
                f.write(json.dumps(line) + "\n")
            self.send_response(code)
            self.send_header("Content-Type", "application/json" if code == 200 else "text/plain")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def log_message(self, fmt, *args):
            pass  # the JSON log is the record

    return Handler


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--version", required=True, help="the installed plugin's version, e.g. 0.24.475")
    ap.add_argument("--port", type=int, default=8765)
    ap.add_argument("--host", default="127.0.0.1")
    ap.add_argument("--log", default="fake-release.jsonl")
    a = ap.parse_args(argv)
    version = a.version.lstrip("vV")
    base = "http://%s:%d" % (a.host, a.port)
    server = ThreadingHTTPServer((a.host, a.port), make_handler(base, version, a.log))
    print("fake release v%s at %s (log %s)" % (version, base, a.log), flush=True)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
