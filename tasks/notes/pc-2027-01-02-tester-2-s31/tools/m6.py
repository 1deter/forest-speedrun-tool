# what DropItem says, and every root that came with it
def roots(): return {re.match(r"\s*(#-?\d+)",l).group(1):l.strip()[:100] for l in g.run("type Rigidbody 14 max=200",errors_ok=True)[0].lines if re.match(r"\s*#-?\d+",l) and "player" not in l}
n0=roots(); n0p={h for h,_ in S.nearest(r,"PickUp",20)}
q=g.run("call %s Inventory.DropItem 53"%LP,"wait 1","call %s Inventory.DropItem 57"%LP,"wait 1",errors_ok=True); show([z.error or z.lines for z in q]); n1=roots(); show("new bodies",[v for k,v in n1.items() if k not in n0]); show("new pickups",[z for z in S.nearest(r,"PickUp",20) if z[0] not in n0p])
