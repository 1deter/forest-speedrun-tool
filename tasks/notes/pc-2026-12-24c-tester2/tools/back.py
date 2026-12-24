import shutil; from pathlib import Path
c=Path("C:/ForestCopies/2/BepInEx/config"); o=Path("C:/ForestCopies/t54"); rd=lambda r:{str(p.relative_to(r)):p.read_bytes() for p in r.rglob("*") if p.is_file()}
assert rd(c)==rd(o/"after-config"),"after-config is not the whole of it"
shutil.rmtree(c); shutil.copytree(o/"config-start",c); print("config equals the start:",rd(c)==rd(o/"config-start"))
