import gzip
RW=raw(A1); show(len(RW)); show([l[:260] for l in RW if re.search(r"WallDefensive|WallChunk",l)][:14])
LG=open(str(e2e.CONFIG.parent/"LogOutput.log"),errors="replace").read().splitlines() if (e2e.CONFIG.parent/"LogOutput.log").exists() else []
show([l[:240] for l in LG if re.search(r"(placed|built) at",l)][-8:])
