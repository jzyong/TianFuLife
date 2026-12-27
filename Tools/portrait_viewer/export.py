"""Write local, offline geometry modules for the inspection page. No network fetches."""
from pathlib import Path
import base64,json,struct
import bpy as b
root=Path.cwd()
out=root/'Reports/Portrait26'
temp=root/'.cache/portraits26'
temp.mkdir(exist_ok=True,parents=True)
for name in ('Lin','Xiao'):
    b.ops.wm.open_mainfile(filepath=str(root/'ArtSource'/(name+'Walk.blend')))
    for o in list(b.context.scene.objects):
        if o.type!='MESH' or o.name.startswith('Far'):
            b.data.objects.remove(o,do_unlink=True)
        else:
            o.parent=None;o.modifiers.clear()
    for m in b.data.materials:
        if m.node_tree:
            p=m.node_tree.nodes.get('Principled BSDF')
            if p:
                for slot in ('Normal','Anisotropic','Coat Normal','Roughness'):
                    for link in list(p.inputs[slot].links):m.node_tree.links.remove(link)
                if m.name.endswith('dermis'):
                    for link in list(p.inputs['Base Color'].links):m.node_tree.links.remove(link)
                p.inputs['Anisotropic'].default_value=0.
    path=temp/(name+'.glb')
    b.ops.export_scene.gltf(filepath=str(path),export_format='GLB',export_skins=False,export_animations=False,
        export_yup=True,export_morph=True,export_texcoords=True,export_extras=False,export_lights=False,export_cameras=False)
    data=path.read_bytes()
    assert b'.jpg' not in data and b'Private/' not in data and b'LookLeft' in data and b'Blink' in data
    size,kind=struct.unpack_from('<I4s',data,12)
    assert kind==b'JSON'
    images=json.loads(data[20:20+size])['images']
    expected={name+'Face','PortraitIris','PortraitEar','PortraitRoots'}
    if name=='Xiao':expected.add('JerseyPrint')
    assert expected<={im['name'] for im in images}
    assert all('bufferView' in im and 'uri' not in im for im in images)
    (out/(name+'.js')).write_bytes(b'window.loadCast("'+name.encode()+b'","'+base64.b64encode(data)+b'");')
