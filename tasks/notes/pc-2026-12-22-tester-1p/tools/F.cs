using System; using System.Collections; using System.Reflection; using System.Text; using HarmonyLib; using UnityEngine; using ForestOverlay.Game;
// FPa: logs every FMOD_StudioSystem.PlayOneShot whose path has "/ui/", with frame, time, the SFX fader, the event's own level and the whole mix's level
public class FPa:MonoBehaviour {
  static Harmony H; static FPa me; const BindingFlags B=BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic; static int n;
  static void W(string s){ BepInEx.Logging.Logger.CreateLogSource("FPa").LogInfo(s); }
  public static string On(){ if(H!=null) return "on already"; var g=new GameObject("FPa"); DontDestroyOnLoad(g); me=g.AddComponent<FPa>(); H=new Harmony("fpa"); int k=0; var s="";
    foreach(var m in typeof(FMOD_StudioSystem).GetMethods(B)) if(m.Name=="PlayOneShot"&&m.ReturnType==typeof(FMOD.Studio.EventInstance)&&m.GetParameters().Length>0&&m.GetParameters()[0].ParameterType==typeof(string)){ H.Patch(m,new HarmonyMethod(typeof(FPa).GetMethod("Pre")),new HarmonyMethod(typeof(FPa).GetMethod("Post"))); k++; s+=" ("+m.GetParameters().Length+")"; }
    return "patched "+k+s; }
  public static string Off(){ if(H!=null) H.UnpatchSelf(); H=null; if(me!=null) Destroy(me.gameObject); return "off"; }
  static int depth; public static void Pre(){ depth++; }
  public static void Post(object[] __args,FMOD.Studio.EventInstance __result){ depth--; var p=__args[0] as string; if(depth>0||p==null||p.IndexOf("/ui/")<0||me==null) return; int i=++n; W("play "+i+" "+p+" frame "+Time.frameCount+" t "+Time.realtimeSinceStartup.ToString("0.000")+" at "+__args[1]+(__result==null?" NOT PLAYED":"")+" sfx "+Fader()); if(__result!=null) me.StartCoroutine(me.Meter(i,__result)); }
  static string Fader(){ try{ var t=GameBridge.FindGameType("PlayerPreferences"); var o=FindObjectOfType(t); var v=t.GetField("SFXControl",B).GetValue(o) as FMOD.Studio.VCA; float f; v.getFaderLevel(out f); return f.ToString("0.00")+" (setting "+t.GetField("Volume",B).GetValue(null)+")"; }catch(Exception e){ return e.GetType().Name; } }
  static float Rms(FMOD.DSP d,FMOD.DSP_METERING_INFO i){ if(d==null||d.getMeteringInfo(null,i)!=FMOD.RESULT.OK||i.numchannels<1) return -1; float m=0; for(int c=0;c<i.numchannels;c++) m=Mathf.Max(m,i.rmslevel[c]); return m; }
  IEnumerator Meter(int i,FMOD.Studio.EventInstance e){ float t0=Time.realtimeSinceStartup,pk=0,mp=0,end=-1,vol; e.getVolume(out vol); FMOD.DSP h=null,mh=null; var a=new FMOD.DSP_METERING_INFO(); var b=new FMOD.DSP_METERING_INFO();
    while(Time.realtimeSinceStartup-t0<6f){ FMOD.Studio.PLAYBACK_STATE st; if(e.getPlaybackState(out st)!=FMOD.RESULT.OK||st==FMOD.Studio.PLAYBACK_STATE.STOPPED){ end=Time.realtimeSinceStartup-t0; break; }
      FMOD.ChannelGroup g; if(h==null&&e.getChannelGroup(out g)==FMOD.RESULT.OK&&g!=null){ g.getDSP(0,out h); if(h!=null) h.setMeteringEnabled(false,true); FMOD.System low; FMOD.ChannelGroup mg; if(g.getSystemObject(out low)==FMOD.RESULT.OK&&low.getMasterChannelGroup(out mg)==FMOD.RESULT.OK){ mg.getDSP(0,out mh); if(mh!=null) mh.setMeteringEnabled(false,true); } }
      pk=Mathf.Max(pk,Rms(h,a)); mp=Mathf.Max(mp,Rms(mh,b)); yield return null; }
    W("end "+i+" after "+end.ToString("0.00")+" s, instance volume "+vol+", loudest rms own "+pk.ToString("0.0000")+", whole mix "+mp.ToString("0.0000")); }
}
