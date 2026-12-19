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
    tabs='<nav class="tabs">'+t("runs","RUNS","list")+("" if MERGED else t("practice","PRACTICE","practice"))+t("compare","COMPARE","")+t("install","INSTALL","")+'</nav>' 
    acct='<a class="act acct" href="#">Sign in</a>' if out else '<a class="act acct name" href="#" title="Signed in">Birchwood</a>'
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
            rows+=f'<div class="{cls}"><span class="rk">{i+1}</span><span class="nm"><span class="l1"><span class="n" title="{e}"><a href="#">{e}</a></span>{tg}</span>{under}</span><span class="tm">{t}</span><span class="dt">{d}</span></div>'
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
RUNNERS=[("maks","0:41.208","Dec 17","#5fb3ff",""),("Kelviner","0:42.870","Dec 12","#d58cff",""),("Birchwood","0:44.015","Dec 9","#46d9d0","own"),("Hollow","0:45.336","Nov 30","",""),("pinecone","0:47.902","Nov 22","",""),("TomTheLogger","0:51.440","Oct 30","","review")]
SPLITS=[("Rope","+0.412","r","0:14.630","0:14.630"),("Ledge","-0.208","g","0:11.902","0:26.532"),("End","-0.031","gold","0:14.676","0:41.208")]
SPOTJS="""<script>
document.addEventListener("click", e => {
  const t = e.target.closest("[data-t]");
  if (t) { const x = document.getElementById(t.dataset.t); x.hidden = !x.hidden; t.classList.toggle("on", !x.hidden); t.setAttribute("aria-expanded", !x.hidden); return; }
  const k = e.target.closest(".tick"); if (k) { k.classList.toggle("on"); return; }
  const sq = e.target.closest(".spd"); if (sq) { const sp = sq.querySelector(".spv"), v = ["1×", "2×", "4×", "0.5×"]; sp.textContent = v[(v.indexOf(sp.textContent) + 1) % v.length]; return; }
  const dn = e.target.closest(".keys span"); if (dn && dn.textContent === "ESCEXIT FULL SCREEN") { parent.postMessage({ go: "p=spot" }, "*"); return; }
  if (dn && dn.textContent === "FFULL SCREEN") { parent.postMessage({ go: "p=full" }, "*"); return; }
  const d = e.target.closest(".dot"); if (d) { d.classList.toggle("off"); return; }
  const r = e.target.closest(".rrow"); if (r) document.querySelectorAll(".rrow").forEach(x => x.classList.toggle("pk", x === r));
});
</script>"""
def runrows(out):
    rr=""
    for i,(n,t,d,col,tag) in enumerate(RUNNERS):
        own = tag=="own" and not out
        dot=f'<a href="#" class="dot{"" if col else " off"}" style="--c:{col or "#777"}" title="Show on the map" aria-label="Show {n} on the map"></a>'
        rr+=f'<div tabindex="0" class="brow rrow{" pk" if i==0 else ""}{" own" if own else ""}"><span class="rk">{i+1}</span><span class="dc">{dot}</span><span class="nm"><span class="l1"><span class="n">{n}</span></span>{'<span class="under">Under review</span>' if tag=="review" else ""}</span><span class="tm">{t}</span><span class="dt">{d}</span></div>'
    return rr
# The replay bar is the tool's own (docs/mocks/T-0712-modes.html bar(), built in T-0783), minus what the site has not:
# keys above the bar, the timeline with its split marks, then the clock and the run's length left, SPEED centred, the views right.
def bar(fs):
    k=lambda caps,word: '<span>'+"".join(f'<kbd>{c}</kbd>' for c in caps)+word+'</span>'
    keys='<div class="keys">'+(k(["ESC"],"EXIT FULL SCREEN") if fs else "")+k(["SPACE"],"PAUSE")+k(["← →"],"5 S")+k(["SHIFT + ← →"],"1 S")+k([", ."],"FRAME")+k(["↑ ↓"],"SPEED")+'</div>'
    return ('<div class="tl" role="slider" aria-label="Replay time" tabindex="0"><b style="width:42%"></b><u style="left:35%"></u><u style="left:64%"></u><s style="left:42%"></s></div>'
      '<div class="rw"><span class="lf"><a class="play" href="#" aria-label="Play or pause"></a>0:17.250 <i>/ 0:41.208</i></span>'
      '<a class="spd" href="#" title="Playback speed" aria-label="Playback speed"><i>SPEED</i> <span class="spv">1×</span></a>'
      '<span class="vw"><kbd>V</kbd><span class="words"><a class="sel" href="#">2D</a><a href="#">3D</a></span></span></div>'+keys)
def spot(state):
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
          '<div class="spotgrid"><section class="mapcol"><div class="mapbox">'+MAP+onmap+'</div><div class="rb">'+bar(False)+'</div></section>'
          '<section class="datacol">'+runners+splits+older+'</section></div>')
    return shell(body,out,"practice",wide=True).replace("</body>",SPOTJS+"</body>")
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
      '<div class="fstop"><span class="fst">Rope skip</span><a class="act x" href="#" data-go="p=spot">Exit</a></div>'
      '<div class="legend">'+lg+'</div>'
      '<div class="fsbar rb">'+bar(True)+'</div>'+JS+SPOTJS+'</body></html>')

def search(state):
    out = state=="out"
    cols=lambda a,b: '<span class="rec">'+a+'</span><span class="by">'+b+'</span>'+("" if out else '<span class="pb">'+("PB" if b else "")+'</span>')
    g='<div class="bhead"><span>RUNS</span>'+cols("RECORD","BY")+'</div>'
    for n,rec,by,cnt,last,pb in CATS:
        if "ca" in n.lower(): g+=f'<div class="crow"><span class="cn"><a href="#" data-go="p=board">{n}</a></span><span class="rec">{rec}</span><span class="by">{by}</span>'+("" if out else f'<span class="pb">{pb}</span>')+'</div>'
    g+='<div class="bhead"><span>PRACTICE</span>'+cols("BEST","")+'</div>'
    for name,spots in SPOTS:
        for n,best,by,cnt,pb,tag in spots:
            if "ca" in n.lower() or "ca" in name.lower():
                tg=f'<span class="tag">{name}</span>' if "ca" not in n.lower() else ""
                g+=f'<div class="crow"><span class="cn sn"><a class="e" href="#" data-go="p=spot">{n}</a>{tg}</span><span class="rec">{best}</span><span class="by">{by}</span>'+("" if out else f'<span class="pb">{pb}</span>')+'</div>'
    body=('<div class="headrow"><label class="find"><input type="search" value="ca" placeholder="Search" aria-label="Search categories and spots"></label></div>'
          '<div class="cats spots'+(" out" if out else "")+'">'+g+'</div>')
    return shell(body,out,"")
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
  <b>SCREEN</b><button data-k="p" data-v="list">RUNS</button><button data-k="p" data-v="board">A BOARD</button><button data-k="p" data-v="practice">PRACTICE</button><button data-k="p" data-v="spot">A SPOT</button><button data-k="p" data-v="full">FULL SCREEN</button><button data-k="p" data-v="search">SEARCH</button>
  <b>WIDTH</b><button data-k="w" data-v="d">DESKTOP</button><button data-k="w" data-v="m">PHONE</button>
  <b>STATE</b><button data-k="s" data-v="board">RUNS</button><button data-k="s" data-v="empty">NO RUNS</button><button data-k="s" data-v="out">SIGNED OUT</button>
</div>
<div class="note" id="note"></div>
<div class="fit" id="fw"><iframe id="iw" title="The proposal"></iframe></div>
<script>
const DOCS = __DOCS__;
const NOTES = {
  list: "RUNS: every category with its record. A category opens its board.",
  search: "Search, typed on RUNS or PRACTICE: one box for both, the results under a band per kind. Clearing the box returns to the tab.",
  full: "The replay over the whole window, from FULL SCREEN on the map. The runs shown are listed on the map with their live speed.",
  board: "A board. RULES opens in place; on a phone the difficulty is a list and the order stays as words.",
  practice: "PRACTICE: the spots runners made, grouped by their own category. A spot opens its page.",
  spot: "A spot: the map with its replay bar, the runners (the dot puts a run on the map, a row picks whose splits show), and the picked run's splits.",
};
const st = { p: "list", w: "d", s: "board", n: "s" };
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
  const doc = (mg ? "m:" : "") + key + "-" + st.s;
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
