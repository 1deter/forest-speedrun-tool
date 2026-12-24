param($id,$out)
$a=[Reflection.Assembly]::LoadFrom('C:\ForestCopies\2\BepInEx\plugins\ForestOverlay.dll'); $t=$a.GetType('ForestOverlay.Data.RunPack')
$f=(Get-ChildItem "C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs\$id\*.fpk" | sort LastWriteTime)[-1].FullName
$o=$t.GetMethod('Unpack').Invoke($null,@([IO.File]::ReadAllBytes($f),200000000)); [IO.File]::WriteAllBytes($out,$o); "$f $($o.Length)"
