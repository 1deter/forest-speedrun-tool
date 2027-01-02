# T-2152: the floating cabin's repair once more, played at 1x: the meshes counted as it comes
import time
r.step="s38h4"; mk=S.show(r,SID); q=out["through"]["boat-repair"]; t0=q["t"][0]; C=e2e.PLUGIN+" "+r.g.mod("practicerun")+"._clock."
g.run(*S.stand(r,t0-1.0)); show([l[:80] for l in g.run("fields %s"%C.rstrip("."),errors_ok=True)[0].lines][:14]); show("clock",t0,q["t"][-1]); show(open(S.__file__).read().split("def played")[1][:900])
