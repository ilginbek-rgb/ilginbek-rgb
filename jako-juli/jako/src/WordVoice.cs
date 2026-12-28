using System;

namespace Tunek
{
    // Short-time spectral envelopes plus a pitch period. No original phase or waveform is stored.
    internal static class WordVoice
    {
        const int N=512,Half=256,Hop=160,Bands=48;
        internal const int Width=Bands+1;
        internal static bool ValidTemplate(Motif voice){
            var code=voice.Template;var envelope=voice.Envelope;
            if(code==null||code.Length%Acoustics.Stride!=0||code.Length>150*Acoustics.Stride||
                envelope==null||envelope.Length%Width!=0||envelope.Length>202*Width)return false;
            int frames=code.Length/Acoustics.Stride;
            if(frames>=9)return true; // Older words may lack a spectral envelope.
            int steps=envelope.Length/Width;
            return frames>=Acoustics.MinimumWordSamples/Acoustics.Hop&&steps>=(Acoustics.MinimumWordSamples+Hop-1)/Hop&&
                steps>=2*frames&&steps<=2*frames+2;
        }
        static readonly double[] window=new double[N],fraction=new double[Half+1],bandWeight=new double[Bands];
        static readonly int[] band=new int[Half+1],reverse=new int[N];
        static readonly double[] cosine=new double[Half],sine=new double[Half];
        static readonly double[] amplitude=new double[256];
        static WordVoice()
        {
            // Code zero also represents exact silence. Excite a band only
            // when the stored spectrum measured energy above the floor.
            for(int i=1;i<amplitude.Length;i++)amplitude[i]=128*Math.Pow(10,(i/255.0*84-84)/20);
            for(int i=0;i<N;i++){
                window[i]=.5-.5*Math.Cos(2*Math.PI*i/N);
                int x=i,r=0;for(int j=0;j<9;j++){r=(r<<1)|(x&1);x>>=1;}reverse[i]=r;
            }
            for(int k=0;k<Half;k++){cosine[k]=Math.Cos(2*Math.PI*k/N);sine[k]=Math.Sin(2*Math.PI*k/N);}
            for(int k=0;k<=Half;k++){
                double location=(Bands-1)*Math.Log(1+k*(Acoustics.Rate/(double)N)/700)/Math.Log(1+8000.0/700);
                int b=Math.Min(Bands-2,(int)location);band[k]=b;fraction[k]=location-b;
                bandWeight[b]+=1-fraction[k];bandWeight[b+1]+=fraction[k];
            }
        }
        static void Transform(double[] re,double[] im,bool inverse)
        {
            for(int i=0;i<N;i++){
                int j=reverse[i];if(i>=j)continue;
                double swap=re[i];re[i]=re[j];re[j]=swap;swap=im[i];im[i]=im[j];im[j]=swap;
            }
            for(int length=2;length<=N;length*=2){
                int half=length/2,step=N/length;
                for(int start=0;start<N;start+=length)for(int j=0;j<half;j++){
                    int a=start+j,b=a+half,k=j*step;
                    double c=cosine[k],s=inverse?sine[k]:-sine[k];
                    double x=c*re[b]-s*im[b],y=s*re[b]+c*im[b];
                    re[b]=re[a]-x;im[b]=im[a]-y;re[a]+=x;im[a]+=y;
                }
            }
        }
        internal static byte[] Encode(short[] clip,byte[] features)
        {
            int count=(clip.Length+Hop-1)/Hop;
            // Filter in acquisition order, before padding the overlapping windows.
            var baseline=new Acoustics.BaselineFilter(clip);
            var signal=new double[clip.Length];
            for(int begin=0;begin<clip.Length;begin+=Acoustics.Hop){
                if(baseline.SettleIfConstant(clip,begin))continue;
                int end=Math.Min(clip.Length,begin+Acoustics.Hop);
                for(int i=begin;i<end;i++)signal[i]=baseline.Next(clip[i])/32768.0;
            }
            var data=new byte[count*Width];var re=new double[N];var im=new double[N];var energy=new double[Bands];
            int scan=1,lastChange=-1;
            for(int f=0;f<count;f++){
                int first=Math.Max(0,f*Hop-Half),end=Math.Min(clip.Length,f*Hop+Half);
                for(;scan<end;scan++)if(clip[scan]!=clip[scan-1])lastChange=scan;
                // A constant PCM level contains no measured acoustic change.
                // The DC filter can still be settling from an earlier sound.
                if(lastChange<first)continue;
                Array.Clear(im,0,N);Array.Clear(energy,0,Bands);
                for(int i=0;i<N;i++){int j=f*Hop+i-Half;re[i]=j>=0&&j<signal.Length?signal[j]*window[i]:0;}
                Transform(re,im,false);
                for(int k=0;k<=Half;k++){
                    double power=(re[k]*re[k]+im[k]*im[k])/(128*128);
                    int b=band[k];energy[b]+=power*(1-fraction[k]);energy[b+1]+=power*fraction[k];
                }
                int at=f*Width;
                // A trailing spectrum can be measured even when there are
                // too few remaining samples for another full pitch window.
                int pitchFrame=f/2;
                if(pitchFrame<features.Length/Acoustics.Stride)data[at]=features[pitchFrame*Acoustics.Stride];
                for(int b=0;b<Bands;b++){
                    double db=10*Math.Log10(1e-12+energy[b]/bandWeight[b]);
                    data[at+1+b]=(byte)Math.Round(255*Life.Unit((db+84)/84));
                }
            }
            return data;
        }
        // A shorter production frame can cover parts of several remembered
        // spectra. Integrate their band powers over the actual overlap.
        static void Spectrum(byte[] envelope,int frame,int frames,int count,double[] bands){
            int start=frame*count,end=start+count;
            int first=start/frames,last=(end-1)/frames;
            if(first==last){
                for(int b=0;b<Bands;b++)bands[b]=amplitude[envelope[first*Width+1+b]];
                return;
            }
            Array.Clear(bands,0,Bands);
            for(int i=first;i<=last;i++){
                int overlap=Math.Min(end,(i+1)*frames)-Math.Max(start,i*frames);
                for(int b=0;b<Bands;b++){
                    double a=amplitude[envelope[i*Width+1+b]];
                    bands[b]+=overlap*(a*a);
                }
            }
            for(int b=0;b<Bands;b++)bands[b]=Math.Sqrt(bands[b]/count);
        }
        internal static byte[] Render(Motif m)
        {
            var envelope=m.Envelope;int count=envelope.Length/Width;
            var periods=new int[count];
            for(int f=0;f<count;f++){
                int at=f*Width;
                periods[f]=-1; // No pitch information without a measured band.
                for(int k=1;k<Width;k++)if(envelope[at+k]!=0){periods[f]=envelope[at];break;}
            }
            int frames=Math.Max(1,(int)Math.Round(count*(.76+.24*m.Skill)));
            var sum=new double[(frames-1)*Hop+N];var norm=new double[sum.Length];
            var source=new double[sum.Length];var random=new Random(unchecked(m.Number*373+m.Attempts));
            double phase=0;
            for(int i=0;i<source.Length;i++){
                int f=Math.Max(0,Math.Min(count-1,(int)((i-Half)*count/(double)(Hop*frames))));
                int period=periods[f];double noise=(random.NextDouble()*2-1);
                if(period<=0){
                    if(period<0)phase=0;
                    source[i]=noise;continue;
                }
                phase+=(1.17+.24*(1-m.Skill))/period;bool pulse=phase>=1;if(pulse)phase-=1;
                source[i]=(pulse?Math.Sqrt(period):0)+.075*noise;
            }
            var re=new double[N];var im=new double[N];var power=new double[Half+2];var bands=new double[Bands];
            for(int f=0;f<frames;f++){
                int start=f*Hop,period=periods[(int)((long)f*count/frames)];
                Array.Clear(im,0,N);
                for(int i=0;i<N;i++)re[i]=source[start+i]*window[i];
                Transform(re,im,false);
                for(int k=0;k<=Half;k++)power[k+1]=power[k]+re[k]*re[k]+im[k]*im[k];
                Spectrum(envelope,f,frames,count,bands);
                int radius=period>0?Math.Max(4,(int)(N*1.6/period)):5;
                for(int k=0;k<=Half;k++){
                    int lo=Math.Max(0,k-radius),hi=Math.Min(Half,k+radius);
                    double local=Math.Sqrt(Math.Max(.000001,(power[hi+1]-power[lo])/(hi-lo+1)));
                    int b=band[k];double gain=(bands[b]*(1-fraction[k])+bands[b+1]*fraction[k])/local;
                    re[k]*=gain;im[k]*=gain;
                    if(k>0&&k<Half){re[N-k]=re[k];im[N-k]=-im[k];}
                }
                Transform(re,im,true);
                for(int i=0;i<N;i++){sum[start+i]+=window[i]*re[i]/N;norm[start+i]+=window[i]*window[i];}
            }
            var samples=new short[frames*Hop];
            double peak=.01;for(int i=0;i<samples.Length;i++){int j=i+Half;peak=Math.Max(peak,Math.Abs(sum[j]/Math.Max(.12,norm[j])));}
            double volume=Math.Min(4,.73/peak);
            for(int i=0;i<samples.Length;i++){
                int j=i+Half;double fade=Math.Min(1,Math.Min(i,samples.Length-1-i)/90.0);
                samples[i]=(short)Math.Round(32767*volume*fade*sum[j]/Math.Max(.12,norm[j]));
            }
            return Acoustics.Wav(samples);
        }
    }
}
