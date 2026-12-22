import b,subprocess,sys
x,z,yaw=sys.argv[1:4]
for c,r in b.run("""setting features.Views on
select s-7e572a000001
restart s-7e572a000001
waitidle 20
wait 1
tp 654 95.5 -695 88
wait .5
tp %s 96.5 %s %s
wait 2.3
shot d0
wait .2
setting features.Views off
wait .4
shot d1
wait .2
setting features.Views on
wait 1
shot d2
wait .2"""%(x,z,yaw),40):
    if "rror" in " ".join(r): print(c,r)
subprocess.run([sys.executable,"img.py","../out/voff-d.jpg","900","d0","d1","d2"])
