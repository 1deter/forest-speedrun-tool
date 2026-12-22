import b,re
def go(t,timeout=60):
    r=b.run(t,timeout)
    for c,l in r:
        l=[x for x in l if "__done" not in x]
        if not c.startswith(("wait","echo")): print(">",c[:140],"|"," / ".join(l)[:500])
    return r
