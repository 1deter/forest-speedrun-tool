"""looks.py <probe>: spawns the 14, waits, freezes, LookTest, shots of each beside its copy"""
import b,sys
P="call static:RD%sKd "%sys.argv[1]
S="""amount_armsy=1 648 -660
amount_baby=1 650 -680
amount_fat=1 635 -655
amount_female=1,paintedTribe=1 670 -675
amount_female_skinny=1 635 -675
amount_fireman=1,useDynamiteMan=1 645 -675
amount_male=1,leader=1 655 -675
amount_male=1,leader=1,paintedTribe=1 650 -675
amount_male=1,pale=1,leader=1,skinnedTribe=1 670 -670
amount_male_skinny=1,leader=1 665 -675
amount_pale=1,pale=1 660 -675
amount_pale=1,pale=1,leader=1,skinnedTribe=1 630 -670
amount_skinny_pale=1,pale=1 640 -675
amount_vags=1 660 -655""".splitlines()
L=["set static:Cheats NoEnemies false"]+[P+"Spawn "+s for s in S]+["wait 6","set static:UnityEngine.Time timeScale 0","wait 0.3",P+"Roster 60",P+"LookTest 60 2.4 C:/ForestCopies/t16/out/look1.txt"]
b.show(b.run("\n".join(L),60))
