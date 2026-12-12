"""Release bump: set the version in ForestOverlay.csproj + src/Plugin.cs and add
the CHANGELOG.md section, keeping each file's BOM and line endings.

    python scripts/bump.py 0.24.248 "New: First bullet." "Fixed: Second bullet."
    python scripts/bump.py 0.24.248 -f notes.md      # bullets from a file, one "- Group: ..." line each

Every bullet starts with its group - New:, Changed: or Fixed: - and an untagged one is refused
(T-0610): promote.py folds the pre-release sections since the last stable release into one grouped
changelog by those tags.
    python scripts/bump.py --by lane-2 0.24.248 "..."  # the release lock's holder (default main)

One plugin release at a time (T-0508): before it edits anything it takes the shared release lock
(`loop.py lock`, in the git common dir) for --by and keeps it - the release skill frees it after the
post-release smoke (`loop.py lock release release --by <who>`). Held by someone else: it refuses,
naming the holder and since when.

It also marks the release's tasks: built plugin tasks whose commits are all in
HEAD become `released` in tasks/tasks.jsonl (docs/harness.md 6c) - and it refuses,
before editing anything, if one of them has no checker accept (router rule 10).

It does not commit, tag or push: the rest is the `release` skill
(.claude/skills/release/SKILL.md). Fails loudly if anything does not match, so a release chain joined
with && stops (gotcha 65)."""
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import tasks as T  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def rw(path, fn):
    raw = open(path, "rb").read()
    bom = raw.startswith(b"\xef\xbb\xbf")
    text = (raw[3:] if bom else raw).decode("utf-8")
    crlf = "\r\n" in text
    out = fn(text.replace("\r\n", "\n"))
    if crlf:
        out = out.replace("\n", "\r\n")
    open(path, "wb").write((b"\xef\xbb\xbf" if bom else b"") + out.encode("utf-8"))


def holder(argv):
    """(--by's value or "main", argv without it)."""
    if "--by" in argv:
        i = argv.index("--by")
        if i + 1 >= len(argv):
            sys.exit("--by needs a name (the lane's worker: main, lane-2)")
        return argv[i + 1], argv[:i] + argv[i + 2:]
    return "main", list(argv)


GROUPS = ("New", "Changed", "Fixed")


def tagged_bullets(lines):
    """['- New: text', ...] from raw bullet lines; exits naming the first one without a group tag."""
    out = []
    for raw in lines:
        raw = raw.strip()
        if not raw:
            continue
        text = raw[1:].strip() if raw[0] in "-*" else raw
        m = re.match(r"(%s)\s*:\s*(\S.*)$" % "|".join(GROUPS), text, re.I)
        if not m:
            sys.exit('bullet without a group: "%s" - start it with New:, Changed: or Fixed: '
                     "(promote.py groups the milestone's changelog by it)" % text[:60])
        out.append("- %s: %s" % (m.group(1).capitalize(), m.group(2).strip()))
    return out


def take_release_lock(by):
    import loop as L
    try:
        took = L.take_lock("release", by)
    except L.LoopError as e:
        sys.exit(str(e))
    if took:
        print("the release lock is taken by %s - free it after the post-release smoke: "
              "`python scripts/loop.py lock release release --by %s`" % (by, by))


def main():
    by, argv = holder(sys.argv)
    if len(argv) < 3 or not re.fullmatch(r"\d+\.\d+\.\d+", argv[1]):
        sys.exit(__doc__)
    new = argv[1]
    if argv[2] == "-f":
        lines = open(argv[3], encoding="utf-8").read().splitlines()
    else:
        lines = argv[2:]
    bullets = "\n".join(tagged_bullets(lines))
    if not bullets:
        sys.exit("no changelog bullets")

    def csproj(t):
        for tag, val in (("Version", new), ("AssemblyVersion", new + ".0"), ("FileVersion", new + ".0")):
            t, n = re.subn(r"<%s>[^<]+</%s>" % (tag, tag), "<%s>%s</%s>" % (tag, val, tag), t)
            if n != 1:
                sys.exit("csproj: %s found %d times" % (tag, n))
        return t

    def plugin(t):
        t, n = re.subn(r'PluginVersion = "[^"]+"', 'PluginVersion = "%s"' % new, t)
        if n != 1:
            sys.exit("Plugin.cs: PluginVersion found %d times" % n)
        return t

    def changelog(t):
        if "\n## v%s " % new in t:
            sys.exit("CHANGELOG already has v" + new)
        i = t.index("\n## v")
        return t[:i] + "\n## v%s - %s\n\n%s\n" % (new, datetime.date.today().isoformat(), bullets) + t[i:]

    # git is slow: ask it before taking the lock, and remember the answers. Inside the lock the
    # plan is made again on the fresh file, which asks git only about commits not seen yet.
    def cached(fn):
        memo = {}

        def call(arg):
            key = tuple(arg) if isinstance(arg, list) else arg
            if key not in memo:
                memo[key] = fn(arg)
            return memo[key]
        return call

    in_head = cached(lambda c: T.git_ok(["merge-base", "--is-ancestor", c, "HEAD"]))
    files_of = cached(T.commit_files)
    tag_of = cached(T.first_tag)
    try:
        T.release_plan(T.load(T.TASKS), new, in_head, tag_of, files_of)
    except T.TaskError as e:
        sys.exit(str(e))
    take_release_lock(by)  # one release at a time; before any file is edited

    with T.locked(T.TASKS):  # load -> save of the task file is one step
        all_tasks = T.load(T.TASKS)
        try:
            T.validate(all_tasks)  # save() validates too; fail here, before any file is edited
            plan = T.release_plan(all_tasks, new, in_head, tag_of, files_of)
        except T.TaskError as e:
            sys.exit(str(e))

        rw(os.path.join(ROOT, "ForestOverlay.csproj"), csproj)
        rw(os.path.join(ROOT, "src", "Plugin.cs"), plugin)
        rw(os.path.join(ROOT, "CHANGELOG.md"), changelog)
        T.mark_released(all_tasks, plan)
        T.save(all_tasks, T.TASKS, T.VIEW)
        print("bumped to", new)
        for task, release in plan:
            print("released:", task["id"], release, task["title"])


if __name__ == "__main__":
    main()
