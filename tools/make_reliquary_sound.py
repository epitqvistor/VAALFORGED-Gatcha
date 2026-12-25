"""Makes reliquary_emerge.ogg from nothing, in time with the model's emerge clip: a spark flies in, stone breaks and hums under a turning cage, everything
is drawn in, air rushes up, eight blocks of stone close. usage: make_reliquary_sound.py <work name> <out.ogg>"""
import sys, wave, subprocess, numpy as np
R=44100; N=int(R*6.2); t=np.arange(N)/R; q=np.random.default_rng(23); out=np.zeros((N,2)); TAU=2*np.pi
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
T0,T1,T2=.34,2.02,2.92
put(noise(500,2600)*sm(0,.30,t)**2*sm(T0+.05,T0-.02,t),-.3,.10); put(noise(1800,6500)*sm(.05,.32,t)**3*sm(T0+.05,T0-.01,t),.1,.035)      # the spark
boom(T0,.62,120,46,.42); stone(T0,.55,0,1.5)
for i in range(26): a=T0+.02+q.exponential(.16); stone(a,.13*np.exp(-(a-T0)*2.2)*q.uniform(.4,1),q.uniform(-.8,.8),q.uniform(.42,.8))        # splinters
turn=sm(T0+.05,T0+.5,t)*sm(T1+.03,T1-.05,t); rise=sm(T0+.3,T1,t)
wob=.62+.38*np.sin(TAU*(1.5*t+.55*np.maximum(t-T0,0)**2)); put(noise(70,330)*turn*wob*(.5+.6*rise),-.1,.16); put(noise(260,1100)*turn*wob**2*(.25+.9*rise),.2,.070)      # the cage grinds round, faster and faster
for f,d,p in((73.4,.003,-.3),(110.,.004,.3),(146.8,.003,0),(220.6,.005,-.5)): put(np.sin(TAU*f*t*(1)+2.2*np.sin(TAU*.31*t+f)+.5*np.sin(TAU*f*2.01*t))*turn*(.2+.8*rise),p,.052)   # a low chord of the seal
put(noise(600,3800)*sm(T1-.62,T1-.01,t)**3*(t<T1),0,.17)                                                    # drawn in
boom(T1,.55,170,52,.30); put(noise(900,5200)*np.exp(-np.maximum(t-T1,0)/.07)*(t>=T1),0,.15); stone(T1,.40,.1,1.1)
air=sm(T1+.06,T1+.34,t)*sm(T2+.12,T2-.25,t); put(noise(320,1500)*air*(.8+.2*np.sin(TAU*7*t)),-.25,.085); put(noise(1500,5200)*air*sm(T1+.6,T1+.2,t),.25,.040)      # up the pillar
for f in(293.7,440.,587.3): put(np.sin(TAU*f*t+1.1*np.sin(TAU*.7*t+f))*air*.6,0,.016)
put(noise(120,900)*sm(T2-.35,T2,t)**3*(t<T2),0,.13); boom(T2,.85,130,38,.62); put(noise(250,2400)*np.exp(-np.maximum(t-T2,0)/.13)*(t>=T2),0,.15); stone(T2+.01,.5,0,1.7)
for i in range(8): stone(T2+.50+.10*((i*3)%8)/8+q.uniform(-.006,.006),.40 if i else .62,(-.5,.5,-.3,.3,-.6,.6,-.1,.1)[i],q.uniform(1.0,1.45))        # the blocks close
boom(T2+.60,.42,95,41,.5); s=np.maximum(t-T2-.6,0); put(noise(60,240)*np.exp(-s/.9)*(s>0)*sm(0,.1,s),0,.06)
M=int(1.9*R); k=np.arange(M)/R; L=1<<int(np.ceil(np.log2(N+M)))
for ch in(0,1):                                                                                             # a wide place of stone
    ir=band(q.normal(0,1,M),110,2400)*np.exp(-k/.42)*(k>.018); ir/=np.sqrt((ir**2).sum()); out[:,ch]+=.30*np.fft.irfft(np.fft.rfft(out[:,ch],L)*np.fft.rfft(ir,L),L)[:N]
out=np.tanh(out/np.abs(out).max()*1.5)/np.tanh(1.5)*.82*sm(6.2,5.2,t)[:,None]
w=wave.open(sys.argv[1]+".wav","wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((out*32767).astype("<i2").tobytes()); w.close()
subprocess.run(["ffmpeg","-y","-v","error","-i",sys.argv[1]+".wav","-c:a","libvorbis","-q:a","6","-map_metadata","-1",sys.argv[2]],check=True)
