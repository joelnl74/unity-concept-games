T=json.load(open('parts/things.json')); TD='../depth/Assets/Games/FourMages/Art/Floors/NorthWalk/'
for n,x,y,f in sorted((('column',29.5,23.625,0),('column',37.5,23.625,0),('angel',23.5,22.625,0),('pillar',23.5,6.625,0),('pillar',43.5,6.625,0),('tomb',38.5,6.625,0),('candles',25.5,5.625,0),('brazier',28.5,20.625,0),('brazier',38.5,20.625,0)),key=lambda q:-q[2]):
    px,py=round(944+16*x),round(648-16*y); k=n+'_shadow'
    if k in T: i=Image.open(f'parts/{k}.png'); I.alpha_composite(i,(px-int(T[k][0]),py-6-int(T[k][4])))
    i=Image.open(f'parts/{n}.png' if n=='tomb' else TD+n+'.png').convert('RGBA'); I.alpha_composite(i,(px-(int(T['tomb'][0]) if n=='tomb' else i.width//2),py-i.height))
