k=json.loads(KEEP.read_text()); T=s.known(r,FAR)["at"]["830-m"]["t"]; s.show(r,FAR); s.view(r,"FirstPerson"); g.run(*s.stand(r,T-4.0)); g.run("wait 1")
W=k["w"][0][0]; one=["get %s._clock.T"%RU,"get %s MeshRenderer.enabled"%k["body"],"get %s LOD_GroupToggle._currentVisibility"%W,"wait 0.04"]
q=g.run(TOG,*(one*70),TOG,timeout=90)[1:-1]; q=[s.value(a) for a in q if a.cmd.startswith("get")]
rows=list(zip(q[0::3],q[1::3],q[2::3])); show("flicker check:",len(rows),"reads from",rows[0][0],"to",rows[-1][0],"drawn",{a[1] for a in rows},"levels",{a[2] for a in rows})
x.leave(r); r.unwind()
