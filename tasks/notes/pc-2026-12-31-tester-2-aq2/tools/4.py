m=watch(); at("shut","3c-shut"); at("open","3c-open"); at("one","3c-one"); at("two","3c-two"); at("shut","3c-back"); esc("3c-after-shut")
watch(); at("shut","3c2-shut"); at("two","3c2-two"); esc("3c2-after-two")
watch(); at("two","3c3-two"); at("one","3c3-one"); at("open","3c3-open"); esc("3c3-after"); show(errs(m))
