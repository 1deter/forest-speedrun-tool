S=lambda f: g.get(e2e.PLUGIN,g.mod("srcsend")+"."+f).strip('"'); API="static:ForestOverlay.Data.SrcSend"
show("key","made-up" if S("_key.Value")=="standin1234" else "OTHER", "api",g.get(API,"Api"))
e2e.to_title(r.context()); g.run("tab close","wait 1"); b("srcbox cat1test/val1test 80.1 Hard"); g.run("wait 1.5"); pic("12-box"); show(texts("12-t")[:40]); b("get %s %s._box"%(e2e.PLUGIN,g.mod("srcsend")))
