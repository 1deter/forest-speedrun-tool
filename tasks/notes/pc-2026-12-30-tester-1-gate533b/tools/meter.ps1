param([int]$target,[int]$ms=8000,[string]$out)
Add-Type -TypeDefinition @'
using System;using System.Text;using System.Threading;using System.Runtime.InteropServices;
[ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMEnum{}
[Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IEnum{[PreserveSig]int EnumAudioEndpoints(int f,int s,out IDevs d);[PreserveSig]int GetDefaultAudioEndpoint(int f,int r,out IDev d);}
[Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDev{[PreserveSig]int Activate(ref Guid i,int c,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)]out object o);}
[Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevs{[PreserveSig]int GetCount(out uint n);[PreserveSig]int Item(uint i,out IDev d);}
[Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMgr{int a();int b();[PreserveSig]int GetSessionEnumerator(out ISE e);}
[Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISE{[PreserveSig]int GetCount(out int n);[PreserveSig]int GetSession(int i,[MarshalAs(UnmanagedType.IUnknown)]out object s);}
[Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface ISC2{int a();int b();int c();int d();int e();int f();int g();int h();int i();int j();int k();[PreserveSig]int GetProcessId(out uint p);}
[Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IMet{[PreserveSig]int GetPeakValue(out float v);}
public class Met{static string who="";public static string Run(int pid,int ms){object o;IDev d;var e=(IEnum)(object)new MMEnum();IMet m=null;int n=0;uint dn;IDevs ds;e.EnumAudioEndpoints(0,1,out ds);ds.GetCount(out dn);var g=typeof(IMgr).GUID;int hit=-1;for(uint k=0;k<dn;k++){ds.Item(k,out d);if(d.Activate(ref g,23,IntPtr.Zero,out o)!=0)continue;ISE s;((IMgr)o).GetSessionEnumerator(out s);int c;s.GetCount(out c);n+=c;for(int i=0;i<c;i++){object x;s.GetSession(i,out x);uint p;((ISC2)x).GetProcessId(out p);if(p==pid){m=(IMet)x;hit=(int)k;who+=" device "+k+" of "+dn;}}}
if(m==null)return "no session of "+pid+" in "+n+" sessions, "+dn+" devices";var b=new StringBuilder();var t0=DateTime.UtcNow;while((DateTime.UtcNow-t0).TotalMilliseconds<ms){float v;m.GetPeakValue(out v);b.Append((DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds.ToString("F3")+" "+v.ToString("F4")+"\n");Thread.Sleep(8);}System.IO.File.WriteAllText(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"met-who.txt"),who);return b.ToString();}}
'@
[Met]::Run($target,$ms) | Set-Content -Encoding ascii $out
