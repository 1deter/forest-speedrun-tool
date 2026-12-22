using System; using System.Collections.Generic; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.SceneManagement; using ForestOverlay.Game;
public static class RDa {
  static GameObject go;
  // path "x,y,z;x,y,z;..." at speed m/s; everything that changes goes to file
  public static string Ride(string path,float speed,string file){ Stop(); go=new GameObject("RDaRider"); var r=go.AddComponent<RDaRider>(); r.Pts=new List<Vector3>(); foreach(string p in path.Split(';')){ var c=p.Split(','); r.Pts.Add(new Vector3(float.Parse(c[0]),float.Parse(c[1]),float.Parse(c[2]))); } r.Speed=speed; r.File=file; System.IO.File.WriteAllText(file,""); return r.Begin(); }
  public static string Stop(){ if(go==null) return "none"; go.GetComponent<RDaRider>().End("stopped"); UnityEngine.Object.Destroy(go); go=null; return "stopped"; }
}
public class RDaRider:MonoBehaviour {
  public List<Vector3> Pts; public float Speed; public string File; Transform P; Rigidbody rb; bool kin; int seg; float d,t0; string last=""; bool on; float health0; readonly List<string> hit=new List<string>();
  static Type LP; static object G(string n){ var f=LP.GetField(n,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic); if(f!=null) return f.GetValue(null); var p=LP.GetProperty(n,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic); return p!=null?p.GetValue(null,null):null; }
  float Hp(){ object s=G("Stats"); var f=s.GetType().GetField("Health"); return f!=null?(float)f.GetValue(s):-1f; }
  string State(){ var s=new StringBuilder("caves ").Append(G("IsInCaves")).Append(" endgame ").Append(G("IsInEndgame")).Append(" scenes"); for(int i=0;i<SceneManager.sceneCount;i++){ var c=SceneManager.GetSceneAt(i); if(c.name=="ForestMain_v08") continue; s.Append(' ').Append(c.name.Replace("_Streaming","")).Append(c.isLoaded?"":"(loading)"); } return s.ToString(); }
  void L(string m){ System.IO.File.AppendAllText(File,(Time.time-t0).ToString("0.00")+" s "+P.position.ToString("F1")+" "+m+"\n"); }
  public string Begin(){ LP=GameBridge.FindGameType("TheForest.Utils.LocalPlayer"); P=(Transform)G("Transform"); rb=P.GetComponent<Rigidbody>(); kin=rb.isKinematic; rb.isKinematic=true; P.position=Pts[0]; t0=Time.time; health0=Hp(); last=State(); L("start "+last); on=true; return "riding "+Pts.Count+" points"; }
  void FixedUpdate(){ if(!on) return; if(seg>=Pts.Count-1){ if(d<3f){ d+=Time.fixedDeltaTime; return; } End("done"); return; }
    d+=Speed*Time.fixedDeltaTime; float len=(Pts[seg+1]-Pts[seg]).magnitude; if(d>=len){ d-=len; seg++; if(seg>=Pts.Count-1){ d=0; rb.MovePosition(Pts[seg]); L("arrived"); return; } len=(Pts[seg+1]-Pts[seg]).magnitude; } rb.MovePosition(Vector3.Lerp(Pts[seg],Pts[seg+1],d/len)); }
  void Update(){ if(!on) return; string s=State(); if(s!=last){ last=s; L(s); } if(Time.unscaledDeltaTime>0.06f) L("frame "+(Time.unscaledDeltaTime*1000f).ToString("0")+" ms"); }
  public void End(string why){ if(!on) return; on=false; rb.isKinematic=kin; L(why+" "+State()+" health "+health0.ToString("0.0")+" -> "+Hp().ToString("0.0")); }
}
