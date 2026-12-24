"""Tests for the Claude Code hooks in scripts/hooks/: each blocked command is
refused with its rule's reason, and the Stop hook reports unfinished work.

    python scripts/tests/test_hooks.py
"""
import json
import os
import shutil
import subprocess
import sys
import tempfile
import unittest

HERE = os.path.dirname(os.path.abspath(__file__))
# The temp repos below must never reach the caller's: a git hook's GIT_DIR
# would point their git (and the Stop hook's) at it (2026-12-03).
for _k in [k for k in os.environ if k.startswith("GIT_")]:
    del os.environ[_k]
sys.path.insert(0, os.path.join(HERE, "..", "hooks"))
import pre_tool as P  # noqa: E402
import stop as S  # noqa: E402

ROOT = r"G:\SteamLibrary\steamapps\common\The Forest"


def bash(command):
    return {"tool_name": "Bash", "tool_input": {"command": command}, "cwd": "."}


def decide(command, branch="feature"):
    return P.decide(bash(command), root=ROOT, branch=branch)


class KeptRunners(unittest.TestCase):
    def test_every_way_at_the_file_is_refused(self):
        for cmd in (r"type %APPDATA%\ForestOverlay\runner.txt",
                    'cat "$APPDATA/ForestOverlay/runner.txt"',
                    "cut -d'|' -f2 \"$APPDATA/ForestOverlay/runner.txt\"",
                    r"Get-Content $env:APPDATA\ForestOverlay\runner.txt | % { $_.Split('|')[1] }",
                    r"$f = \"$env:APPDATA\ForestOverlay\runner.txt\"; Get-Content $f",
                    'cd "$APPDATA/ForestOverlay" && awk -F"|" "{print $2}" runner.txt',
                    "cd /c/Users/user/AppData/Roaming/ForestOverlay; cat *",
                    'cp "$APPDATA/ForestOverlay/runner.txt" /tmp/x',
                    r"Get-ChildItem $env:APPDATA\ForestOverlay | Get-Content",
                    "python - <<'E'\nimport os\nprint(open(os.environ['APPDATA'] + '/ForestOverlay/runner.txt').read())\nE",
                    "python -c \"print(open(r'C:\\Users\\user\\AppData\\Roaming\\ForestOverlay\\runner.txt').read())\"",
                    'python scripts/runner-file.py list; cat "$APPDATA/ForestOverlay/runner.txt"',
                    'cd "$APPDATA" && cat ForestOverlay/*',
                    "bash <<'E'\ncat \"$APPDATA/ForestOverlay/runner.txt\"\nE",
                    "cat > /tmp/x.sh <<'E'\ncut -d'|' -f2 \"$APPDATA/ForestOverlay/runner.txt\"\nE",
                    r"Get-Content (Join-Path $env:APPDATA 'ForestOverlay\*')",
                    "python - <<'E'\nimport os\nd = os.path.join(os.environ['APPDATA'], 'ForestOverlay')\n"
                    "for f in os.listdir(d): print(open(os.path.join(d, f)).read())\nE",
                    'grep -rn 8791 "$APPDATA"',
                    'grep -rn 8791 "$APPDATA"/*',
                    'cd "$APPDATA" && grep -rn 8791 ForestOverlay',
                    'cd "$APPDATA" && grep -rn 8791 .',
                    r"Select-String -Path $env:APPDATA\ForestOverlay\runner.txt -Pattern http",
                    r"Select-String -LiteralPath runner.txt -Pattern http",
                    r"Select-String -Path $env:APPDATA\ForestOverlay\* -Pattern http",
                    'grep "$APPDATA/ForestOverlay/runner.txt" -e http',
                    'ls "$(cat "$APPDATA/ForestOverlay/runner.txt")"',
                    'ls "$(cat $APPDATA/ForestOverlay/runner.txt)"',
                    'cat $(ls "$APPDATA/ForestOverlay/runner.txt")',
                    'cat `ls "$APPDATA/ForestOverlay/runner.txt"`',
                    'python scripts/bump.py 0.24.511 -f "$APPDATA/ForestOverlay/runner.txt"',
                    "cat <<E | python -\nprint(open('$APPDATA/ForestOverlay/runner.txt').read())\nE",
                    "cat <<E | bash\ncat $APPDATA/ForestOverlay/runner.txt\nE",
                    'grep -n deter "$APPDATA/ForestOverlay/runner.txt"',
                    'git diff --no-index /dev/null "$APPDATA/ForestOverlay/runner.txt"',
                    'python scripts/tasks.py evidence T-2200 "$(cat "$APPDATA/ForestOverlay/runner.txt")"',
                    'python scripts/tasks.py evidence T-2200 "$(cat $APPDATA/ForestOverlay/runner.txt)"'):
            d = decide(cmd)
            self.assertIsNotNone(d, cmd)
            self.assertEqual("deny", d[0], cmd)
            self.assertIn("scripts/runner-file.py list", d[1])

    def test_powershell_quotes_and_line_ends(self):
        file, folder = r"$env:APPDATA\ForestOverlay\runner.txt", "$env:APPDATA\\ForestOverlay\\"
        ps = lambda c: P.decide({"tool_name": "PowerShell", "tool_input": {"command": c}, "cwd": "."}, root=ROOT)
        for cmd in ("ls %s\nGet-Content %s" % (folder, file), 'ls "%s"; Get-Content "%s"' % (folder, file),
                    "Get-Content " + file, "Get-Content (ls %s)" % folder, "(Get-Item %s) | gc" % file,
                    "Select-String -Path %s -Pattern http" % file):
            self.assertEqual("deny", (ps(cmd) or ("passed",))[0], cmd)
        for cmd in ("ls " + folder, 'ls "%s"' % folder, 'python scripts\\runner-file.py list --folder "%s"' % folder.rstrip("\\")):
            self.assertIsNone(ps(cmd), cmd)

    def test_the_script_and_words_about_the_file_pass(self):
        for cmd in ("python scripts/runner-file.py list",
                    'python scripts/runner-file.py list --folder "$APPDATA/ForestOverlay"',
                    "python scripts/runner-file.py remove http://127.0.0.1:8791",
                    'git grep -n "runner.txt" -- docs',
                    "git commit -F - <<'E'\nrunner.txt is read by the script only\nE",
                    'python scripts/tasks.py evidence T-2200 "runner.txt listed; no token"',
                    'ls -la "$APPDATA/ForestOverlay"',
                    'python "scripts/runner-file.py" list --folder "$APPDATA/ForestOverlay"',
                    'python -u scripts/runner-file.py list --folder "$APPDATA/ForestOverlay"',
                    'python3.12 C:/x/scripts/runner-file.py list --folder "$APPDATA/ForestOverlay"',
                    r"& python scripts\runner-file.py list --folder $env:APPDATA\ForestOverlay",
                    'python scripts/tasks.py evidence T-2200 \\\n  "runner.txt listed"',
                    'python scripts/bump.py 0.24.511 "Fixed: runner.txt is kept"',
                    'cd "$APPDATA" && ls',
                    'grep -n x "$HOME/AppData/LocalLow/SKS/a.log"',
                    "dotnet test > /tmp/test-runner.txt; tail -5 /tmp/test-runner.txt",
                    "git commit -F - <<'E'\nno copy of runner.txt, no open()\nE",
                    'cp -r "$HOME/AppData/LocalLow/SKS/TheForest/0" /tmp/b && ls "$G/BepInEx/config/ForestOverlay"',
                    'cat "$LOCALAPPDATA/x.log"; cat "$G/BepInEx/config/ForestOverlay/segments/a.txt"',
                    'ls "$APPDATA"',
                    "ls BepInEx/config/ForestOverlay && cat BepInEx/config/ForestOverlay/segments/my-segments.txt"):
            self.assertIsNone(decide(cmd), cmd)


class GithubApi(unittest.TestCase):
    def test_fetching_is_refused_with_the_rule(self):
        for cmd in ("curl -s https://api.github.com/repos/1deter/forest-speedrun-tool/releases/latest",
                    "Invoke-RestMethod https://api.github.com/repos/x/y",
                    "python -c \"import urllib.request; urllib.request.urlopen('https://api.github.com/x')\""):
            kind, reason = decide(cmd)
            self.assertEqual(kind, "deny", cmd)
            self.assertIn("Router rule 4", reason)
            self.assertIn("releases/download", reason)

    def test_webfetch_is_refused(self):
        d = P.decide({"tool_name": "WebFetch", "tool_input": {"url": "https://api.github.com/repos/x"}})
        self.assertEqual(d[0], "deny")

    def test_reading_about_it_passes(self):
        self.assertIsNone(decide('git grep -n "api.github.com" -- scripts'))
        self.assertIsNone(decide("gh run list --limit 3"))
        self.assertIsNone(P.decide({"tool_name": "WebFetch", "tool_input": {"url": "https://github.com/x"}}))


class ForcePush(unittest.TestCase):
    def test_forced_push_to_main_is_refused(self):
        for cmd in ("git push --force origin main", "git push -f origin main", "git push origin +main",
                    "git push --force-with-lease origin HEAD:main", "git fetch && git push -f origin main"):
            kind, reason = decide(cmd)
            self.assertEqual(kind, "deny", cmd)
            self.assertIn("rewrites the history", reason)

    def test_forced_push_with_no_refspec_on_main(self):
        self.assertEqual(decide("git push --force", branch="main")[0], "deny")
        self.assertIsNone(decide("git push --force", branch="ui-redesign"))

    def test_normal_pushes_pass(self):
        for cmd in ("git push", "git push origin main", "git push origin v0.24.249", "git push -u origin topic",
                    "git push --force origin ui-redesign", "git push --follow-tags origin main"):
            self.assertIsNone(decide(cmd, branch="main"), cmd)


class Deploy(unittest.TestCase):
    def test_a_hand_deploy_passes(self):
        # Author, 2026-10-10: copying by hand is always fine.
        for cmd in ("./scripts/deploy.ps1 -GameRoot $env:FOREST_ROOT",
                    'cp bin/Release/net35/ForestOverlay.dll "/g/SteamLibrary/steamapps/common/The Forest/BepInEx/plugins/"'):
            self.assertIsNone(decide(cmd), cmd)

    def test_an_open_loop_run_refuses_the_ask(self):
        d = tempfile.mkdtemp()
        self.addCleanup(shutil.rmtree, d)
        p = os.path.join(d, "loop.jsonl")
        with open(p, "w", encoding="utf-8") as f:
            f.write('{"event": "begin", "run": "R-1"}\n')
        self.assertTrue(P.loop_open(p))
        with open(p, "a", encoding="utf-8") as f:
            f.write('{"event": "stop", "run": "R-1"}\n')
        self.assertFalse(P.loop_open(p))
        self.assertFalse(P.loop_open(os.path.join(d, "none.jsonl")))
        out = P.answer(("ask", "why"), unattended=True)["hookSpecificOutput"]
        self.assertEqual(out["permissionDecision"], "deny")
        self.assertIn("loop run is open", out["permissionDecisionReason"])
        self.assertEqual(P.answer(("ask", "why"))["hookSpecificOutput"]["permissionDecision"], "ask")

    def test_test_install_and_reading_logs_pass(self):
        self.assertIsNone(decide('./scripts/deploy.ps1 -GameRoot "D:\\ForestTest"'))
        self.assertIsNone(decide('cat "/g/SteamLibrary/steamapps/common/The Forest/BepInEx/LogOutput.log"'))
        self.assertIsNone(decide('ls "G:\\SteamLibrary\\steamapps\\common\\The Forest\\BepInEx\\plugins"'))


class PowerShell(unittest.TestCase):
    def test_round_trip_warns(self):
        d = P.decide({"tool_name": "PowerShell", "tool_input": {"command": "Get-Content a.md | Set-Content a.md"}})
        self.assertEqual(d[0], "warn")
        self.assertIsNone(decide("python - <<'EOF'\nnote = 'Get-Content | Set-Content'\nEOF"))
        kind, reason = decide('powershell -c "Get-Content a.md | Set-Content a.md"')
        self.assertEqual(kind, "warn")
        self.assertIn("gotcha 9", reason)
        out = P.answer((kind, reason))
        self.assertNotIn("permissionDecision", out["hookSpecificOutput"])

    def test_plain_read_passes(self):
        self.assertIsNone(decide("Get-Content a.md -TotalCount 5"))


class WideSearch(unittest.TestCase):
    HOME = "c:/users/deter"

    def wide(self, cmd):
        return P.wide_search(cmd, ROOT, home=self.HOME)

    def test_a_crawl_of_a_drive_or_the_home_folder_is_refused_with_the_places(self):
        for cmd in ('python scripts/tasks.py show T-0150 | head -40; find / -path "*BepInEx/config/x.txt" 2>/dev/null',
                    "find /c -name x", "find /g/ -iname '*.foseg'", "find ~ -name x", "find $HOME -name x",
                    'find /c/Users/deter -maxdepth 4 -iname "quality-document*"', "ls -R /", "grep -rn Slot1 ~",
                    'Get-ChildItem C:\\ -Recurse -Filter my-segments.txt', "gci -r $env:USERPROFILE -Filter *.run",
                    "Get-ChildItem -Path G:\\ -Recurse", "dir /s C:\\", "where /r C:\\ ForestOverlay.dll",
                    "rg --files / | grep x", "cd x && find \"/\" -name y", "timeout 5 find / -name x",
                    "timeout -k 2 30 find /c -name x", "nohup find ~ -name x &", "xargs find / -name",
                    "python - <<'EOF'\nimport os\nfor d, _, f in os.walk('/'): pass\nEOF"):
            d = self.wide(cmd)
            self.assertIsNotNone(d, cmd)
            self.assertEqual(d[0], "deny", cmd)
            self.assertIn("22 min", d[1])
            self.assertIn("ForestOverlay", d[1])  # where the plugin's files are
        self.assertEqual(decide("find / -name x")[0], "deny")

    def test_searches_where_the_file_lives_pass(self):
        for cmd in ("find . -name x", "find src -name '*.cs'", "find ~/Downloads/qa-reports -name '*.zip'",
                    "find / -maxdepth 0", "find /c/Users/deter -maxdepth 2 -name x", "Get-ChildItem C:\\",
                    "find /c/Users/deter/AppData/Local/Temp -maxdepth 6 -iname x",
                    "Get-ChildItem (Join-Path $root 'BepInEx\\plugins') -Recurse -File", "gci -r ~ -Depth 1",
                    'find "/g/SteamLibrary/steamapps/common/The Forest/BepInEx/config/ForestOverlay" -name x',
                    "grep -rn x src", "grep -n x / 2>/dev/null", "ls ~", "find . -name x -exec cat {} \\;",
                    # quoted text is not a command
                    'python scripts/tasks.py add "t" --behavior "lines; find / anything | find ~ else"',
                    'grep -rn "a\\|b" --include=*.cs . | grep -v x',
                    "cat > f.md <<'EOF'\nfind / inspect / get\nEOF",
                    "Get-Process | Where-Object { $_.Name -eq 'find' }",
                    "python -c \"import glob; glob.glob('**/*.cs', recursive=True)\""):
            self.assertIsNone(self.wide(cmd), cmd)


class HookProcess(unittest.TestCase):
    def run_hook(self, script, payload):
        p = subprocess.run([sys.executable, os.path.join(HERE, "..", "hooks", script)],
                           input=json.dumps(payload), capture_output=True, text=True, timeout=60)
        self.assertEqual(p.returncode, 0, p.stderr)
        return json.loads(p.stdout) if p.stdout.strip() else None

    def test_pre_tool_answers_json(self):
        out = self.run_hook("pre_tool.py", bash("curl https://api.github.com/x"))
        self.assertEqual(out["hookSpecificOutput"]["permissionDecision"], "deny")
        self.assertIsNone(self.run_hook("pre_tool.py", bash("ls")))

    def test_bad_input_is_silent(self):
        p = subprocess.run([sys.executable, os.path.join(HERE, "..", "hooks", "pre_tool.py")],
                           input="not json", capture_output=True, text=True, timeout=60)
        self.assertEqual((p.returncode, p.stdout), (0, ""))

    def test_stop_on_a_dirty_tree_blocks_once(self):
        d = tempfile.mkdtemp()
        try:
            g = lambda *a: subprocess.run(["git"] + list(a), cwd=d, capture_output=True, check=True)
            g("init", "-q")
            g("config", "user.email", "t@t")
            g("config", "user.name", "t")
            with open(os.path.join(d, "a.txt"), "w") as f:
                f.write("x")
            g("add", ".")
            g("commit", "-qm", "a")
            with open(os.path.join(d, "a.txt"), "w") as f:
                f.write("y")
            out = self.run_hook("stop.py", {"cwd": d, "stop_hook_active": False})
            self.assertEqual(out["decision"], "block")
            self.assertIn("1 uncommitted change(s) (a.txt)", out["reason"])
            again = self.run_hook("stop.py", {"cwd": d, "stop_hook_active": True})
            self.assertNotIn("decision", again)
            self.assertIn("uncommitted", again["systemMessage"])
            g("commit", "-qam", "b")
            self.assertIsNone(self.run_hook("stop.py", {"cwd": d, "stop_hook_active": False}))
        finally:
            shutil.rmtree(d, ignore_errors=True)


class StopFindings(unittest.TestCase):
    def test_each_finding(self):
        out = S.findings("r", [" M src/A.cs"], "0.24.9", False, None, ["about 60% less garbage"])
        joined = "\n".join(out)
        self.assertIn("1 uncommitted change(s) (src/A.cs)", joined)
        self.assertNotIn("not pushed", joined)  # removed, harness review 2026-10-08
        self.assertIn("no tag v0.24.9", joined)
        self.assertNotIn("running note", joined)  # removed, harness review 2026-12-03
        self.assertIn("gotcha 44", joined)

    def test_tag_not_pushed(self):
        out = S.findings("r", [], "0.24.9", True, False, [])
        self.assertEqual(out, ["tag v0.24.9 is not pushed - git push origin v0.24.9 (CI publishes the DLL from it)"])
        self.assertEqual(S.findings("r", [], "0.24.9", True, True, []), [])
        self.assertEqual(S.findings("r", [], "0.24.9", True, None, []), [])  # offline: no claim

    def test_claims(self):
        diff = ("+++ b/CHANGELOG.md\n+- Loads about 40% faster.\n+- Measured: 12 ms less per frame (measured A/B).\n"
                "+- Restores no longer hang.\n- - an old 50% line\n+- 3x less garbage\n")
        self.assertEqual(S.claims(diff), ["- Loads about 40% faster.", "- 3x less garbage"])

    def test_unreviewed_tasks_with_unpushed_commits(self):
        d = tempfile.mkdtemp()
        try:
            os.makedirs(os.path.join(d, "tasks"))
            rows = [{"id": "T-0001", "status": "built", "checker": True, "commits": ["abc1234"]},
                    {"id": "T-0002", "status": "built", "checker": True, "commits": ["abc1234"],
                     "reviews": [{"verdict": "accept", "commits": ["abc1234"]}]},
                    {"id": "T-0003", "status": "built", "checker": True, "commits": ["fff0000"]},
                    {"id": "T-0004", "status": "built", "checker": False, "commits": ["abc1234"]},
                    {"id": "T-0005", "status": "built", "checker": True, "commits": ["abc1234", "abc9999"],
                     "reviews": [{"verdict": "accept", "commits": ["abc1234"]}]}]
            with open(os.path.join(d, "tasks", "tasks.jsonl"), "w") as f:
                f.write("\n".join(json.dumps(r) for r in rows) + "\n")
            self.assertEqual(S.unreviewed_tasks(d, ["abc1234deadbeef"]), ["T-0001", "T-0005"])
            self.assertEqual(S.unreviewed_tasks(d, []), [])
        finally:
            shutil.rmtree(d)

    HANDOFF = ("# x\n\n## Where we are (replaced at each handoff)\n\n"
               "- **run A:** done. **Next:** answer T-0001 / T-0002 /\n  T-0003; the chain's next run.\n\n"
               "- **run B:** done. **Next:** answered 2026-10-19 (below).\n\n"
               "- **Standing:** answer T-0004 is not a Next line.\n\n"
               "## Where everything else lives\n\n**Next:** answer T-0005\n")

    def test_stale_handoff(self):
        tasks = {"T-0001": {"status": "todo", "question": "which?", "needs": "author-decision"},
                 "T-0002": {"status": "todo", "question": None, "needs": "none"},           # answered
                 "T-0003": {"status": "wontfix", "question": "left over", "needs": "none"},  # closed
                 "T-0004": {"status": "done"}, "T-0005": {"status": "done"}}
        # wrapped ids are joined; 'answered' is no ask; only Next lines inside Where we are count
        self.assertEqual(S.stale_handoff(self.HANDOFF, tasks), ["T-0002", "T-0003"])
        tasks["T-0002"]["question"] = "back"
        tasks["T-0003"]["status"] = "todo"
        self.assertEqual(S.stale_handoff(self.HANDOFF.replace("\n", "\r\n"), tasks), [])
        self.assertEqual(S.stale_handoff(self.HANDOFF, {}), [])   # no task file: no opinion
        self.assertEqual(S.stale_handoff("no section", tasks), [])

    def test_unknown_id_is_stale(self):
        self.assertEqual(S.stale_handoff(self.HANDOFF, {"T-0001": {"status": "todo", "question": "q"}}),
                         ["T-0002", "T-0003"])

    def test_stale_finding(self):
        out = S.findings("r", [], None, None, None, [], [], ["T-0152", "T-0153"])
        self.assertEqual(len(out), 1)
        self.assertIn("answer T-0152, T-0153", out[0])
        self.assertIn("Where we are", out[0])

    def test_unreviewed_finding_names_the_checker(self):
        out = S.findings("r", [], None, None, None, [], ["T-0009"])
        self.assertEqual(len(out), 1)
        self.assertIn("forest-checker", out[0])
        self.assertIn("before pushing", out[0])

    def test_cloud_thread_gate_is_the_pull_request(self):
        # a cloud thread pushes as it goes: the finding must not wait for an unpushed commit (T-0714)
        out = S.findings("r", [], None, None, None, [], ["T-0009"], (), True)
        self.assertIn("before the pull request", out[0])
        self.assertTrue(S.is_cloud({"CLAUDE_CODE_REMOTE": "true"}))
        self.assertFalse(S.is_cloud({"CLAUDE_CODE_REMOTE": "true", "FOREST_SESSION": "local"}))


class CloudThread(unittest.TestCase):
    """The context cap is the PC sessions'; a cloud project thread gets no warning (docs/areas/cloud.md)."""

    def run_hook(self, context, **env):
        d = tempfile.mkdtemp()
        try:
            path = os.path.join(d, "t.jsonl")
            with open(path, "w", encoding="utf-8") as f:
                f.write(json.dumps({"type": "assistant", "message": {"usage": {
                    "input_tokens": 1, "cache_read_input_tokens": context - 1,
                    "cache_creation_input_tokens": 0}}}) + "\n")
            e = {k: v for k, v in os.environ.items() if k not in ("CLAUDE_CODE_REMOTE", "FOREST_SESSION")}
            e.update(env, TMP=d, TEMP=d, TMPDIR=d)  # the hook's once-per-step mark goes to the temp folder
            payload = dict(bash("ls"), transcript_path=path, session_id="cloud-test")
            p = subprocess.run([sys.executable, os.path.join(HERE, "..", "hooks", "pre_tool.py")],
                               input=json.dumps(payload), capture_output=True, text=True, timeout=60, env=e)
            self.assertEqual(p.returncode, 0, p.stderr)
            return p.stdout
        finally:
            shutil.rmtree(d, ignore_errors=True)

    def test_is_cloud(self):
        self.assertTrue(P.is_cloud({"CLAUDE_CODE_REMOTE": "true"}))
        self.assertFalse(P.is_cloud({}))
        self.assertFalse(P.is_cloud({"CLAUDE_CODE_REMOTE": "true", "FOREST_SESSION": "local"}))

    def test_the_cap_warns_on_the_pc_and_not_in_the_cloud(self):
        self.assertIn("past the 250k cap", self.run_hook(300000))
        self.assertEqual(self.run_hook(300000, CLAUDE_CODE_REMOTE="true"), "")
        self.assertIn("past the 250k cap", self.run_hook(300000, CLAUDE_CODE_REMOTE="true", FOREST_SESSION="local"))
        self.assertEqual(self.run_hook(100000), "")


class ContextCap(unittest.TestCase):
    def write(self, d, context):
        path = os.path.join(d, "t.jsonl")
        with open(path, "w", encoding="utf-8") as f:
            f.write(json.dumps({"type": "assistant", "message": {"usage": {
                "input_tokens": 1, "cache_read_input_tokens": context - 1, "cache_creation_input_tokens": 0}}}) + "\n")
        return {"transcript_path": path, "session_id": "s1"}

    def test_warns_once_per_step_past_the_cap(self):
        d = tempfile.mkdtemp()
        try:
            self.assertIsNone(P.context_cap(self.write(d, 240000), d))
            kind, reason = P.context_cap(self.write(d, 251000), d)
            self.assertEqual(kind, "warn")
            self.assertIn("251k, past the 250k cap", reason)
            self.assertIsNone(P.context_cap(self.write(d, 270000), d))  # same 25k step
            self.assertEqual(P.context_cap(self.write(d, 276000), d)[0], "warn")
        finally:
            shutil.rmtree(d)

    def test_a_subagent_is_not_warned(self):
        d = tempfile.mkdtemp()
        try:
            payload = dict(self.write(d, 300000), agent_id="a1")
            self.assertIsNone(P.context_cap(payload, d))
            self.assertEqual(P.context_cap(self.write(d, 300000), d)[0], "warn")  # main's mark untouched
        finally:
            shutil.rmtree(d)

    def test_no_transcript_is_no_opinion(self):
        self.assertIsNone(P.context_cap({}))

    def test_same_cap_as_the_loop(self):
        sys.path.insert(0, os.path.join(HERE, ".."))
        import loop
        self.assertEqual(P.CONTEXT_CAP, loop.MAX_CONTEXT)


if __name__ == "__main__":
    unittest.main()
