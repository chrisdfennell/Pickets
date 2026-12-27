"""Draws the track of the file that got out: masks (trail*.webp) and the pressed grass they show (pressed-*.webp),
made from track-straight-*.webp. Run it from anywhere: python art/yard/trail.py (needs numpy and Pillow)."""
from pathlib import Path
import numpy as np
from PIL import Image,ImageFilter
Y=str(Path(__file__).resolve().parents[2]/'site'/'yard')+'/'
rng=np.random.default_rng(11)
def noise1(n,step):
    k=rng.uniform(-1,1,n//step+4);x=np.arange(n)/step;i=x.astype(int);f=x-i;f=f*f*(3-2*f);return k[i]*(1-f)+k[i+1]*f
def noise2(h,w,s):
    a=Image.fromarray((rng.random((h//s+2,w//s+2))*255).astype('uint8')).resize((w,h),Image.BICUBIC);return np.asarray(a)/127.5-1
def spline(P):
    P=np.array(P,float);P=np.vstack([2*P[0]-P[1],P,2*P[-1]-P[-2]]);out=[]
    for i in range(1,len(P)-2):
        a,b,c,d=P[i-1:i+3];n=max(8,int(np.hypot(*(c-b)[:2])/STEP))
        t=np.linspace(0,1,n,endpoint=False)[:,None]
        q=.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t**2+(-a+3*b-3*c+d)*t**3)
        q[:,2]=np.clip(b[2]+(c[2]-b[2])*(t[:,0]**2*(3-2*t[:,0])),0,1);out.append(q)
    return np.vstack(out)
def mask(name,P,w,h,scale,width,ends=False):
    """points (x,y,strength) in units; w,h units; scale px per unit; width of the track in units"""
    global STEP;STEP=.8/scale
    S=spline(P);n=len(S);W,H=round(w*scale),round(h*scale)
    r=np.clip(.8+.2*noise1(n,int(9*width/STEP/ (1 if scale>3 else 1)/3)+1)+.08*noise1(n,int(width/STEP)+1),.6,1)
    if ends: e=np.minimum(1,np.minimum(np.arange(n),np.arange(n)[::-1])*STEP/(1.2*width)); r=r*e+.8*(1-e)
    r=r*width/2*scale;d=np.full((H,W),9.);st=np.zeros((H,W));R=int(width*scale)+2
    for (x,y,s),q in zip(S,r):
        x*=scale;y*=scale;x0,x1=max(0,int(x)-R),min(W,int(x)+R);y0,y1=max(0,int(y)-R),min(H,int(y)+R)
        if x0>=x1 or y0>=y1:continue
        yy,xx=np.mgrid[y0:y1,x0:x1];k=np.hypot(xx+.5-x,yy+.5-y)/q;D=d[y0:y1,x0:x1];m=k<D;D[m]=k[m];st[y0:y1,x0:x1][m]=s
    g=max(2,int(width*scale/7));d+=.30*noise2(H,W,g)+.2*noise2(H,W,g*4)
    a=np.clip((1.12-d)/.62,0,1);a=a*a*(3-2*a)*st*(.86+.14*noise2(H,W,g*5))
    im=np.zeros((H,W,4),'uint8');im[...,3]=np.clip(a*255,0,255)
    im=Image.fromarray(im);im.putalpha(im.getchannel('A').filter(ImageFilter.GaussianBlur(.7)));im.save(Y+name+'.webp',quality=40,alpha_quality=60,method=6);import os;print(name,W,H,os.path.getsize(Y+name+'.webp'));return im
D=[(31.8,44,1),(30,48,.9),(33.6,56,.8),(28,70,.8),(34,86,.8),(29.4,100,.75),(33.4,110,.8),(31.5,119,1),(27.5,131,.9),(34,142,.6),(43,152,.35),(47,162,.25),(52,172,.65),(56,181,.85),(52.8,192,.75),(57,204,.4),(56,216,.4),(57,232,.5),(50,241,.8),(36,246.5,.75),(21,250,.5),(11.5,259,.75),(7.5,273,.85),(11,288,.5),(8,303,.12),(5.5,318,0),(9,332,.45),(11,346,.8),(6.5,361,.75),(10.5,377,.45),(12,392,.4),(6.5,408,.75),(9.8,428,1),(15,439,1),(28,446.5,.75),(43,444,.3),(57,444.5,.3),(70,451,.75),(76,462,.7),(74,484,.5),(79,498,.75),(74,510,.8),(67,519,.4),(76,535,.4),(85,554,.65),(79,566,.75),(76,590,.4),(80,614,.8),(86,628,.55),(78.5,642,.25),(83.5,655,.7),(78,667,.75),(76,690,.4),(75,705,.7),(80.5,715,.6),(78,730,.3)]
mask('trail',[(x,y-38,s) for x,y,s in D],100,692,6,2.7)
mask('trail-home',[(12,0,.9),(9.6,3,.9),(14,8,.8),(11,14,.9),(13,20,.9)],24,20,14,2.7)
# phone: down one side (56 px wide), and the two halves of the way across (195 x 150 px)
mask('trail-side',[(26,-20,.8),(26,0,.8),(27,40,.85),(39,150,.75),(16,290,.6),(33,400,.15),(35,480,.1),(17,590,.6),(36,730,.85),(25,850,.8),(26,900,.8),(26,920,.8)],56,900,1.5,17,True)
mask('trail-out',[(169,-20,.8),(169,0,.8),(168,18,.8),(146,54,.85),(92,69,.7),(40,63,.4),(0,68,.12),(-30,72,0)],195,150,2,17)
mask('trail-in',[(225,66,0),(195,68,.12),(150,78,.35),(98,72,.7),(48,84,.85),(27,124,.8),(26,150,.8),(26,170,.8)],195,150,2,17)
mask('trail-pen',[(169,-20,.8),(169,0,.8),(166,30,.85),(130,70,.85),(80,78,.8),(20,84,.6)],195,150,2,17)
# the pressed grass itself, a small tile
for t in('day','dusk'):
    s=np.asarray(Image.open(Path(__file__).with_name(f'track-straight-{t}.webp')).convert('RGB')).astype(float)[:,280:360];h,w=640,480;o=np.zeros((h,w,3));wt=np.zeros((h,w,1));p=np.clip(np.minimum(np.arange(80),np.arange(80)[::-1])/14+.02,0,1)[None,:,None]
    for i in range(8):
        k=np.roll(s if i%2 else s[:,::-1],int(rng.integers(640)),0)
        for c in range(80):o[:,(i*60+c)%w]+=k[:,c]*p[:,c];wt[:,(i*60+c)%w]+=p[:,c]
    o/=wt;g=np.asarray(Image.open(Y+f'ground-{t}-1440.webp').convert('RGB')).astype(float);L=np.percentile(g.mean(2).reshape(-1,1),50);gm=np.median(g.reshape(-1,3),0);print(t,'track',o.mean((0,1)),'ground',gm)
    lum=o.mean(2,keepdims=True)/o.mean();target=(np.array([124,144,64.]) if t=='day' else gm*np.array([1.7,1.55,1.6])+4)
    o=np.clip(target*(1+(lum-1)*.72),0,255).astype('uint8')
    Image.fromarray(o).resize((360,480),1).save(Y+f'pressed-{t}.webp',quality=55,method=6)
