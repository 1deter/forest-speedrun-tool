# bye.ps1: closes copy 3's game and nothing else
$p = Get-Process TheForest -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq 'C:\ForestCopies\3\TheForest.exe' }
foreach ($x in $p) { "closing $($x.Id)"; [void]$x.CloseMainWindow(); if (-not $x.WaitForExit(12000)) { "still up, stopping $($x.Id)"; Stop-Process -Id $x.Id -Force } }
