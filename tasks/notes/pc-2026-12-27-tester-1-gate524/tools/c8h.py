# step 7: Cave 7's flares crate; and the frames of breaks
exec(open("C:/ForestCopies/t90/c.py").read())
at=(179.61,-11.61,-712.69); m=mark()
IN=lambda: run("get %s IsInCaves"%ME)[0].lines[0].split("=")[1].split()[0]
def world(): return [n for h,n,p in near("BreakCrate",5000) if "C7_Room02/BreakableCrate_Flares" in n]
def stand(): run("tp %.2f %.2f %.2f 270"%(at[0]+1.5,at[1]+1.6,at[2]),*tilt(45),"wait 1")
