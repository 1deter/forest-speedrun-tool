# exc.sh <build> <tag>: fresh start, load slot 1, hook, two entries; exceptions with whole stacks in st_<tag>.txt
cd "$(dirname "$0")"; (cd ../t/tools; bash dep.sh $1; python load.py 1 | tail -1)
python - $2 <<'P'
import sys,os; sys.path.insert(0,"../mp"); from br import *
f=os.path.abspath("st_%s.txt"%sys.argv[1]).replace("\\","/"); open(f,"w").close()
print(bridge(["set static:Cheats GodMode true","call static:System.Reflection.Assembly LoadFrom "+os.path.abspath("out/Mem1.dll"),"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear","call static:Mem1 Hook "+f])[-120:])
P
python ent.py $2 ${3:-2}; echo "--- st_$2"; cat st_$2.txt
