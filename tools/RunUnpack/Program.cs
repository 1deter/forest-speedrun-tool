using System;
using System.IO;
using ForestOverlay.Data;

// dotnet run --project tools/RunUnpack -- <file> [<file> ...]
//   x.run.fpk -> x.run beside it; any other file -> <file>.fpk beside it.
// A file that is there already is never overwritten.
int failed = 0;
foreach (string path in args)
{
    try
    {
        byte[] data = File.ReadAllBytes(path);
        bool packed = RunPack.Is(data);
        string to = !packed ? path + ".fpk" : path.EndsWith(".fpk", StringComparison.OrdinalIgnoreCase) ? path[..^4] : path + ".run";
        byte[] made = packed ? RunPack.Unpack(data, int.MaxValue) : RunPack.Packed(data);
        using (var f = new FileStream(to, FileMode.CreateNew)) f.Write(made);
        Console.WriteLine($"{to}: {data.Length} -> {made.Length} bytes");
    }
    catch (Exception ex) { Console.Error.WriteLine($"{path}: {ex.Message}"); failed = 1; }
}
return failed;
