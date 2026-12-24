# ForestOverlay installer - https://github.com/1deter/forest-speedrun-tool
#
#   irm https://forest.deter.cloud/install.ps1 | iex
#
# Installs BepInEx 5.4 (pinned, hash-checked) into The Forest if it is not
# there yet, then the latest ForestOverlay.dll and its practice tools
# (ForestOverlay.Practice.dll) into BepInEx\plugins, and the overlay's own
# ForestOverlay.Updater.dll (out of ForestOverlay.dll) into BepInEx\patchers.
# Touches nothing else: no saves, no BepInEx\config, no admin rights.
# Another game folder: set $env:FOREST_DIR = "D:\Games\The Forest" first.
# Windows PowerShell 5.1 compatible (decisions.md *One-command install*).

& {
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'   # 5.1's progress bar makes downloads crawl
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

    $BepInExVersion = '5.4.23.5'
    $BepInExUrl = "https://github.com/BepInEx/BepInEx/releases/download/v$BepInExVersion/BepInEx_win_x64_$BepInExVersion.zip"
    $BepInExSha256 = '82F9878551030F54657792C0740D9D51A09500EEAE1FBA21106B0C441E6732C4'
    $PluginUrl = 'https://github.com/1deter/forest-speedrun-tool/releases/latest/download/ForestOverlay.dll'
    $PracticeUrl = 'https://github.com/1deter/forest-speedrun-tool/releases/latest/download/ForestOverlay.Practice.dll'

    function Say($text, $color) { if ($color) { Write-Host $text -ForegroundColor $color } else { Write-Host $text } }

    function Test-GameDir($dir) {
        return $dir -and (Test-Path -LiteralPath (Join-Path $dir 'TheForest.exe'))
    }

    function Find-GameDir {
        if (Test-GameDir $env:FOREST_DIR) { return $env:FOREST_DIR }
        $steam = $null
        foreach ($key in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam', 'HKLM:\SOFTWARE\Valve\Steam') {
            try {
                $p = Get-ItemProperty -Path $key -ErrorAction Stop
                if ($p.SteamPath) { $steam = $p.SteamPath; break }
                if ($p.InstallPath) { $steam = $p.InstallPath; break }
            } catch { }
        }
        $libraries = New-Object System.Collections.Generic.List[string]
        if ($steam) {
            $libraries.Add(($steam -replace '/', '\'))
            $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
            if (Test-Path -LiteralPath $vdf) {
                foreach ($m in [regex]::Matches((Get-Content -LiteralPath $vdf -Raw), '"path"\s+"([^"]+)"')) {
                    $libraries.Add(($m.Groups[1].Value -replace '\\\\', '\'))
                }
            }
        }
        foreach ($lib in $libraries) {
            $dir = Join-Path $lib 'steamapps\common\The Forest'
            if (Test-GameDir $dir) { return $dir }
        }
        return $null
    }

    # ForestOverlay.dll carries ForestOverlay.Updater.dll as an embedded resource
    # and writes it to BepInEx\patchers on its first launch. That is too late for
    # ModAPI, whose game code the updater repairs before the game loads it, so the
    # installer places the same bytes (T-1280). The file is read as data, never
    # loaded: PE header -> CLI header -> resources, each a length and its bytes.
    function Export-Updater($plugin, $to) {
        $b = [IO.File]::ReadAllBytes($plugin)
        $pe = [BitConverter]::ToInt32($b, 0x3C)
        $sections = [BitConverter]::ToUInt16($b, $pe + 6)
        $optional = $pe + 24
        $table = $optional + [BitConverter]::ToUInt16($b, $pe + 20)
        $toOffset = {
            param($rva)
            for ($i = 0; $i -lt $sections; $i++) {
                $s = $table + 40 * $i
                $start = [BitConverter]::ToInt32($b, $s + 12)
                if ($rva -ge $start -and $rva -lt $start + [BitConverter]::ToInt32($b, $s + 16)) {
                    return $rva - $start + [BitConverter]::ToInt32($b, $s + 20)
                }
            }
            throw 'not a readable DLL'
        }
        $directories = $optional + 96
        if ([BitConverter]::ToUInt16($b, $optional) -eq 0x20B) { $directories = $optional + 112 }
        $cli = & $toOffset ([BitConverter]::ToInt32($b, $directories + 14 * 8))
        $at = & $toOffset ([BitConverter]::ToInt32($b, $cli + 24))
        $first = $at
        $end = $at + [BitConverter]::ToInt32($b, $cli + 28)
        while ($at + 4 -lt $end) {
            $length = [BitConverter]::ToInt32($b, $at)
            if ($length -lt 0 -or $at + 4 + $length -gt $end) { break }
            if ($length -gt 1024 -and $b[$at + 4] -eq 0x4D -and $b[$at + 5] -eq 0x5A) {
                $data = New-Object byte[] $length
                [Array]::Copy($b, $at + 4, $data, 0, $length)
                [IO.File]::WriteAllBytes($to, $data)
                try { $name = [Reflection.AssemblyName]::GetAssemblyName($to).Name } catch { $name = $null }
                if ($name -eq 'ForestOverlay.Updater') { return }
            }
            $at += 4 + $length
            $at += (8 - ($at - $first) % 8) % 8   # each starts on 8 bytes, counted from the first
        }
        throw 'it is not in this ForestOverlay.dll'
    }

    Say ''
    Say 'ForestOverlay installer' Cyan

    $game = Find-GameDir
    if (-not $game) {
        Say 'Could not find The Forest in your Steam libraries.' Yellow
        $typed = Read-Host 'Paste the game folder (the one with TheForest.exe), or press Enter to stop'
        if (-not $typed) { Say 'Nothing installed.'; return }
        $typed = $typed.Trim().Trim('"')
        if (-not (Test-GameDir $typed)) { Say "No TheForest.exe in $typed - nothing installed." Red; return }
        $game = $typed
    }
    Say "Game folder: $game"

    $exe = [IO.Path]::GetFullPath((Join-Path $game 'TheForest.exe'))
    $running = Get-Process -Name 'TheForest' -ErrorAction SilentlyContinue | Where-Object { -not $_.Path -or $_.Path -eq $exe }
    if ($running) {
        Say 'The Forest is running. Close it and run the installer again.' Red
        return
    }

    $tmp = Join-Path ([IO.Path]::GetTempPath()) ('ForestOverlay-install-' + [Guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $tmp | Out-Null
    try {
        # BepInEx: keep a 5.4 that is already there; install the pinned one otherwise (over an older 5.x too).
        $core = Join-Path $game 'BepInEx\core\BepInEx.dll'
        $have = $null
        if ((Test-Path -LiteralPath $core) -and (Test-Path -LiteralPath (Join-Path $game 'winhttp.dll'))) {
            $have = [Diagnostics.FileVersionInfo]::GetVersionInfo($core).FileVersion
        }
        if ($have -and $have.StartsWith('5.4')) {
            Say "BepInEx $have is already installed - keeping it."
        } elseif ($have -and -not $have.StartsWith('5.')) {
            Say "BepInEx $have is installed; ForestOverlay needs BepInEx 5.4. Remove BepInEx (the BepInEx folder, winhttp.dll, doorstop_config.ini) and run the installer again." Red
            return
        } else {
            Say "Downloading BepInEx $BepInExVersion..."
            $zip = Join-Path $tmp 'BepInEx.zip'
            Invoke-WebRequest -Uri $BepInExUrl -OutFile $zip -UseBasicParsing
            $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
            if ($hash -ne $BepInExSha256) {
                Say "The BepInEx download does not match its known hash - nothing installed. Try again later." Red
                return
            }
            Expand-Archive -LiteralPath $zip -DestinationPath $game -Force
            Say "BepInEx $BepInExVersion installed."
        }

        $plugins = Join-Path $game 'BepInEx\plugins'
        New-Item -ItemType Directory -Path $plugins -Force | Out-Null

        Say 'Downloading the latest ForestOverlay.dll...'
        $dll = Join-Path $tmp 'ForestOverlay.dll'
        Invoke-WebRequest -Uri $PluginUrl -OutFile $dll -UseBasicParsing
        if ((Get-Item -LiteralPath $dll).Length -lt 100000) {
            Say 'The ForestOverlay download looks broken - nothing changed in plugins. Try again later.' Red
            return
        }
        # A second copy (ForestOverlay(1).dll from a browser) would load twice.
        # ForestOverlay.Practice.dll is not a copy: it is the practice tools' file.
        Get-ChildItem -LiteralPath $plugins -Filter 'ForestOverlay*.dll' | Where-Object { $_.Name -ne 'ForestOverlay.dll' -and $_.Name -ne 'ForestOverlay.Practice.dll' } | ForEach-Object {
            Move-Item -LiteralPath $_.FullName -Destination ($_.FullName + '.old') -Force
            Say "Renamed $($_.Name) to $($_.Name).old (a second copy would load twice)."
        }
        $target = Join-Path $plugins 'ForestOverlay.dll'
        $updated = Test-Path -LiteralPath $target
        Copy-Item -LiteralPath $dll -Destination $target -Force
        # An update downloaded in the game and not installed yet would go over this copy at the next start.
        foreach ($name in 'ForestOverlay.dll', 'ForestOverlay.Practice.dll') {
            $pending = Join-Path $plugins ($name + '.pending')
            if (Test-Path -LiteralPath $pending) { Remove-Item -LiteralPath $pending -Force }
        }
        $version = [Diagnostics.FileVersionInfo]::GetVersionInfo($target).ProductVersion -replace '\+.*$', ''
        if ($updated) { Say "ForestOverlay $version installed (replaced the old copy)." } else { Say "ForestOverlay $version installed." }

        # Optional too: without it the overlay writes the file itself on its first launch.
        try {
            $updater = Join-Path $tmp 'ForestOverlay.Updater.dll'
            Export-Updater $dll $updater
            $patchers = Join-Path $game 'BepInEx\patchers'
            New-Item -ItemType Directory -Path $patchers -Force | Out-Null
            Copy-Item -LiteralPath $updater -Destination (Join-Path $patchers 'ForestOverlay.Updater.dll') -Force
        } catch {
            Say "The updater file was not placed ($($_.Exception.Message)); the overlay adds it on the first start. With ModAPI, restart the game once after that." Yellow
        }

        # The practice tools, a second file of the same release (T-0474).
        # Optional: the overlay runs without it, so a failed download only says so.
        # Asked, default no: a plain install is the run tool alone (author, 2026-12-08).
        $practice = Join-Path $tmp 'ForestOverlay.Practice.dll'
        # Already there: kept up to date without asking (an old copy would not load).
        $havePractice = Test-Path -LiteralPath (Join-Path $plugins 'ForestOverlay.Practice.dll')
        $wantPractice = $havePractice -or ((Read-Host 'Also install the practice tools? (y/N)') -match '^\s*y')
        if ($wantPractice) { try {
            Invoke-WebRequest -Uri $PracticeUrl -OutFile $practice -UseBasicParsing
            if ((Get-Item -LiteralPath $practice).Length -lt 10000) { throw 'the download looks broken' }
            Copy-Item -LiteralPath $practice -Destination (Join-Path $plugins 'ForestOverlay.Practice.dll') -Force
            Say 'Practice tools installed.'
        } catch {
            Say "The practice tools were not installed ($($_.Exception.Message)); run the installer again later for them." Yellow
        } }

        Say ''
        Say 'Done. Start The Forest as usual and press F2 for the overlay.' Green
        Say 'Updates install themselves from inside the game from now on.'
    } catch {
        $e = $_.Exception
        while ($e.InnerException -and -not ($e -is [UnauthorizedAccessException])) { $e = $e.InnerException }
        if ($e -is [UnauthorizedAccessException]) {
            Say "Windows refused to write into $game. Run PowerShell as administrator and try again." Red
        } else {
            Say "Install failed: $($_.Exception.Message)" Red
        }
    } finally {
        Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue
    }
}
