# reset.sh: game closed, config back to the start copy, then the test values
cd "$(dirname "$0")"; python m.py game '{"action":"close"}' | tail -1; python back.py do config | tail -3 | cut -c1-300; python testcfg.py; python cfg.py set Site.SpeedrunKey= Display.BorderlessWindowed=false
