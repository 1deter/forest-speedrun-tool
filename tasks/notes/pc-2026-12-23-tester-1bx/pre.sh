python testcfg.py http://127.0.0.1:5084
python cfgadd.py Network DevSrcApiUrl=http://127.0.0.1:8767
python cfgadd.py Site SpeedrunKey=standin1234 SendRuns=true SendRunAttempts=true SpeedrunSend=true
python cfg.py set Site.Token= Site.SpeedrunKey=standin1234
