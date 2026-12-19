import json, html
ROOT="/home/user/forest-speedrun-tool/"
old_css=open(ROOT+"site/ForestSite/wwwroot/style.css",encoding="utf-8-sig").read()
new_css=open(ROOT+"tasks/notes/T-0961-tools/new.css",encoding="utf-8").read()
FONT='<link rel="preconnect" href="https://fonts.googleapis.com"><link rel="preconnect" href="https://fonts.gstatic.com" crossorigin><link href="https://fonts.googleapis.com/css2?family=Anton&family=Montserrat:wght@400;500;600&display=swap" rel="stylesheet">'
# runner, time, date, when set, kind: "" tool, "src" speedrun.com, tool best under an src row, tag
ROWS=[("Kelviner","11:42.310","Dec 14","#1","src","12:03.870",""),
      ("maks","11:58.004","Dec 17","#2","","",""),
      ("Birchwood","12:07.551","Dec 9","#2","","","own"),
      ("TomTheLogger","12:31.118","Nov 30","#3","","","approved"),
      ("spookyghost","12:44.902","Dec 2","#5","src","",""),
      ("a_very_long_runner_name_for_the_ellipsis","13:02.660","Oct 21","#4","","",""),
      ("Hollow","13:19.027","Dec 18","#7","","",""),
      ("pinecone","13:40.415","Nov 11","#6","","","")]
def old(state):
    if state=="empty":
        body='<p class="sub">0 runners</p><p class="empty">No runs yet.</p>'
    else:
        tr=""
        for i,(n,t,d,w,k,tool,tag) in enumerate(ROWS):
            name=f'<a href="#">{n}</a>'
            if k=="src":
                name+='<span class="tag">SRC</span>'
                if tool: name+=f'<div class="sub">Best with the tool <a href="#">{tool}</a></div>'
            if tag=="approved": name+='<div class="sub">approved by a moderator</div>'
            cls=f' class="p{i+1}"' if i<3 else ""
            tr+=f'<tr{cls}><td class="r">{i+1}</td><td class="name">{name}</td><td class="r">{t}</td><td class="r wide">{d}</td><td class="r wide">{w}</td></tr>'
        body=('<p class="sub">8 runners · suggested plane spawn: Beach</p><div class="tablewrap"><table class="board"><thead><tr><th class="r">#</th><th>Runner</th><th class="r">Time</th>'
              '<th class="r wide">Date</th><th class="r wide">When set</th></tr></thead><tbody>'+tr+'</tbody></table></div>')
    return ('<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'+FONT+'<style>'+old_css+'</style></head><body>'
      '<header class="top"><a class="brand" href="#">THE FOREST <span>practice runs</span></a><nav><a class="on" href="#">Spots</a><a href="#">Compare</a><a href="#">About</a><a class="me" href="#">Birchwood</a></nav></header>'
      '<main id="view"><h1>Any%</h1><p class="note">Each runner\'s fastest verified time.</p>'
      '<div class="chips"><a class="chip on">All difficulties</a><a class="chip">Peaceful</a><a class="chip">Normal</a><a class="chip">Hard</a></div>'
      '<div class="chips"><a class="chip on">Top times</a><a class="chip">Recent</a></div>'+body+'</main>'
      '<footer class="foot">A community tool, not affiliated with or endorsed by Endnight Games. The Forest is a trademark of Endnight Games Ltd.</footer></body></html>')
CATS=[("Any%","11:42.310","Kelviner",8,"Dec 18","12:07.551 · #3"),("No skips","19:05.772","maks",5,"Dec 16",""),("100%","1:12:40.019","Hollow",3,"Dec 11","1:20:02.440 · #2"),
      ("All cassettes","34:18.250","pinecone",4,"Nov 29",""),("Vegan","27:51.604","Kelviner",2,"Nov 20",""),("Glitchless","24:09.133","TomTheLogger",6,"Dec 17","")]
# Inside a frame nothing navigates: a link with data-go asks the mock to switch screens,
# RULES and the choose-one words work in place.
JS="""<script>
document.addEventListener("click", e => {
  const a = e.target.closest("a"); if (!a) return;
  e.preventDefault();
  if (a.dataset.go) { parent.postMessage({ go: a.dataset.go }, "*"); return; }
  if (a.dataset.rules !== undefined) { const r = document.querySelector(".rules"); const on = r.classList.toggle("open"); a.classList.toggle("on", on); a.setAttribute("aria-expanded", on); return; }
  const w = a.closest(".words"); if (w) w.querySelectorAll("a").forEach(x => { x.classList.toggle("sel", x === a); });
});
</script>"""
def shell(body, out):
    tabs='<nav class="tabs"><a class="sel" aria-current="page" href="#" data-go="p=list">RUNS</a><a href="#">PRACTICE</a><a href="#">COMPARE</a><a href="#">INSTALL</a></nav>'
    acct='<a class="act acct" href="#">Sign in</a>' if out else '<a class="act acct name" href="#" title="Signed in">Birchwood</a>'
    return ('<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'+FONT+'<style>'+new_css+'</style></head><body>'
      f'<header class="top b"><div class="page"><div class="line"><a class="brand" href="#" data-go="p=list">FOREST OVERLAY</a>{tabs}{acct}</div></div></header>'
      '<main class="page">'+body+'</main>'
      '<footer><div class="page"><span>A community tool, not affiliated with or endorsed by Endnight Games. The Forest is a trademark of Endnight Games Ltd.</span><nav><a class="act" href="#">GitHub</a><a class="act" href="#">Discord</a></nav></div></footer>'+JS+'</body></html>')
def catlist(state):
    out = state=="out"
    rows=""
    for n,rec,by,cnt,last,pb in CATS:
        norun = state=="empty"
        rows+=(f'<div class="crow"><span class="cn"><a href="#" data-go="p=board">{n}</a></span>'
               f'<span class="rec">{"" if norun else rec}</span><span class="by">{"" if norun else by}</span>'
               f'<span class="g">{0 if norun else cnt}</span><span class="g">{"" if norun else last}</span>'
               +("" if out else f'<span class="pb">{"" if norun else pb}</span>')+'</div>')
    head=('<div class="bhead"><span>CATEGORY</span><span class="r rec">RECORD</span><span class="by">BY</span><span class="r g">RUNNERS</span><span class="r g">LATEST RUN</span>'
          +("" if out else '<span class="r pb">PB</span>')+'</div>')
    css='<style>.cats{grid-template-columns:1fr max-content max-content max-content max-content}</style>' if out else ""
    return shell(css+'<div class="cats">'+head+rows+'</div>', out)
def board(layout,state):
    out = state=="out"
    if state=="empty":
        tbl='<div class="empty">No runs yet.</div>'
        meta="Plane spawn Beach"
    else:
        rows=""
        for i,(n,t,d,w,k,tool,tag) in enumerate(ROWS):
            own = tag=="own" and not out
            cls="brow"+(" first" if i==0 else "")+(" own" if own else "")
            tg='<span class="tag" title="Verified on speedrun.com">SRC</span>' if k=="src" else ('<span class="tag" title="Approved by a moderator">Approved</span>' if tag=="approved" else "")
            under=f'<span class="under">Best with the tool <a href="#">{tool}</a></span>' if tool else ""
            e=html.escape(n)
            rows+=f'<div class="{cls}"><span class="rk">{i+1}</span><span class="nm"><span class="l1"><span class="n" title="{e}"><a href="#">{e}</a></span>{tg}</span>{under}</span><span class="tm">{t}</span><span class="dt">{d}</span></div>'
        tbl=('<div class="board"><div class="bhead"><span class="r">#</span><span>RUNNER</span><span class="r tm">TIME</span><span class="r dt">DATE</span></div>'+rows+'</div>')
        meta="8 runners · plane spawn Beach"
    rules=('<div class="rules"><div class="bhead">RULES</div><dl><dt>Time starts</dt><dd>First control after the plane crash</dd><dt>Time ends</dt><dd>The final choice at the end of the lab</dd>'
           '<dt>Difficulty</dt><dd>Any</dd><dt>Not allowed</dt><dd>Console commands, save loading, mods other than the allowed list</dd></dl></div>')
    chev='<i class="chev" aria-hidden="true"></i>' if layout=="rail" else ""
    acts='<div class="acts"><a class="act" href="#" data-rules aria-expanded="false">Rules</a><a class="act" href="#">speedrun.com ↗</a></div>'
    if layout=="row":
        head=('<nav class="catrow" aria-label="Categories">'+"".join(f'<a href="#"{" class=sel aria-current=page" if i==0 else ""}>{c[0]}</a>' for i,c in enumerate(CATS))+'</nav>'
              '<div class="headrow"><div class="meta">'+meta+'</div>'+acts+'</div>')
    else:
        head='<div class="headrow"><div><h1>Any%'+chev+'</h1><div class="meta">'+meta+'</div></div>'+acts+'</div>'
    body=(head+rules+
      '<div class="picks"><div class="words" aria-label="Difficulty"><a class="sel" href="#">All</a><a href="#">Peaceful</a><a href="#">Normal</a><a href="#">Hard</a></div>'
      '<div class="words" aria-label="Order"><a class="sel" href="#">Top times</a><a href="#">Recent</a></div></div>'+tbl)
    if layout=="rail":
        r='<nav class="rail" aria-label="Categories"><div class="bhead">CATEGORIES</div>'+"".join(f'<a href="#"{" class=sel aria-current=page" if i==0 else ""}><span>{c[0]}</span><em>{c[1]}</em></a>' for i,c in enumerate(CATS))+'</nav>'
        body='<div class="withrail">'+r+'<div>'+body+'</div></div>'
    return shell(body, out)
def old_out(s):
    return old("board" if s=="out" else s).replace('<a class="me" href="#">Birchwood</a>','' if s=="out" else '<a class="me" href="#">Birchwood</a>').replace("</body>",JS+"</body>")
def old_home(s):
    # the site's home today: the Official runs block is its list of categories
    d=old("board")
    a=d.index('<main id="view">'); z=d.index('</main>')
    groups="".join(f'<div class="subgroup"><h3 class="fold"><button type="button"><span class="caret">▾</span>{c[0]}<span class="count">{c[3]}</span></button></h3>'
      f'<ul class="spots"><li><a href="#"><span class="name">{c[2]}</span><span class="meta">{c[4]}</span><span class="best">{c[1]}</span></a></li></ul></div>' for c in CATS[:3])
    home=('<main id="view"><h1>Spots</h1><p class="note">Practice segments and everyone\'s runs of them: lines, ghosts and splits, recorded by ForestOverlay in game.</p>'
      '<div class="official"><section class="group"><h2 class="fold"><button type="button"><span class="caret">▾</span>Official runs<span class="count">28</span></button></h2>'
      '<p class="note">Each runner\'s best finished run mode run in the published categories, fastest first.</p><button class="chip" type="button">Show recent runs</button>'+groups+'</section></div>')
    return (d[:a]+home+d[z:]).replace("</body>",JS+"</body>")
docs={}
for s in ("board","empty","out"):
    docs["now-board-"+s]=old_out(s)
    docs["now-list-"+s]=old_home(s)
    docs["list-"+s]=catlist(s)
    for c in ("page","rail","row"):
        docs[f"{c}-{s}"]=board(c,s)
page='''<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Forest Overlay - the website's shell and a category board, mock (T-0961)</title>
<!-- T-0961, revision 1 (2026-12-19): the first frame of the website's
     UI pass - the page shell (title, nav, footer) with a category board
     in it. Every other page copies this frame.
     Left: the site as it is (its real style.css, the board's real markup).
     Right: the proposal, in the overlay's look (white text, yellow = the
     open tab / own row, band for the column names, choose-one as
     underlined words, bare-capital actions, grey tags after a name) with
     a website's mechanics (a fluid page, real links, hover, page scroll).
     Revision 2 (2026-12-19), after forest-ux's read: the own row is a
     yellow name on a stronger tint, the second time in a row is its own
     link, phone targets padded to 44 px, tags 12 px, a signed-out state,
     the footer keeps the trademark line.
     Revision 3 (2026-12-19), the author's review of rev 2. Decided: the
     header is one line (title, tabs, account); no "place when set"
     column; RULES opens in place; the speedrun.com link stays for now.
     Fixed: a click inside a frame loaded the mock into itself (a "#"
     link in a srcdoc frame resolves against the mock's own address);
     links now work in place. Open, the switch CATEGORIES, each drawn as
     real screens: A a list of the boards and a board per page, B the
     categories beside the board, C a row of words on top.
     Runner names and times are made up. Notes:
     tasks/notes/site-ui-audit-2026-12-19.md. -->
<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Montserrat:wght@400;500;600&display=swap" rel="stylesheet">
<style>
  html,body{margin:0;background:#111;color:#ddd;font-family:Montserrat,"Segoe UI",Arial,sans-serif}
  .bar{display:flex;flex-wrap:wrap;gap:6px;padding:10px 12px 4px;align-items:center}
  .bar b{font-size:12px;letter-spacing:.08em;color:#888;margin:0 6px 0 14px} .bar b:first-child{margin-left:0}
  .bar button{background:#1c1c1c;color:#ccc;border:1px solid #333;padding:7px 11px;font:600 12px Montserrat,"Segoe UI",Arial,sans-serif;letter-spacing:.06em;cursor:pointer}
  .bar [hidden]{display:none}
  .bar button.on{background:rgb(227,195,0);color:#000;border-color:rgb(227,195,0)}
  .note{padding:4px 12px 10px;font-size:13px;color:#aaa;max-width:1100px;line-height:1.45;min-height:38px}
  .pair{display:flex;gap:12px;padding:0 12px 24px;align-items:flex-start;justify-content:center}
  .side{flex:0 0 auto} .side h2{margin:0 0 6px;font-size:12px;font-weight:600;letter-spacing:.08em;color:#888}
  .fit{position:relative;overflow:hidden;border:1px solid #333;background:#000}
  .fit iframe{position:absolute;left:0;top:0;border:0;transform-origin:0 0;background:#000}
</style>
</head>
<body>
<div class="bar">
  <b>CATEGORIES</b><button data-k="c" data-v="page">A: A LIST, THEN THE BOARD</button><button data-k="c" data-v="rail">B: BESIDE THE BOARD</button><button data-k="c" data-v="row">C: A ROW ON TOP</button>
  <b id="pl">SCREEN</b><button data-k="p" data-v="list">THE LIST</button><button data-k="p" data-v="board">A BOARD</button>
  <b>WIDTH</b><button data-k="w" data-v="d">DESKTOP</button><button data-k="w" data-v="m">PHONE</button>
  <b>STATE</b><button data-k="s" data-v="board">RUNS</button><button data-k="s" data-v="empty">NO RUNS</button><button data-k="s" data-v="out">SIGNED OUT</button>
</div>
<div class="note" id="note"></div>
<div class="pair">
  <div class="side"><h2>NOW</h2><div class="fit" id="fn"><iframe id="in" title="The site now"></iframe></div></div>
  <div class="side"><h2>NEW</h2><div class="fit" id="fw"><iframe id="iw" title="The proposal"></iframe></div></div>
</div>
<script>
const DOCS = __DOCS__;
const NOTES = {
  page: "A: RUNS opens a list of every category with its record, who holds it, how many runners and the signed-in runner's PB. A category opens its board; RUNS leads back. Two screens, and the list is where a visitor lands.",
  rail: "B: the categories sit beside the board with their records, as in the game's Runs tab. One screen: RUNS opens the first board. On a phone the heading opens the list in place.",
  row: "C: the categories are a row of words over the board and the open one is the heading. One screen, nothing beside the board; the row wraps as categories are added.",
};
const st = { c: "page", p: "list", w: "d", s: "board" };
const W = { d: [1366, 768], m: [375, 740] };
function draw() {
  document.querySelectorAll(".bar button").forEach(b => b.classList.toggle("on", st[b.dataset.k] === b.dataset.v));
  document.getElementById("note").textContent = NOTES[st.c] + " Click inside the new page: categories, RUNS, RULES and the underlined words work.";
  const two = st.c === "page";
  document.getElementById("pl").hidden = !two;
  document.querySelectorAll('[data-k="p"]').forEach(x => x.hidden = !two);
  const key = two && st.p === "list" ? "list" : st.c;
  const [w, h] = W[st.w];
  const room = (document.documentElement.clientWidth - 24 - 12 - 4) / 2;
  const k = Math.min(1, room / w);
  for (const [fit, frame, doc] of [["fn", "in", "now-" + (key === "list" ? "list" : "board") + "-" + st.s], ["fw", "iw", key + "-" + st.s]]) {
    const f = document.getElementById(fit), i = document.getElementById(frame);
    f.style.width = Math.round(w * k) + "px"; f.style.height = Math.round(h * k) + "px";
    i.style.width = w + "px"; i.style.height = h + "px"; i.style.transform = "scale(" + k + ")";
    if (i.dataset.doc !== doc) { i.dataset.doc = doc; i.srcdoc = DOCS[doc]; }
  }
}
document.querySelector(".bar").addEventListener("click", e => { const b = e.target.closest("button"); if (b) { st[b.dataset.k] = b.dataset.v; draw(); } });
window.addEventListener("message", e => { const g = e.data && e.data.go; if (typeof g !== "string") return; const [k, v] = g.split("="); if (k in st) { st[k] = v; draw(); } });
if (location.hash) for (const p of location.hash.slice(1).split(",")) { const [k, v] = p.split("="); if (k in st) st[k] = v; }
window.addEventListener("resize", draw);
draw();
</script>
</body>
</html>
'''
out=page.replace("__DOCS__",json.dumps(docs).replace("</","<\\/"))
open(ROOT+"docs/mocks/T-0961-board.html","w",encoding="utf-8",newline="\n").write(out)
print(len(out))
