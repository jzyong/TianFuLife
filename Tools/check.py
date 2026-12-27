"""Inspect the Git index, then optionally verify local release artifacts."""
import argparse
from pathlib import Path
import re
import subprocess
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
RES = 'Project/Assets/Resources/'
MAPS = 'BookWalk Campus Lakeside Districts Footprints Parking Rails Roads Urban Hexu Jinjiang GlobalCentre Wanan Market RoadRules Furong Skyline Outskirts WanHomes WanWalks'.split()
DOCS = {'README.md', 'LICENSE', 'NOTICE.md', 'OFL.txt'}


def require(value, message):
    if not value:
        raise SystemExit(message)


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT)


def check_index():
    files = {}
    for line in git('ls-files', '-s', '-z').split(b'\0'):
        if not line:
            continue
        record, name = line.decode().split('\t', 1)
        mode, oid, stage = record.split()
        require(mode in ('100644', '100755') and stage == '0', name)
        files[name] = oid
    essential = DOCS | {RES + m + '.txt' for m in MAPS} | {
        'Project/Assets/Scenes/Chengdu.unity', 'Project/Packages/manifest.json',
        'Project/ProjectSettings/ProjectVersion.txt', 'Project/Packages/packages-lock.json',
        'Project/Assets/Editor/SUVImporter.cs', RES+'RiverSUV.suvmesh', 'Project/Assets/Scripts/Traveler.cs',
        RES+'DriveSans.ttf', RES+'RoadGlyphs.png', RES+'RoadGlyphs.txt',
        RES+'Models/Market.fbx', RES+'Models/Wayfinding.fbx', RES+'Basin.bytes', RES+'Plain.bytes'}
    missing = essential - files.keys()
    require(not missing, f'Missing: {sorted(missing)}')
    unsafe = re.compile(rb'(?i)(?:[\\/]users[\\/][^\\/\s]+[\\/]|/[h]ome/[^/\s]+/|-----[B]EGIN [^\n]*PRIVATE KEY-----|https?://[^/\s:@]+:[^/\s]+@|gh[pousr]_[a-z0-9]{30,}|github_pat_[a-z0-9_]{30,}|AKIA[A-Z0-9]{16})')
    with subprocess.Popen(['git','cat-file','--batch'], cwd=ROOT, stdin=subprocess.PIPE, stdout=subprocess.PIPE) as proc:
        for name, oid in files.items():
            require(name in DOCS | {'.gitignore'} or name.startswith(('Project/Assets/', 'Project/Packages/', 'Project/ProjectSettings/', 'Tools/')) or re.fullmatch(r'Reports/roam/[A-Z]+\.md', name), name)
            require(not re.search(r'(?i)(^|/)(private|\.env|\.cache|builds|library|temp|logs|obj)(/|\.|$)|\.(zip|log|mov|mp4|blend|pem|key|p12|keystore|exe|dll|dmg|psd)(\.meta)?$', name), name)
            if name.startswith('Project/Assets/') and not name.endswith('.meta'):
                require(name+'.meta' in files, 'Missing metadata: '+name)
            if name.lower().endswith(('.fbx','.obj','.glb','.gltf')):
                require(name in essential, 'Review model: '+name)
            proc.stdin.write((oid+'\n').encode())
            proc.stdin.flush()
            size = int(proc.stdout.readline().split()[-1])
            require(size < 50*1024*1024, 'Oversized: '+name)
            blob = proc.stdout.read(size)
            require(proc.stdout.read(1)==b'\n' and not unsafe.search(blob), 'Review content: '+name)
        proc.stdin.close()
    print(f'Index OK ({len(files)} files)')
    return {f for f in files if f.startswith('Reports/roam/')}


def check_logs():
    import verge_check
    suites = {
        'roam': ['AUDIT SUV ready True','AUDIT hardware True','AUDIT lights True',
                 'AUDIT shoeGuide True','AUDIT shoeScout True','ROAM zoom True drag True pin True',
                 'ROAM keep True','ROAM parked True','ROAM turnout True','target True',
                 'ROAM return True','ROAM walk True clear True boarded True','ROAM landmark True','ROAM junior True','ROAM COMPLETE'],
        'driveplus': ['PLUS COMPLETE failures=0'],
        'handling': ['HANDLING reroute True recover True','HANDLING transfer red True green True',
                     'HANDLING WanAn parked True','HANDLING return 17093 out True B1 True',
                     'HANDLING return 17095 out True B1 True','HANDLING COMPLETE'],
        'district': ['DISTRICT walk True return True','DISTRICT COMPLETE']}
    for suite, markers in suites.items():
        log = (ROOT/'Reports/test'/suite/'player.log').read_text()
        require(not re.search(r'Exception:|Shader error|^Error:|^MissingReference', log, re.M), 'Inspect '+suite)
        for marker in markers:
            require(marker in log, suite+' missing '+marker)
        if suite == 'district':
            print(verge_check.validate(log))
        print(suite+' OK')


def check_packages(guides):
    for platform, app in [('Mac','TianfuLife.app/Contents/MacOS/TianfuLife'), ('Windows','TianfuLife.exe')]:
        package = 'TianfuLife-'+platform
        with ZipFile(ROOT/'Builds'/(package+'.zip')) as archive:
            names = set(archive.namelist())
            for f in DOCS | guides | {app} | {'MapData/'+m+'.txt' for m in MAPS}:
                require(package+'/'+f in names, 'Missing '+f)
            for f in names:
                require(not re.search(r'BackUpThisFolder|BurstDebugInformation|\.pdb$|/\.git/', f), f)
            require(archive.testzip() is None, 'Damaged archive '+package)
            print(package+' OK')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--logs', action='store_true')
    parser.add_argument('--packages', action='store_true')
    args = parser.parse_args()
    guides = check_index()
    if args.logs:
        check_logs()
    if args.packages:
        check_packages(guides)
