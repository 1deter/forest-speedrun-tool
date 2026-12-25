import subprocess
def pids():
    o=subprocess.run(['powershell','-NoProfile','-Command',"Get-Process TheForest -ErrorAction SilentlyContinue | %{ \"$($_.Id)|$($_.Path)\" }"],capture_output=True,text=True).stdout
    return [int(l.split('|')[0]) for l in o.splitlines() if 'ForestCopies\\2' in l]
