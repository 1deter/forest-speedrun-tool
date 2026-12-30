b("type EnemyHealth 60 max=8","get %s EnemyHealth.Health"%v)
a=males(); v=a[0][0]
b("get %s EnemyHealth.Health"%v,"call %s EnemyHealth.HitReal 500"%v,"wait 3","type EnemyHealth 60 max=8","find Dummy 60 max=8","type DamageCorpse 80 all max=14")
pic("hitreal")
