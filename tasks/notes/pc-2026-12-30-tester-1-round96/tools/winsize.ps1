# the game's saved window values in the REAL registry (through WMI). Reads only.
$hku=[uint32]2147483651; $sid=[Security.Principal.WindowsIdentity]::GetCurrent().User.Value; $reg=[wmiclass]'\\.\root\default:StdRegProv'
Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
$k="$sid\Software\SKS\TheForest"; $e=$reg.EnumValues($hku,$k)
foreach($n in $e.sNames){ if($n -match 'Screen|Resolution|Fullscreen|Monitor'){ $n+' = '+$reg.GetDWORDValue($hku,$k,$n).uValue } }
