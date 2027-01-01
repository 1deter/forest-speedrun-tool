w17=P.load_file(e2e.ROOT/"tests"/"rounds"/"17_practice_online.py","r17h"); p=w17.lib(r); xf=p.files(r)
def words(n): show(n,[t[0].text.strip() for t in fr(n).texts() if t[0].text.strip()][:90])
def onl(): return w17.where(r,w17.MINE) is not None
