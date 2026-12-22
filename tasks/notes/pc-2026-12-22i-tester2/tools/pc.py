"""pc.py: bridge lines from stdin with long replies"""
import sys,b
for c,r in b.run(sys.stdin.read(),100):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x]
    if not c.startswith(("wait","echo")): print("> "+c[:150]); print("\n".join("   "+x[:400] for x in r[:70]))
