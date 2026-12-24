import winreg
with winreg.OpenKey(winreg.HKEY_CURRENT_USER,r"Software\SKS\TheForest",0,winreg.KEY_READ|winreg.KEY_SET_VALUE) as k:
    for n,v,t in [winreg.EnumValue(k,i) for i in range(winreg.QueryInfoKey(k)[1])]:
        for w,x in(("Screenmanager Resolution Width_h",2560),("Screenmanager Resolution Height_h",1664)):
            if n.startswith(w): winreg.SetValueEx(k,n,0,t,x); print(n.split("_h")[0],v,"->",x)
