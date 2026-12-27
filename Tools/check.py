"""Validate packaged artifacts and the native Mac audit. No photo content is logged."""
from pathlib import Path
import hashlib,json,math,re,struct,zipfile,sys,os
root=Path(__file__).resolve().parents[1]
r=root/'Reports'
def require(ok,why):
    if not ok: raise RuntimeError(why)
def check_island(data):
    lines={}
    for row in (data/'Furong.txt').read_text().splitlines():
        kind,key,raw=row.split('|')
        pts=[tuple(map(float,point.split(','))) for point in raw.split(';')]
        require(key not in lines and len(pts)>1 and all(math.dist(a,b)>.01 for a,b in zip(pts,pts[1:])),'park map polyline')
        lines[key]=(kind,pts)
    require(len(lines)==21 and sum(k=='BankPath' for k,p in lines.values())==4,'island map coverage')
    ring=lines['477879255'][1]
    area=abs(sum(x*v-y*u for (x,y),(u,v) in zip(ring,ring[1:])))*.5
    require(ring[0]==ring[-1] and abs(area-29891.63)<1,'island outline')
    paths={p for k,line in lines.values() if k not in ('Island','North','East') for p in line}
    for key,kind,expected in [('1073550505','North',89.20),('1073550506','East',84.21)]:
        name,pts=lines[key]
        length=sum(math.dist(a,b) for a,b in zip(pts,pts[1:]))
        require(kind==name and abs(length-expected)<.02 and pts[0] in paths,'mapped footbridge to park')
    print('Furong map, bridge links and shoreline OK',round(area,1),'m²')

def check_skyline(data):
    # Match Unity's first-node replacement key. Repeated keys in Districts
    # would inadvertently remove an unrelated building from the street.
    from collections import Counter
    keys=Counter(r.split('|')[3].split(';')[0] for r in (data/'Districts.txt').read_text().splitlines() if r.startswith('B|'))
    footprints=set()
    counts=Counter()
    last=None
    for line in (data/'Skyline.txt').read_text().splitlines():
        kind,key,index,raw,*tail=line.split('|')
        require(keys[key]==1,'unique replacement key '+key)
        pts=[tuple(map(float,p.split(','))) for p in raw.split(';')]
        require(all(len(p)==2 and all(map(math.isfinite,p)) for p in pts),'finite skyline vertices')
        if kind=='Expo':
            part=int(index)
            require(part==counts[kind] and len(pts)==(6 if part%2 else 22),'exhibition section order')
            reach=list(map(float,tail[0].split(';')))
            require(len(reach)*2==len(pts) and min(reach)>32,'continuous entrance apron')
            if last is not None:
                require(last==(key,pts[:2],reach[0]),'inter-hall seam')
            last=(key,pts[-2:],reach[-1])
        else:
            require(key not in footprints and int(index) in ((2,) if kind=='Pavilion' else (45,47,48)),'residential footprint')
            footprints.add(key)
            ids=list(map(int,tail[0].split(',')))
            require(len(ids)==3*(len(pts)-2) and min(ids)>=0 and max(ids)<len(pts),'skyline cap indices')
            area=sum(x*v-y*u for (x,y),(u,v) in zip(pts,pts[1:]+pts[:1]))
            caps=0.
            for j in range(0,len(ids),3):
                (x,y),(u,v),(r,s)=(pts[k] for k in ids[j:j+3])
                tri=(u-x)*(s-y)-(v-y)*(r-x)
                require(tri<0,'upward skyline cap normals')
                caps+=tri
            require(abs(area-caps)<.001,'entire roof covered')
        counts[kind]+=1
    require(counts=={'Peak':10,'Pavilion':2,'Expo':17},'skyline coverage')
    print('West bank replacements, roof winding and exhibition seams OK')

def check_housing(data):
    plan={'West':(5,{32}),'South':(9,{11}),'North':(13,{10,16,17}),'Spring':(11,set(range(18,33)))}
    counts=dict.fromkeys(plan,0)
    originals={(r[1],r[7]) for line in (data/'Urban.txt').read_text().splitlines() if (r:=line.split('|'))[0]=='I'}
    seen=set()
    for line in (data/'WanHomes.txt').read_text().splitlines():
        tag,pair,kind,width,depth,height,yaw,lot=line.split('|')
        require(tag=='WanHome' and (pair,lot) in originals and pair not in seen,'Wan’an anchor')
        require(int(height) in plan[kind][1] and 26<=int(width)<=41 and depth=='16' and abs(float(yaw))<90,'Wan’an dimensions')
        seen.add(pair)
        counts[kind]+=1
    require(counts=={k:v[0] for k,v in plan.items()},'Wan’an estates')
    areas={'Edge':0.,'Walk':0.}
    for line in (data/'WanWalks.txt').read_text().splitlines():
        key,points=line.split('|')
        (x,z),(a,b),(u,v)=[tuple(map(float,p.split(','))) for p in points.split(';')]
        area=((b-z)*(u-x)-(a-x)*(v-z))*.5
        require(area>0,'Wan’an walkway winding')
        areas[key]+=area
    require(min(areas.values())>800 and 11780<sum(areas.values())<11783,'Wan’an walkway coverage')
    print('Wan’an housing anchors and walkway area OK',len(seen),round(sum(areas.values()),1))

def check_garden(audit,sample,data):
    if edition=='bays':check_housing(data)
    if edition in ('peaks','bays'):
        blob=(data/'Basin.bytes').read_bytes()
        magic,n,m,datum=struct.unpack_from('<4sIIf',blob)
        require((magic,n,m,datum)==(b'TIN1',174959,344800,489) and len(blob)==16+12*(n+m),'basin header')
        vertices=list(struct.iter_unpack('<fff',blob[16:16+n*12]))
        require(all(0<y<7000 for x,y,z in vertices),'basin elevation')
        for i,j,k in struct.iter_unpack('<III',blob[16+n*12:]):
            x,_,z=vertices[i]
            u,_,v=vertices[j]
            a,_,b=vertices[k]
            require((v-z)*(a-x)>(u-x)*(b-z),'basin winding')
        require((data/'Plain.bytes').stat().st_size==2560*4096*2,'land cover grid')
        cover=(data/'Plain.bytes').read_bytes()
        require(cover[1::2].count(255)==159372 and cover[::2].count(228)==3445825,'water and urban cells')
        blocks=(data/'Outskirts.txt').read_text().splitlines()
        require(len(blocks)==56586 and sum(r.startswith('B|') for r in blocks)==38926,'mapped and inferred blocks')
        require(sum(float(r.split('|')[4])>=17 for r in blocks)==47564,'distant building count')
        print('Basin relief and land cover OK',n,m)
    if edition in ('sky','hall','twins','stroll','terrace','peaks','bays'):check_skyline(data)
    if edition in ('isle','sky','hall','twins','stroll','terrace','peaks','bays'):check_island(data)
    if edition in ('arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
        way_ids={row.split('|')[-1] for row in (data/'Roads.txt').read_text().splitlines()}
        rules=[row.split('|') for row in (data/'RoadRules.txt').read_text().splitlines()]
        require({row[0] for row in rules}==way_ids and len(rules)==len(way_ids),'one rule per mapped way')
        require(all(5<=int(v)<=140 and source in ('0','1') and int(lanes)>=0 for _,v,source,lanes in rules),'road speed and lane bounds')
        print('Road coverage',len(rules),'ways,',sum(int(row[2]) for row in rules),'numeric limits')
    rows=(data/'GlobalCentre.txt').read_text().splitlines()
    tags=[row.split('|')[0] for row in rows]
    require(tags.count('Aisle')==14 and tags.count('Link')==2 and tags.count('Loop')==1,'parking and walking links')
    pts=[tuple(map(float,p.split(','))) for p in rows[tags.index('Outer')].split('|')[1].split(';')]
    area=sum(x*v-y*u for (x,y),(u,v) in zip(pts,pts[1:]))*.5
    require(pts[0]==pts[-1] and abs(area-229737)<1,'Global Centre outline')
    for log,res in [(audit/'play.log',(1920,1080)),(sample/'player.log',(2560,1440))]:
        text=log.read_text()
        for marker in ('pavilion passage True seats True','plaza parking walk True','plaza walkway True wall True road True'):
            require('AUDIT '+marker in text,marker)
        frames=['centre','pavilion','gateWalk','entrance','centreSun','loop','eastLot','junction']
        if edition in ('quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            for marker in ('blue True reflection True planar True lamps 20','river economy True lamps 5',
                           'step climb True levels 31'):
                require('AUDIT '+marker in text,marker)
            step=re.search(r'AUDIT step climb True levels 31 rise (\S+) return True camera True smooth True peak (\S+)',text)
            require(step and .72<float(step[1])<.74 and 0<float(step[2])<.04,'stair climb and camera')
            for q in (0,2):
                timing=re.search(r'AUDIT waterfront %s frames 90 fps (\S+)' % q,text)
                require(timing and float(timing[1])>0,'missing waterfront sample')
            frames+=['bridgeLight','bridgeLow','bridgeBlue','stepsBlue','lookout']
        if edition in ('transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require('AUDIT transfer walk True' in text and 'AUDIT station phases 4' in text,'transfer connection and signals')
            require('AUDIT portal totals walks 6 rails 6 stops 6 labels 6 boarded True' in text,'station access and clearance')
            links=re.findall(r'AUDIT portal (\w+) path (\S+) connected True enter True rails True return',text)
            require(len(links)==6 and {item[0] for item in links}=={'A','B1','B2','C1','C2','D'} and all(5<float(v)<22 for k,v in links),'public footway connections')
            frames+=['wananB2','wananD','wananStreet','wananBike','wananApproach','dinganEast','wananLight','wananWalk']
        if edition in ('market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            records=[list(map(float,line.split('|'))) for line in (data/'Market.txt').read_text().splitlines()]
            require(len(records)>=47 and all(len(row)==5 and all(math.isfinite(v) for v in row) and min(row[2:])>0 for row in records),'market fixture bounds')
            require(f'AUDIT market visits 4 barriers 4 cameras 4 return True fixtures {len(records)}' in text,'shop entry, glazing, camera and boarding')
            require('AUDIT retail high True low True' in text and 'AUDIT retail obstruction' not in text,'shop reflections and unobstructed walk')
            require((log.parent/'salon.png').read_bytes()!=(log.parent/'salonLow.png').read_bytes(),'mirror images must differ')
            frames+=['salonVisit','salonLow','shops','shopsNight','fresh','freshNight','fruit','clinic','salon','pets','shopStreet']
        if edition in ('arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            chart=re.search(r'TRIP chart True distance (\S+) now (\S+)',text)
            require(chart and float(chart[1])>float(chart[2])>9000,'route map remaining distance')
            destinations=13 if edition in ('sky','hall','twins','stroll','terrace','peaks','bays') else 12 if edition=='isle' else 11
            require(len(re.findall('TRIP born [0-9]+ ready True board True',text))==destinations,'every quick start and boarding')
            counts=re.search(rf'TRIP starts {destinations} pairs {destinations} water (\d+) poles (\d+) cuts (\d+)',text)
            require(counts and min(map(int,counts.groups()))>0,'companion spawning, water rejection and junction paint')
            pair=re.search(r'TRIP family outside True gap (\S+) shop True swap True return True gap (\S+) boarded True',text)
            require(pair and all(.65<float(v)<1.6 for v in pair.groups()),'pair follows through shop and back')
            require('TRIP speed 万东北一路 limit 40 warning True' in text and 'TRIP fleet 5' in text,'speed warning and service vehicles')
            change=re.search(r'TRIP pass .* blocked True clear True shift (\S+) pitch (\S+) returned True error (\S+)',text)
            require(change and abs(float(change[1])-float(change[2]))<.3 and abs(float(change[3]))<.3,'pass when clear and return')
            frames+=['chart','startMenu','routeHud','speedAlert','lines','services','together']
            planted=re.search(r'AUDIT arbor beds (\d+) rooted (\d+) paving (\d+)',text)
            require(planted and int(planted[1])>=30 and len(set(planted.groups()))==1,'street trees aligned to pavement')
            travel=re.search(r'AUDIT arbor walkway 258 travel (\S+) trunk True road 0.040',text)
            require(travel and 8.4<float(travel[1])<8.8,'walkway height, clear path and trunk contact')
            lod=re.search(r'AUDIT arbor lod (\d+) (\d+) bark True',text)
            require(lod and 0<int(lod[1])<int(lod[2])<7500,'groundcover detail and bark normals')
            frames+=['treePit','leaves','shade','walkSun','walkRain','walkPaving']
        if edition in ('folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            for marker in ('READ reflection True lowOff True','READ plaza True','READ sit True','READ roundtrip True board True','READ hall True landing 0.368 floor -0.920',
                           'READ visit barriers True pair True camera True corridor True return True switched True','READ COMPLETE'):
                require(marker in text,marker)
            fish=re.search(r'READ fish (\d+) animated True fixtures (\d+)',text)
            require(fish and int(fish[1])>800 and int(fish[2])>=20,'lakeside animation and colliders')
            require('READ blocked' not in text,'library navigation')
            glide=re.search(r'READ glide 150 frames fps (\S+)',text)
            require(glide and float(glide[1])>0,'missing reading room glide')
            require((log.parent/'readingDay.png').read_bytes()!=(log.parent/'readingBlue.png').read_bytes(),'library day and night must differ')
            print('Library roundtrip, seating and water OK',res,glide[1],'fps')
            frames+=['readingEntry','exhibit','readingHall','forum','bookAisle','lakeCafe','lakeGlass','readingDay','readingBlue','bookPair','forumSeats','forumEyes','page']
        if edition in ('crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require('AUDIT retail crossing blocked True cleared True' in text,'market crossings')
            seams=re.search(r'KERB seams (\d+) corners (\d+) ramps 8 poles 8 phases 650',text)
            require(seams and int(seams[1])>=20000 and int(seams[2])>0,'street joints')
            pair=re.search(r'KERB pairs 16 longest (\S+) margin (\S+)',text)
            require(pair and 0<float(pair[1])<25 and float(pair[2])>0,'pedestrian timing')
            trip=re.search(r'KERB outing True switch 1 boarded True metres (\S+)',text)
            require(trip and float(trip[1])>440 and 'KERB seats 4' in text and 'KERB COMPLETE' in text,'station trip')
            require('KERB blocked' not in text and 'KERB missed' not in text,'unreachable pavement')
            print('Station walk, signals and seating OK',res,trip[1],'m')
            frames+=['intersect','survey','highStreet','kerb','crossEye','turning','pedNight','walkLight','rest','bench','lantern']
        if edition in ('sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require('SPROUT COMPLETE' in text and 'SPROUT seating 4' in text and 'SPROUT equipment True' in text,'courtyard seats and collisions')
            require('SPROUT missed' not in text and 'SPROUT blocked' not in text,'courtyard path')
            gap=re.search(r'SPROUT approaches 16 gap (\S+)',text)
            ride=re.search(r'SPROUT ride True steps True swap True glide True landed True jump (\S+) peak (\S+) time (\S+) arm (\S+) gap (\S+)',text)
            require(gap and float(gap[1])>.56 and ride and float(ride[1])<.1 and 2<float(ride[2])<5 and 9<float(ride[3])<12 and float(ride[4])>1.5 and float(ride[5])>.56,'slide traversal')
            bay=re.search(r'SPROUT bay near (\S+) free (\S+)',text)
            require(bay and float(bay[1])<1 and float(bay[2])>1.25,'garage orbit')
            compass=re.search(r'SPROUT guide True out (\S+) return (\S+) cleared True',text)
            path=re.search(r'SPROUT B1 True back True boarded True metres (\S+)',text)
            require(compass and path and 360<float(path[1])<390 and abs(sum(map(float,compass.groups()))-float(path[1]))<4,'garage route and return')
            print('Garden play and B1 return OK',res,path[1],'m')
            frames+=['playPlan','playGarden','playPath','playTea','playRest','playB1','playEntry','playClimb','playWatch','playRide','playSide','playBlue','playReturn']
        if edition in ('isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require('ISLE plans 22 spans 89.20 84.21' in text and 'ISLE COMPLETE' in text,'park geometry')
            edges=re.search(r'^ISLE edges (\d+) wet 0$',text,re.M)
            require(edges and int(edges[1])>15000,'park paving clears river triangles')
            require('ISLE arcs True True' in text and 'ISLE reverse True True' in text,'park walls and mid-bridge return')
            require('ISLE guard True east True roof True end True' in text,'island parapets')
            require('AUDIT arrival 芙蓉岛公园 True' in text,'island parking')
            guide=re.search(r'ISLE compass (\S+) (\S+) swapped True cleared True',text)
            walk=re.search(r'ISLE shore True north True entered True roof True east True return True boarded True run (\S+) rise (\S+) gap (\S+)',text)
            require(guide and walk and 540<float(walk[1])<575 and abs(sum(map(float,guide.groups()))-float(walk[1]))<4 and float(walk[2])<.12 and float(walk[3])<1.55,'island round trip')
            print('Furong parking, both bridges, rooftop switch and return OK',res,walk[1],'m')
            frames+=['island'+name for name in 'Plan Gallery Bridge Aerial Crescent South Bank Guide Cross Roof Return Blue Dusk'.split()]
        if edition in ('sky','hall','twins','stroll','terrace','peaks','bays'):
            require('SKY door True' in text and 'SKY COMPLETE' in text and 'SKY walls 521 misses 0 streets 0' in text,'west bank hull coverage')
            require('AUDIT arrival 世纪城新会展中心 True' in text,'exhibition parking')
            require('SKY walk True gate True switch True back True boarded True' in text,'exhibition round trip')
            frames+=['sky'+name for name in 'Hall Gate Drive River Sun Balcony Night Glass Pair Menu Nav Guide'.split()]
            print('Century City walls, parking and duo walk OK',res)
        if edition in ('hall','twins','stroll','terrace','peaks','bays'):
            require('HALL portal True enter True platform True' in text and 'HALL rail True sight True' in text,'hall entry, car barrier and low rail')
            arm=re.search(r'HALL camera (\d+) arm (\S+)',text)
            require(arm and int(arm[1])>=140 and 4.6<=float(arm[2])<=4.71,'hall orbit clearance')
            trip=re.search(r'HALL loop True gap (\S+) error (\S+) step (\S+) stopped True exit True boarded True',text)
            require(trip and abs(float(trip[1])-.916)<.003 and float(trip[2])<.003 and .08<float(trip[3])<.1,'tram spacing, movement, return to car')
            require('HALL restart True reset True' in text and 'HALL COMPLETE' in text,'tram restart and interrupted ride reset')
            frames+=['hall'+name for name in 'Entry Board Tram Window Span Towers Night Leaf Cloud Arc Face'.split()]
            print('Hall 5 entry, dual ride, reset and return OK',res,arm[1],'orbit samples',arm[2],'m minimum')
        if edition in ('twins','stroll','terrace','peaks','bays'):
            require('TWINS hulls 2 petals 6 edges 270 misses 0 winding 0' in text,'outward normals and finance district wall checks')
            walk=re.search(r'TWINS plaza True axis True look True grove True seat True back True car True length (\S+) gap (\S+)',text)
            require(walk and 300<float(walk[1])<310 and .8<float(walk[2])<1.6,'twin tower walk and return')
            require('TWINS release True restore True' in text and 'TWINS COMPLETE' in text,'twin tower atlas eviction')
            sample_light=re.search(r'TWINS pixels (\d+) (\d+) magenta 0 0',text)
            require(sample_light and min(map(int,sample_light.groups()))>=380,'visible independent change in both facades')
            show=re.search(r'TWINS lights True changes (\d+) frames 240 fps (\S+) p95 (\S+) max (\S+)',text)
            require(show and 61<=int(show[1])<=65 and all(float(x)>0 for x in show.groups()[1:]),'animated double facade probe')
            for platform in ('Mac','Windows'):
                build_log=(audit/(platform+'.log')).read_text()
                require('Shader error' not in build_log and 'error CS' not in build_log and 'Exiting batchmode successfully' in build_log,platform+' compilation')
            frames+=['twin'+name for name in 'Axis Blue Dusk Road Plan Door Weave Silk Garden Walkway Crossing Street Crown Pair Bench Rest Sky Flow'.split()]
            print('Jiaozi walk, tower collision, lighting and camera OK',res,show[2],'FPS',show[3],'ms p95')
        if edition in ('stroll','terrace','peaks','bays'):
            require('STROLL early True' in text and 'STROLL COMPLETE' in text,'reach pedestrian plaza')
            spread=re.search(r'STROLL switch True open True side (\S+) lag (\S+) narrow True spread (\S+) behind (\S+)',text)
            require(spread and .83<float(spread[1])<.96 and .16<float(spread[2])<.31 and float(spread[3])<.07 and .82<float(spread[4])<1,'paired approach and single file')
            for phase,count in [('return True',4000),('sprint True single True',1400)]:
                motion=re.search('STROLL '+phase+r' steps (\d+) hits 0 gap (\S+) (\S+) jump (\S+)',text)
                require(motion and int(motion[1])>count and .62<float(motion[2])<float(motion[3])<1.33 and 0<float(motion[4])<.09,'spacing and obstacle clearance '+phase)
            contacts=re.search(r'STROLL contacts 204 drift (\S+) vertical (\S+) flight (\S+)',text)
            require(contacts and max(map(float,contacts.groups()[:2]))<.002 and .03<float(contacts[3])<.12,'jog grounding and airborne stride')
            require('STROLL camera near True clear True' in text,'camera companion occlusion')
            frames+=['stroll'+name for name in 'Back Profile Front Child Lead Aside Gap Clear Evening Single Run Near'.split()]
            print('Dual walk, single file, occlusion, recovery and jogging OK',res)
        if edition in ('terrace','peaks','bays'):
            approach=re.search(r'TERRACE path True enter True distance (\S+)',text)
            require(approach and 200<float(approach[1])<205,'B1 to F2 on foot')
            require('TERRACE lift True seat True board True guide True' in text,'garden return loop')
            require('TERRACE buildings 7/7 doors True speed 6.00 reset True' in text and 'TERRACE COMPLETE' in text,'elevator safety and reset')
            frames+=['terrace'+name for name in 'Path Door Dark Window Roof Crown Facade Guide Lobby Open Cabin View Walk Bench Evening Return'.split()]
            print('Seven lobby and roof pairs, shared lift, seating and return OK',res)
        if edition in ('peaks','bays'):
            require('RIDGE mesh 174959 faces 344800 datum 489' in text and 'RIDGE COMPLETE' in text,'basin loaded')
            path=re.search(r'RIDGE from B1 True distance (\S+)',text)
            require(path and 145<float(path[1])<148 and 'RIDGE back True' in text,'west trail')
            require('RIDGE lookout True controls True' in text,'zoom and character switch')
            pan=re.search(r'RIDGE pan 240 fps (\S+) p95 (\S+) max (\S+)',text)
            require(pan and 0<float(pan[2])<=float(pan[3]) and 0<float(pan[1])<1000,'16x panning')
            frames+=['ridge'+name for name in 'Home Alps Sun Mist East EastBlue City Night Glass Snow Light Drive Lake Park River Jinjiang Finance High'.split()]
            print('Lookout, zoom and walk back OK',res,pan[0])
        if edition=='bays':
            require('BAYS shells 38/38 entrances 76' in text and 'BAYS walk True return True' in text and 'BAYS COMPLETE' in text,'Wan’an lobby collision and companion')
            require('BAYS paving trimmed 2 overlap 0' in text,'Wan’an road and pavement overlap')
            frames+=['bay'+name for name in 'Verge Kerb Gate West Park Balcony Dusk South Homes Door North Avenue Glass Lights Rain Plan Spring Court Walk Pair'.split()]
            print('Housing, forecourts and companion OK',res)
        for frame in frames:
            with (log.parent/(frame+'.png')).open('rb') as f:
                require(struct.unpack('>II',f.read(24)[16:24])==res,frame)
    h=(audit/'handling.log').read_text()
    require('HANDLING COMPLETE' in h and 'Exception:' not in h,'handling audit interrupted')
    def values(pattern,count,check):
        found=re.findall('^HANDLING '+pattern,h,re.M)
        require(len(found)==count and all(check(*map(float,row)) for row in found),pattern)
    if edition in ('sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
        require('HANDLING reroute True recover True' in h,'driveway rerouting and corner recovery')
        require('AUDIT busClearance True gap 4.85' in h,'bus crossing clearance')
        for seed in (17093,17095):
            ticks=re.findall(rf'^HANDLING return {seed} out True B1 True shifts 2 inner True ticks (\d+)',h,re.M)
            require(len(ticks)==1 and 0<int(ticks[0])<=7000,f'return trip {seed}')
        print('Ding’an left turns, garage return and bus clearance OK')
    values(r'nodes min (\S+) peakAcc (\S+) distance (\S+)',1,lambda v,a,d:v>13.95 and a<.1 and 159<d<160)
    values(r'fixed peak (\S+) rebound (\S+) clear True',3,lambda x,v:-6<v<-.1)
    values(r'car tail (?:False|True) at \S+ retained (\S+) transferred (\S+) pushed (\S+) clear True',2,
           lambda v,k,d:1<v<35 and 0<k<=14 and 0<d<12)
    values(r'scrape after (\S+) final (\S+) along (\S+) clear True',1,lambda v,w,d:0<w<=v<19 and d>10)
    grip_targets=[('1',3.1),('0.66',2.6)] if edition in ('arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays') else [('1',2.5),('0.66',2)]
    for grip,minimum in grip_targets:
        for sign in (1,-1):
            values(r'fast grip '+re.escape(grip)+f' sign {sign} '+r'lateral (\S+) yaw (\S+) slip \S+ angle (\S+)',1,
                   lambda x,y,a:minimum<x*sign<4 and 8<y*sign<20 and 2<a*sign<5)
    values(r'follow gap (\S+) brake (\S+) resume (\S+)',1,lambda d,b,v:5<d<9 and 0<b<5 and v>5)
    values(r'WanAn parked True maxBrake (\S+) hard 0 holds (\d+) seconds (\S+)',1,lambda b,n,t:0<b<5 and n<=4 and t<130)
    if edition in ('transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
        gap=re.search(r'HANDLING transfer red True green True clearance (\S+)',h)
        require(gap and 0<float(gap[1])<1,'Jinhan Rd red light and restart')
        print('Wanan walk, crossing and 6 entrances OK')
    print('Handling, pilot, plaza and courtyard OK')

def verify_log(log):
    t=log.read_text()
    for name in ('entrance','escape','trunk','tower','sideImpact','tailImpact','trafficPlayer','trafficCross','walkGarage','walkCity','walkTurn','yielding','walkEyes','walkMouse','xtPhoto','LinGoldFrame','XiaoGoldFrame','Lin0Atlas','Xiao0Atlas','lake','shoeLin','shoeXiao','campus','bookstore','bayWalk','bayRail','shoulder'):
        require('AUDIT '+name+' True' in t,name+' '+log.name)
    require('AUDIT arrival 兴隆湖书店 True' in t,'bookstore parking')
    require('AUDIT bayRail True bank True' in t,'bank and bridge')
    arm=re.search(r'AUDIT shoulder True offsets (\S+) (\S+) arm (\S+)',t)
    require(arm and .4<float(arm[1])<.6 and -.6<float(arm[2])<-.4 and 0<float(arm[3])<1,'shoulder obstruction')
    mid=re.search(r'AUDIT midBay True gap (\S+) clear True',t)
    require(mid and 2.9<float(mid[1])<3.3,'mid-bay reverse clearance')
    require('AUDIT lanes 44 106' in t,'Dingan and Jinhan lane counts')
    require('AUDIT campus True gross 21112' in t,'school area')
    require('Mapped shells 785' in t and 'AUDIT parked=True' in t,'street data and parking')
    for marker in ['AUDIT release True','AUDIT bank True','AUDIT wet True','AUDIT bump True','AUDIT cross True','AUDIT evasive True','AUDIT grade True','AUDIT hill True','AUDIT red True','AUDIT green True','AUDIT COMPLETE','AUDIT restore True','AUDIT stops 17','AUDIT blocked True','AUDIT wall True','AUDIT metre 1 forward 1 wheelbase 2.779','AUDIT brake 0','AUDIT reverse -','AUDIT fire calls 1','AUDIT metro stop True']:
        require(marker in t,marker)
    require('Exception:' not in t and 'only with the built-in renderer' not in t,log.name)
    require('AUDIT unwind True' in t,'steering return')
    require(int(re.search(r'Courtyard trees (\d+)',t)[1])>=55,'missing courtyard trees')
    bends=re.findall(r'AUDIT bend True grip (\S+) path (\S+) yaw (\S+) lateral (\S+)',t)
    require(len(bends)==2 and float(bends[0][1])<float(bends[1][1]),'dry and wet corner stops')
    for role in ('Lin','Xiao'):
        require('FACE '+role+' 2 Cornea=0/1/2/3 Face=0/1/-1/-1' in t,role+' facial blend shapes')
    sprint,stop,final=map(float,re.search(r'AUDIT sprint (\S+) stop (\S+) final (\S+)',t).groups())
    require(7<sprint<8.4 and 36<stop<45 and final==0,'longitudinal motion')
    wet=float(re.search(r'AUDIT wet True metres (\S+)',t)[1])
    require(stop<wet<75,'wet stopping distance')
    require(3.5<float(re.search(r'AUDIT radius (\S+)',t)[1])<5.5,'reference turn radius')
    lift,low,high=map(float,re.search(r'AUDIT bump True lift (\S+) pitch (\S+) (\S+)',t).groups())
    require(.005<lift<.05 and -3<low<0<high<3,'road input response')
    moving=re.search(r'AUDIT moving (\S+) frames 380 meanFPS (\S+) p95ms (\S+) maxms (\S+) metres (\S+)',t)
    require(moving,'missing moving test')
    fps,p95,peak,travel=map(float,moving.groups()[1:])
    require(fps>0 and 0<p95<=peak and travel>200,'moving test sample')
    print(log.name,moving[0])
    turns=re.findall(r'AUDIT turn (-?1) yaw (\S+) roll (\S+) angles (\S+) (\S+)',t)
    require(len(turns)==2,'left and right')
    for row in turns:
        side,yaw,roll,left,right=map(float,row)
        # Arbor targets a 40–50 degree heading change from 17 m/s in 2.4 s.
        # Keep the old range for builds with slower steering.
        lo,hi=(40,50) if edition in ('arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays') else (20,45)
        require(lo<yaw*side<hi and 0<roll*side<3 and left<right and left*right>0,'steering geometry')
    require(abs(float(turns[0][1])+float(turns[1][1]))<.05,'steering symmetry')
    require(len(re.findall(r'^SHIFT ',t,re.M))>=2,'upshifts')
    for token,n in [('WanAn',3),('B1',3),('arrival',11 if edition in ('sky','hall','twins','stroll','terrace','peaks','bays') else 10 if edition=='isle' else 9 if edition in ('rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays') else 8)]:
        require(len(re.findall('AUDIT '+token+' [^\\n]+ True ',t))==n,token)
    require(len(set(re.findall(r'AUDIT vehicle (\S+)',t)))==16,'fleet')
    require(float(re.search('AUDIT vehicle 挖掘机 load (\\S+)',t)[1])>0,'bucket')
    require(len(set(re.findall(r'AUDIT preset (\d)',t)))==4,'quality')
    for metric in ('grip','childGrip'):
        require(float(re.search('AUDIT '+metric+r' (\S+)',t)[1])<0.005,metric)
    require(float(re.search(r'AUDIT soil (\S+)',t)[1])>0,'terrain')
    for scene in ['street','bench']:
        require(len(re.findall(r'^AUDIT '+scene+r' \d \d+x\d+ 100 frames ',t,re.M))==2,scene)
    for scene,q,size,sec in re.findall(r'AUDIT (bench|street) (\d) (\S+) 100 frames (\S+) s',t):
        print(log.name, scene, size, q, round(100/float(sec),1),'fps')
release=sys.argv[1] if len(sys.argv)>1 else 'v8'
# The district pass extends the same set of drive, walk and building checks.
edition='bays' if release in ('rise','roam') else release
require(edition in ('drive9','streets','rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays','v8'),'unknown build')
variant=edition!='v8'
audit=r/release if variant else r
build=root/'Builds'
if variant:
    build/= release
    if release=='roam':
        folder=audit/'free'
        test=(folder/'player.log').read_text()
        for marker in ('zoom True drag True pin True','keep True planned','parked True','walk True clear True boarded True','landmark True','COMPLETE'):
            require('ROAM '+marker in test,marker)
        require('Exception:' not in test and float(re.search(r'ROAM keep True planned (\S+)',test)[1])>150,'custom trip')
        require(re.search(r'ROAM turnout True .* target True ',test),'walk to custom marker')
        back=re.search(r'ROAM return True walked (\S+) left (\S+) at .* buddy (\S+)',test)
        require(back and float(back[1])>20 and float(back[2])<.5 and float(back[3])<1.6,'trace back to both doors')
        for key in 'mark route foot companion bank return'.split():
            with (folder/(key+'.png')).open('rb') as f:
                require(struct.unpack('>II',f.read(24)[16:24])==(2560,1440),key)
        print('Map input, parking, handoff and named destination OK')
    if release in ('rise','roam'):
        folder=audit/'final'
        district=(folder/'player.log').read_text()
        require('DISTRICT COMPLETE' in district and 'Exception:' not in district,'district interrupted')
        require('DISTRICT counters tris True draws True resolution 2560x1440' in district,'district counters')
        require(re.search(r'DISTRICT shoulders [1-9]\d* broken 0 posts 2 wan True',district),'T junction edges and sign clearance')
        if release=='roam':
            from verge_check import validate as check_verges
            coverage=check_verges(district)
            with (folder/'bend.png').open('rb') as image:
                require(struct.unpack('>II',image.read(24)[16:24])==(2560,1440),'bend')
            print('Continuous sidewalks and walking heights OK',coverage)
        require('DISTRICT walk True return True' in district,'two-way pedestrian crossing')
        curb=re.search(r'DISTRICT curb mm ([0-9.]+)',district)
        require(curb and 0<float(curb[1])<2,'smooth pedestrian ramp')
        passes=re.findall(r'DISTRICT pass (\d) frames 300 fps (\S+) p95 (\S+) max (\S+) over33 (\d+) triangles (\d+) draws (\d+)',district)
        require([v[0] for v in passes]==['0','1','2'] and
                all(float(f)>0 and 0<float(p)<=float(m) and int(n)<=300 and 0<int(t)<11000000 and 0<int(d)<4200
                    for _,f,p,m,n,t,d in passes),'street render budget')
        for key in 'road0 road50 road90 windows night high zoom plan plate lane ramp pair back'.split():
            with (folder/(key+'.png')).open('rb') as f:
                require(struct.unpack('>II',f.read(24)[16:24])==(2560,1440),key)
        print('Lexue crossings, paired travel and render counters OK')
    sample=audit/sys.argv[2] if len(sys.argv)>2 else audit/('qhd' if edition in ('streets','rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays') else 'qhd-4')
    for log,resolution in [(audit/'play.log','1920x1080'), (sample/'player.log','2560x1440')]:
        verify_log(log)
        for marker in ('hardware True','lights True','COMPLETE','moving '+resolution):
            require('AUDIT '+marker in log.read_text(),marker)
    for folder in ([audit,sample] if edition in ('crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays') else [sample]):
        samples=(folder/'samples.csv').read_text().splitlines()
        # During shutdown ps can still see the PID and RSS after the executable
        # path disappears. Only tolerate a missing count on the very last row.
        if samples and samples[-1].endswith(','):
            log=folder/('play.log' if folder==audit else 'player.log')
            require('AUDIT COMPLETE' in log.read_text() and 'CodeReloadManager destroyed' in log.read_text(),'missing process count before shutdown')
            print(folder.name,'incomplete final ps sample at shutdown',samples.pop())
        counts=[int(row.split(',')[2]) for row in samples]
        require(len(counts)>10,'missing process samples')
        shared=sum(n!=1 for n in counts)
        print(folder.name,'non-isolated samples',shared,'of',len(counts))
        if shared:
            print('WARNING',folder.name,'functional checks only. Discard timing due to concurrent or missing player.')
    if edition in ('streets','rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
        for log in (audit/'play.log',sample/'player.log'):
            status=re.search('AUDIT residences True courtClear True corridors ([0-9]+)',log.read_text())
            require(status and int(status[1])>53,'courtyard colliders and road data')
            require('AUDIT hexu True' in log.read_text(),'Jinhan project and vacant courtyard')
        for name in ('hexu','residence','herbs','wanDong','courtyard','rain','golden','dingan','crossing'):
            require(struct.unpack('>II',(audit/(name+'.png')).read_bytes()[16:24])==(1920,1080),name)
    if edition in ('rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
        data=root/'Project/Assets/Resources'
        if edition in ('garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):check_garden(audit,sample,data)
        spans={}
        triangles=0
        def point(value):return tuple(map(float,value.split(',')))
        for row in (data/'Jinjiang.txt').read_text().splitlines():
            kind,*coords=row.split('|')
            if kind=='J':
                (x,z),(u,v),(a,b)=map(point,coords)
                require((u-x)*(b-z)<(v-z)*(a-x),'Jinjiang triangle winding')
                triangles+=1
            if kind in ('Main','Lower'):
                pts=list(map(point,coords[0].split(';')))
                require(abs(sum(math.dist(a,b) for a,b in zip(pts,pts[1:]))-{'Main':352.60,'Lower':236.34}[kind])<.2,kind+' path length')
                spans[kind]=pts
        require(triangles==544 and spans['Lower'][0] in spans['Main'],'river faces and bridge connection')
        source=root/'ArtSource/RiverSUV/game'
        levels=[]
        for i in range(3):
            with (source/f'SUV_LOD{i}.glb').open('rb') as glb:
                magic,v,size,n,kind=struct.unpack('<4sIII4s',glb.read(20))
                require(magic==b'glTF' and v==2 and kind==b'JSON','SUV source')
                spec=json.loads(glb.read(n))
            require({node['name'] for node in spec['nodes']}=={'SUV_'+key for key in ('FL','FR','RL','RR','Body','Cabin','Steering')},'RiverSUV nodes')
            count=sum(spec['accessors'][p['indices']]['count']//3 for mesh in spec['meshes'] for p in mesh['primitives'])
            levels.append(f'RiverSUV LOD{i} triangles {count} renderers 21')
        for log,res in [(audit/'play.log',(1920,1080)),(sample/'player.log',(2560,1440))]:
            t=log.read_text()
            for marker in (*levels,'SUV ready True','arrival 五岔子大桥 True','bridge link True','bridge walk True lower True','bridge rail True'):
                require('AUDIT '+marker in t,marker)
            crossing=re.search(r'AUDIT river crossing True True (\S+) (\S+) wet True ramp True',t)
            require(crossing and float(crossing[1])-float(crossing[2])>7,'bridge height separation')
            for frame in ('riverBend','riverSun','riverArch','riverWalk','riverLower','view1','view2','xtHero','xtRear','console'):
                require(struct.unpack('>II',(log.parent/(frame+'.png')).read_bytes()[16:24])==res,frame)
    for name in ['turnFront' ,'turnRear','avenue','WananSun','alloy']:
        require(struct.unpack('>II',(audit/(name+'.png')).read_bytes()[16:24])==(1920,1080),name)
else:
    for file in ['play.log','qhd.log']:verify_log(r/file)
    if (r/'package-play.log').exists():verify_log(r/'package-play.log')
db=root/'Project/Assets/Resources'
for stem in ['estate','dingan','mirror','LinGaze','LinBlink','LinSmile','XiaoGaze','XiaoBlink','XiaoSmile','Lin0','Lin45','Lin90','Xiao0','Xiao45','Xiao90','SUV-35','SUV-90','SUV-140','signal','crossing','platform','view1','gate']:
    data=(audit/(stem+'.png')).read_bytes()
    require(struct.unpack('>II',data[16:24])==(1920,1080),stem)
districts=(db/'Districts.txt').read_text().splitlines()
shapes=(db/'Footprints.txt').read_text().splitlines()
require(len(shapes)==785,'mapped building count')
for shape in shapes:
    ordinal,ccw,values=shape.split('|')
    kind,_,_,raw=districts[int(ordinal)].split('|')
    ids=list(map(int,values.split(',')))
    require(kind=='B' and ccw in ['0','1'] and len(ids)%3==0 and min(ids)>=0 and max(ids)<raw.count(';'),'roof indices')
urban=(db/'Urban.txt').read_text().splitlines()
require(sum(row.startswith('I|') for row in urban)==8283,'infill count')
require(sum(row.startswith('W|') for row in urban)==3631,'water count')
for row,count in zip((db/'Rails.txt').read_text().splitlines(),(21,17,3)):
    name,line,stops=row.split('|')
    d=[float(stop.split(',')[1]) for stop in stops.split(';')]
    require(len(d)==count and d==sorted(set(d)),name)
lakeside=(db/'Lakeside.txt').read_text().splitlines()
require(sum(x.startswith('S|') for x in lakeside)==4463,'Luxi shore segments')
require(sum(x.startswith('L|') for x in lakeside)==877,'Luxi surface triangles')
for row in lakeside:
    kind,*xy=row.split('|')
    pts=[tuple(map(float,value.split(','))) for value in xy]
    if kind=='S':
        a,b=pts
        require(.04**2<(b[0]-a[0])**2+(b[1]-a[1])**2<12.03**2,'coast collision subdivision')
    if kind=='L':
        a,b,c=pts
        require((b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])<0,'lake triangle orientation')
paths={}
plaza=set()
for row in (db/'BookWalk.txt').read_text().splitlines():
    key,num,coords=row.split('|')
    pts=[tuple(map(float,point.split(','))) for point in coords.split(';')]
    if key=='A':
        a,b,c=pts
        require((b[0]-a[0])*(c[1]-a[1])<(b[1]-a[1])*(c[0]-a[0]),'plaza winding')
        plaza.update(pts)
    else:
        require(num not in paths and len(pts)>1,'walkway data')
        paths[num]=pts
deck=paths['1322825323']
require(len(paths)==8 and deck[0] in plaza and paths['1322825317'][-1] in plaza and deck[-1] in paths['1322825328'],'plaza topology')
require(90<sum(math.dist(a,b) for a,b in zip(deck,deck[1:]))<100,'bridge length')
# Validate the three current vehicle tiers, independent of the retired photo viewer.
asset=db/'RiverSUV.suvmesh'
require(asset.is_file() and asset.open('rb').read(4)==b'SUV1','SUV import header')
for tier,expected in enumerate((436688,174909,94910)):
    glb=root/'ArtSource/RiverSUV/game'/f'SUV_LOD{tier}.glb'
    with glb.open('rb') as f:
        sig,v,size,length,kind=struct.unpack('<4sIII4s',f.read(20))
        require(sig==b'glTF' and v==2 and size==glb.stat().st_size and kind==b'JSON','GLB header')
        scene=json.loads(f.read(length))
    require({node['name'] for node in scene['nodes']}=={'SUV_'+key for key in ('FL','FR','RL','RR','Body','Cabin','Steering')},'SUV pivots')
    require({m['name'] for m in scene['materials']}=={'Trim','Alaska','Glass','Smoke','Stop','DRL','Dial'},'SUV materials')
    require(sum(scene['accessors'][p['indices']]['count']//3 for mesh in scene['meshes'] for p in mesh['primitives'])==expected,'SUV triangle count')
require(struct.unpack('>II',(r/'xtPhotoMode.png').read_bytes()[16:24])==(1920,1080),'photo mode')
gallery=(r/'index.html').read_text()
ids=re.findall(r"\['([A-Za-z0-9-]+)','",gallery.split('const groups=')[1].split('const fresh=')[0])
require(len(ids)==len(set(ids))==77,'gallery images')
fresh=set(re.findall(r"'([A-Za-z0-9-]+)'",gallery.split('const fresh=')[1].split('const details=')[0]))
require(fresh=={'stepLin','walkEyes','campus','avenue','xtHero','xtTop','xtHigh','xtFace','xtRight','xtRear','LinTarget','XiaoTarget','LinGold','XiaoGold','luxi','bookstore','bookRoof','boardwalk'} and fresh.issubset(ids),'new screenshots')
for stem in ids:
    require(struct.unpack('>II',(r/(stem+'.png')).read_bytes()[16:24])==(1920,1080),stem)
    if stem not in fresh:
        require((r/'v7'/(stem+'.png')).exists(),stem+' previous version')
for role in ('Lin','Xiao'):
    img=(db/'Models'/(role+'Face.png')).read_bytes()
    require(struct.unpack('>II',img[16:24])==(2048,2048),role+' atlas')
for role in ('Lin','Xiao','LinWalk','XiaoWalk','Wayfinding'):
    require((root/'ArtSource'/(role+'.blend')).stat().st_size>500000,role)
    require((db/'Models'/(role+'.fbx')).stat().st_size>500000,role)
mask=(db/'Surfaces'/'SkinResponse.png').read_bytes()
require(struct.unpack('>II',mask[16:24])==(512,512) and mask[25]==6,'skin mask RGBA')
require('_MASKMAP' in (db/'Surfaces'/'Pores.mat').read_text(),'skin response shader')
require(not list((db/'Models').glob('Test*')),'unexpected test assets')
require('bundleVersion: 0.8.0' in (root/'Project/ProjectSettings/ProjectSettings.asset').read_text(),'bundle version')
manifest=root/'Private/manifest.tsv'
if strict_sources:require(manifest.is_file(),'missing private portrait manifest')
if not manifest.exists():print('SKIP private portrait checksums (Private/manifest.tsv absent)')
if manifest.exists():
    rows=manifest.read_text().splitlines();require(len(rows)==30,'manifest')
    for item in rows:
        filename,digest,_=item.split('\t')
        require(hashlib.sha256((manifest.parent/filename).read_bytes()).hexdigest()==digest,filename)
for osname in ('Mac','Windows'):
    require(re.search('DRIVE BUILD .* Succeeded',(audit/(osname+'.log')).read_text()),osname)
    archive=(build if variant else build/'v8')/('TianfuLife-'+osname+'.zip')
    with zipfile.ZipFile(archive) as z:
        require(z.testzip() is None,archive.name)
        names=z.namelist()
        require(not any(re.search(r'Private/|codex-clipboard|\.jpg$|BackUpThisFolder',k) for k in names),'unexpected source material')
        for k in ('Assembly-CSharp.dll','data.unity3d','OFL.txt','NOTICE.md'):
            require(any(name.endswith('/'+k) for name in names),k)
        managed=next(n for n in names if n.startswith(archive.stem+'/') and n.endswith('/Managed/Assembly-CSharp.dll'))
        player=build/('TianfuLife.app/Contents/Resources/Data' if osname=='Mac' else 'Windows/TianfuLife_Data')
        if variant:
            note,source=('STREETS.md','STREETS.md') if edition in ('streets','rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays') else ('SUV.md','试驾说明.md')
            require(z.read(archive.stem+'/'+note)==(audit/source).read_bytes(),'test drive instructions')
            require(z.read(managed.split('/Managed/')[0]+'/data.unity3d')==(player/'data.unity3d').read_bytes(),'packed game data')
        require(z.read(managed)==(player/'Managed/Assembly-CSharp.dll').read_bytes(),osname+' gameplay assembly')
        require(z.read(archive.stem+'/README.md')==(root/'README.md').read_bytes(),osname+' readme version')
        for k in ('BookWalk','Campus','Lakeside','Parking','Roads','Rails','Districts','Footprints','Urban'):
            require(z.read(archive.stem+'/MapData/'+k+'.txt')==(db/(k+'.txt')).read_bytes(),k)
        if edition in ('streets','rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/MapData/Hexu.txt')==(db/'Hexu.txt').read_bytes(),'Hexu envelope data')
        if edition in ('rivers','garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/MapData/Jinjiang.txt')==(db/'Jinjiang.txt').read_bytes(),'Jinjiang map')
            require(z.read(archive.stem+'/RIVERS.md')==(audit/'RIVERS.md').read_bytes(),'river instructions')
        if edition in ('garden','quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/MapData/GlobalCentre.txt')==(db/'GlobalCentre.txt').read_bytes(),'plaza map')
            require(z.read(archive.stem+'/GARDEN.md')==(audit/'GARDEN.md').read_bytes(),'updated guide')
        if edition in ('quay','transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/QUAY.md')==(audit/'QUAY.md').read_bytes(),'quay notes')
        if edition in ('transfer','market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/TRANSFER.md')==(audit/'TRANSFER.md').read_bytes(),'station guide')
            require(z.read(archive.stem+'/MapData/Wanan.txt')==(db/'Wanan.txt').read_bytes(),'station positions')
        if edition in ('market','arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/MARKET.md')==(audit/'MARKET.md').read_bytes(),'retail walk')
            require(z.read(archive.stem+'/MapData/Market.txt')==(db/'Market.txt').read_bytes(),'retail fixtures')
        if edition in ('arbor','folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/MapData/RoadRules.txt')==(db/'RoadRules.txt').read_bytes(),'road limits and lane counts')
            require(z.read(archive.stem+'/ARBOR.md')==(audit/'ARBOR.md').read_bytes(),'arbor guide')
        if edition in ('twins','stroll','terrace','peaks','bays'):
            if edition in ('stroll','terrace','peaks','bays'):
                require(z.read(archive.stem+'/STROLL.md')==(audit/'STROLL.md').read_bytes(),'promenade controls')
            if edition in ('terrace','peaks','bays'):
                require(z.read(archive.stem+'/TERRACE.md')==(audit/'TERRACE.md').read_bytes(),'terrace controls')
            if edition in ('peaks','bays'):
                require(z.read(archive.stem+'/PEAKS.md')==(audit/'PEAKS.md').read_bytes(),'viewpoint controls')
                require(z.read(archive.stem+'/MapData/Outskirts.txt')==(db/'Outskirts.txt').read_bytes(),'outer blocks')
            if release=='roam':
                require(z.read(archive.stem+'/ROAM.md')==(audit/'ROAM.md').read_bytes(),'map guide')
            if release in ('rise','roam'):
                require(z.read(archive.stem+'/RISE.md')==(audit/'RISE.md').read_bytes(),'district guide')
            if edition=='bays':
                require(z.read(archive.stem+'/BAYS.md')==(audit/'BAYS.md').read_bytes(),'Wan’an guide')
                for asset in ('WanHomes.txt','WanWalks.txt'):
                    require(z.read(archive.stem+'/MapData/'+asset)==(db/asset).read_bytes(),asset)
            require(z.read(archive.stem+'/TWINS.md')==(audit/'TWINS.md').read_bytes(),'Tianfu guide')
        if edition in ('hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/HALL.md')==(audit/'HALL.md').read_bytes(),'hall guide')
        if edition in ('sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/SKY.md')==(audit/'SKY.md').read_bytes(),'skyline guide')
            require(z.read(archive.stem+'/MapData/Skyline.txt')==(db/'Skyline.txt').read_bytes(),'west bank footprints')
        if edition in ('isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/ISLE.md')==(audit/'ISLE.md').read_bytes(),'island guide')
            require(z.read(archive.stem+'/MapData/Furong.txt')==(db/'Furong.txt').read_bytes(),'island paths')
        if edition in ('sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/SPROUT.md')==(audit/'SPROUT.md').read_bytes(),'courtyard guide')
        if edition in ('crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/CROSSING.md')==(audit/'CROSSING.md').read_bytes(),'crossing guide')
        if edition in ('folio','crossing','sprout','isle','sky','hall','twins','stroll','terrace','peaks','bays'):
            require(z.read(archive.stem+'/FOLIO.md')==(audit/'FOLIO.md').read_bytes(),'reading guide')
        if osname=='Windows':
            pe=z.read(archive.stem+'/TianfuLife.exe')
            offset=struct.unpack_from('<I',pe,60)[0]
            require(pe[offset:offset+6]==b'PE\0\0d\x86','PE x64')
        else:
            require(any(name.endswith('/Contents/MacOS/TianfuLife') for name in names),'Mac binary')
        require(z.read(archive.stem+'/NOTICE.md')==(root/'NOTICE.md').read_bytes(),osname+' notice version')
    print(archive.name,'OK')
if not variant and (r/'endurance.log').exists():
    from endurance_report import read_run
    run=read_run('endurance')
    stats=run['summary']
    require(stats['wall']>=359.5 and stats['metres']>10000 and len(run['rows'])>=12,'continuous driving')
    require(max(x['tiles'] for x in run['rows'])<=81,'resident tile bound')
    print('1440p continuous drive',stats['wall'],'s',stats['metres'],'m',stats['fps'],'FPS')
print('PASS. Windows hardware test pending.')
