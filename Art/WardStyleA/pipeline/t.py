import sys; from mage import *
p=pal('violet'); sheet([frame(f(),p) for f in (south,east,north)]).save(sys.argv[1])
