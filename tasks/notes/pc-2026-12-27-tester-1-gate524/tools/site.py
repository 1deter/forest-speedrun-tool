import os,subprocess,importlib.util,sys
s=importlib.util.spec_from_file_location("ss","scripts/site-smoke.py"); m=importlib.util.module_from_spec(s); s.loader.exec_module(m)
env=m.site_env("C:/ForestCopies/t90/sitedata"); env.pop("FOREST_SRC_SYNC"); env["Logging__LogLevel__Default"]="Information"
for k in list(env):
    if k.startswith("FOREST_") and k not in("FOREST_DATA","FOREST_ADMIN_TOKEN","FOREST_ROOT","FOREST_MANAGED_PATH"): env.pop(k)
env["FOREST_ADMIN_TOKEN"]="local-admin"
sys.exit(subprocess.call(["dotnet",os.path.join(m.SITE,"bin","Release","net10.0","ForestSite.dll"),"--urls","http://127.0.0.1:5187"],cwd=m.SITE,env=env,stdin=subprocess.DEVNULL))
