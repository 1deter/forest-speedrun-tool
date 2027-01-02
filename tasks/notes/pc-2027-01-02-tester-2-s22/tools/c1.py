mk=r.mark(); step("35_fights","1"); show("\n".join(l[:400] for l in r.said(mk).splitlines() if "Replay sounds" in l)); show(errs(mk)[:5])
