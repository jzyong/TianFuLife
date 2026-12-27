"""Extract game driving defaults and numeric OSM speed tags by way ID."""
from pathlib import Path
import json
folder=Path("Project/Assets/Resources")
ids={line.rstrip().split("|")[-1] for line in (folder/"Roads.txt").read_text().splitlines()}
ways={str(i):t for i,t,_ in json.loads(Path(".cache/region.json").read_text()) if str(i) in ids}
assert len(ids)==len(ways)
marked=0
with (folder/"RoadRules.txt").open("w") as f:
    for key in sorted(ways):
        tags=ways[key]
        road=tags["highway"]
        posted=tags.get("maxspeed","")
        known=posted.isdigit() and 5<=int(posted)<=140
        limit=int(posted) if known else dict(motorway=100,trunk=80,primary=60,secondary=50,tertiary=40,residential=30,living_street=20).get(road,40)
        lanes=tags.get("lanes","")
        print(key,limit,int(known),int(lanes) if lanes.isdigit() else 0,sep="|",file=f)
        marked+=known
print(len(ids),"ways,",marked,"numeric tags")
