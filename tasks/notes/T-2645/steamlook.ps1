# steamlook.ps1 - what Steam says about The Forest right now. Reads only: starts, ends and writes nothing.
#   powershell -ExecutionPolicy Bypass -File steamlook.ps1
# "real" = read through WMI, what the game and the restart script see. "here" = this shell's own view:
# a shell inside the Claude app can see (and Steam started from it writes) a private copy instead.
$ErrorActionPreference = 'SilentlyContinue'
$hku = [uint32]2147483651
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
$reg = [wmiclass]'\\.\root\default:StdRegProv'

function Show($key, $name) {
    $r = $reg.GetDWORDValue($hku, "$sid\Software\Valve\Steam\$key", $name)
    $real = if ($r.ReturnValue -eq 0) { $r.uValue } else { 'missing' }
    $here = (Get-ItemProperty "HKCU:\Software\Valve\Steam\$key").$name
    if ($null -eq $here) { $here = 'missing' }
    $note = if ("$real" -ne "$here") { '   <-- differ: a private registry copy' } else { '' }
    '{0,-26} real {1,-12} here {2}{3}' -f "$key $name", $real, $here, $note
}

Get-Date -Format 'yyyy-MM-dd HH:mm:ss'
Show 'Apps\242760' 'Running'
Show 'ActiveProcess' 'pid'
Show 'ActiveProcess' 'ActiveUser' | ForEach-Object { $_ -replace '\b[1-9]\d{3,}\b', '(signed in)' }

''
'steam.exe and who started it:'
foreach ($p in Get-WmiObject Win32_Process -Filter "Name='steam.exe'") {
    $parent = Get-WmiObject Win32_Process -Filter "ProcessId=$($p.ParentProcessId)"
    '  pid {0}, started by {1}' -f $p.ProcessId, $(if ($parent) { $parent.Name } else { "pid $($p.ParentProcessId), gone" })
}

''
'What Steam tracked for 242760 (gameprocess_log.txt, last 40 lines) and whether it still runs:'
$steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam').SteamPath
if (-not $steam) { $steam = 'C:\Program Files (x86)\Steam' }
$lines = @(Get-Content (Join-Path $steam 'logs\gameprocess_log.txt') -Tail 2000 | Where-Object { $_ -match '242760' } | Select-Object -Last 40)
if (-not $lines) { '  no line found' }
foreach ($l in $lines) {
    $state = ''
    if ($l -cmatch '\bPID (\d+)') {
        $q = Get-Process -Id $Matches[1]
        $state = if ($q) { "   [runs now as $($q.ProcessName)]" } else { '   [gone]' }
    }
    # no command line: it can hold a user name
    '  ' + ($l -replace '".*$', '').Trim() + $state
}
