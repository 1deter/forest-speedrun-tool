es=enemies(120); h=es[0][0]
b("type mutantFollowerFunctions 120 max=3","members %s mutantFollowerFunctions"%h,"call %s Animator.GetCurrentAnimatorStateInfo 0"%h,"get %s mutantVis.animEnabled"%h)
fsm(h,"x"); show(IX[h]); show(read(h))
b("type mutantVis 120 max=2")
