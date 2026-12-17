import json,glob,sys
for f in sorted(glob.glob(sys.argv[1]+'/**/*.jsonl',recursive=True)):
    if 'p12-drive' in f: continue
    fr={}
    for l in open(f,encoding='utf-8'):
        d=json.loads(l)
        if d['type']=='event' and d['what'] in('control','planecrash'): fr[d['what']]=d
        if d['type']=='heavy' and d['reason']=='control+35': e=d['engine']
    p,c=fr['planecrash'],fr['control']
    fN=float(c['frame'])-float(p['frame']); rt=float(c['t'])-float(p['t']); gt=float(c['game_time'])-float(p['game_time'])
    print(f[-26:],'frames',int(fN),'real %.1f game %.1f fps %.0f frames/gamesec %.0f'%(rt,gt,fN/rt,fN/gt),'vsync',e['vSyncCount'],'cap',e['captureFramerate'])
