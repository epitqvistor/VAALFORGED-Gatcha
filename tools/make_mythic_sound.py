"""Makes pact_mythic.ogg from nothing: old bells struck as the light reaches each of three Seals (0.65, 1.15 and 1.65 s), and a deep toll."""
import sys, wave, subprocess, numpy as np
R=44100; N=int(R*5.2); t=np.arange(N)/R; q=np.random.default_rng(5); out=np.zeros((N,2))
def band(x,lo,hi):
    f=np.fft.rfftfreq(len(x),1/R); return np.fft.irfft(np.fft.rfft(x)*np.exp(-(np.log(np.maximum(f,1)/np.sqrt(lo*hi))/np.log(hi/lo)*1.7)**4),len(x))
def put(x,at,pan,gain):
    i=int(at*R); n=min(len(x),N-i); out[i:i+n,0]+=x[:n]*gain*np.cos((pan+1)*np.pi/4); out[i:i+n,1]+=x[:n]*gain*np.sin((pan+1)*np.pi/4)
def bell(f,last,dark):   # partials of a cast bell, each a beating pair, with a soft clapper
    x=np.zeros(int(last*R)); s=np.arange(len(x))/R
    for r,a,d in((.5,.8,1.),(1,1,.75),(1.183,.7,.6),(1.506,.45,.5),(2,.62,.42),(2.514,.3,.3),(2.662,.25,.27),(3.011,.2,.22),(4.166,.13,.14),(5.433,.07,.1),(6.796,.04,.07)):
        for w in(1-.0011,1+.0013): x+=a*r**-dark*np.exp(-s/(last*.32*d))*np.sin(2*np.pi*f*r*w*s+q.uniform(0,6.28))
    hit=band(q.normal(0,1,len(x)),700,2600)*np.exp(-s/.018)*1.1; return (x+hit)*(1-np.exp(-s/.0035))*np.minimum(1,(last-s)/.2)
for at,f,pan,g in((.65,146.8,-.45,.20),(1.15,174.6,.45,.22),(1.65,220.,0,.24)): put(bell(f,3.2,.55),at,pan,g)
put(bell(73.4,3.5,.8),1.65,0,.42)
s=np.arange(int(1.6*R))/R; put(np.sin(2*np.pi*(38*s+9*(1-np.exp(-s*14))/1.))*np.exp(-s/.38)*(1-np.exp(-s/.006)),1.65,0,.62)   # felt more than heard
for ch in(0,1):   # the light running from one to the next: breath and grains of metal, never a tone
    n=q.normal(0,1,N); run=np.clip(t/.5,0,1)*np.exp(-np.maximum(t-1.6,0)/.5); pulse=.55+.45*np.cos((t-.65)*4*np.pi)**2
    out[:,ch]+=band(n,900,3200)*run*pulse*.045+band(q.normal(0,1,N),160,420)*run*.10
for _ in range(150):
    at=.15+q.beta(2,2.4)*2.6; m=int(.12*R); g=np.arange(m)/R; f=q.uniform(2100,5200); put((np.sin(2*np.pi*f*g)+.5*np.sin(2*np.pi*f*1.47*g))*np.exp(-g/q.uniform(.012,.035))*(1-np.exp(-g/.0008)),at,q.uniform(-.9,.9),.012*q.uniform(.3,1))
M=int(2.4*R); k=np.arange(M)/R; wet=np.zeros((N+M,2))   # a stone hall
for ch in(0,1):
    ir=band(q.normal(0,1,M),180,2400)*np.exp(-k/.55)*(k>.018); ir/=np.sqrt((ir**2).sum()); L=1<<int(np.ceil(np.log2(N+M))); wet[:,ch]=np.fft.irfft(np.fft.rfft(out[:,ch],L)*np.fft.rfft(ir,L),L)[:N+M]
o=out+.34*wet[:N]; o=np.tanh(o/np.abs(o).max()*1.25)/np.tanh(1.25)*.72; o*=np.minimum(1,(t[-1]-t)/.6)[:,None]
w=wave.open(sys.argv[1]+".wav","wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((o*32767).astype("<i2").tobytes()); w.close()
subprocess.run(["ffmpeg","-y","-v","error","-i",sys.argv[1]+".wav","-c:a","libvorbis","-q:a","5","-map_metadata","-1",sys.argv[2]],check=True)
