mk=r.mark(); g.run("tab close","wait 0.4"); LK=e2e.PLUGIN+" "+g.mod("livelink")+"."
b("get %sBaseUrl"%LK,"get %s_phase"%LK)
url=e2e.parse_value(g.run("get %sBaseUrl"%LK)[0].lines[0])
if "localhost" in url or "127.0.0.1" in url:
    g.run("call %sOpenSession"%LK,"wait 2",errors_ok=True); b("get %s_phase"%LK,"get %s_status"%LK); b("steps Walk to the cave | Say what you see ~ Done"); g.run("wait 1"); pic("v1-steps"); b("get %s_phase"%LK,"get %sSteps.Count"%LK)
