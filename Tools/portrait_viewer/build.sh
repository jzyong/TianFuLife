#!/bin/bash
set -eu
cd "$(dirname "$0")/../.."
target=Reports/Portrait26
python3 - <<'CAMERAS'
import json
from pathlib import Path
views={}
for n in ('Lin','Xiao'):
    source=json.loads(Path('Private',n+'-view26.json').read_text())
    views[n]={key:source[key] for key in ('matrix','lens')}
Path('Tools/portrait_viewer/cameras.json').write_text(json.dumps(views,indent=2)+'\n')
CAMERAS
export NODE_PATH="$PWD/.cache/xt4-inspect/node_modules"
"$NODE_PATH/.bin/esbuild" Tools/portrait_viewer/viewer.js --bundle --minify --outfile="$target/viewer.js"
cp Tools/portrait_viewer/index.html "$target/"
cp "$NODE_PATH/three/LICENSE" "$target/three-license.txt"
