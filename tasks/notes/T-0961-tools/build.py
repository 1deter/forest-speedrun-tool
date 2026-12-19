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
def new(variant,rail,state):
    out = state=="out"
    tabs='<nav class="tabs"><a class="sel" aria-current="page" href="#">RUNS</a><a href="#">PRACTICE</a><a href="#">COMPARE</a><a href="#">INSTALL</a></nav>'
    acct='<a class="act acct" href="#">Sign in</a>' if out else '<a class="act acct name" href="#" title="Signed in">Birchwood</a>'
    if variant in ("a","c"):
        top=f'<header class="top a{" c" if variant=="c" else ""} page"><div class="line"><a class="brand" href="#">FOREST OVERLAY</a>{acct}</div>{tabs}</header>'
    else:
        top=f'<header class="top b"><div class="page"><div class="line"><a class="brand" href="#">FOREST OVERLAY</a>{tabs}{acct}</div></div></header>'
    if state=="empty":
        board='<div class="empty">No runs yet.</div>'
        meta="Plane spawn Beach"
    else:
        rows=""
        for i,(n,t,d,w,k,tool,tag) in enumerate(ROWS):
            own = tag=="own" and not out
            cls="brow"+(" first" if i==0 else "")+(" own" if own else "")
            tg='<span class="tag" title="Verified on speedrun.com">SRC</span>' if k=="src" else ('<span class="tag" title="Approved by a moderator">Approved</span>' if tag=="approved" else "")
            under=f'<span class="under">Best with the tool <a href="#">{tool}</a></span>' if tool else ""
            e=html.escape(n)
            rows+=f'<div class="{cls}"><span class="rk">{i+1}</span><span class="nm"><span class="l1"><span class="n" title="{e}"><a href="#">{e}</a></span>{tg}</span>{under}</span><span class="tm">{t}</span><span class="dt">{d}</span><span class="ws">{w}</span></div>'
        board=('<div class="board"><div class="bhead"><span class="r">#</span><span>RUNNER</span><span class="r tm">TIME</span><span class="r dt">DATE</span><span class="r ws" title="Its place on the board the day it was set">PLACE WHEN SET</span></div>'+rows+'</div>')
        meta="8 runners · plane spawn Beach"
    chev='<i class="chev" aria-hidden="true"></i>' if rail else ""
    body=('<div class="headrow"><div><h1>Any%'+chev+'</h1><div class="meta">'+meta+'</div></div><div class="acts"><a class="act" href="#">Rules</a><a class="act" href="#">speedrun.com ↗</a></div></div>'
      '<div class="picks"><div class="words" aria-label="Difficulty"><a class="sel" aria-current="true" href="#">All</a><a href="#">Peaceful</a><a href="#">Normal</a><a href="#">Hard</a></div>'
      '<div class="words" aria-label="Order"><a class="sel" aria-current="true" href="#">Top times</a><a href="#">Recent</a></div></div>'+board)
    if rail:
        cats=[("Any%","11:42.310",1),("No skips","19:05.772",0),("100%","1:12:40.019",0),("All cassettes","34:18.250",0),("Vegan","27:51.604",0),("Glitchless","24:09.133",0)]
        r='<nav class="rail" aria-label="Categories"><div class="bhead">CATEGORIES</div>'+"".join(f'<a href="#"{" class=sel aria-current=page" if s else ""}><span>{n}</span><em>{t}</em></a>' for n,t,s in cats)+'</nav>'
        body='<div class="withrail">'+r+'<div>'+body+'</div></div>'
    return ('<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'+FONT+'<style>'+new_css+'</style></head><body>'+top+
      '<main class="page">'+body+'</main>'
      '<footer><div class="page"><span>A community tool, not affiliated with or endorsed by Endnight Games. The Forest is a trademark of Endnight Games Ltd.</span><nav><a class="act" href="#">GitHub</a><a class="act" href="#">Discord</a></nav></div></footer></body></html>')
def old_out(s):
    return old("board" if s=="out" else s).replace('<a class="me" href="#">Birchwood</a>','' if s=="out" else '<a class="me" href="#">Birchwood</a>')
docs={}
for s in ("board","empty","out"):
    docs["now-"+s]=old_out(s)
    for v in "abc":
        for c in ("page","rail"):
            docs[f"{v}-{c}-{s}"]=new(v,c=="rail",s)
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
     Two open questions, each a switch. HEADER: A the game menu's frame
     (title line, then the tabs as large words), B the same with the tabs
     at sub-tab size, C one line as most sites have. CATEGORIES: a page
     of their own, or listed beside the board as in the game's Runs tab.
     Revision 2 (2026-12-19), after forest-ux's read: the own row is a
     yellow name on a stronger tint, the second time in a row is its own
     link, phone targets padded to 44 px, tags 12 px, a signed-out state,
     the footer keeps the trademark line.
     Not drawn yet: the trail (it starts one level down, on an attempt:
     on a board the lit RUNS tab is already the way back).
     Runner names and times are made up. Notes:
     tasks/notes/site-ui-audit-2026-12-19.md. -->
<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Montserrat:wght@400;500;600&display=swap" rel="stylesheet">
<style>
  html,body{margin:0;background:#111;color:#ddd;font-family:Montserrat,"Segoe UI",Arial,sans-serif}
  .bar{display:flex;flex-wrap:wrap;gap:6px;padding:10px 12px 4px;align-items:center}
  .bar b{font-size:12px;letter-spacing:.08em;color:#888;margin:0 6px 0 14px} .bar b:first-child{margin-left:0}
  .bar button{background:#1c1c1c;color:#ccc;border:1px solid #333;padding:7px 11px;font:600 12px Montserrat,"Segoe UI",Arial,sans-serif;letter-spacing:.06em;cursor:pointer}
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
  <b>HEADER</b><button data-k="v" data-v="a">A: THE MENU'S FRAME</button><button data-k="v" data-v="c">B: THE MENU'S FRAME, SMALLER TABS</button><button data-k="v" data-v="b">C: ONE LINE</button>
  <b>CATEGORIES</b><button data-k="c" data-v="page">A PAGE OF THEIR OWN</button><button data-k="c" data-v="rail">BESIDE THE BOARD</button>
  <b>WIDTH</b><button data-k="w" data-v="d">DESKTOP</button><button data-k="w" data-v="m">PHONE</button>
  <b>STATE</b><button data-k="s" data-v="board">BOARD</button><button data-k="s" data-v="empty">NO RUNS</button><button data-k="s" data-v="out">SIGNED OUT</button>
</div>
<div class="note" id="note"></div>
<div class="pair">
  <div class="side"><h2>NOW</h2><div class="fit" id="fn"><iframe id="in" title="The site now"></iframe></div></div>
  <div class="side"><h2>NEW</h2><div class="fit" id="fw"><iframe id="iw" title="The proposal"></iframe></div></div>
</div>
<script>
const DOCS = __DOCS__;
const NOTES = {
  a: "A: the title sits small at the top left and the tabs are large words, as in the game's menu, so the site reads as the same tool. Costs about 40 px more height than B.",
  c: "B: the menu's frame with the tabs at sub-tab size, the open one white with the yellow underline. The page heading stays the largest thing on the page.",
  b: "C: the title and the tabs share one line, as on most sites. Leaves the most room for the board.",
};
const CATS = {
  page: "Categories: RUNS opens a list of the boards and each board is a page (drawn next).",
  rail: "Categories: listed beside the board with each record, as in the game's Runs tab, so another board is one click. On a phone the heading opens the list in place.",
};
const st = { v: "a", c: "page", w: "d", s: "board" };
const W = { d: [1366, 768], m: [375, 740] };
function draw() {
  document.querySelectorAll(".bar button").forEach(b => b.classList.toggle("on", st[b.dataset.k] === b.dataset.v));
  document.getElementById("note").textContent = NOTES[st.v] + " " + CATS[st.c] + " A row is a link: point at one. The signed-in runner's own row is yellow. RULES opens the category's rules in place. On a phone the date columns drop and a long name is cut, never the time.";
  const [w, h] = W[st.w];
  const room = (document.documentElement.clientWidth - 24 - 12 - 4) / 2;
  const k = Math.min(1, room / w);
  for (const [fit, frame, doc] of [["fn", "in", "now-" + st.s], ["fw", "iw", st.v + "-" + st.c + "-" + st.s]]) {
    const f = document.getElementById(fit), i = document.getElementById(frame);
    f.style.width = Math.round(w * k) + "px"; f.style.height = Math.round(h * k) + "px";
    i.style.width = w + "px"; i.style.height = h + "px"; i.style.transform = "scale(" + k + ")";
    if (i.dataset.doc !== doc) { i.dataset.doc = doc; i.srcdoc = DOCS[doc]; }
  }
}
document.querySelector(".bar").addEventListener("click", e => { const b = e.target.closest("button"); if (b) { st[b.dataset.k] = b.dataset.v; draw(); } });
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
