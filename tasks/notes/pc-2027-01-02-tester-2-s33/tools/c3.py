# T-2199 8: Edit HUD's + Item list by real keys, its typed lines
h=P.load_file(e2e.ROOT/"tests"/"rounds"/"47_edit_hud.py","r47h"); hl=h.lib(r); HW=lambda f: hl.hud(r,f)
hl.to(r,"values"); t_=fr("c3-v"); show([(t[0].text.strip(),tuple(round(v) for v in t[0].ink)) for t in t_.texts() if t[0].text.strip() and t[0].ink[0]<520][:40])
