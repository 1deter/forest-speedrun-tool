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
  // a value with a chevron opens its list in place under the row; the pick is not repeated in it
  const o = document.querySelector(".opts");
  if (a.dataset.list) {
    const was = o.dataset.for === a.getAttribute("aria-label") && !o.hidden;
    document.querySelectorAll(".val").forEach(v => v.classList.remove("open"));
    if (was) { o.hidden = true; return; }
    const cur = a.querySelector("span").textContent;
    o.replaceChildren(...a.dataset.list.split("|").filter(t => t !== cur).map(t => { const x = document.createElement("a"); x.href = "#"; x.textContent = t; x.dataset.pick = "1"; return x; }));
    o.dataset.for = a.getAttribute("aria-label"); o.className = "opts " + (a.classList.contains("ord") ? "right" : ""); o.hidden = false; a.classList.add("open");
  } else if (a.dataset.pick) {
    const v = [...document.querySelectorAll(".val")].find(v => v.getAttribute("aria-label") === o.dataset.for);
    v.querySelector("span").textContent = a.textContent; v.classList.remove("open"); o.hidden = true;
  }
});
</script>"""
MERGED=False
def shell(body, out, tab="runs", wide=False):
    if MERGED and tab=="practice": tab="runs"
    def t(k,label,go): return f'<a href="#"{" class=sel aria-current=page" if k==tab else ""}{" data-go=p="+go if go else ""}>{label}</a>'
    tabs='<nav class="tabs">'+t("runs","RUNS","list")+("" if MERGED else t("practice","PRACTICE","practice"))+t("compare","COMPARE","compare")+t("install","INSTALL","install")+'</nav>' 
    acct='<a class="act acct" href="#" data-go="p=signin">Sign in</a>' if out else '<a class="act acct name" href="#" title="Account" data-go="p=signin">Birchwood</a>'
    return ('<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'+FONT+'<style>'+new_css+'</style></head><body'+(' class="wide"' if wide else '')+'>'
      f'<header class="top b"><div class="page"><div class="line"><a class="brand" href="#" data-go="p=list">FOREST OVERLAY</a>{tabs}{acct}</div></div></header>'
      '<main class="page">'+body+'</main>'
      '<footer><div class="page"><span>A community tool, not affiliated with or endorsed by Endnight Games. The Forest is a trademark of Endnight Games Ltd.</span><nav><a class="act" href="#">GitHub</a><a class="act" href="#">Discord</a></nav></div></footer>'+JS+'</body></html>')
NORUN='<span class="norun">No runs yet</span>'
def catlist(state):
    out = state=="out"
    rows=""
    for n,rec,by,cnt,last,pb in CATS:
        norun = state=="empty"
        rows+=(f'<div class="crow"><span class="cn"><a href="#" data-go="p=board">{n}</a></span>'
               f'<span class="rec">{NORUN if norun else rec}</span><span class="by">{"" if norun else by}</span>'
               f'<span class="g">{"" if norun else cnt}</span><span class="g lt">{"" if norun else last}</span>'
               +("" if out else f'<span class="pb">{"" if norun else pb}</span>')+'</div>')
    head=('<div class="bhead"><span>CATEGORY</span><span class="rec">RECORD</span><span class="by">BY</span><span class="g">RUNNERS</span><span class="g lt">LATEST RUN</span>'
          +("" if out else '<span class="pb">PB</span>')+'</div>')
    css='<style>@media (min-width:901px){.cats{grid-template-columns:1fr max-content max-content max-content max-content}}</style>' if out else ""
    find='<div class="headrow"><label class="find"><input type="search" placeholder="Search" aria-label="Search categories and spots"></label></div>'
    return shell(css+find+'<div class="cats lst'+(" out" if out else "")+'">'+head+rows+'</div>', out)
def board(layout,state,mv='b'):
    out = state=="out"
    if state=="empty":
        tbl='<div class="empty">No runs yet. A finished run in run mode sets the first time.</div>'
        meta="Plane spawn Beach"
    else:
        rows=""
        for i,(n,t,d,w,k,tool,tag) in enumerate(ROWS):
            own = tag=="own" and not out
            cls="brow"+(" first" if i==0 else "")+(" own" if own else "")
            tg='<span class="tag" title="Verified on speedrun.com">SRC</span>' if k=="src" else ('<span class="tag" title="Approved by a moderator">Approved</span>' if tag=="approved" else "")
            under=f'<span class="under">Best with the tool <a href="#">{tool}</a></span>' if tool else ""
            e=html.escape(n)
            rows+=f'<div class="{cls}"><span class="rk">{i+1}</span><span class="nm"><span class="l1"><span class="n" title="{e}"><a href="#" data-go="p=run">{e}</a></span>{tg}</span>{under}</span><span class="tm">{t}</span><span class="dt">{d}</span></div>'
        tbl=('<div class="board"><div class="bhead"><span class="rk">#</span><span>RUNNER</span><span class="tm">TIME</span><span class="dt">DATE</span></div>'+rows+'</div>')
        meta="8 runners · plane spawn Beach"
    rules=('<div class="rules"><div class="bhead">RULES</div><dl><dt>Time starts</dt><dd>First control after the plane crash</dd><dt>Time ends</dt><dd>The final choice at the end of the lab</dd>'
           '<dt>Difficulty</dt><dd>Any</dd><dt>Plane spawn</dt><dd>Beach suggested</dd><dt>Not allowed</dt><dd>Console commands, save loading, mods other than the allowed list</dd></dl></div>')
    chev='<i class="chev" aria-hidden="true"></i>' if layout=="rail" else ""
    acts='<div class="acts"><a class="act" href="#" data-rules aria-expanded="false">Rules</a><a class="act src" href="#">speedrun.com ↗</a></div>'
    if layout=="row":
        head=('<nav class="catrow" aria-label="Categories">'+"".join(f'<a href="#"{" class=sel aria-current=page" if i==0 else ""}>{c[0]}</a>' for i,c in enumerate(CATS))+'</nav>'
              '<div class="headrow"><div class="meta">'+meta+'</div>'+acts+'</div>')
    else:
        head='<div class="headrow"><h1>Any%'+chev+'</h1>'+acts+'</div>'
    body=(head+rules+("" if state=="empty" else
      '<div class="picks m'+mv+'">'
      '<div class="words dif" aria-label="Difficulty"><a href="#">Peaceful</a><a href="#">Normal</a><a class="sel" href="#">Hard</a></div>'
      '<a class="val dif" href="#" data-list="Peaceful|Normal|Hard" aria-label="Difficulty"><span>Hard</span><i class="cv" aria-hidden="true"></i></a>'
      '<div class="words ord" aria-label="Order"><a class="sel" href="#">Top times</a><a href="#">Recent</a></div>'
      '<a class="val ord" href="#" data-list="Top times|Recent" aria-label="Order"><span>Top times</span><i class="cv" aria-hidden="true"></i></a>'
      '</div><div class="opts" hidden></div>')+tbl+('' if state=="empty" else '<div class="srcfoot"><a class="act" href="#">speedrun.com ↗</a></div>'))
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
# ---- PRACTICE: the spots, grouped by the runner's own category; a group's band carries the column names ----
SPOTS=[("Cave 2",[("Rope skip","0:41.208","maks",7,"0:44.015 · #3",""),("Katana room","1:12.660","Kelviner",5,"",""),("Exit climb","0:28.934","Hollow",4,"0:31.402 · #4","")]),
       ("Sinkhole",[("Keycard run","2:05.117","Kelviner",9,"2:11.530 · #2",""),("Vault door","0:52.300","pinecone",3,"",""),("Lab entrance","","",0,"","Teleport")]),
       ("Other",[("Yacht to cave 1","3:40.772","TomTheLogger",2,"",""),("Plane to beach cave","1:58.049","spookyghost",6,"","")])]
def practice(state, merged=False):
    out = state=="out"
    g=""
    if merged:
        # one list: the full-game categories are its first band, then the spots by group
        g+='<div class="bhead"><span>FULL GAME</span><span class="rec">RECORD</span><span class="by">BY</span>'+("" if out else '<span class="pb">PB</span>')+'</div>'
        for n,rec,by,cnt,last,pb in CATS:
            norun = state=="empty"
            g+=(f'<div class="crow"><span class="cn"><a href="#" data-go="p=board">{n}</a></span><span class="rec">{NORUN if norun else rec}</span><span class="by">{"" if norun else by}</span>'
                +("" if out else f'<span class="pb">{"" if norun else pb}</span>')+'</div>')
    for gi,(name,spots) in enumerate(SPOTS):
        if merged: gi+=1
        # the column names once, on the first band (each fact once)
        cols=('<span class="rec">BEST</span><span class="by">'+("" if merged else "BY")+'</span>'+("" if out else '<span class="pb">'+("" if merged else "PB")+'</span>')) if gi==(1 if merged else 0) else ('<span></span><span></span>'+("" if out else '<span></span>'))
        g+='<div class="bhead"><span>'+name.upper()+'</span>'+cols+'</div>'
        for n,best,by,cnt,pb,tag in spots:
            tg=f'<span class="tag" title="No timer: a place to teleport to">{tag}</span>' if tag else ""
            g+=(f'<div class="crow"><span class="cn sn"><a class="e" href="#" data-go="p=spot">{n}</a>{tg}</span><span class="rec">{best}</span><span class="by">{by}</span>'
                +("" if out else f'<span class="pb">{pb}</span>')+'</div>')
    ph="Search"
    body=(f'<div class="headrow"><label class="find"><input type="search" placeholder="{ph}" aria-label="{ph}"></label></div>'
          '<div class="cats spots'+(" out" if out else "")+'">'+g+'</div>')
    return shell(body,out,"practice")

# ---- a spot: the map and its replay bar, the runners, the focused run's splits ----
MAP="""<svg class="map" viewBox="0 0 900 560" preserveAspectRatio="xMidYMid slice" role="img" aria-label="Map of the spot and the runs shown">
<rect width="900" height="560" fill="#0b1114"/>
<path d="M-20 120 C120 60 260 90 380 40 S640 10 920 70 V-20 H-20Z" fill="#0d1a22"/>
<path d="M-20 330 C90 300 150 380 280 360 S470 250 600 300 S800 420 920 380 V580 H-20Z" fill="#131b12"/>
<path d="M520 420 C580 380 690 400 720 460 S640 560 560 540 S480 470 520 420Z" fill="#0d1a22"/>
<g stroke="rgba(255,255,255,.05)" stroke-width="1">""" + "".join(f'<path d="M{x} 0V560"/>' for x in range(100,900,100)) + "".join(f'<path d="M0 {y}H900"/>' for y in range(80,560,80)) + """</g>
<g fill="none" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round">
<path d="M150 430 C220 400 250 330 330 310 S440 300 500 240 S620 170 740 150" stroke="#5fb3ff"/>
<path d="M150 430 C210 380 280 350 340 322 S450 280 505 248 S640 190 740 150" stroke="#d58cff" opacity=".9"/>
<path d="M150 430 C240 420 270 350 325 300 S420 310 495 232 S600 150 740 150" stroke="#46d9d0" opacity=".9"/>
</g>
<g fill="none" stroke-width="2">
<circle cx="150" cy="430" r="26" stroke="rgb(60,200,90)"/><circle cx="335" cy="312" r="22" stroke="#fff" stroke-dasharray="4 5" opacity=".7"/>
<circle cx="500" cy="242" r="22" stroke="#fff" stroke-dasharray="4 5" opacity=".7"/><circle cx="740" cy="150" r="26" stroke="rgb(235,80,60)"/>
</g>
<g font-family="Montserrat,sans-serif" font-size="12" font-weight="600" letter-spacing=".06em" fill="#c9c9c9">
<text x="150" y="476" text-anchor="middle">START</text><text x="335" y="352" text-anchor="middle">ROPE</text><text x="500" y="282" text-anchor="middle">LEDGE</text><text x="740" y="196" text-anchor="middle">END</text></g>
<circle cx="392" cy="300" r="6" fill="#5fb3ff" stroke="#000" stroke-width="2"/><circle cx="372" cy="308" r="5" fill="#d58cff" stroke="#000" stroke-width="2"/><circle cx="352" cy="305" r="5" fill="#46d9d0" stroke="#000" stroke-width="2"/>
</svg>"""
def map3d():
    # a drawn stand-in for the 3D view: the ground in perspective, each run above its shadow
    g="".join(f'<path d="M{450+(x-450)*0.25:.0f} 170L{450+(x-450)*2.2:.0f} 560"/>' for x in range(0,901,75))
    g+="".join(f'<path d="M0 {y}H900"/>' for y in (190,215,250,300,370,470))
    def run(d,c,o=1): return f'<path d="{d}" stroke="#000" opacity=".45" transform="translate(0 34)"/><path d="{d}" stroke="{c}" opacity="{o}"/>'
    return ('<svg class="map" viewBox="0 0 900 560" preserveAspectRatio="xMidYMid slice" role="img" aria-label="3D view of the spot and the runs shown">'
      '<rect width="900" height="560" fill="#0b1114"/><rect y="170" width="900" height="390" fill="#10170f"/><path d="M0 170H900" stroke="#1d2a30"/>'
      '<g stroke="rgba(255,255,255,.07)" stroke-width="1">'+g+'</g>'
      '<path d="M560 330 C640 310 760 330 780 380 S700 450 600 430 S500 360 560 330Z" fill="#0d1a22"/>'
      '<g fill="none" stroke-width="3" stroke-linejoin="round" stroke-linecap="round">'
      +run("M120 470 C220 420 300 330 380 320 S480 330 540 270 S640 230 720 215","#5fb3ff")
      +run("M120 470 C200 400 320 360 390 335 S490 300 545 278 S650 240 720 215","#d58cff",.9)
      +run("M120 470 C240 450 300 350 370 300 S470 330 535 262 S630 220 720 215","#46d9d0",.9)+'</g>'
      '<g fill="none" stroke-width="2"><ellipse cx="120" cy="500" rx="44" ry="13" stroke="rgb(60,200,90)"/><path d="M76 500V452M164 500V452" stroke="rgb(60,200,90)" opacity=".5"/><ellipse cx="120" cy="452" rx="44" ry="13" stroke="rgb(60,200,90)" opacity=".5"/>'
      '<ellipse cx="720" cy="240" rx="26" ry="8" stroke="rgb(235,80,60)"/><path d="M694 240V212M746 240V212" stroke="rgb(235,80,60)" opacity=".5"/><ellipse cx="720" cy="212" rx="26" ry="8" stroke="rgb(235,80,60)" opacity=".5"/></g>'
      '<g font-family="Montserrat,sans-serif" font-size="12" font-weight="600" letter-spacing=".06em"><text x="120" y="536" text-anchor="middle">START</text><text x="720" y="268" text-anchor="middle">END</text></g>'
      '<circle cx="412" cy="322" r="7" fill="#5fb3ff" stroke="#000" stroke-width="2"/><circle cx="398" cy="332" r="6" fill="#d58cff" stroke="#000" stroke-width="2"/><circle cx="380" cy="296" r="6" fill="#46d9d0" stroke="#000" stroke-width="2"/></svg>')
RUNNERS=[("maks","0:41.208","Dec 17","#5fb3ff",""),("Kelviner","0:42.870","Dec 12","#d58cff",""),("Birchwood","0:44.015","Dec 9","#46d9d0","own"),("Hollow","0:45.336","Nov 30","",""),("pinecone","0:47.902","Nov 22","",""),("TomTheLogger","0:51.440","Oct 30","","review")]
SPLITS=[("Rope","+0.412","r","0:14.630","0:14.630"),("Ledge","-0.208","g","0:11.902","0:26.532"),("End","-0.031","gold","0:14.676","0:41.208")]
SPOTJS="""<script>
document.addEventListener("click", e => {
  const t = e.target.closest("[data-t]");
  if (t) { const x = document.getElementById(t.dataset.t); x.hidden = !x.hidden; t.classList.toggle("on", !x.hidden); t.setAttribute("aria-expanded", !x.hidden); return; }
  const cp = e.target.closest("[data-copy]"); if (cp) { cp.textContent = "Copied"; cp.classList.add("on"); setTimeout(() => { cp.textContent = cp.closest(".cmd") ? "Copy" : "Copy link"; cp.classList.remove("on"); }, 1400); return; }
  const k = e.target.closest(".tick"); if (k) { k.classList.toggle("on"); return; }
  const sq = e.target.closest(".spd"); if (sq) { const sp = sq.querySelector(".spv"), v = ["1×", "2×", "4×", "0.5×"]; sp.textContent = v[(v.indexOf(sp.textContent) + 1) % v.length]; return; }
  const vw = e.target.closest("[data-view]"); if (vw && document.body.dataset.views) { parent.postMessage({ go: "p=" + (vw.dataset.view === "2D" ? "spot" : "spot3d") }, "*"); return; }
  const d = e.target.closest(".dot"); if (d) { d.classList.toggle("off"); return; }
  const r = e.target.closest(".rrow"); if (r) document.querySelectorAll(".rrow").forEach(x => x.classList.toggle("pk", x === r));
});
</script>"""
def runrows(out):
    rr=""
    for i,(n,t,d,col,tag) in enumerate(RUNNERS):
        own = tag=="own" and not out
        dot=f'<a href="#" class="dot{"" if col else " off"}" style="--c:{col or "#777"}" title="Show on the map" aria-label="Show {n} on the map"></a>'
        rr+=f'<div tabindex="0" class="brow rrow{" pk" if i==0 else ""}{" own" if own else ""}"><span class="rk">{i+1}</span><span class="dc">{dot}</span><span class="nm"><span class="l1"><span class="n">{n}</span></span>{'<span class="under" title="Much faster than the best so far: a moderator looks at it before it counts">Under review</span>' if tag=="review" else ""}</span><span class="tm">{t}</span><span class="dt">{d}</span></div>'
    return rr
# The replay bar is the tool's own (docs/mocks/T-0712-modes.html bar(), built in T-0783), minus what the site has not:
# keys above the bar, the timeline with its split marks, then the clock and the run's length left, SPEED centred, the views right.
def bar(fs, view="2D", total="0:41.208", now="0:17.250"):
    k=lambda caps,word: '<span>'+"".join(f'<kbd>{c}</kbd>' for c in caps)+word+'</span>'
    keys='<div class="keys">'+k(["SPACE"],"PAUSE")+k(["← →"],"5 S")+k(["SHIFT + ← →"],"1 S")+k([", ."],"FRAME")+k(["↑ ↓"],"SPEED")+k(["DRAG"],"TURN" if view!="2D" else "MOVE")+k(["SCROLL"],"ZOOM")+'</div>'
    return ('<div class="tl" role="slider" aria-label="Replay time" tabindex="0"><b style="width:42%"></b><u style="left:35%"></u><u style="left:64%"></u><s style="left:42%"></s></div>'
      '<div class="rw"><span class="lf"><a class="play" href="#" aria-label="Play or pause"></a>'+now+' <i>/ '+total+'</i></span>'
      '<a class="spd" href="#" title="Playback speed" aria-label="Playback speed"><i>SPEED</i> <span class="spv">1×</span></a>'
      '<span class="vw"><kbd>V</kbd><span class="words">'+"".join(f'<a{" class=sel" if v==view else ""} href="#" data-view="{v}"{" title=\'The camera stays behind the picked run\'" if v=="FOLLOW" else ""}>{v}</a>' for v in ("2D","3D","FOLLOW"))+'</span></span></div>'+keys)
def spot(state, view="2D"):
    out = state=="out"
    runners='<div class="board runs"><div class="bhead"><span class="rk">#</span><span></span><span>RUNNER</span><span class="tm">TIME</span><span class="dt">DATE</span></div>'+runrows(out)+'</div>'
    sr="".join(f'<div class="brow"><span class="nm">{n}</span><span class="dl {c}">{d}</span><span class="sg">{s}</span><span class="tm">{t}</span></div>' for n,d,c,s,t in SPLITS)
    splits=('<div class="board splits"><div class="bhead"><span>SPLIT</span><span class="dl"><a class="vs" href="#" data-t="vslist" aria-expanded="false">VS KELVINER<i class="cv"></i></a></span><span class="sg">SEGMENT</span><span class="tm">TIME</span></div>'
            '<div id="vslist" class="inl" hidden><a href="#">VS BEST SEGMENTS</a><a href="#">VS BIRCHWOOD</a></div>'+sr+
            '<div class="brow sum"><span class="nm">Load-removed</span><span class="dl"></span><span class="sg">1 load</span><span class="tm">0:39.870</span></div><div class="brow sum2"><span class="nm">Sum of best</span><span class="dl"></span><span class="sg"></span><span class="tm">0:40.911</span></div></div>')
    # one map for everyone (no background or layer options); its two controls sit on it
    onmap='<div class="onmap"><a class="act" href="#" data-go="p=full">Full screen</a></div>'
    older='<div class="older"><a href="#">Older route · Nov 2 · 12 runs</a></div>'
    body=('<div class="headrow"><h1>Rope skip</h1></div>'
          '<div class="spotgrid"><section class="mapcol"><div class="mapbox">'+(MAP if view=="2D" else map3d())+onmap+'</div><div class="rb">'+bar(False,view)+'</div></section>'
          '<section class="datacol">'+runners+splits+older+'</section></div>')
    return shell(body,out,"practice",wide=True).replace("<body ",'<body data-views="1" ').replace("</body>",SPOTJS+"</body>")
# ---- a run (was "Run attempt"): the replay first, what a viewer wants beside it, the moderator's material behind one opener ----
RSPLITS=[("Cave 1 exit","-2.140","g","2:51.300","2:51.300"),("Keycard","+0.904","r","3:20.118","6:11.418"),("Sinkhole","-0.377","g","2:44.092","8:55.510"),("Vault door","-1.050","gold","1:36.700","10:32.210"),("End","+0.213","r","1:10.100","11:42.310")]
import re
MAP1=re.sub(r'<path d="[^"]+" stroke="#(?:d58cff|46d9d0)"[^>]*/>|<circle [^>]*fill="#(?:d58cff|46d9d0)"[^>]*/>',"",MAP)
CHECKS={"ok":("ok","Checked","The log matches what the site received, on time, and nothing else ran in the game.",[]),
        "amber":("warn","Needs a look","The log disagrees with itself.",[("warn","Final timer is 3.2 s off the log's real time")]),
        "red":("bad","Problems found","Something contradicts the run, or something ran that a run does not allow.",[("bad","ModAPI detected"),("bad","The clock started outside the category's start")]),
        "running":("","In progress","The run is still going, or its log has not arrived yet.",[])}
def run(state, v="ok"):
    out = state=="out"; going = v=="running"
    line=lambda m,t: f'<div class="ln {m}"><i></i><span>{t}</span></div>'
    facts=('<div class="rules open runfacts"><div class="bhead">RUN</div><dl>'+("" if going else '<dt>Time</dt><dd class="w">11:42.310</dd><dt>Load-removed</dt><dd>11:20.118</dd><dt>Place</dt><dd>'+("Not listed" if v=="red" else "1")+'</dd>')+'<dt>Date</dt><dd>Dec 18</dd><dt>Start</dt><dd>New game, Hard, Beach spawn</dd></dl></div>')
    mk,word,says,why=CHECKS[v]
    check=('<div class="rules open chk"><div class="bhead">CHECK</div><div class="verdict">'+line(mk,word)+'<p>'+says+("" if going else " A moderator still rules on a record, from the video.")+'</p>'
           +"".join(line(m,t) for m,t in why).replace('class="ln','class="ln why')+'</div></div>')
    if going: check+='<div class="empty">Splits and the route show when the run ends.</div>'
    sr="".join(f'<div class="brow"><span class="nm">{n}</span><span class="dl {c}">{d}</span><span class="sg">{sg}</span><span class="tm">{t}</span></div>' for n,d,c,sg,t in RSPLITS)
    splits=('<div class="board splits"><div class="bhead"><span>SPLIT</span><span class="dl"><a class="vs" href="#" data-t="vslist" aria-expanded="false">VS HOLLOW<i class="cv"></i></a></span><span class="sg">SEGMENT</span><span class="tm">TIME</span></div>'
            '<div id="vslist" class="inl" hidden><a href="#">VS BEST SEGMENTS</a>'+("" if out else '<a href="#">VS BIRCHWOOD</a>')+'</div>'+sr+'</div>')
    if going: splits=""
    rules=('<div class="rules"><div class="bhead">RULES WHEN THIS RAN</div><dl><dt>Time starts</dt><dd>First control after the plane crash</dd><dt>Time ends</dt><dd>The final choice at the end of the lab</dd>'
           '<dt>Difficulty</dt><dd>Any</dd><dt>Not allowed</dt><dd>Console commands, save loading, mods other than the allowed list</dd></dl></div>')
    mod=('<div class="under-acts"><a class="act lite" href="#" data-t="mod" aria-expanded="false">Moderator details<i class="cv"></i></a></div>'
         '<div id="mod" class="mod" hidden>'
         '<div class="bhead">CHECK A CODE</div><div class="modb"><label class="find code"><input type="text" placeholder="Code from the video" aria-label="Code from the video"></label><a class="act" href="#">Check</a></div>'
         '<div class="bhead">THE SITE SAW</div><div class="modb">'+line("ok","702 checkpoints, each on time")+line("ok","The log arrived 4 s after the end")+'</div>'
         '<div class="bhead">THE LOG</div><div class="modb">'+line("ok","Splits in route order")+line("ok","Final timer matches the log's real time")+'</div>'
         '<div class="bhead">RAN IN THE GAME</div><div class="modb">'+line("ok","Forest Overlay 1.0.0, run file only")+line("ok","No other mods")+'<a class="act lite sm" href="#">The game\'s report</a></div>'
         '<div class="bhead">MOVES THE GAME SAW</div><div class="modb">'+line("warn","6:02.4 Item duplication. The category may not allow it.")+line("","8:31.0 Wall clip")+'</div>'
         '<div class="bhead">EVENTS</div><div class="modb ev"><div><span>0:00.000</span>Run started</div><div><span>2:51.300</span>Left cave 1</div><div><span>6:11.418</span>Picked up keycard</div><div><span>6:40.210</span>1 load, 22.192 s</div><div><span>11:42.310</span>Run ended</div></div>'
         '</div>')
    if going: mod=""
    body=('<div class="headrow"><h1><a class="hl" href="#" data-go="p=board">Any%</a> · Kelviner</h1><div class="acts"><a class="act" href="#" data-rules aria-expanded="false">Rules</a></div></div>'+rules+
          '<div class="spotgrid'+(" norules" if 0 else "")+'"><section class="mapcol"><div class="mapbox">'+MAP1+'<div class="onmap"><a class="act" href="#">Full screen</a></div></div><div class="rb">'+bar(False,"2D","11:42.310","4:58.250")+'</div></section>'
          '<section class="datacol">'+facts+check+splits+mod+'</section></div>')
    return shell(body,out,"runs",wide=True).replace("</body>",SPOTJS+"</body>")
def full(state):
    out = state=="out"
    # the replay over the whole window: the runs shown are a short list on the map, each with its live speed
    lg=""
    for i,(n,t,d,col,tag) in enumerate(RUNNERS[:3]):
        own = tag=="own" and not out
        dot=f'<a href="#" class="dot{"" if col else " off"}" style="--c:{col or "#777"}" title="Show on the map" aria-label="Show {n} on the map"></a>'
        sp=["6.4","6.1","5.8"][i]
        lg+=f'<div class="lrow{" own" if own else ""}"><span class="dc">{dot}</span><span class="n">{n}</span><span class="tm">{t}</span><span class="sp">{sp+" m/s" if sp else ""}</span></div>'
    return ('<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">'+FONT+'<style>'+new_css+'</style></head><body class="fs">'
      '<div class="fsmap">'+MAP+'</div>'
      '<div class="fstop"><span class="fst">Rope skip</span><a class="act x" href="#" data-go="p=spot"><kbd>ESC</kbd>Exit full screen</a></div>'
      '<div class="legend">'+lg+'</div>'
      '<div class="fsbar rb">'+bar(True)+'</div>'+JS+SPOTJS+'</body></html>')

def hl(text,q):
    # letters match in order anywhere (decisions.md *Filter dropdowns*); a run of letters together wins over scattered ones
    low=text.lower(); i=low.find(q)
    if i>=0: idx=set(range(i,i+len(q)))
    else:
        idx=set(); j=0
        for ch in q:
            j=low.find(ch,j)
            if j<0: return None
            idx.add(j); j+=1
    return "".join(f'<mark>{html.escape(c)}</mark>' if k in idx else html.escape(c) for k,c in enumerate(text))
def search(state):
    out = state=="out"; q="ca"
    cols=lambda a,b: '<span class="rec">'+a+'</span><span class="by">'+b+'</span>'+("" if out else '<span class="pb">'+("PB" if b else "")+'</span>')
    g='<div class="bhead"><span>RUNS</span>'+cols("RECORD","BY")+'</div>'
    for n,rec,by,cnt,last,pb in CATS:
        m=hl(n,q)
        if m: g+=f'<div class="crow"><span class="cn"><a href="#" data-go="p=board">{m}</a></span><span class="rec">{rec}</span><span class="by">{by}</span>'+("" if out else f'<span class="pb">{pb}</span>')+'</div>'
    g+='<div class="bhead"><span>PRACTICE</span>'+cols("BEST","")+'</div>'
    hits=[]
    for name,spots in SPOTS:
        for n,best,by,cnt,pb,tag in spots:
            m=hl(n,q); gm=hl(name,q)
            if not (m or gm): continue
            # a name with the letters together first, then scattered ones, then spots found by their group
            rank=0 if q in n.lower() else 1 if m else 2
            hits.append((rank,m or html.escape(n),f'<span class="tag">{gm if not m else html.escape(name)}</span>',best,by,pb))
    for rank,m,tg,best,by,pb in sorted(hits,key=lambda h:h[0]):
        g+=f'<div class="crow"><span class="cn sn"><a class="e" href="#" data-go="p=spot">{m}</a>{tg}</span><span class="rec">{best}</span><span class="by">{by}</span>'+("" if out else f'<span class="pb">{pb}</span>')+'</div>'
    body=('<div class="headrow"><label class="find"><input type="search" value="ca" placeholder="Search" aria-label="Search categories and spots"></label></div>'
          '<div class="cats spots'+(" out" if out else "")+'">'+g+'</div>')
    return shell(body,out,"")
# ---- the small pages: sign in / account, install, not found, and COMPARE ----
def band(title, rows):
    return '<div class="rules open pg"><div class="bhead">'+title+'</div><dl>'+"".join(f'<dt>{a}</dt><dd>{b}</dd>' for a,b in rows)+'</dl></div>'
def signin(state):
    if state=="out":
        # one way in: the speedrun.com key (decisions.md 2026-12-19: the key links the account); a linked game opens the site signed in
        body=('<div class="headrow"><h1>Sign in</h1></div><div class="narrow">'
          '<div class="rules open pg"><div class="bhead">WITH SPEEDRUN.COM</div><dl>'
          '<dt>1</dt><dd><a class="act" href="#">Open the key page ↗</a></dd>'
          '<dt>2</dt><dd>Copy the key shown there</dd>'
          '<dt class="mid">3</dt><dd class="mid"><span class="inrow"><label class="find code"><input type="password" placeholder="Paste the key" aria-label="speedrun.com key"></label><a class="act" href="#">Sign in</a></span></dd></dl></div>'
          '<p class="quiet">Checked once, never kept. Share the key with nobody.</p>'
          +band("FROM A LINKED GAME",[("In game",path("!F2","Settings","General","Runs on the website","Open"))])
          +'</div>')
    else:
        body=('<div class="headrow"><h1>Birchwood</h1><div class="acts"><a class="act" href="#">Sign out</a></div></div><div class="narrow">'
          +band("ACCOUNT",[("speedrun.com","Linked")])
          +'<div class="cats lst pb3"><div class="bhead"><span>BEST RUNS</span><span class="rec">TIME</span><span class="pl">PLACE</span></div>'
          +"".join(f'<div class="crow"><span class="cn{c}"><a href="#" data-go="p={g}">{n}</a></span><span class="rec">{t}</span><span class="pl">{pl}</span></div>' for n,t,pl,g,c in [("Any%","12:07.551","3","run",""),("100%","1:20:02.440","2","run",""),("Rope skip","0:44.015","3","spot"," sn"),("Exit climb","0:31.402","4","spot"," sn"),("Keycard run","2:11.530","2","spot"," sn")])+'</div></div>')
    return shell(body,state=="out","")
def path(*parts):
    # where something is in the game: the steps as they read on screen, a thin mark between them
    return '<span class="path">'+'<i></i>'.join((f'<kbd>{x[1:]}</kbd>' if x.startswith("!") else f'<span>{x}</span>') for x in parts)+'</span>'
def install(state):
    ul=lambda items: '<ul class="feat">'+"".join(f'<li>{x}</li>' for x in items)+'</ul>'
    chk=lambda m,w,t: f'<dt class="ck {m}"><i></i>{w}</dt><dd>{t}</dd>'
    body=('<div class="headrow"><h1>Install</h1><div class="acts"><a class="act" href="#">GitHub ↗</a></div></div><div class="narrow">'
      +band("INSTALL",[("1","Close the game"),("2",'Open PowerShell and paste<span class="cmd"><code>irm https://forest.deter.cloud/install.ps1 | iex</code><a class="act" href="#" data-copy>Copy</a></span>'),("3","Start the game and press <kbd>F2</kbd>")])
      +'<p class="quiet">Finds the game in the Steam library, adds the BepInEx mod loader if missing, asks about the practice tool. <a class="lnk" href="#">View the script ↗</a></p>'
      +'<div class="two"><div class="rules open pg"><div class="bhead">RUN TOOL</div>'+ul(["Timer and splits","Boards and official runs","Ghost deltas","Fix for loads slowing down"])+'</div>'
      +'<div class="rules open pg"><div class="bhead">PRACTICE TOOL</div>'+ul(["Everything in the run tool","Spots and savestates","Teleports","Map, freecam, collider views","No official runs while loaded"])+'</div></div>'
      +band("SWITCH TOOLS",[("In game",path("!F2","Updates","Switch to the practice tool"))])
      +band("RUNS ON THE SITE",[("Upload","Automatic, after a yes to the game's question"),("Name","Steam name, or the speedrun.com name once linked")])
      +'<div class="rules open pg cks"><div class="bhead">RUN CHECKS</div><dl>'+chk("ok","Checked","The log matches what the site received, and nothing else ran")+chk("warn","Partly checked","Nothing contradicts it; the rest needs the video's codes")+chk("warn","Needs a look","The log disagrees with itself")+chk("bad","Problems found","Something contradicts the run, or ran that a run does not allow")+chk("","In progress","Still running, or the log has not arrived")+'</dl></div>'
      +'<p class="quiet">A moderator rules on a record, from the video.</p></div>')
    return shell(body,state=="out","install")
def notfound(state):
    # the site answers the same for a missing and a private run, so one page says both
    body=('<div class="headrow"><h1>Not found</h1></div><p class="lead">Nothing at this address, or a run that is private to its runner.</p><div class="acts big">'
          +('<a class="act" href="#" data-go="p=signin">Sign in</a>' if state=="out" else "")+'<a class="act" href="#" data-go="p=list">Runs</a><a class="act" href="#" data-go="p=practice">Practice</a></div>')
    return shell(body,state=="out","")
def compare(state):
    empty = state=="empty"
    def side(k,name,frame,st,en,tot,clk):
        vid='<div class="vid"><span>Paste a YouTube link</span></div>' if empty else '<div class="vid on"><i></i></div>'
        steps='<span class="words steps">'+"".join(f'<a href="#">{x}</a>' for x in ("−10","−1","+1","+10"))+'</span>'
        top=('<section class="cside"><div class="bhead cb"><span>RUN '+k+'</span></div>'
          '<div class="cin"><label class="find"><input type="text" placeholder="Runner" aria-label="Runner '+k+'" value="'+("" if empty else name)+'"></label>'
          '<label class="find"><input type="url" placeholder="YouTube link" aria-label="YouTube link '+k+'" value="'+("" if empty else "youtu.be/"+("dQx7Forest1" if k=="A" else "h0LLowAny02"))+'"></label></div>'+vid+'</section>')
        facts=('<section class="cside"><dl class="cfacts"><dt>Frame</dt><dd><b>'+("" if empty else frame+'<em>'+clk+'</em>')+'</b>'+steps+'</dd>'
          '<dt>Start</dt><dd><b>'+("" if empty else st)+'</b><span class="cacts"><a class="act" href="#">Set</a><a class="act lite" href="#">Go</a></span></dd>'
          '<dt>End</dt><dd><b>'+("" if empty else en)+'</b><span class="cacts"><a class="act" href="#">Set</a><a class="act lite" href="#">Go</a></span></dd>'
          '<dt>Split</dt><dd><b></b><span class="cacts"><a class="act" href="#">Split here</a></span></dd>'
          '<dt>Time</dt><dd><b class="w">'+("" if empty else tot)+'</b><span class="cacts"><a class="act lite" href="#" data-t="fps'+k+'" aria-expanded="false">60 fps<i class="cv"></i></a></span></dd></dl>'
          '<div id="fps'+k+'" class="inl" hidden><a href="#">50 FPS</a><a href="#">30 FPS</a><a href="#">25 FPS</a><a href="#">24 FPS</a></div></section>')
        return top,facts
    k=lambda caps,word: '<span>'+"".join(f'<kbd>{c}</kbd>' for c in caps)+word+'</span>'
    keys='<div class="keys">'+k(["SPACE"],"PLAY BOTH")+k(["← →"],"1 S")+k(["SHIFT + ← →"],"10 S")+k([", ."],"FRAME")+k(["SHIFT + , ."],"10 FRAMES")+'</div>'
    barc=('<div class="rb cbar"><div class="tl" role="slider" aria-label="Run time of both" tabindex="0"><b style="width:'+("0" if empty else "42")+'%"></b>'+("" if empty else '<u style="left:24%"></u><u style="left:53%"></u><u style="left:76%"></u>')+'<s style="left:'+("0" if empty else "42")+'%"></s></div>'
          '<div class="rw"><span class="lf"><a class="play" href="#" aria-label="Play or pause both"></a>'+("0:00.000" if empty else "4:58.250 <i>/ 11:42.310</i>")+'</span>'
          '<a class="spd" href="#" title="Playback speed" aria-label="Playback speed"><i>SPEED</i> <span class="spv">1×</span></a>'
          '<span class="vw"><a class="act lite" href="#" data-t="from" aria-expanded="false">From start<i class="cv"></i></a></span></div>'
          '<div id="from" class="inl" hidden><a href="#">FROM CAVE 1 EXIT</a><a href="#">FROM KEYCARD</a><a href="#">FROM SINKHOLE</a></div>'
          '<div class="words steps both">'+"".join(f'<a href="#">{x}</a>' for x in ("−1 S","−1 F","+1 F","+1 S"))+'</div>'+keys+'</div>')
    rows=[("Cave 1 exit","2:51.300","2:51.300","2:53.440","2:53.440","+2.140","+2.140","r"),("Keycard","6:11.418","3:20.118","6:12.654","3:19.214","+1.236","-0.904","g"),("Sinkhole","8:55.510","2:44.092","8:57.123","2:44.469","+1.613","+0.377","r"),("End","11:42.310","2:46.800","11:44.983","2:47.860","+2.673","+1.060","r")]
    cell=lambda t,sg: f'<a class="seek" href="#" title="Go to this moment">{t}</a><small>{sg}</small>' if t else '<a class="act lite sm2" href="#">Set</a>'
    if empty: rows=[("End","","","","","","","")]
    tbl=('<div class="board csplits"><div class="bhead"><span>SPLIT</span><span class="tm">'+("RUN A" if empty else "KELVINER")+'</span><span class="tm">'+("RUN B" if empty else "HOLLOW")+'</span><span class="dl">'+("B − A" if empty else "DELTA")+'</span><span></span></div>'
         +"".join(f'<div class="brow"><span class="nm"><input class="sname" value="{n}" aria-label="Split name"></span><span class="tm">{cell(a,sa)}</span><span class="tm">{cell(b,sb)}</span><span class="dl"><b class="{"r" if d[:1]=="+" else "g"}">{d}</b><small class="{c}">{sd}</small></span><span class="rm">{"" if n=="End" else "<a class=\"act lite sm2\" href=\"#\">Remove</a>"}</span></div>' for n,a,sa,b,sb,d,sd,c in rows)+'</div>'
         '<div class="under-acts"><a class="act" href="#">Add split</a></div>')
    (ta,fa),(tb,fb)=side("A","Kelviner","17 895","1 204","43 342","11:42.310","4:58.250"),side("B","Hollow","18 010","988","43 286","11:44.983","4:58.250")
    body=('<div class="headrow"><h1>Compare</h1><div class="acts"><a class="act" href="#" data-copy>Copy link</a></div></div>'
          '<div class="cgrid">'+ta+tb+'</div>'+barc+'<div class="cgrid f">'+fa+fb+'</div>'+tbl)
    return shell(body,state=="out","compare",wide=True).replace("</body>",SPOTJS+"</body>")
docs={}
for m in (False,):
    MERGED=m; pre="m:" if m else ""
    for s in ("board","empty","out"):
        s2="board" if s=="empty" else s
        docs[pre+"list-"+s]=practice(s,True) if m else catlist(s)
        docs[pre+"board-"+s]=board("page",s)
        if not m: docs["practice-"+s]=practice(s2)
        docs[pre+"spot-"+s]=spot(s2)
        docs[pre+"full-"+s]=full(s2)
        docs["search-"+s]=search(s2)
        docs["spot3d-"+s]=spot(s2,"3D")
        docs["run-"+s]=run(s2)
        docs["signin-"+s]=signin(s2); docs["install-"+s]=install(s2); docs["notfound-"+s]=notfound(s2); docs["compare-"+s]=compare(s)
        for v in ("amber","red","running"): docs["run-"+s+":"+v]=run(s2,v)
page='''<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>Forest Overlay - the website, mock (T-0961)</title>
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
     Revision 4 (2026-12-19): the NOW frame is gone (author: dated, and
     it kept the new page from a full-screen view); the page fills the
     window at its true size.
     Revision 5 (2026-12-19): the author picked the list, then a board
     per page (best on a phone); the other two layouts are gone. Columns
     follow the menu's rule (decisions.md *One spacing rule for table
     columns*): data columns as wide as their longest text plus one equal
     gap, the last too, grouped rightmost and left-aligned; the page is
     1080 px at most so a name and its time stay close.
     Revision 6-7 (2026-12-19): a two-line row has equal padding (the
     author's close-up of row 1) and its rank, time and date sit on the
     name's line; forest-ux's second read applied: the list drops columns
     below 900 px instead of scrolling sideways, a band's text lines up
     with the page edge, RULES opens at the board's width, empty states
     lose the filters and the zeros.
     Revision 8 (2026-12-19, author): no line under the category title
     (the runner count is on the list, the plane spawn moves into RULES);
     the RULES band runs the board's full width.
     Revision 9 (2026-12-19, author: the board's top is cluttered on a
     phone): on a phone the heading row is the title and RULES, the two
     choose-ones share one row (switch PHONE TOP: A both as values that
     open a list in place, B difficulty a list and the order as words),
     and the speedrun.com link moves under the board.
     Revision 10 (2026-12-19): the author took phone top B and cut the
     ALL difficulty; the frame, RUNS and the board are accepted. The file
     is now the whole site's mock (was T-0961-board.html) with the pages
     joined: added PRACTICE (the spots) and a spot's page. On the spot
     page the map options, the player values, the compare-to list and the
     older routes each open in place; the community group is gone.
     Revision 11 (2026-12-19), forest-ux's read of the new pages: run
     colours avoid the accent yellow and red; the playback speed is a
     control (tap cycles it), SHIFT 1 S on the key row; a hovered row no
     longer looks picked; a runner's flags are grey tags; a long spot name
     is cut; load-removed time keeps a row. Not drawn yet: 3D with
     Follow, the empty states of these two pages.
     Revision 12 (2026-12-19, author): no file downloads anywhere (runs
     reach the site by themselves); the spot page has one map for everyone
     (no background or layer options) and no VALUES panel; its two map
     controls sit on the map, so a phone goes from the title straight to
     the map; the map takes the window's height on a desktop; FULL SCREEN
     is a screen of its own (the runs shown listed on the map with their
     live speed); an older route is a line under the runners; the review
     flag reads "Under review" under the name. PRACTICE loses the RUNNERS
     column. Open, the switch NAV: RUNS and PRACTICE as two tabs, or
     merged into one RUNS list (full-game categories first).
     Revision 13 (2026-12-19, author): the replay bar is the tool's own
     (T-0712-modes.html bar(), as built in T-0783) minus what the site has
     not: keys above the bar, the thick timeline with split marks, the
     clock and the run's length left, SPEED centred, the views (2D / 3D,
     key V) right; a play mark shows only where there is no keyboard. A
     band that sticks while its rows scroll is solid and above them. With
     two tabs, both lists carry the same search (it covers both).
     Revision 14 (2026-12-19, author): RUNS and PRACTICE stay two tabs
     with one search for both (SEARCH: results under a band per kind); the
     merged list is gone. The key row is back under the bar in its quiet
     form; ESC reads EXIT FULL SCREEN; outside full screen the one way in
     is FULL SCREEN on the map; V and the view words spaced as the tool's.
     Revision 15 (2026-12-19, author): in full screen EXIT FULL SCREEN is
     top right with its ESC cap, clickable like the way in; search matches
     letters in order as the tool does, matched letters yellow. New: a
     spot in 3D (views 2D / 3D / FOLLOW as words on the bar; DRAG and
     SCROLL in the key row) and a run's page (was "Run attempt").
     Revision 16 (2026-12-21; the author keeps COMPARE for 1.0): the
     last pages - COMPARE (one bar for both videos in the replay bar's
     form, four frame steps a side, the rest on keys), INSTALL (was
     About), sign in and the account page, not found / private run.
     Revision 17 (2026-12-22, author on INSTALL): a tool's features are
     a list, not a sentence; where something is in the game reads as its
     path (key, tab, row), never as explaining sentences; no ModAPI
     restart step (the installer is to place the patcher itself); the
     script link says what it opens.
     Runner names and times are made up. Notes:
     tasks/notes/site-ui-audit-2026-12-19.md. -->
<link rel="preconnect" href="https://fonts.googleapis.com">
<link href="https://fonts.googleapis.com/css2?family=Montserrat:wght@400;500;600&display=swap" rel="stylesheet">
<style>
  html,body{margin:0;background:#111;color:#ddd;font-family:Montserrat,"Segoe UI",Arial,sans-serif}
  .bar{display:flex;flex-wrap:wrap;gap:4px;padding:6px 12px 2px;align-items:center}
  .bar b{font-size:12px;letter-spacing:.08em;color:#888;margin:0 6px 0 14px} .bar b:first-child{margin-left:0}
  .bar button{background:#1c1c1c;color:#ccc;border:1px solid #333;padding:4px 9px;font:600 11px Montserrat,"Segoe UI",Arial,sans-serif;letter-spacing:.06em;cursor:pointer}
  .bar [hidden]{display:none}
  .bar button.on{background:rgb(227,195,0);color:#000;border-color:rgb(227,195,0)}
  .note{padding:2px 12px 8px;font-size:12px;color:#aaa;line-height:1.4}
  .fit{margin:0 auto;border-top:1px solid #333;background:#000}
  .fit iframe{display:block;width:100%;height:100%;border:0;background:#000}
</style>
</head>
<body>
<div class="bar">
  <b>SCREEN</b><button data-k="p" data-v="list">RUNS</button><button data-k="p" data-v="board">A BOARD</button><button data-k="p" data-v="practice">PRACTICE</button><button data-k="p" data-v="spot">A SPOT</button><button data-k="p" data-v="spot3d">A SPOT IN 3D</button><button data-k="p" data-v="full">FULL SCREEN</button><button data-k="p" data-v="run">A RUN</button><button data-k="p" data-v="search">SEARCH</button><button data-k="p" data-v="compare">COMPARE</button><button data-k="p" data-v="install">INSTALL</button><button data-k="p" data-v="signin">SIGN IN / ACCOUNT</button><button data-k="p" data-v="notfound">NOT FOUND</button>
  <b>WIDTH</b><button data-k="w" data-v="d">DESKTOP</button><button data-k="w" data-v="m">PHONE</button>
  <b>STATE</b><button data-k="s" data-v="board">RUNS</button><button data-k="s" data-v="empty">NO RUNS</button><button data-k="s" data-v="out">SIGNED OUT</button>
  <b class="rv">CHECK</b><button class="rv" data-k="v" data-v="ok">CHECKED</button><button class="rv" data-k="v" data-v="amber">NEEDS A LOOK</button><button class="rv" data-k="v" data-v="red">PROBLEMS</button><button class="rv" data-k="v" data-v="running">IN PROGRESS</button>
</div>
<div class="note" id="note"></div>
<div class="fit" id="fw"><iframe id="iw" title="The proposal"></iframe></div>
<script>
const DOCS = __DOCS__;
const NOTES = {
  list: "RUNS: every category with its record. A category opens its board.",
  spot3d: "A spot in 3D. The views are words on the bar as in the tool: 2D, 3D (turn it freely) and FOLLOW (the camera stays behind the picked run). The picture is a drawn stand-in.",
  run: "A run, opened from a board row. The replay first, the run's facts, its check and splits beside it; what a moderator needs opens under MODERATOR DETAILS.",
  compare: "COMPARE: two YouTube videos side by side, timed by frame. One bar plays both; the splits table times each segment. NO RUNS shows it before any link is pasted.",
  install: "INSTALL (was About): the one command, the two tools, how runs reach the site and how a run is checked.",
  signin: "Sign in (state SIGNED OUT) and the account page a signed-in name opens (other states).",
  notfound: "Not found. In the state SIGNED OUT: a private run's page.",
  search: "Search, typed on RUNS or PRACTICE: one box for both, the results under a band per kind. Clearing the box returns to the tab.",
  full: "The replay over the whole window, from FULL SCREEN on the map. The runs shown are listed on the map with their live speed.",
  board: "A board. RULES opens in place; on a phone the difficulty is a list and the order stays as words.",
  practice: "PRACTICE: the spots runners made, grouped by their own category. A spot opens its page.",
  spot: "A spot: the map with its replay bar, the runners (the dot puts a run on the map, a row picks whose splits show), and the picked run's splits.",
};
const st = { p: "list", w: "d", s: "board", n: "s", v: "ok" };
function draw() {
  document.querySelectorAll(".bar button").forEach(b => b.classList.toggle("on", st[b.dataset.k] === b.dataset.v));
  const mg = false;
  document.getElementById("note").textContent = NOTES[mg && st.p === "list" ? "mlist" : st.p] + " The pages are joined: click through them inside the frame.";
  const key = st.p;
  // The page fills the window under the bar at its true size (no NOW frame: author, 2026-12-19); a phone is 375 wide, centred.
  const f = document.getElementById("fw"), i = document.getElementById("iw");
  const top = f.getBoundingClientRect().top + window.scrollY;
  const h = Math.max(480, window.innerHeight - top - 1);
  f.style.width = st.w === "m" ? "375px" : "100%"; f.style.height = h + "px";
  document.querySelectorAll(".rv").forEach(x => { x.hidden = key !== "run"; });
  const doc = key + "-" + st.s + (key === "run" && st.v !== "ok" ? ":" + st.v : "");
  if (i.dataset.doc !== doc) { i.dataset.doc = doc; i.srcdoc = DOCS[doc]; }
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
open(ROOT+"docs/mocks/T-0961-site.html","w",encoding="utf-8",newline="\n").write(out)
print(len(out))
