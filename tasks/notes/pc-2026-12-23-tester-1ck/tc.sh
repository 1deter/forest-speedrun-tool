# tc.sh: denis' config + his HUD profile back from bak, with the test values (game closed)
cd "$(dirname "$0")"; C="/c/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx/config"
cp ../../bak/config/com.deter.forestoverlay.cfg "$C/"; cp ../../bak/config/ForestOverlay/hud/Default.txt "$C/ForestOverlay/hud/"
python testcfg.py $1; python cfg.py set Site.SpeedrunKey= Site.Token= Site.TokenSite= Display.BorderlessWindowed=false >/dev/null
