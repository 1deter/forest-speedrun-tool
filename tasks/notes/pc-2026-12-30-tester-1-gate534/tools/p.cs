foreach (var f in args) System.Console.WriteLine(System.Text.Encoding.UTF8.GetString(ForestOverlay.Data.RunPack.Unpack(System.IO.File.ReadAllBytes(f), 400000000)));
