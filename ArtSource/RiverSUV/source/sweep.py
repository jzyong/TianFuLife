profile=[(9,-.008),(10,-.002)]+[(10+5*sin(t),5-5*cos(t)) for t in span(.01,pi/2,20)]+[(15,18)]
q=B.data.meshes.new('Infinity')
q.from_pydata([(r*cos(t),r*sin(t),z) for r,z in profile for t in span(0,tau,120)[:-1]],[],[(i*120+j,(i+1)*120+j,(i+1)*120+(j+1)%120,i*120+(j+1)%120) for i in range(len(profile)-1) for j in range(120)])
for f in q.polygons:f.use_smooth=True
q.materials.append(floor)
obj=B.data.objects.new('Infinity',q);col.objects.link(obj);obj.visible_shadow=False
softbox('Console', (1.37,0,1.47),(.69,0,.98),.55,.32,4.8).visible_glossy=False
softbox('Seat bounce',(1.97,0,1.42),(2.35,0,.65),.52,.43,3.6).visible_glossy=False
softbox('Rims',(.2,-4.2,.97),(1.1,0,.52),4.5,.34,58,(1,.98,.93))
softbox('Rims B',(1,4.4,.92),(1.1,0,.52),4.5,.29,46)
softbox('Kicker',(-5.3,-1.4,2),(-.72,0,.72),1.2,1.5,64).visible_glossy=False
softbox('Gradient',(-4,6,5),(-8,7,1.8),5,3,720,(.82,.88,1))
softbox('Horizon',(-.2,4.8,5.7),(1.52,0,1.23),5,.32,120,(1,.99,.94))
