A=s.known(r,"e2e-tao-sap")["at"]; W=A["walked"]["t"]; g.run(*jump(1.2),"wait 3",*jump(A["later"]["t"]),"wait 1.5"); r.shot("4-later"); sap("later, jumped")
x.leave(r)
h=re.search(r"(#-?\d+)",[l for l in g.run("type touchBendingPlayerListener")[0].lines if "player" in l][0]).group(1)
g.run("tp 456.7 76.8 109.6 270","wait 15",timeout=60); sap("before")
SP="get %s touchBendingPlayerListener.Player_Speed"%h; one=[UT+"time","get player Transform.position",SP]
q=g.run("axis Vertical 1 0.3","wait 0.5","axis Vertical 1 0.9",*(one*36),"release all",timeout=60)[3:-1]
rows=[(float(s.value(q[i]).split()[0]),e2e.parse_vec(s.value(q[i+1])),float(s.value(q[i+2]).split()[0])) for i in range(0,len(q),3)]
show([(round(a[0]-rows[0][0],2),round(a[1][0],2),round(a[2],2)) for a in rows]); sap("after live walk"); r.shot("4-live")
mv=[(round((rows[i-3][1][0]-rows[i][1][0])/(rows[i][0]-rows[i-3][0]),1)) for i in range(3,len(rows))]; show("m/s",mv)
x.calm(r)
