param($wt,[switch]$NoPractice)
Set-Location "C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\$wt"
$o = & .\scripts\deploy.ps1 -NoPractice:$NoPractice; $o | Select-String 'Deployed|Warn|Error'
$p='C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\plugins'
foreach($f in 'ForestOverlay.dll','ForestOverlay.Practice.dll'){ "$f same as build: " + ((Get-FileHash "$p\$f").Hash -eq (Get-FileHash "bin\Dev\net35\$f").Hash) }
