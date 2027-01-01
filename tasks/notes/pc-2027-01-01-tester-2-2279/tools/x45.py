go(SID,"x4",picw=True); go(SID,"x5",picw=True)
import shutil
for p in (e2e.CONFIG/"savestates"/(SID+"-src.fosave"),e2e.CONFIG/"savestates"/"segments"/(SID+".fosave")): shutil.copyfile(str(p)+".whole",str(p))
