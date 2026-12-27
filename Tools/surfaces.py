"""Fetch the CC0 materials used by the HD pipeline. No user data transmitted."""
import json,hashlib,subprocess
from pathlib import Path
dst=Path('Project/Assets/Resources/Surfaces')
dst.mkdir(exist_ok=True,parents=True)
for item,short in [('aerial_asphalt_01','Road'),('concrete_floor_02','Concrete'),('grass_path_2','Grass'),('kloofendal_48d_partly_cloudy_puresky','Clouds')]:
    path=Path('.cache',item+'.json')
    if not path.exists(): subprocess.run(['curl','-fsSL','-A','TianfuLife Local prototype/0.2','https://api.polyhaven.com/files/'+item,'-o',str(path)],check=True)
    idx=json.loads(path.read_text())
    for channel,fmt,dim in ([('hdri','hdr','2k')] if 'hdri' in idx else [('Diffuse','jpg','1k'),('nor_gl','jpg','1k')]):
        ref=idx[channel][dim][fmt]
        out=dst/(short+('Normal' if channel=='nor_gl' else '')+'.'+fmt)
        if not out.exists() or out.stat().st_size!=ref['size']:
            subprocess.run(['curl','-fsSL','--retry','2','--max-time','40',ref['url'],'-o',str(out)],check=True)
        assert hashlib.md5(out.read_bytes()).hexdigest()==ref['md5']
        print(out,ref['size'],flush=True)
