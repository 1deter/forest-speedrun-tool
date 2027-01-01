param([string]$out,[int]$sec=50)
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.IO; using System.Threading;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDE {}
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEn { int a(); [PreserveSig] int GetDefaultAudioEndpoint(int f,int r,out IDev d); }
[Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev { [PreserveSig] int Activate(ref Guid id,int ctx,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)] out object o); }
[Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMet { [PreserveSig] int GetPeakValue(out float f); }
public static class Pk { public static void Go(string f,int s){ IDev d; ((IEn)new MMDE()).GetDefaultAudioEndpoint(0,1,out d); Guid g=typeof(IMet).GUID; object o; d.Activate(ref g,23,IntPtr.Zero,out o); IMet m=(IMet)o;
 using(var w=new StreamWriter(f)){ var e=DateTime.UtcNow.AddSeconds(s); while(DateTime.UtcNow<e){ float p; m.GetPeakValue(out p); w.WriteLine(((DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds).ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" "+p.ToString("F4",System.Globalization.CultureInfo.InvariantCulture)); Thread.Sleep(15);} } } }
'@
[Pk]::Go($out,$sec)
