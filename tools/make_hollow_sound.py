"""Makes hollow_shard.ogg from nothing: a splinter of volcanic glass set down on stone, short and quiet, since it plays often."""
import sys, wave, subprocess, numpy as np
R=44100; N=int(R*.62); t=np.arange(N)/R; q=np.random.default_rng(11); out=np.zeros((N,2))
def band(x,lo,hi):
    f=np.fft.rfftfreq(len(x),1/R); return np.fft.irfft(np.fft.rfft(x)*np.exp(-(np.log(np.maximum(f,1)/np.sqrt(lo*hi))/np.log(hi/lo)*1.7)**4),len(x))
for at,g,pan in((.004,1,-.1),(.038,.42,.25),(.061,.2,-.3)):   # it lands, and settles twice
    s=np.maximum(t-at,0); on=(t>=at)*(1-np.exp(-s/.0012))
    x=sum(a*np.sin(2*np.pi*f*s+p)*np.exp(-s/d) for f,a,d,p in((1130,.34,.050,.3),(1710,.26,.036,1.1),(2630,.15,.024,2.),(3890,.06,.014,.7)))
    x+=band(q.normal(0,1,N),500,2300)*np.exp(-s/.011)*.9+np.sin(2*np.pi*190*s)*np.exp(-s/.030)*.40
    for ch in(0,1): out[:,ch]+=x*on*g*(1-.35*pan*(1 if ch==0 else -1))
M=int(.5*R); k=np.arange(M)/R
for ch in(0,1):   # a little of the room
    ir=band(q.normal(0,1,M),250,2600)*np.exp(-k/.11)*(k>.009); ir/=np.sqrt((ir**2).sum()); L=1<<int(np.ceil(np.log2(N+M))); out[:,ch]+=.22*np.fft.irfft(np.fft.rfft(out[:,ch],L)*np.fft.rfft(ir,L),L)[:N]
out=np.tanh(out/np.abs(out).max()*1.1)/np.tanh(1.1)*.6*np.minimum(1,(t[-1]-t)/.15)[:,None]
w=wave.open(sys.argv[1]+".wav","wb"); w.setnchannels(2); w.setsampwidth(2); w.setframerate(R); w.writeframes((out*32767).astype("<i2").tobytes()); w.close()
subprocess.run(["ffmpeg","-y","-v","error","-i",sys.argv[1]+".wav","-c:a","libvorbis","-q:a","5","-map_metadata","-1",sys.argv[2]],check=True)
