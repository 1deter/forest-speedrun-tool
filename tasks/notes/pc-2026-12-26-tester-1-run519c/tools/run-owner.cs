using System;using System.IO;using System.Text;using System.Linq;using ForestOverlay.Data;
// args: file with own ids (one a line), then run files. Prints no id.
if(args[0]=="--id"){var bb=File.ReadAllBytes(File.ReadAllText(args[1]).Trim());var tt=Encoding.UTF8.GetString(RunPack.Unpack(bb,300000000));Console.WriteLine(tt.Split((char)10).First(x=>x.StartsWith("runner|")).Split((char)124)[1]);return;}
var own=File.ReadAllLines(args[0]).Where(x=>x.Trim()!="").Select(x=>x.Trim()).ToArray();
foreach(var f in File.ReadAllLines(args[1])){ try{
 var b=File.ReadAllBytes(f); var t=Encoding.UTF8.GetString(RunPack.Is(b)?RunPack.Unpack(b,300000000):b);
 string G(string k){var l=t.Split('\n').FirstOrDefault(x=>x.StartsWith(k+"|"));return l==null?"-":l.Trim();}
 var r=G("runner").Split('|'); string who=r.Length<2||r[1]==""?"no runner":own.Contains(r[1])?"OWN":"other#"+Math.Abs(r[1].Aggregate(7,(a,c)=>a*31+c)%1000);
 Console.WriteLine(f.Replace("C:/ForestCopies/","")+"  "+who+"  "+string.Join(" ",t.Split((char)10).Take(14).Where(x=>!x.StartsWith("runner")).Select(x=>x.Trim()).Where(x=>x.Length<70))+"  "+G("route"));
}catch(Exception e){Console.WriteLine(f+" ! "+e.Message);} }
