import sys, os; from mage import *
out = sys.argv[1]; p = pal('violet'); fr = [frame(l, p) for l in IDLE_S]
fr[0].save(out+'/still_S.png'); sheet(fr).save(out+'/idle_S.png')
