# Continuous vertex displacement shared by neighbouring panels and their shut lines
for name,(points,*_) in parts.items():
    if name.startswith(('08','09','10')):continue
    for i,(x,y,z) in enumerate(points):
        a=abs(y)
        front=ease(-.34,-.81,x)
        # rake at break line; tuck bumper back at lip and chamfer corners
        x+=front*(.025*ease(.57,.94,z)-.017*ease(.679,.54,z)+.021*ease(.39,.255,z))
        x+=front*ease(.48,.829,a)*(.035+.035*ease(.86,.45,z))
        x+=front*.016*ease(.42,.603,a)*ease(.76,.62,z)*ease(.49,.62,z)*ease(.755,.619,a)
        x-=ease(3.18,3.56,x)*(.045*ease(.56,.85,a)+.086*ease(.71,.319,z))
        # draw in lower rear quarters and front bumper
        y-=copysign(.033*ease(.54,.26,z)*max(ease(-.44,-.78,x),ease(3.15,3.47,x))*ease(.51,.83,a),y)
        # pressed shoulder, continuous swage
        y+=copysign(.009*ease(.55,.89,a)*ease(.32,.8,x)*ease(2.61,2.22,x)*exp(-((z-.93-.05*x)/.061)**2),y)
        points[i]=(x,y,z)
