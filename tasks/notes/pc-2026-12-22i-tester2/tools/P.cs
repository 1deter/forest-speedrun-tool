using System; using System.Collections.Generic; using System.Text; using UnityEngine; using ForestOverlay.Game; using ForestOverlay.Data;
public static class GPd {
  public static ArmsReplica R; public static GameObject Tick; public static List<Material> Mats=new List<Material>();
  static Animator Live(){ return AnimReader.PlayerAnimator(); }
  public static string Build(float ahead){
    if(R!=null) R.Destroy(); string why; float t=Time.realtimeSinceStartup;
    R=ArmsReplica.Build(null,out why); if(R==null) return "no: "+why;
    Transform p=Live().transform.parent; Vector3 f=p.forward; f.y=0; f.Normalize();
    R.Place(p.position+f*ahead, p.eulerAngles.y+180f);
    if(Tick==null){ Tick=new GameObject("GPdTick"); Tick.AddComponent<GPdTick>(); }
    GPdTick.Mirror=true; return "built "+((Time.realtimeSinceStartup-t)*1000f).ToString("0.0")+" ms, stripped "+R.Stripped+" left "+R.Left;
  }
  // Every shown renderer of the copy with its layer; and how many the camera's mask leaves out.
  public static string Info(){ var s=new StringBuilder(); int on=0,cut=0; int m=Camera.main.cullingMask;
    foreach(var r in R.Body.GetComponentsInChildren<Renderer>(false)){ if(!r.enabled) continue; on++; bool c=(m&(1<<r.gameObject.layer))==0; if(c) cut++;
      var k=r as SkinnedMeshRenderer; s.Append("\n").Append(r.name).Append(" layer ").Append(r.gameObject.layer).Append(c?" CUT":"").Append(" ").Append(r.GetType().Name).Append(k!=null&&k.sharedMesh==null?" NOMESH":"").Append(" [").Append(r.sharedMaterial!=null?r.sharedMaterial.shader.name:"-").Append("]"); }
    return "on "+on+", cut by the camera "+cut+s; }
  public static int Relayer(int layer){ int n=0,m=Camera.main.cullingMask; foreach(var r in R.Body.GetComponentsInChildren<Renderer>(true)) if((m&(1<<r.gameObject.layer))==0){ r.gameObject.layer=layer; n++; } return n; }
  static readonly Dictionary<Renderer,Material[]> Old=new Dictionary<Renderer,Material[]>();
  // mode 0 = as copied, 1 = see-through flat colour, 2 = the game's own materials with a tinted colour
  public static string Tint(int mode,string shader){ foreach(var kv in Old) if(kv.Key!=null) kv.Key.sharedMaterials=kv.Value; Old.Clear(); if(mode==0) return "put back";
    Shader sh=mode==1?Shader.Find(shader):null; if(mode==1&&sh==null) return "no shader "+shader; int n=0;
    foreach(var r in R.Body.GetComponentsInChildren<Renderer>(false)){ if(!r.enabled) continue; r.SetPropertyBlock(null); var a=r.sharedMaterials; Old[r]=a; var b=new Material[a.Length];
      for(int i=0;i<a.Length;i++){ if(a[i]==null) continue; if(mode==1){ b[i]=new Material(sh); if(a[i].HasProperty("_MainTex")&&b[i].HasProperty("_MainTex")) b[i].mainTexture=a[i].mainTexture; b[i].color=new Color(1f,0.35f,0.75f,0.45f);} else { b[i]=new Material(a[i]); if(b[i].HasProperty("_Color")) b[i].color=new Color(1f,0.35f,0.75f,1f);} n++; }
      r.sharedMaterials=b; }
    return n+" materials"; }
  public static string Floats(){ var a=Live(); var s=new StringBuilder(); foreach(var p in a.parameters) if(p.type==AnimatorControllerParameterType.Float) s.Append(p.name).Append("=").Append(a.GetFloat(p.nameHash).ToString("0.##")).Append(" "); for(int l=0;l<a.layerCount;l++){ var i=a.GetCurrentAnimatorStateInfo(l); s.Append("\nlayer ").Append(l).Append(" ").Append(a.GetLayerName(l)).Append(" w ").Append(a.GetLayerWeight(l).ToString("0.##")).Append(" hash ").Append(i.fullPathHash).Append(" len ").Append(i.length); } return s.ToString(); }
  // No recorded animation: base layer in the live idle/locomotion state, driven only by the speed floats.
  public static string NoTrack(float speed){ GPdTick.Mirror=false; GPdTick.Speed=speed; GPdTick.Free=true; R.Anim.speed=1f; return "free, speed "+speed; }
  public static string MirrorOn(){ GPdTick.Free=false; GPdTick.Mirror=true; return "mirror"; }
  public static float CostMs(){ float v=GPdTick.Sum/Mathf.Max(1,GPdTick.N); GPdTick.Sum=0; GPdTick.N=0; return v; }
  public static string Turn(float x,float yaw){ Transform p=Live().transform.parent; Vector3 f=p.forward; f.y=0; f.Normalize(); R.Place(p.position+f*x, p.eulerAngles.y+yaw); return "ok"; }
  public static string Save(string f){ System.IO.File.WriteAllText(f, Info()+"\n--\n"+Floats()); return "saved"; }
  public static string Watch(string f){ GPdTick.Log=f; return "watching"; }
  public static string Held(int id){ R.Prepare(new int[]{id}); R.SetHeld(new int[]{id}); int n=Relayer(18); return R.HeldCount+" held, relayered "+n; }
  public static string Lamp(float i){ Transform p=Live().transform.parent; var g=new GameObject("GPLamp"); g.transform.parent=Tick.transform; g.transform.position=p.position+Vector3.up*0.6f+p.forward*0.5f; var l=g.AddComponent<Light>(); l.range=12f; l.intensity=i; l.color=Color.white; return "lamp"; }
  public static string Modes(){ var b=new StringBuilder(); foreach(var r in R.Body.GetComponentsInChildren<Renderer>(false)) if(r.enabled) b.Append(r.name).Append(" ").Append(r.shadowCastingMode).Append(" | "); return b.ToString(); }
  public static string Hair(){ var b=new StringBuilder(); foreach(var r in R.Body.GetComponentsInChildren<Renderer>(false)) if(r.enabled&&r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly){ bool dup=r.name.EndsWith("ShadowOnly"); if(!dup) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; b.Append(r.name).Append(dup?" kept, ":" shown, "); } return b.ToString(); }
  public static string Err(){ return GPdTick.Error??"none"; }
  public static void End(){ if(R!=null) R.Destroy(); R=null; if(Tick!=null) UnityEngine.Object.Destroy(Tick); Tick=null; }
}
public class GPdTick:MonoBehaviour {
  public static bool Mirror,Free; public static float Speed,Sum; public static int N; public static string Error; AnimLayerState[] L; int[] H; float[] F; public static string Log; float ph;
  void LateUpdate(){ try{ var r=GPd.R; if(r==null||!r.Alive) return; var a=AnimReader.PlayerAnimator(); if(a==null) return;
    if(H==null){ var h=new List<int>(); foreach(var p in a.parameters) if(p.type==AnimatorControllerParameterType.Float) h.Add(p.nameHash); H=h.ToArray(); F=new float[H.Length]; L=new AnimLayerState[a.layerCount]; }
    if(Log!=null&&Time.unscaledTime>ph){ ph=Time.unscaledTime+0.25f; var rb=a.transform.parent.GetComponent<Rigidbody>(); var v=rb.velocity; System.IO.File.AppendAllText(Log,"v "+new Vector3(v.x,0,v.z).magnitude.ToString("0.0")+" | "+GPd.Floats().Replace("\n"," ; ")+"\n"); }
    if(Free){ r.Anim.SetFloat("overallSpeed",Speed); r.Anim.SetFloat("vSpeed",Speed); return; }
    if(!Mirror) return;
    for(int l=0;l<L.Length;l++){ var i=a.GetCurrentAnimatorStateInfo(l); var s=new AnimLayerState(); s.Hash=i.fullPathHash; s.Time=i.normalizedTime; s.Rate=1f/Mathf.Max(0.01f,i.length); s.Weight=l==0?1f:a.GetLayerWeight(l);
      if(a.IsInTransition(l)){ var n=a.GetNextAnimatorStateInfo(l); s.Next=n.fullPathHash; s.NextTime=n.normalizedTime; s.NextRate=1f/Mathf.Max(0.01f,n.length); s.P=a.GetAnimatorTransitionInfo(l).normalizedTime; } L[l]=s; }
    for(int k=0;k<H.Length;k++) F[k]=a.GetFloat(H[k]);
    float t=Time.realtimeSinceStartup; r.PoseLayers(L,H,F); Sum+=(Time.realtimeSinceStartup-t)*1000f; N++; } catch(Exception e){ Error=e.ToString(); } } }
