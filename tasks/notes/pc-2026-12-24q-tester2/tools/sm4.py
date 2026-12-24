from sm import *
R("restart zzs","waitidle 30","wait 1","tp 598.94 69.11 940.89 104","wait 5","tab close","call %s %s._timer.Run.Abort"%(P,M)); snap("ct_pre"); b=bag(tag="before save"); a=own(state("ct0")); t0=time.time()
R(*save_lines(slot())); saved(t0); b1=bag(tag="after save"); bagcmp(b,b1); s=own(state("ct1")); print(" ",a,"\n ",s)
