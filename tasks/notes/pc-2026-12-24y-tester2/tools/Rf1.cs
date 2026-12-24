using System; using System.Collections; using System.Reflection; using UnityEngine;
public static class Rf1 {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
  public static object Get(object o, string n) {
    for (Type t = o.GetType(); t != null; t = t.BaseType) {
      FieldInfo f = t.GetField(n, F); if (f != null) return f.GetValue(o);
      PropertyInfo p = t.GetProperty(n, F); if (p != null) return p.GetValue(o, null); }
    throw new Exception("no " + n); }
  public static string Cmp(string file) {
    foreach (MonoBehaviour b in GameObject.Find("BepInEx_Manager").GetComponents<MonoBehaviour>()) {
      if (b.GetType().Name != "OverlayPlugin") continue;
      foreach (object m in (IEnumerable)Get(Get(b, "_host"), "_modules")) {
        if (m.GetType().Name != "RunTimerModule") continue;
        object s = Get(m, "Store"); object a = s.GetType().GetMethod("LoadFile", new Type[] { typeof(string) }).Invoke(s, new object[] { file });
        if (a == null) return "no run"; m.GetType().GetProperty("ReferenceAttempt").SetValue(m, a, null);
        return "set, " + ((IList)Get(a, "Samples")).Count + " samples, " + ((IList)Get(a, "Buildings")).Count + " buildings"; } }
    return "no timer"; }
}
