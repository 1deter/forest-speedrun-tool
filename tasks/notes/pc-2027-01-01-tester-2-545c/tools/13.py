from urllib.request import urlopen
from urllib.parse import quote
M="%s %s"%(e2e.PLUGIN,g.mod("srcsend")); R="this video stops before the last split and the timer can't be read there, so please send it again with all of the run on it"; show("reason",len(R))
b("set %s._run.CategoryId zz-any"%M,"call %s._box.Paste https://youtu.be/dQw4w9WgXcQ"%M); g.run("wait 0.5"); show(texts("13-a")[10:20]); pic("13-filled"); K("1c",3); pic("13-sent"); show(texts("13-t")[:24]); show(urlopen("http://127.0.0.1:8767/ctl/runs").read()[:300])
