import runpy
from lib import *
real(h,"key",0.3,"3C",0.08); time.sleep(1.2)
sys.argv[0]="host.py"; runpy.run_path("host.py",run_name="__main__")
