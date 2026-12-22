"""rec.py <probe> <spot> <recfile>: a fight recorded at the surface spot"""
import b,sys
n,sp,f=sys.argv[1:4]; P="call static:RD"+n
b.show(b.run("\n".join(["restart "+sp,"wait 1.5",P+"Tr Rec C:/ForestCopies/t16/out/"+f,"tp 655 95.3 -688 0","wait 0.5",P+"Tr WakeAll 75","wait 6","shot a0","tp 640 95.3 -700 20","wait 5","shot a1",P+"Kd Kill 1 hit","wait 5","shot a2","tp 660 95.3 -705 330","wait 8","shot a3",P+"Tr Info","tp 650 97 -620 180","wait 1.5",P+"Tr Info",P+"Tr Stop"]),110)[4:])
