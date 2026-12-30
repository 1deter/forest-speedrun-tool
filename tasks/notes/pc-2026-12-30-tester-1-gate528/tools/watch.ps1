param([int]$Seconds=130)
# what happens in a restart: game, steam, script windows, Steam's real Running / pid. Reads only. No ids of an account.
$ErrorActionPreference='SilentlyContinue'
Add-Type @"
using System; using System.Text; using System.Collections.Generic; using System.Runtime.InteropServices;
public class W { public delegate bool P(IntPtr h, IntPtr l);
[DllImport("user32.dll")] static extern bool EnumWindows(P p, IntPtr l); [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
[DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
public static string All(){ var o=new List<string>(); EnumWindows((h,l)=>{ if(IsWindowVisible(h)){ var s=new StringBuilder(200); GetWindowText(h,s,200); var t=s.ToString(); if(t.StartsWith("Forest Overlay")||t=="TheForest"||t.Contains("Configuration")||t=="Steam"||t.Contains("Error")||t.Contains("Game")) o.Add(t);} return true;}, IntPtr.Zero); o.Sort(); return String.Join(" / ",o);} }
"@
$hku=[uint32]2147483651; $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value; $reg=[wmiclass]'\\.\root\default:StdRegProv'
$t0=Get-Date; $was=''
while(((Get-Date)-$t0).TotalSeconds -lt $Seconds){
 $g=(Get-Process TheForest).Id -join ','; $s=(Get-Process steam).Id -join ','
 $r=$reg.GetDWORDValue($hku,"$sid\Software\Valve\Steam\Apps\242760",'Running').uValue
 $p=$reg.GetDWORDValue($hku,"$sid\Software\Valve\Steam\ActiveProcess",'pid').uValue
 $now="game[$g] steam[$s] Running=$r pid=$p windows[$([W]::All())]"
 if($now -ne $was){ '{0:HH:mm:ss} +{1,5:0.0}s {2}' -f (Get-Date),((Get-Date)-$t0).TotalSeconds,$now; $was=$now }
 Start-Sleep -Milliseconds 500 }
