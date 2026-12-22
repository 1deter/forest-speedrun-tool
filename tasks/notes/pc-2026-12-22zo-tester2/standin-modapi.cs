using System; using System.IO; using System.Linq; using Mono.Cecil; using Mono.Cecil.Cil;
// standin <vanilla Assembly-CSharp.dll> <out>: what ModAPI's rebuild does to RemoveItem (T-0246): the old body renamed, a new method calling it,
// optional parameters flagged HasDefault with no Constant row, and a reference to BaseModLib. No mod in it.
var res=new DefaultAssemblyResolver(); res.AddSearchDirectory(Path.GetDirectoryName(args[0]));
var a=AssemblyDefinition.ReadAssembly(args[0],new ReaderParameters{AssemblyResolver=res}); var m=a.MainModule;
m.AssemblyReferences.Add(new AssemblyNameReference("BaseModLib",new Version(1,0,0,0)));
var t=m.Types.Single(x=>x.Name=="PlayerInventory"); var o=t.Methods.Single(x=>x.Name=="RemoveItem");
var n=new MethodDefinition(o.Name,o.Attributes,o.ReturnType); o.Name="__RemoveItem__Original"; o.Attributes&=~(MethodAttributes.Virtual|MethodAttributes.NewSlot);
var il=n.Body.GetILProcessor(); il.Emit(OpCodes.Ldarg_0); int k=0;
foreach(var p in o.Parameters){ var q=new ParameterDefinition(p.Name,p.Attributes,p.ParameterType); n.Parameters.Add(q); il.Emit(OpCodes.Ldarg,q); if(p.HasConstant) k++; }
il.Emit(OpCodes.Call,o); il.Emit(OpCodes.Ret); t.Methods.Add(n);
a.Write(args[1]);
var c=AssemblyDefinition.ReadAssembly(args[1]).MainModule; Console.WriteLine(k+" default(s) dropped; refs BaseModLib "+c.AssemblyReferences.Any(r=>r.Name=="BaseModLib"));
foreach(var x in c.Types.Single(x=>x.Name=="PlayerInventory").Methods.Where(x=>x.Name.Contains("RemoveItem"))) Console.WriteLine(x.FullName+" | "+string.Join(", ",x.Parameters.Select(p=>p.Name+":"+p.HasDefault+"/"+p.HasConstant)));
