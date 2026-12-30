"""Stone by numbers for the Road of Seven Faces. All our own: reads no picture and no model."""
import numpy as np, math
F=np.float32
def tab(seed,*n): return np.random.default_rng(seed).random(n).astype(F)
def vn(x,y,seed):      # gradient noise, about -1..1
    a=tab(seed,256,256)*2*np.pi; gx,gy=np.cos(a),np.sin(a); i=np.floor(x).astype(int); j=np.floor(y).astype(int); u=(x-i).astype(F); v=(y-j).astype(F); w=lambda t:t*t*t*(t*(t*6-15)+10)
    c=lambda p,q:gx[(i+p)&255,(j+q)&255]*(u-p)+gy[(i+p)&255,(j+q)&255]*(v-q); U,W=w(u),w(v); return ((c(0,0)*(1-U)+c(1,0)*U)*(1-W)+(c(0,1)*(1-U)+c(1,1)*U)*W)*1.5
def fbm(x,y,seed,o=5,g=.5,ridge=False):
    r=0; a=1.; s=0
    for k in range(o): n=vn(x*2**k+k*17.3,y*2**k+k*9.1,seed+k); r=r+a*((1-2*np.abs(n)) if ridge else n); s+=a; a*=g
    return r/s
def st(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def blocks(x,y,rowh,lenm,seed,jit=.32,vary=.35):
    """courses of blocks: number of course and block, distance to the nearest joint, place within the block (-1..1)"""
    g=np.random.default_rng(seed); n=int((y.max()-y.min())/rowh)+6; H=np.cumsum(rowh*g.uniform(1-vary,1+vary,n)); H=np.r_[0,H]+y.min()-rowh; r=np.clip(np.searchsorted(H,y.ravel()).reshape(y.shape)-1,0,n-1); lo,hi=H[r],H[r+1]
    L=(lenm*g.uniform(.72,1.35,n))[r]; u=x/L+g.uniform(0,50,n)[r]+500; J=tab(seed+1,64,512)*2*jit-jit; i=np.floor(u).astype(int); bd=lambda k:k+J[r&63,k&511]; i=np.where(u<bd(i),i-1,i); i=np.where(u>=bd(i+1),i+1,i); a,b=bd(i),bd(i+1)
    dx=np.minimum(u-a,b-u)*L; dy=np.minimum(y-lo,hi-y); return r,i,dx.astype(F),dy.astype(F),(2*(u-a)/(b-a)-1).astype(F),(2*(y-lo)/(hi-lo)-1).astype(F)
def rnd(seed,r,i): return tab(seed,64,512)[r&63,i&511]
def cells(x,y,seed):      # voronoi: distance to the edge, number
    i=np.floor(x).astype(int); j=np.floor(y).astype(int); A,B=tab(seed,256,256),tab(seed+1,256,256); d1=np.full(x.shape,9.,F); d2=d1.copy(); idn=np.zeros(x.shape,F); C=tab(seed+2,256,256)
    for p in(-1,0,1):
        for q in(-1,0,1):
            a,b=(i+p)&255,(j+q)&255; d=np.hypot(i+p+A[a,b]-x,j+q+B[a,b]-y).astype(F); n=d<d1; d2=np.where(n,d1,np.minimum(d2,d)); idn=np.where(n,C[a,b],idn); d1=np.where(n,d,d1)
    return d2-d1,idn
def blur(h,r):
    for ax in(0,1):
        n=h.shape[ax]; c=np.cumsum(np.concatenate([np.zeros_like(np.take(h,[0],ax)),h],ax),ax,dtype=np.float64); a=np.clip(np.arange(n)-r,0,n); b=np.clip(np.arange(n)+r+1,0,n); sh=[1,1]; sh[ax]=-1; h=((np.take(c,b,ax)-np.take(c,a,ax))/(b-a).reshape(sh)).astype(F)
    return h
# ---- the giant's face; head space in metres of a head 2 high, -y towards the road
A3=lambda *a:np.array(a,F)
def ell(p,c,r): q=p-A3(*c); r=A3(*r); a=np.linalg.norm(q/r,axis=1); b=np.linalg.norm(q/(r*r),axis=1)+1e-9; return a*(a-1)/b
def cap(p,a,b,ra,rb): a=A3(*a); d=A3(*b)-a; t=np.clip(((p-a)@d)/float(d@d),0,1); return np.linalg.norm(p-a-t[:,None]*d,axis=1)-(ra+(rb-ra)*t)
def un(a,b,k): h=np.clip(k-np.abs(a-b),0,None)/k; return np.minimum(a,b)-h*h*k*.25
def sub(a,b,k): return -un(-a,b,k)
def giant(p):
    """a stern sleeper under a cowl: deep carving, meant to be read from far above"""
    s=p.copy(); s[:,0]=np.abs(p[:,0])
    d=ell(p,(0,.10,.20),(.60,.60,.80)); d=un(d,ell(p,(0,-.02,-.42),(.43,.52,.56)),.24); d=un(d,ell(s,(.36,-.30,-.05),(.20,.20,.13)),.16); d=un(d,ell(p,(0,-.46,-.83),(.17,.18,.15)),.18); d=un(d,cap(s,(.50,-.02,-.12),(.28,-.24,-.74),.10,.10),.16)
    d=sub(d,ell(s,(.40,-.60,-.36),(.13,.20,.24)),.18)                                                # sunken cheeks
    d=un(d,cap(s,(.07,-.60,.255),(.30,-.56,.315),.050,.046),.15); d=un(d,cap(s,(.30,-.56,.315),(.52,-.34,.20),.046,.03),.14)      # heavy brows
    d=sub(d,ell(s,(.265,-.68,.105),(.185,.25,.115)),.05)
    d=un(d,ell(s,(.265,-.375,.075),(.150,.135,.105)),.018)                                           # the ball under closed lids
    d=sub(d,cap(s,(.125,-.545,.045),(.265,-.545,.005),.018,.022),.010); d=sub(d,cap(s,(.265,-.545,.005),(.405,-.480,.045),.022,.014),.010)     # the slit
    d=sub(d,cap(s,(.14,-.53,.150),(.38,-.48,.155),.012,.010),.022); d=un(d,cap(s,(.16,-.475,-.085),(.36,-.43,-.075),.030,.022),.05)      # fold of the lid, bag under it
    d=un(d,cap(p,(0,-.58,.24),(0,-.82,-.15),.052,.074),.060); d=un(d,ell(p,(0,-.80,-.185),(.080,.085,.070)),.04); d=un(d,ell(s,(.105,-.69,-.205),(.062,.095,.062)),.030); d=sub(d,ell(s,(.058,-.76,-.262),(.036,.07,.028)),.02)
    d=un(d,ell(p,(0,-.46,-.50),(.24,.19,.17)),.10); d=sub(d,cap(s,(.165,-.70,-.20),(.29,-.60,-.50),.022,.020),.06); d=sub(d,cap(p,(0,-.72,-.29),(0,-.70,-.39),.018,.026),.04)
    d=un(d,cap(s,(.03,-.685,-.425),(.185,-.590,-.490),.038,.016),.050); d=un(d,cap(s,(0,-.665,-.580),(.15,-.590,-.545),.050,.024),.050); d=sub(d,ell(p,(0,-.66,-.503),(.175,.16,.030)),.014); d=sub(d,ell(p,(0,-.66,-.675),(.12,.07,.035)),.05)
    d=sub(d,cap(s,(.045,-.66,.33),(.075,-.63,.42),.012,.008),.03); d=sub(d,cap(s,(.30,-.52,.47),(0,-.55,.43),.011,.014),.03); d=sub(d,cap(s,(.30,-.45,.60),(0,-.50,.57),.011,.014),.03)
    # the cowl: cloth in heavy carved folds round the face
    a=np.arctan2(p[:,0]*1.25,p[:,2]-.02); r=np.hypot(p[:,0]*1.25,(p[:,2]-.02)*.90); w=.018*np.sin(a*7+1.1)+.010*np.sin(a*13)
    for k,(R,y,q) in enumerate(((.80,-.36,.085),(.925,-.25,.075),(1.045,-.13,.070))): d=un(d,(np.hypot(r-R-w*(1+k*.6),(p[:,1]-y)*.8)-q)*.72,.022)
    return d
def relief(x,z,n=46):      # how far the face stands out (towards -y), nan beside it
    p=np.stack([x.ravel(),np.full(x.size,-1.2,F),z.ravel()],1).astype(F); live=np.arange(len(p)); out=np.zeros(len(p),bool)
    for _ in range(n):
        d=giant(p[live]); p[live,1]+=np.clip(d*.85,-.01,.2); k=(d>1.5e-3)&(p[live,1]<.35); live=live[k]
        if len(live)==0: break
    r=-p[:,1]; r[p[:,1]>.10]=-.35; return r.reshape(x.shape)
def poly_d(x,z,G):
    d=np.full(x.shape,9.,F); r=np.zeros(x.shape,bool)
    for a,b in zip(G,np.roll(G,-1,0)):
        e=b-a; t=np.clip(((x-a[0])*e[0]+(z-a[1])*e[1])/(e@e),0,1); d=np.minimum(d,np.hypot(x-a[0]-t*e[0],z-a[1]-t*e[1])); r^=((a[1]>z)!=(b[1]>z))&(x<(b[0]-a[0])*(z-a[1])/(b[1]-a[1]+1e-12)+a[0])
    return np.where(r,-d,d)
