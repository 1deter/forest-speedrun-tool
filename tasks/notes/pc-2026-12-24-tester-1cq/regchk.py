import winreg
with winreg.OpenKey(winreg.HKEY_CURRENT_USER,r"Software\SKS\TheForest") as k:
    for i in range(winreg.QueryInfoKey(k)[1]):
        n,v,_=winreg.EnumValue(k,i)
        if n.startswith("Screenmanager"): print(n.split("_h")[0],v)
