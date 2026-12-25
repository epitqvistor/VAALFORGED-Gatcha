"""Makes cube_omen.ogg from nothing, in time with the window: the sign of iron cracks, whispers are drawn in, the veil tears along the cube with a rip of cloth
and a low choir, and closes again. usage: make_omen_sound.py <work name> <out.ogg>"""
import sys, wave, subprocess, numpy as np
R=44100; N=int(R*3.6); t=np.arange(N)/R; q=np.random.default_rng(41); out=np.zeros((N,2)); TAU=2*np.pi
sm=lambda a,b,x:(lambda k:k*k*(3-2*k))(np.clip((x-a)/(b-a),0,1))
def band(x,lo,hi):
    f=np.fft.rfftfreq(len(x),1/R); return np.fft.irfft(np.fft.rfft(x)*np.exp(-(np.log(np.maximum(f,1)/np.sqrt(lo*hi))/np.log(hi/lo)*1.7)**4),len(x))
def noise(lo,hi): x=band(q.normal(0,1,N),lo,hi); return x/x.std()
def put(x,pan=0.,g=1.): out[:,0]+=x*g*np.sqrt(.5-.5*pan); out[:,1]+=x*g*np.sqrt(.5+.5*pan)
def stone(at,g,pan,size=1.):                                    # a block struck: dull modes that do not ring, grit, a thump
    s=np.maximum(t-at,0); on=(t>=at)*(1-np.exp(-s/.0011)); x=np.zeros(N)
    for f,a,d in((168,.9,.085),(271,.6,.060),(433,.42,.042),(702,.28,.028),(1180,.16,.017),(2050,.08,.010)): x+=a*np.sin(TAU*f/size*q.uniform(.94,1.06)*s+q.uniform(0,6))*np.exp(-s/(d*size))
    x+=.32*band(q.normal(0,1,N),350,2600)/.25*np.exp(-s/(.018*size))*.5; put(x*on,pan,g)
def boom(at,g,f0,f1,d):
    s=np.maximum(t-at,0); ph=TAU*(f1*s+(f0-f1)*.06*(1-np.exp(-s/.06))); put(np.sin(ph)*np.exp(-s/d)*(t>=at)*(1-np.exp(-s/.004)),0,g); put(noise(45,260)*np.exp(-s/(d*.7))*(t>=at)*(1-np.exp(-s/.006)),0,g*.35)
T1=.30                                                                                                      # the tear begins; the sign breaks at 0
stone(0,.42,-.1,1.25); boom(0,.40,120,46,.34)
for f,a,d in((311,.30,.50),(497,.24,.42),(823,.17,.30),(1307,.10,.20),(1960,.06,.12)): put(np.sin(TAU*f*t+a)*np.exp(-t/d)*(1-np.exp(-t/.002)),.1,a*.26)      # struck iron, dull
crack=(q.random(N)<90/R*np.exp(-t/.16))*q.uniform(.3,1,N); put(band(np.convolve(crack,np.exp(-np.arange(300)/45),'same')[:N],700,4200),0,.55)
suck=sm(0,T1,t)**2*sm(T1+.04,T1-.01,t); put(noise(500,2600)*suck,0,.13)
s=np.maximum(t-T1,0); rip=(t>=T1)*(1-np.exp(-s/.01))*np.exp(-s/.20); grain=.35+.65*(np.sin(TAU*(46*s-30*s*s))>0)*np.clip(q.normal(.8,.3,N),0,2)
for p in(-1,1): put(noise(420,3300)*rip*band(grain-grain.mean(),1,900)/.3+0*t,p*.8,.075)                      # the rip
boom(T1+.04,.60,88,31,.75); put(noise(70,420)*(t>=T1)*np.exp(-s/.8)*(1-np.exp(-s/.05)),0,.13)
hold=sm(T1,T1+.35,t)*sm(2.55,1.45,t)                                                                        # what is behind: a choir without words, uneasy
for f,p,g in((73.4,0,.10),(110,-.5,.075),(116.5,.5,.055),(146.8,-.3,.055),(220,.6,.032),(233.1,-.6,.022)):
    w=sum(np.sin(TAU*f*k*(1+c)*t+2.2*np.sin(TAU*(4.7+.3*k)*t+k)*.05*k+q.uniform(0,6))/k**1.5 for k in range(1,9) for c in(-.0035,.0,.0041)); put(band(w,60,1500)*hold,p,g*.55)
put(noise(1400,4200)*hold*(.5+.5*np.sin(TAU*6.1*t+2*np.sin(TAU*1.3*t)))**3,.5,.020); put(noise(1100,3600)*hold*(.5+.5*np.sin(TAU*5.3*t+1.4))**3,-.5,.020)      # whispers
s=np.maximum(t-2.0,0); put(noise(160,1300)*sm(1.62,2.04,t)**2*sm(2.10,2.02,t),0,.10); boom(2.04,.30,70,34,.30)                # it closes
M=int(1.9*R); k=np.arange(M)/R; L=1<<int(np.ceil(np.log2(N+M)))
for ch in(0,1):                                                                                             # a wide place of stone
    ir=band(q.normal(0,1,M),110,2400)*np.exp(-k/.42)*(k>.018); ir/=np.sqrt((ir**2).sum()); out[:,ch]+=.30*np.fft.irfft(np.fft.rfft(out[:,ch],L)*np.fft.rfft(ir,L),L)[:N]
out=np.tanh(out/np.abs(out).max()*1.5)/np.tanh(1.5)*.82*sm(3.6,2.6,t)[:,None]
w=wave.open(sys.argv[1]+".wav","wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((out*32767).astype("<i2").tobytes()); w.close()
subprocess.run(["ffmpeg","-y","-v","error","-i",sys.argv[1]+".wav","-c:a","libvorbis","-q:a","6","-map_metadata","-1",sys.argv[2]],check=True)
