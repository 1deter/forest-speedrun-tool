K("01",0.8); g.run("call "+vp("ClearHidden"),"set %s false"%vp("_draw.ShowColliders"),errors_ok=True); show("cam",vg("_freeCamOn"),"filter",vg("_filterMode"),"hidden",vg("_shapesHidden"))
if vg("_freeCamOn")=="True": K("01",0.8); show("cam",vg("_freeCamOn"))
m.typed(r,"open settings keys"); f=fr("a3k"); t=[(t_[0].text.strip(),[round(v) for v in t_[0].ink]) for t_ in f.texts() if t_[0].text.strip()]; show([x_ for x_ in t][:70]); pic("a3-keys"); end()
