from pt import *
import act
RT=act.RC; K="get %s.Run.Recorder.Current.Actors.Keys"%RT
R(["restart zzt119w","wait 5"]); key("11",.3); time.sleep(2)
t=R([K,"wait 2",K,"set %s._actorsLoop false"%RT,"wait .5",K,"wait 2",K,"set %s._actorsLoop true"%RT,"call %s.ActorsAtFrameEnd"%RT,"wait .5",K,"wait 2",K]); print("keys: on, +2 s | off, +2 s | on, +2 s:",re.findall(r"Keys = (\d+)",t))
