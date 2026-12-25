from lab import *
go_flat()
for sid in ('e2e-g-suit','e2e-g-arm','e2e-g-suit'):
    if watch(sid): time.sleep(1); shot('w-'+sys.argv[1]+sid[-4:]); leave()
