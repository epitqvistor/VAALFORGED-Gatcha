"""Makes cube_stir.ogg from nothing, in time with the window: her smoke draws a breath, bursts out to both sides, two eyes catch fire with a growl, and
eight tiles take flame one after another. usage: make_stir_sound.py <work name> <out.ogg>"""
import sys, wave, subprocess, numpy as np
R=44100; N=int(R*4.2); t=np.arange(N)/R; q=np.random.default_rng(23); out=np.zeros((N,2)); TAU=2*np.pi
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
T0,T1=.34,.60
put(noise(180,1500)*sm(0,T0,t)**2.2*sm(T0+.05,T0-.01,t),0,.15); put(noise(1600,5200)*sm(.08,T0,t)**3*sm(T0+.04,T0-.01,t),0,.04)                      # the breath
boom(T0,.62,105,38,.55)
for p in(-1,1):                                                                                             # the smoke shoots out to both sides
    s=np.maximum(t-T0,0); put(noise(240,2100)*(t>=T0)*np.exp(-s/.24)*(1-np.exp(-s/.02)),p*.9,.15); put(noise(90,520)*(t>=T0)*np.exp(-s/.75)*(1-np.exp(-s/.10)),p*.7,.10)
s=np.maximum(t-T1+.10,0); g=(t>=T1-.10)*(1-np.exp(-s/.10))*np.exp(-np.maximum(s-.35,0)/.42)                  # the growl: a rough low throat, falling
f=61-15*(1-np.exp(-s/.6))+2.2*np.sin(TAU*5.3*t); ph=TAU*np.cumsum(f)/R; saw=sum(np.sin(k*ph+.7*np.sin(TAU*23*t+k))/k**.8 for k in range(1,26)); rough=.55+.45*np.sin(TAU*27*t+3*np.sin(TAU*3.1*t))
v=saw*rough; put((band(v,190,520)*1.5+band(v,60,170)+.45*band(v,700,1300))*g,0,.125); put(noise(300,1400)*g*rough,0,.045)
s=np.maximum(t-T1,0); put(noise(380,3000)*(t>=T1)*np.exp(-s/.16)*(1-np.exp(-s/.008)),0,.17); crack=(q.random(N)<34/R)*q.uniform(.3,1,N); put(band(np.convolve(crack,np.exp(-np.arange(400)/60),'same'),900,5200)*(t>=T1)*np.exp(-s/1.1),.1,.5)   # the eyes catch fire
for i in range(8):                                                                                          # the tiles
    a=1.05+.065*i; s=np.maximum(t-a,0); w=(t>=a)*(1-np.exp(-s/.014)); p=(-.4,0,.4,.5,.4,0,-.4,-.5)[i]; put(noise(170,1250)*w*np.exp(-s/.15),p,.095); put(np.sin(TAU*(62+3*i)*s)*w*np.exp(-s/.11),p*.5,.13)
    put(np.sin(TAU*(293.7,349.2,440.,587.3)[i%4]*t+.8*np.sin(TAU*.9*t+i))*w*np.exp(-s/.8),p,.010)
fire=sm(1.1,1.7,t)*sm(4.1,2.4,t); put(noise(110,620)*fire*(.75+.25*np.sin(TAU*3.7*t)),-.2,.030)
M=int(1.9*R); k=np.arange(M)/R; L=1<<int(np.ceil(np.log2(N+M)))
for ch in(0,1):                                                                                             # a wide place of stone
    ir=band(q.normal(0,1,M),110,2400)*np.exp(-k/.42)*(k>.018); ir/=np.sqrt((ir**2).sum()); out[:,ch]+=.30*np.fft.irfft(np.fft.rfft(out[:,ch],L)*np.fft.rfft(ir,L),L)[:N]
out=np.tanh(out/np.abs(out).max()*1.5)/np.tanh(1.5)*.82*sm(4.2,3.1,t)[:,None]
w=wave.open(sys.argv[1]+".wav","wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((out*32767).astype("<i2").tobytes()); w.close()
subprocess.run(["ffmpeg","-y","-v","error","-i",sys.argv[1]+".wav","-c:a","libvorbis","-q:a","6","-map_metadata","-1",sys.argv[2]],check=True)
