"""Bake seamless fruit skins, stems and leaves into one HDRP atlas (bottom to top)."""
from pathlib import Path
from uuid import uuid5, NAMESPACE_URL
import numpy as np
from PIL import Image

out = Path('Project/Assets/Resources/Surfaces')
rng = np.random.default_rng(7581)
h, w = 320, 1024
y, x = np.mgrid[0:h, 0:w]
u, v = x/w, y/h


def noise(cols, rows):
    """Wrap in longitude, with smooth interpolation across cell boundaries."""
    a = rng.normal(size=(rows+1, cols))
    i, j = (v*rows).astype(int), (u*cols).astype(int)
    def smooth(t):
        return t*t*(3-2*t)
    s, t = smooth(u*cols-j), smooth(v*rows-i)
    def row(k):
        return a[k,j]*(1-s)+a[k,(j+1)%cols]*s
    return row(i)*(1-t)+row(i+1)*t


def save(name, pixels, preset):
    path = out / ('Xiaoman'+name+'.png')
    meta = path.with_suffix('.png.meta')
    if not meta.exists():
        lines = (out / (preset+'.png.meta')).read_text().splitlines()
        lines[1] = 'guid: '+uuid5(NAMESPACE_URL, str(path)).hex
        meta.write_text('\n'.join(lines)+'\n')
    Image.fromarray(np.clip(pixels[::-1],0,255).astype('uint8')).save(path)


def bake():
    albedo = np.zeros((1024, w, 3))
    mask = np.zeros((1024, w, 4))
    mask[:,:,1] = 255
    mask[:,:,3] = 70
    height = np.zeros((1024, w))
    for k in range(3):
        patch = noise(7, 4)
        dust = rng.normal(size=u.shape)
        pores = noise(330, 145)
        flecks = np.clip((pores-1.30)*1.9, 0, 1)
        if k==0:
            streak = noise(90, 6)+.55*noise(192, 12)
            blush = np.clip(.26+.35*np.cos(2*np.pi*u)+.22*patch+.12*streak,0,1)
            rgb = [197,37,40]+blush[...,None]*[48,82,8]+flecks[...,None]*[52,91,53]
            grain = 4*streak+4*dust+6*patch
        elif k==1:
            rgb = [219,194,71]+patch[...,None]*[14,6,-4]-flecks[...,None]*[95,88,44]
            grain = 5*dust+7*noise(52, 40)
        else:
            rgb = [255,141,25]+patch[...,None]*[2,13,3]-flecks[...,None]*[7,20,6]
            grain = 4*dust+5*pores
        band = slice(k*h,(k+1)*h)
        albedo[band] = (rgb+grain[...,None])*(.70+.30*np.sin(v*np.pi)**.65)[...,None]
        mask[band,:,3] = [135,88,109][k]+12*patch+6*dust-24*flecks
        height[band] = (pores*.35+flecks+noise(170,75)*.28)*[.11,.15,.30][k]
    albedo[960:,:512] = [102,64,32]
    albedo[960:,512:] = [80,128,41]
    albedo[990:996,512:] = [156,178,68]
    dy, dx = np.gradient(height)
    normals = np.stack([-dx,-dy,np.ones_like(dx)],axis=-1)
    normals /= np.linalg.norm(normals,axis=2,keepdims=True)
    save('Fruit',albedo,'Walnut')
    save('Normal',(normals+1)*127.5,'CamphorBarkNormal')
    save('Mask',mask,'LinSkinResponse')


if __name__ == '__main__':
    bake()
