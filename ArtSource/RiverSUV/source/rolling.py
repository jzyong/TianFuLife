part('08 Running gear.Underbody')
box((1390,0,307),(3350,1250,194),D,66)
box((3060,0,370),(674,1130,188),T,83)
tube([(2830,0,261),(2990,0,255),(3192,0,248),(3378,0,316)],34,M,14,False,5)
box((1440,0,334),(1610,1730,142),T,55)
for x0 in axles:
    disc((x0,-831,355),(x0,831,355),52,T,32)
    for s,key in sides:
        yc=805 if not x0 else 806.5
        name='09 Wheels.'+('F' if not x0 else 'R')+key
        part(name);pivots[name]=(x0,s*yc,364.25)
        def wp(r,t,d,offset=0):
            return (x0+r*sin(t)+offset*cos(t),s*(yc+d),364.25+r*cos(t)-offset*sin(t))
        def turn(seq,c,n=112):
            grid([[wp(r,t,d) for r,d in seq] for t in span(0,tau,n)[:-1]],c,True,True)
        # 245/45 ZR20. Four rain channels, alternating swept shoulder blocks
        turn([(253,-101),(302,-122.5),(334,-117),(352,-104),(357,-94),(357,94),(352,104),(340,113),(319,121),(300,122.5),(279,120),(267,115),(253,109),(250,95)],R)
        for j in range(78):
            for l,(start,end) in enumerate([(-108,-67),(-60,-23),(-17,17),(23,60),(67,108)]):
                def tread(v,k,h):
                    t=(j+k+.41*abs(v)/107+.27*(l%2))*tau/78
                    return wp(364.25-11*ease(90,112,abs(v))-h,t,v)
                loft([[tread(v,k,h) for v,k in [(start,.04),(end,.11),(end,.93),(start,.88)]] for h in (9,0)],T,False)
        for r,d,h in [(274,119,1.4),(285,121.4,.9),(320,121,.9),(329,118,.8),(337,115,.65)]:
            turn([(r+h*cos(t),d+h*sin(t)) for t in span(0,tau,6)[:-1]],T)
        for i in range(124):
            if i%31>14:tube([wp(292,i*tau/124,122.4),wp(315,i*tau/124+.016,121.9)],.65,T,5)
        for title,t0 in [('245/45 R20',0),('RADIAL',pi),('M+S',pi/2),('TUBELESS',-pi/2)]:
            for j,ch in enumerate(title):
                if ch==' ':continue
                t=t0-s*(j-len(title)/2)*.054
                letters(ch,wp(303,t,122.6),21,T,(0,s,0),(-s*cos(t),0,s*sin(t)))
        turn([(243,-105),(239,-102),(238,99),(245,109.6),(257,111.5),(260,103),(251,91),(248,-103)],M)
        turn([(244,101),(245,111),(249,114),(264,114),(267,112),(267,105),(253,95)],A)
        turn([(241,109),(241,112),(244,114),(245,114),(245,110)],C)
        turn([(68,66),(68,79),(176,79),(179,77),(179,63)],'Disc')
        for r in [119,142,160,174]:
            turn([(r,78.9),(r+.5,79.4),(r+1,78.9)],M,72)
        disc(wp(0,0,39),wp(0,0,92),85,M,48)
        # Seven fans with diverging diamond-cut faces, dark sides and central spine
        for j in range(7):
            for a in [-1,0,1]:
                angle=j*tau/7-.35
                shape=[(55,0,11,99),(70,12,11,108),(90,16,9,117),(114,23,8,121),(178,37,9,117),(225,46,10,112),(251,52,12,110)]
                if a==0:shape=[(76,0,6,112),(106,0,5,117),(146,0,4,117),(185,0,4,115),(222,0,4,114),(252,0,6,112)]
                else:shape=[(61,12,8,104),(78,12,10,111),(101,18,8,118),(145,29,8,121),(190,40,10,118),(226,50,12,115),(255,56,15,112)]
                def blade(r,b,w,d,u,h):
                    return wp(r,angle,d+h,a*b+w*u)
                loft([[blade(r,b,w,d,u,h) for u,h in [(-1.24,-25),(1.24,-25),(1.06,-3),(.84,0),(-.84,0),(-1.06,-3)]] for r,b,w,d in shape],M)
                grid([[blade(r,b,w,d,u,h) for u,h in [(-.92,-.45),(-.83,1.4),(0,2),(.83,1.4),(.92,-.45)]] for r,b,w,d in shape],A)
        disc(wp(0,0,78),wp(0,0,115),85,A,72,69)
        turn([(71,104),(78,108),(81,111),(77,113),(68,116),(66,114)],A,72)
        disc(wp(0,0,110),wp(0,0,118),33,K,48)
        for t in span(.14,tau+.14,5)[:-1]:
            disc(wp(51,t,109),wp(51,t,119),15,K,24)
            disc(wp(51,t,117),wp(51,t,125),10.5,A,6,9)
        disc(wp(243,.31,88),wp(229,.31,103),4.4,R,12)
        part('08 Running gear.Liners')
        disc((x0,640*s,411),(x0,679*s,411),384,D,64)
        part('08 Running gear.Caliper '+name[-2:])
        loft([[wp(r,t,d) for r,d in [(122,47),(192,43),(201,61),(195,92),(160,96),(127,94)]] for t in span(1.17,1.92,13)],M)
        disc((x0-124,s*387,220),(x0,s*748,304),36,T,16)
