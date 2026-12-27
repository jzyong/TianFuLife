"""Check the real player captures and simulation traces written by orchard.sh."""
import re
import struct
from pathlib import Path

root = Path(__file__).resolve().parents[1] / "Reports/orchard/final"


def verify(scene, *patterns):
    log = (root / scene / "player.log").read_text(errors="replace")
    error = re.search(r"^.*(?:Exception:|Assertion failed|Shader error|Error while).*", log, re.M)
    if error:
        raise SystemExit(f"{scene}: {error.group()}")
    for pattern in patterns:
        if not re.search(pattern, log, re.M):
            raise SystemExit(f"{scene}: missing {pattern}")
    print(scene, "OK")


verify("orchard", r"^SHOP route True .*parked True ",
       r"^SHOP cancel True", r"^SHOP street True open True goods True meshes True",
       r"^SHOP child True kept True limit True unpaid True checkout True fen 1720",
       r"^SHOP paid True visible True exit True swap True returned True boarded True stowed 3 hidden True",
       r"^SHOP reset True", r"^SHOP COMPLETE")
verify("market", r"^AUDIT retail crossing blocked True cleared True",
       r"^AUDIT market visits 4 barriers 4 cameras 4 return True fixtures 47",
       r"^AUDIT retail high True low True")
verify("roam", r"^ROAM zoom True drag True pin True", r"^ROAM keep True",
       r"^ROAM parked True", r"^ROAM return True", r"^ROAM walk True clear True boarded True",
       r"^ROAM landmark True", r"^ROAM COMPLETE")
verify("handling", r"^HANDLING scrape .*clear True", r"^HANDLING WanAn parked True .*hard 0",
       r"^HANDLING reroute True recover True", r"^HANDLING COMPLETE")
verify("driveplus", r"^PLUS COMPLETE failures=0")
verify("trips", r"^TRIP chart True", r"^TRIP starts 13 pairs 13 water [1-9]\d* poles [1-9]\d* cuts [1-9]\d*",
       r"^TRIP family outside True .*shop True swap True return True .*boarded True",
       r"^TRIP speed 万东北一路 limit 40 warning True", r"^TRIP fleet 5",
       r"^TRIP pass .*blocked True clear True .*returned True error 0\.00")

for frame in "fresh freshNight fruit shopMap parked select pay parcel carry bag loaded".split():
    with (root / "orchard" / (frame + ".png")).open("rb") as stream:
        header = stream.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(">II", header[16:]) != (2560, 1440):
        raise SystemExit(f"Invalid frame {frame}")
print("QHD captures OK")
