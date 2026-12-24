from cl import *
import cl
def lst():
    r=R(["type EnemyHealth","type animalHealth","type wormHealth","type enemyWeaponMelee"] [:3]); return dict((m[0],(m[1],float(m[2]))) for m in re.findall(r"(#-?\d+)\s+(.*?)\s+\([^)]*\)\s+([\d.]+) m",r))
W="worm male_skinny female_skinny skinny_pale male female fireman dynamiteman pale vags baby fat girl rabbit lizard turtle tortoise raccoon squirrel boar crocodile".split()
W=W[:11] if sys.argv[1]=="1" else W[11:]
seen=lst(); shots=[]
for k,w in enumerate(W):
    o(); t("spawn "+w); e(); time.sleep(1.1); n=lst(); print(w,[v for h,v in n.items() if h not in seen],"open",OP()); x(); seen.update(n)
    if k in (3,8): S("q%d"%k,w=600); shots.append("q%d"%k)
S("q9",w=600); LG("pawn|xception"); jo(shots+["q9"],cols=2,w=560)
