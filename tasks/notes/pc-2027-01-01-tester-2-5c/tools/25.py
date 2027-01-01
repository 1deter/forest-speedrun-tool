# T-1588 4: where the shore is at x 690
h_=lambda x,z: float(re.findall(r"returned (-?[\d.]+)",g.run("call static:UnityEngine.Terrain activeTerrain.SampleHeight %.1f,0,%.1f"%(x,z))[0].lines[0])[0])
for x in (650,670,690,710): show(x,[(z,round(h_(x,z),1)) for z in range(-380,-460,-8)])
