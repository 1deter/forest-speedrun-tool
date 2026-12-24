using System; using System.IO; using System.Reflection; using UnityEngine;
public static class Mp1 {
  const BindingFlags B=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
  static Component C(){ foreach(var o in Resources.FindObjectsOfTypeAll(typeof(MonoBehaviour))) if(o.GetType().Name=="CaveMapDrawer" && ((Component)o).gameObject.scene.IsValid()) return (Component)o; return null; }
  static object G(string n){ var c=C(); return c.GetType().GetField(n,B).GetValue(c); }
  static int N(bool[,] a){ int n=0; foreach(var b in a) if(b) n++; return n; }
  public static string Count(){ return "cave "+N((bool[,])G("_visitedAreas"))+" world "+N((bool[,])G("_worldVisitedAreas")); }
  public static string Fill(){ foreach(var n in new[]{"_visitedAreas","_worldVisitedAreas"}){ var a=(bool[,])G(n); for(int x=0;x<a.GetLength(0)-1;x++) for(int y=0;y<a.GetLength(1)-1;y++) if((x*7+y*3)%10!=0) a[x,y]=true; } return Count(); }
  public static string Dump(string f){ var c=(Color[])G("_colors"); int on=0,part=0; using(var w=new StreamWriter(f)) for(int i=0;i<c.Length;i++){ w.WriteLine(i+" "+c[i].r.ToString("0.000")+" "+c[i].g.ToString("0.000")+" "+c[i].b.ToString("0.000")+" "+c[i].a.ToString("0.000")); if(c[i].a>0.99f) on++; else if(c[i].a>0.01f) part++; } return on+" full, "+part+" part of "+c.Length; }
}
