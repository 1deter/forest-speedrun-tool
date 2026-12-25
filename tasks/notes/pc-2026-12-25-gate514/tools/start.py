from lab import *
e2e.ensure_cli()
g.call('game',{'action':'launch','via':'exe'})
import importlib.util
spec=importlib.util.spec_from_file_location('pr',r'C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\tester1-gate514\scripts\play-round.py'); pr=importlib.util.module_from_spec(spec); spec.loader.exec_module(pr)
pr.test_save(g); print('save folder 0 ok')
up=g.mod('upload')
run('set %s %s._enabled.Value false'%(e2e.PLUGIN,up),'set %s %s._asked.Value true'%(e2e.PLUGIN,up))
t=e2e.Context(g,e2e.Log(),None); t.after_load=None
run('shot gate-title'); time.sleep(2)
e2e.load_slot(t,5); print(g.status())
