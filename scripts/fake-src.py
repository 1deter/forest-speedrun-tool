"""A local stand-in for speedrun.com's API, so the game's send, edit, delete and
status reads can be tested without a real run (T-1033, T-1037, T-1034).

    python scripts/fake-src.py [--port 8767] [--source <category>/<value> ...]

The Dev build's cfg points at it (the Release build has no such setting):

    [Network]
    DevSrcApiUrl = http://127.0.0.1:8767

Any key of 8 or more letters and digits is taken, so test with a made-up one
(SpeedrunKey = standin1234), never the runner's. --source: a run category's
speedrun.com source as the website has it, so its subcategory resolves; give one
for each category under test. Runs live in memory only.

The API's paths (github.com/speedruncomorg/api, version1): GET /profile,
GET /games/<id>, GET /categories/<id>/variables, POST /runs, GET and DELETE
/runs/<id> (the run on success, 404 in JSON once it is gone).

Driving it, from a browser or curl:
    /ctl/runs                                 every run and how it stands
    /ctl/status?id=last&status=verified       or rejected&reason=..., or new; &time=670.1 retimes it
    /ctl/fail?what=post&how=refuse            the next POST fails; what: get, post, delete, any;
                                              how: refuse (400 with words), forbid (403 about the run),
                                              key (403, key), html (a proxy's page), silent (done, but no answer);
                                              &times=2 for more than one
    /ctl/slow?seconds=4                       every answer waits (to see SENDING, DELETING)
    /ctl/clear                                no runs, no failures, no wait
Each request is one line on the console; a key is only ever "key" or "no key".
Stdlib only; Ctrl+C stops it.
"""
import argparse
import json
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, unquote, urlparse

FAILS = ("refuse", "forbid", "key", "html", "silent")
WHAT = ("get", "post", "delete", "any")


class State:
    def __init__(self, sources=()):
        self.lock = threading.Lock()
        self.values = {}
        for s in sources:
            cat, _, value = s.partition("/")
            self.values.setdefault(cat, []).append(value)
        self.clear()

    def clear(self):
        self.runs, self.order, self.fails, self.slow = {}, [], [], 0.0
        self.count = getattr(self, "count", 0)   # ids are never used twice

    def fail_for(self, method):
        """The failure the next `method` request gets, or None; used up as it is taken."""
        for f in self.fails:
            if f["what"] in (method, "any") and f["left"] > 0:
                f["left"] -= 1
                return f["how"]
        return None


def error(code, message, errors=None):
    d = {"status": code, "message": message}
    if errors:
        d["errors"] = errors
    return code, d


def good_key(key):
    return key is not None and len(key) >= 8 and key.isalnum()


def api(state, method, path, key, body):
    """(code, JSON object) for an API request."""
    parts = [unquote(p) for p in path.strip("/").split("/")]
    if method == "GET" and parts == ["profile"]:
        if not good_key(key):
            return error(403, "Invalid API key.")
        return 200, {"data": {"id": "standin", "names": {"international": "StandIn"}}}
    if method == "GET" and parts[0] == "games" and len(parts) == 2:
        return 200, {"data": {"id": parts[1], "ruleset": {"run-times": ["realtime"], "default-time": "realtime"},
                              "platforms": {"data": [{"id": "8gej2n93", "name": "PC"}]}}}
    if method == "GET" and parts[0] == "categories" and parts[2:] == ["variables"]:
        values = {v: {"label": v} for v in state.values.get(parts[1], []) if v}
        return 200, {"data": [{"id": "standinvar", "is-subcategory": True, "values": {"values": values}}] if values else []}
    if parts[0] != "runs":
        return error(404, "Not found.")
    if method == "POST" and len(parts) == 1:
        if not good_key(key):
            return error(403, "Invalid API key.")
        try:
            run = json.loads(body.decode("utf-8"))["run"]
            seconds = float(next(iter(run["times"].values())))
        except (ValueError, KeyError, TypeError, StopIteration, AttributeError):
            return error(400, "The submitted run does not validate.", ["the body is not a run"])
        state.count += 1
        rid = "standin%d" % state.count
        state.runs[rid] = {"id": rid, "weblink": "https://www.speedrun.com/run/" + rid, "category": run.get("category"),
                           "date": run.get("date"), "values": run.get("variables"),
                           "videos": {"links": [{"uri": run.get("video")}]},
                           "status": {"status": "new"}, "times": {"primary_t": seconds, "realtime_t": seconds}}
        state.order.append(rid)
        return 201, {"data": state.runs[rid]}
    if len(parts) == 2 and method in ("GET", "DELETE"):
        run = state.runs.get(parts[1])
        if method == "DELETE" and not good_key(key):
            return error(403, "Invalid API key.")
        if run is None:
            return error(404, "Run %s could not be found." % parts[1])
        if method == "DELETE":
            del state.runs[parts[1]]
            state.order.remove(parts[1])
        return 200, {"data": run}
    return error(405, "Method not allowed.")


def control(state, what, q):
    """(code, JSON object) for a /ctl request."""
    def one(name, default=""):
        return q.get(name, [default])[0]
    if what == "clear":
        state.clear()
    elif what == "slow":
        state.slow = min(20.0, max(0.0, float(one("seconds", "0"))))
    elif what == "fail":
        if one("what", "any") not in WHAT or one("how") not in FAILS:
            return error(400, "what: %s; how: %s" % (", ".join(WHAT), ", ".join(FAILS)))
        state.fails.append({"what": one("what", "any"), "how": one("how"), "left": int(one("times", "1"))})
    elif what == "status":
        rid = one("id", "last")
        rid = state.order[-1] if rid == "last" and state.order else rid
        run = state.runs.get(rid)
        if run is None or one("status") not in ("new", "verified", "rejected"):
            return error(400, "id: a run of /ctl/runs or last; status: new, verified, rejected")
        run["status"] = {"status": one("status")}
        if one("status") == "rejected":
            run["status"]["reason"] = one("reason", "the video starts after the plane crash")
        if one("time"):
            run["times"]["primary_t"] = float(one("time"))
    elif what != "runs":
        return error(404, "runs, status, fail, slow, clear")
    return 200, {"runs": [state.runs[r] for r in state.order], "fails": state.fails, "slow": state.slow}


def make_handler(state, say):
    class Handler(BaseHTTPRequestHandler):
        def answer(self, code, body, kind="application/json"):
            self.send_response(code)
            self.send_header("Content-Type", kind)
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def handle_one(self):
            url = urlparse(self.path)
            body = self.rfile.read(int(self.headers.get("Content-Length") or 0))
            key = self.headers.get("X-API-Key")
            method = self.command
            if url.path.startswith("/ctl/"):
                with state.lock:
                    try:
                        code, d = control(state, url.path[5:].strip("/"), parse_qs(url.query))
                    except ValueError as ex:
                        code, d = error(400, str(ex))
                    out = json.dumps(d, indent=1).encode("utf-8")
                say("control %s -> %d" % (self.path, code))
                return self.answer(code, out)
            with state.lock:
                how, wait = state.fail_for(method.lower()), state.slow
                if how is None or how == "silent":
                    code, d = api(state, method, url.path, key, body)
                elif how == "refuse":
                    code, d = error(400, "The request was refused.", ["speedrun.com: the stand-in was told to refuse this."])
                elif how == "forbid":
                    code, d = error(403, "You may not change this run.")
                elif how == "key":
                    code, d = error(403, "Invalid API key.")
                else:
                    code, d = 403, None
                out = b"<html>Attention Required!</html>" if d is None else json.dumps(d).encode("utf-8")
            say("%s %s (%s) -> %s" % (method, url.path, "key" if key else "no key", "no answer" if how == "silent" else code))
            if wait:
                time.sleep(wait)
            if how == "silent":
                self.close_connection = True
                return None
            return self.answer(code, out, "text/html" if d is None else "application/json")

        do_GET = do_POST = do_DELETE = handle_one

        def log_message(self, *args):
            pass
    return Handler


def serve(port, sources, say=lambda s: print(s, flush=True)):
    """The server, on this PC only; the caller runs serve_forever."""
    return ThreadingHTTPServer(("127.0.0.1", port), make_handler(State(sources), say))


def main():
    ap = argparse.ArgumentParser(description="A stand-in for speedrun.com's API on this PC.")
    ap.add_argument("--port", type=int, default=8767)
    ap.add_argument("--source", action="append", default=[], help="a category's speedrun.com source: <category>/<value>")
    a = ap.parse_args()
    s = serve(a.port, a.source)
    print("stand-in for speedrun.com on http://127.0.0.1:%d" % a.port, flush=True)
    try:
        s.serve_forever()
    except KeyboardInterrupt:
        pass


if __name__ == "__main__":
    main()
