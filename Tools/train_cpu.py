"""Small CPU 3DGS reference trainer. Learn SH0, opacity and isotropic log-scale with fixed SfM-aligned centers."""
import argparse
import json
from pathlib import Path
import numpy as np
import pycolmap
from PIL import Image

parser = argparse.ArgumentParser()
parser.add_argument('root', type=Path)
parser.add_argument('--epochs', type=int, default=5)
parser.add_argument('--scale',type=float,default=.20,help='metres per SfM unit')
args = parser.parse_args()
root = args.root
model = root/'sparse/0'
rec = pycolmap.Reconstruction(str(model if model.exists() else root/'sparse'))
if len(rec.points3D) < 10 or rec.num_reg_images() < 3 or args.scale<=0 or args.epochs<1:
    raise ValueError('Need registered views, positive scale and at least one epoch')
cams = sorted(rec.images.values(), key=lambda c:c.name)
ref = cams[len(cams)//2].cam_from_world()
W, H = 216, 150
P = np.array([p.xyz for p in rec.points3D.values() if p.error < 2])
views = []
for c in cams:
    assert c.camera.model.name in ('PINHOLE','SIMPLE_PINHOLE'), 'Undistort photographs before training'
    k = np.diag([W/c.camera.width,H/c.camera.height,1]) @ c.camera.calibration_matrix()
    pose = c.cam_from_world()
    photo = Image.open(root/'images'/c.name).convert('RGB').resize((W,H),Image.Resampling.LANCZOS)
    views.append((pose,k,np.asarray(photo).reshape(-1,3)/255.))

def seed(view):
    pose,k,img = view
    q = (pose*P) @ k.T
    q = q[q[:,2]>0]
    xy = q[:,:2]/q[:,2:]
    yy,xx = np.mgrid[1:H:2,1:W:2]
    uv = np.stack((xx.ravel(),yy.ravel()),1)
    depths = []
    for chunk in np.array_split(uv,60):
        dist = ((chunk[:,None,:]+.5-xy)**2).sum(2)
        near = np.argpartition(dist,5,axis=1)[:,:5]
        depths.extend(np.median(q[near,2],axis=1))
    z = np.array(depths).clip(*np.percentile(q[:,2],[3,97]))
    xyz = (np.c_[uv+.5,np.ones(len(z))]*z[:,None]) @ np.linalg.inv(k).T
    return np.c_[pose.inverse()*xyz,img[yy.ravel()*W+xx.ravel()],1.30*z/k[0,0]]

seeds = np.concatenate([seed(views[i]) for i in sorted({len(views)//5,len(views)//2,4*len(views)//5})])
xyz, rgb, radius = seeds[:,:3], seeds[:,3:6], seeds[:,6]
n = len(xyz)
print('Gaussians',n,flush=True)

# Cache sorted fragments for bounded scale changes. Alpha compositing is front-to-back.
def project(view):
    pose,k,target = view
    q = (pose*xyz) @ k.T
    ids = np.where(q[:,2]>.1)[0]
    centers = q[ids,:2]/q[ids,2:]
    dy,dx = np.mgrid[-3:4,-3:4]
    u,v = (np.floor(centers).astype(int)[:,None,:] + np.stack((dx.ravel(),dy.ravel()),1)).transpose(2,0,1)
    valid = (u>=0)&(u<W)&(v>=0)&(v<H)
    j = ids[np.nonzero(valid)[0]]
    u,v = u[valid],v[valid]
    d2 = ((u+.5)*q[j,2]-q[j,0])**2 + ((v+.5)*q[j,2]-q[j,1])**2
    d2 /= (k[0,0]*radius[j])**2
    idx = np.where(d2<12)[0]
    pixel = u+W*v
    order = idx[np.lexsort((q[j[idx],2],pixel[idx]))]
    pix = pixel[order]
    start = np.r_[0,np.where(np.diff(pix)!=0)[0]+1]
    return j[order].astype('i'),pix.astype('i'),start,np.diff(np.r_[start,len(pix)]),d2[order].astype('f'),target

def prefix(x,start,count):
    # Exclusive prefix per pixel. Use double precision to avoid cumulative drift.
    s = np.cumsum(x,dtype='d')-x
    return s-np.repeat(s[start],count)

def forward(cache,train):
    j,pix,start,count,d2,target = cache
    dist = d2*np.exp(-2*param[j,4])
    kernel = np.exp(-.5*dist)
    alpha = param[j,3]*kernel
    trans = np.exp(prefix(np.log1p(-alpha),start,count))
    weight = alpha*trans
    image = np.zeros_like(target)
    for a in range(3):
        image[:,a] = np.bincount(pix,weight*param[j,a],minlength=W*H)
    diff = image-target
    if not train:
        return image, float(np.mean(diff**2))
    grad = np.zeros_like(param)
    da = np.zeros_like(alpha,dtype='d')
    for a in range(3):
        value = param[j,a]
        contrib = weight*value
        behind = image[pix,a]-prefix(contrib,start,count)-contrib
        da += diff[pix,a]*(trans*value-behind/(1-alpha))
        grad[:,a] = np.bincount(j,weight*diff[pix,a],minlength=n)
    grad[:,3] = np.bincount(j,da*kernel,minlength=n)
    grad[:,4] = np.bincount(j,da*alpha*dist,minlength=n)
    return grad

cache = [project(v) for v in views]
param = np.c_[rgb,np.full(n,.62),np.zeros(n)]
def evaluate():
    results = [forward(c,False) for c in cache]
    return float(np.mean([r[1] for r in results]))
before = evaluate()
print('Initial MSE',before,flush=True)
m = v = 0
rng = np.random.default_rng(42)
step = 0
for epoch in range(args.epochs):
    for i in rng.permutation(len(cache)):
        step += 1
        g = forward(cache[i],True)
        m,v = .9*m+.1*g,.999*v+.001*g*g
        param -= .028*(1-.75*epoch/args.epochs)*m/(1-.9**step)/(np.sqrt(v/(1-.999**step))+1e-8)
        param = param.clip([0,0,0,.03,-.55],[1,1,1,.97,.38])
    print('Epoch',epoch+1,flush=True)
after = evaluate()
preview = forward(cache[len(views)//2],False)[0]
Image.fromarray(np.uint8(preview.reshape(H,W,3)*255)).save(root/'preview.png')
# COLMAP camera frame, x right, y down, z forward. SH degree 0.
fields = 'x y z nx ny nz f_dc_0 f_dc_1 f_dc_2 opacity scale_0 scale_1 scale_2 rot_0 rot_1 rot_2 rot_3'.split()
data = np.c_[(ref*xyz)*args.scale,np.zeros_like(xyz),(param[:,:3]-.5)/.28209479177,
             np.log(param[:,3]/(1-param[:,3])),np.tile(np.log(radius*args.scale)+param[:,4],(3,1)).T,
             np.ones(n),np.zeros_like(xyz)]
assert np.isfinite(data).all()
with (root/'trained.ply').open('wb') as f:
    f.write(('ply\nformat binary_little_endian 1.0\nelement vertex %d\n'%n+
             ''.join('property float '+s+'\n' for s in fields)+'end_header\n').encode())
    data.astype('<f4').tofile(f)
metrics = dict(views=len(views),points=rec.num_points3D(),reprojection_px=rec.compute_mean_reprojection_error(),
               gaussians=n,steps=step,initial_train_mse=before,final_train_mse=after,metres_per_unit=args.scale,
               reference=cams[len(cams)//2].name)
print(metrics)
(root/'metrics.json').write_text(json.dumps(metrics,indent=2))

