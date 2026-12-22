"""ld2.py <tag> <delay> <spot>: restart (closing and launching first), then state 11 s later"""
import subprocess,sys
r=lambda *a:print((lambda x:(x.stdout+x.stderr)[-700:])(subprocess.run([sys.executable]+list(a),capture_output=True,text=True,errors="replace")))
r("mcp.py","game","action=close"); r("mcp.py","game","action=launch"); r("ldr.py","202"); r("ld1.py",*sys.argv[1:])
