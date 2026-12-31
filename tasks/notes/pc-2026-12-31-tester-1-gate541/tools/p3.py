exec(open("C:/ForestCopies/t144/tools/A.py").read())
def ty(): return [last(q) for q in g.run("get static:ForestOverlay.Core.MenuRows _typing","get static:ForestOverlay.Core.MenuRows _typingOwner",errors_ok=True)], text()
m=r.mark()
for w,x,y in (("label",150,697),("label again",150,697),("middle",400,697),("number NONE",700,697)):
    clk(x,y,.4); show(w,ty()); typ("8"); show("  after 8",ty()); cap("3"+w[:6].strip()); typ("ESC"); time.sleep(.3)
    show("  open",o.is_open(r))
    if not o.is_open(r): o.open_options(r,"controls"); time.sleep(.8)
show(ty()); sheet("s3","3label","3middle","3number"); said(m)
