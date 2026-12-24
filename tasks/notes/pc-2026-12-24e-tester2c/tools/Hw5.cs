using System; using System.Collections; using System.Reflection; using UnityEngine;
public static class Hw5 {
  const BindingFlags B=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.FlattenHierarchy;
  static object G(object o,string n){ for(var t=o.GetType();t!=null;t=t.BaseType){ var f=t.GetField(n,B); if(f!=null) return f.GetValue(o); var p=t.GetProperty(n,B); if(p!=null) return p.GetValue(o,null);} throw new Exception("no "+n); }
  static object Mod(){ var c=GameObject.Find("BepInEx_Manager").GetComponent("OverlayPlugin"); foreach(var m in (IEnumerable)G(G(c,"_host"),"_modules")) if(m!=null&&m.GetType().Name=="PracticeRunModule") return m; return null; }
  public static string Watch(string path){ var m=Mod(); var s=G(G(m,"_timer"),"Store"); object a=null; foreach(var x in s.GetType().GetMethods(B)) if(x.Name=="LoadFile"&&x.GetParameters().Length==1) a=x.Invoke(s,new object[]{path}); if(a==null) return "FAIL not read";
    foreach(var x in m.GetType().GetMethods(B)) if(x.Name=="WatchAttempt"&&x.GetParameters().Length==2) return "watch: '"+x.Invoke(m,new object[]{a,null})+"'"; return "FAIL no method"; }
}
