exec(open("C:/ForestCopies/t91/k.py").read())
stand(); st("K0"); print(run("capture e2e-t91-A","wait 1")[0].lines[:1])
for i in (1,2,3):
    print("hits",axe(at,3)); st("K%db"%i); run("restore e2e-t91-A","wait 1"); stand(); st("K%dw"%i)
errs(); sheet("K0","K1b","K1w","K2b","K2w","K3b","K3w")
