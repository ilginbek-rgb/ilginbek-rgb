using System;

namespace Tunek
{
    // A temporary replay check, not speech recognition. Two quantized values
    // per 10 ms describe relative energy and how much it changes between
    // adjacent samples. No sample, phase, transcript or pitch is retained.
    internal static class VoiceReplay {
        const int Hop=Acoustics.Rate/100;
        internal static void Erase(ref byte[] shape){
            if(shape!=null)Array.Clear(shape,0,shape.Length);
            shape=null;
        }
        internal static byte[] Describe(short[] pcm){return Describe(pcm,0);}
        static byte[] Describe(short[] pcm,int offset){
            if(pcm==null||pcm.Length<Hop*80||pcm.Length>Hop*610)return null;
            int n=(pcm.Length-offset)/Hop-1,peak=0;
            var shape=new byte[2*n];
            double priorE=0,priorD=0,priorSum=0;
            for(int i=0;i<=n;i++){
                double energy=0,diff=0,sum=0;
                int start=offset+i*Hop,stop=start+Hop;
                for(int j=start;j<stop;j++){
                    double x=pcm[j],d=j==start?0:x-pcm[j-1];
                    energy+=x*x;diff+=d*d;sum+=x;
                }
                if(i>0){
                    // Measure variation around the mean of this actual
                    // 20 ms window, including the step across its midpoint.
                    double total=priorSum+sum;
                    double e=priorE+energy-total*total/(2*Hop);
                    double middle=(double)pcm[start]-pcm[start-1];
                    int level=(int)Math.Round(12*Math.Log(1+e/(2*Hop)));
                    peak=Math.Max(peak,level);
                    shape[2*i-2]=(byte)level;
                    shape[2*i-1]=(byte)Math.Round(127.5*Math.Sqrt((priorD+diff+middle*middle)/Math.Max(1,e)));
                }
                priorE=energy;priorD=diff;priorSum=sum;
            }
            if(peak<95){Erase(ref shape);return null;}
            for(int i=0;i<shape.Length;i+=2)shape[i]=(byte)(peak-shape[i]);
            return shape;
        }
        internal enum Comparison { Uncertain, Same, Different }
        internal static bool Matches(byte[] cue,short[] pcm){
            var current=Describe(pcm);
            try{return Matches(cue,pcm,current);}
            finally{Erase(ref current);}
        }
        // The sound that triggered recall can reappear with one or both
        // ends missing. Use the same whole-excerpt check as recent learning.
        internal static bool Matches(byte[] cue,short[] pcm,byte[] current){
            if(cue==null||current==null)return false;
            if(Math.Abs(cue.Length-current.Length)<=24)
                return Compare(cue,pcm,current)==Comparison.Same;
            return MatchesTrim(cue,current);
        }
        internal static Comparison Compare(byte[] cue,short[] pcm,byte[] first=null){
            if(cue==null||pcm==null)return Comparison.Uncertain;
            // Try finer starts only for near matches. Never stretch a syllable
            // to fit a different utterance. A single shift covers the whole clip.
            for(int offset=0;offset<Hop;offset+=Hop/8){
                var shape=offset==0&&first!=null?first:Describe(pcm,offset);
                try{
                    if(shape==null)return Comparison.Uncertain;
                    double score=Distance(cue,shape);
                    if(score<=1)return Comparison.Same;
                    if(offset==0&&score<100&&SmoothGain(cue,shape))return Comparison.Same;
                    // 100 is the sentinel for inadequate overlap or too
                    // few edges. It cannot clear an existing rhythm veto.
                    if(offset==0&&score>5)return score<100?Comparison.Different:Comparison.Uncertain;
                }finally{if(shape!=first)Erase(ref shape);}
            }
            return Comparison.Uncertain;
        }
        // Subtracting log energies turns varying microphone gain into a
        // slowly changing difference. Never count that smoothness alone:
        // rapid, signed changes must coincide across the excerpt as well.
        static bool SmoothGain(byte[] a,byte[] b){
            if(a.Length!=b.Length)return false;
            int va=Variation(a),vb=Variation(b);
            if(va<0||vb<0||Math.Abs(va-vb)>8)return false;
            var recent=new int[7];
            try{
                for(int lag=-12;lag<=12;lag++)
                    if(GainAligned(a,b,lag,recent))return true;
                return false;
            }finally{Array.Clear(recent,0,recent.Length);}
        }
        static void Order(ref int x,ref int y){
            if(x>y){int swap=x;x=y;y=swap;}
        }
        static int Median(int a,int b,int c,int d,int e){
            Order(ref a,ref b);Order(ref c,ref d);
            // Discard the smaller pair minimum and keep the other pair intact.
            if(a>c){c=a;int swap=b;b=d;d=swap;}
            Order(ref b,ref e);
            return Math.Min(Math.Max(b,c),Math.Min(d,e));
        }
        static bool GainAligned(byte[] a,byte[] b,int lag,int[] recent){
            int start=Math.Max(0,-lag)+3,end=Math.Min(a.Length/2,b.Length/2-lag)-3,n=end-start;
            int low=255,high=-255,first=-1,last=-10,edges=0,active=0,band=0,drift=0,cost=0;
            for(int j=0;j<n;j++){
                int i=start+j,x=2*i,y=2*(i+lag);
                // A five-frame median suppresses isolated sub-frame offsets.
                int gap=Median(a[x-4]-b[y-4],a[x-2]-b[y-2],a[x]-b[y],
                    a[x+2]-b[y+2],a[x+4]-b[y+4]);
                if(j>0&&Math.Abs(gap-recent[(j-1)%7])>4)return false;
                if(j>=6){
                    // Curvature at 30 ms on each side, allowing two units
                    // for quantization and a small residual over the clip.
                    int bend=Math.Abs(gap+recent[(j-6)%7]-2*recent[(j-3)%7]);
                    cost+=Math.Max(0,bend-2);
                    if(cost*5>n-6)return false;
                }
                recent[j%7]=gap;low=Math.Min(low,gap);high=Math.Max(high,gap);
                if(Math.Min(a[x],b[y])<=60){
                    int change=a[x+1]-b[y+1];
                    active++;drift+=change;band+=Math.Min(40,Math.Abs(change));
                }
                if(i-last<6)continue;
                int left=a[x+2]-a[x-2],right=b[y+2]-b[y-2];
                if(Math.Abs(left)<12||Math.Abs(right)<12||left*right<=0)continue;
                edges++;last=i;if(first<0)first=i;
            }
            // Matching loudness patterns can hide a different carrier.
            // Check both average distance and a consistent signed offset.
            return high-low>=12&&edges>=5&&last-first>=n/2&&active>=n/5&&
                band<=2*active&&20*Math.Abs(drift)<=3*active;
        }
        // Added noise can fill quiet valleys and change the distance without
        // changing the order of the loud and quiet intervals. In that case
        // keep the rhythm veto. Correlation alone never declares a replay.
        internal static bool DifferentEnvelope(byte[] a,byte[] b){
            if(a==null||b==null||Math.Abs(a.Length-b.Length)>24)return false;
            for(int shift=-12;shift<=12;shift++){
                int start=Math.Max(0,-shift),end=Math.Min(a.Length/2,b.Length/2-shift);
                double x=0,y=0,xx=0,yy=0,xy=0,n=end-start;
                for(int j=start;j<end;j++){
                    double u=Math.Min(70,(int)a[2*j]),v=Math.Min(70,(int)b[2*(j+shift)]);
                    x+=u;y+=v;xx+=u*u;yy+=v*v;xy+=u*v;
                }
                double variance=(n*xx-x*x)*(n*yy-y*y);
                if(variance<=0||n*xy-x*y>=.90*Math.Sqrt(variance))return false;
            }
            return true;
        }
        // A single coarse measure of successive-sample variation. Two tones
        // can have the same energy envelope. This only limits the additional
        // repeat veto; it cannot identify a speaker or create a positive vote.
        internal static int Variation(byte[] shape){
            bool sparse;
            return Variation(shape,false,out sparse);
        }
        static int Variation(byte[] shape,bool spacing,out bool sparse){
            sparse=false;
            // Only the short-lived spacing check can compare a shorter
            // phrase. Recall checks still require at least two seconds.
            if(shape==null||shape.Length<(spacing?158:398))return -1;
            int count=0,sum=0,edges=0;
            for(int j=0;j<shape.Length;j+=2){
                if(j>0&&Math.Abs(Math.Min(70,(int)shape[j])-Math.Min(70,(int)shape[j-2]))>=4)edges++;
                if(shape[j]<=60){count++;sum+=shape[j+1];}
            }
            sparse=edges<6;
            return count>=shape.Length/10&&edges>=(spacing?4:6)?(sum+count/2)/count:-1;
        }
        // Exclude the edges so only the incoming excerpt needs to be
        // shifted. The stored summary is one 32-bit cadence, not a vector.
        internal static int Cadence(byte[] shape,int shift){
            int borderline,contrast;
            return Cadence(shape,shift,out borderline,false,out contrast);
        }
        static int Cadence(byte[] shape,int shift,out int borderline,bool spacing,out int contrast){
            int length=shape.Length/2-24;
            var energy=new double[16];double mean=0;
            for(int i=0;i<16;i++){
                int start=12+shift+i*length/16,end=12+shift+(i+1)*length/16;
                for(int j=start;j<end;j++)energy[i]+=Math.Min(70,(int)shape[2*j]);
                energy[i]/=end-start;mean+=energy[i]/16;
            }
            int bits=0;borderline=0;double power=0;
            for(int i=0;i<16;i++){
                double distance=Math.Abs(energy[i]-mean);
                if(spacing)power+=distance*distance;
                if(energy[i]>mean)bits|=1<<i;
                if(distance>8)bits|=1<<(i+16);
                if(distance<=1)borderline|=1<<i;
                if(Math.Abs(distance-8)<=1)borderline|=1<<(i+16);
            }
            // A shared rhythm can hide different amounts of contrast.
            // Keep two rounded statistics only for short-lived exclusions.
            contrast=spacing?1+(int)Math.Round(mean)+256*(int)Math.Round(Math.Sqrt(power/16)):0;
            return bits;
        }
        internal static bool SameCadence(int a,int b){
            int d=a^b;
            return (d&unchecked(d-1))==0;
        }
        // A retired recall cue may later turn up on the training side.
        // Keep only two bit masks, length and a variation estimate. This
        // veto cannot identify a speaker, trigger recall or approve a pair.
        internal struct CueMark
        {
            readonly int length,variation,cadence,changes,contrast;
            readonly bool sparse;
            internal CueMark(byte[] shape,bool spacing=false){
                variation=Variation(shape,spacing,out sparse);
                length=variation<0?0:shape.Length;
                int borderline;contrast=0;
                cadence=length==0?0:Cadence(shape,0,out borderline,spacing,out contrast);
                changes=length==0?0:Changes(shape);
            }
            internal bool Usable {get{return length>0;}}
            internal bool Matches(byte[] incoming,bool exactRhythm=false){
                if(!Usable||incoming==null||incoming.Length!=length)return false;
                bool weak;
                int v=Variation(incoming,contrast!=0,out weak);
                if(v<0||Math.Abs(v-variation)>8)return false;
                if((sparse||weak)&&!exactRhythm)return false;
                for(int lag=-12;lag<=12;lag++){
                    if((sparse||weak)&&lag!=0)continue;
                    int borderline,other;
                    int code=Cadence(incoming,lag,out borderline,contrast!=0,out other);
                    if(contrast!=0&&(Math.Abs((contrast&255)-(other&255))>1||
                        Math.Abs((contrast>>8)-(other>>8))>1))continue;
                    if(sparse||weak)return cadence==code&&changes==Changes(incoming);
                    // With a matching independent 24-bin rhythm at zero
                    // shift, several borderline bins may flip together
                    // after a gain change. Still require the edge pattern.
                    if(exactRhythm&&lag==0&&((cadence^code)&~borderline)==0&&
                        SameCadence(changes,Changes(incoming)))return true;
                    // A single low-bit change can invert a strong peak into
                    // a deep valley. Both upper bits confirm the contrast.
                    int bothStrong=(cadence>>16)&(code>>16)&0xffff;
                    if(((cadence^code)&bothStrong)!=0)continue;
                    if(!SameCadence(cadence,code)){
                        // Two bits may flip at quantization boundaries only
                        // when every signed change still agrees.
                        int bits=cadence^code;
                        if((bits&~borderline)==0&&SameCadence(bits&unchecked(bits-1),0)&&
                            changes==Changes(incoming,lag))return true;
                        continue;
                    }
                    if(SameCadence(changes,Changes(incoming,lag)))return true;
                    // Relative energy is rounded to whole units. Permit the
                    // two sides of an edge to straddle that rounding boundary,
                    // only at the very same alignment as the cadence match.
                    if((changes&~Changes(incoming,lag,Step-1))==0&&
                        (Changes(incoming,lag,Step+1)&~changes)==0)return true;
                }
                return false;
            }
        }
        // The lower bit places a bin above/below the mean attenuation.
        // Its upper bit marks a large departure on that side of the mean.
        static int Level(int code,int i){
            int far=(code>>(16+i))&1;
            return ((code>>i)&1)==0?1-far:2+far;
        }
        internal static bool ReversedPair(int a,int b){
            for(int i=1;i<16;i++)for(int j=0;j<i;j++){
                int first=Level(a,i)-Level(a,j);
                if(Math.Abs(first)<2)continue;
                int second=Level(b,i)-Level(b,j);
                if(first*second<=-4)return true;
            }
            return false;
        }
        // Slow changes in gain can reverse the apparent order of syllables.
        // Record only whether a rise/fall over 30 ms occurred in each bin.
        // No times, amplitudes or extra copies of the detailed trace survive.
        const int Step=14;
        internal static int Changes(byte[] shape,int shift=0,int threshold=Step){
            int length=shape.Length/2-24,mask=0;
            for(int i=0;i<16;i++){
                int start=Math.Max(1,12+shift+i*length/16);
                int end=Math.Min(shape.Length/2-2,12+shift+(i+1)*length/16);
                for(int j=start;j<end;j++){
                    int delta=shape[2*(j-1)]-shape[2*(j+2)];
                    if(delta>=threshold)mask|=1<<i;
                    if(delta<=-threshold)mask|=1<<(16+i);
                }
            }
            return mask;
        }
        internal static bool DifferentChanges(int stored,byte[] incoming,bool changedVariation=false){
            // A borderline change may be on either side of the old threshold.
            // A single plausible alignment preserves this item's rhythm veto.
            // Noise can fill valleys and hide an old step. If the successive
            // sample variation changed, accept even a weak surviving edge.
            int minimum=changedVariation?4:Step/2;
            for(int lag=-12;lag<=12;lag++){
                int possible=Changes(incoming,lag,minimum);
                if((stored&~possible)!=0)continue;
                int definite=Changes(incoming,lag,Step+Step/2);
                if((definite&~stored)==0)return false;
            }
            return true;
        }
        // Different durations alone are no evidence of new speech. To lift
        // the old rhythm veto we require a reversal in the level ordering and
        // incompatible signed changes in two bins at every possible crop.
        internal static bool DifferentSpan(int storedLength,int cadence,int changes,byte[] incoming){
            if(storedLength<398||incoming==null||incoming.Length<398||storedLength==incoming.Length)return false;
            // A time-scaled version of the same cadence must remain possible.
            for(int lag=-12;lag<=12;lag++)
                if(!ReversedPair(cadence,Cadence(incoming,lag)))return false;
            int frames=incoming.Length/2,length=storedLength/2-24;
            int extra=frames-storedLength/2;
            var means=new double[16];
            try{
                // Slide the shorter interval through the longer one. Only
                // complete bins can contradict the historical observation.
                for(int shift=Math.Min(0,extra)-12;shift<=Math.Max(0,extra)+12;shift++){
                    int first=-1,conflicts=0;bool reversed=false;
                    for(int i=0;i<16;i++){
                        int start=12+shift+i*length/16,end=12+shift+(i+1)*length/16;
                        if(start<1||end>frames-2)continue;
                        if(first<0)first=i;
                        int sum=0,up=0,down=0;
                        for(int j=start;j<end;j++){
                            int change=incoming[2*(j-1)]-incoming[2*(j+2)];
                            up=Math.Max(up,change);down=Math.Max(down,-change);
                            sum+=Math.Min(70,(int)incoming[2*j]);
                        }
                        if(((changes&(1<<i))!=0?up<Step/2:up>=Step+Step/2)||
                           ((changes&(1<<(i+16)))!=0?down<Step/2:down>=Step+Step/2))conflicts++;
                        means[i]=(double)sum/(end-start);
                        if(!reversed)for(int j=first;j<i;j++){
                            int order=Level(cadence,i)-Level(cadence,j);
                            if(Math.Abs(order)>=2&&Math.Sign(order)*(means[i]-means[j])<=-8){reversed=true;break;}
                        }
                        if(reversed&&conflicts>=2)break;
                    }
                    if(!reversed||conflicts<2)return false;
                }
                return true;
            }finally{Array.Clear(means,0,means.Length);}
        }
        // The normalized rhythm can change completely when an end is cut.
        // Compare the whole shorter trace against contiguous portions only.
        // No time stretching, individual syllable realignment or extra storage.
        internal static bool MatchesTrim(byte[] a,byte[] b){
            if(a==null||b==null||Math.Min(a.Length,b.Length)<398||Math.Abs(a.Length-b.Length)<=24)return false;
            return (a.Length<b.Length?Distance(a,b,true):Distance(b,a,true))<=1;
        }
        // Invert the quantization in Describe. This table is independent of
        // the sound and does not retain any sample from an encounter.
        static readonly double[] Power=PowerScale();
        static double[] PowerScale(){
            var scale=new double[256];
            for(int i=0;i<scale.Length;i++)scale[i]=Math.Exp(-i/12.0);
            return scale;
        }
        static bool ConsistentCrop(byte[] a,byte[] b,int shift,double gain,bool noisy){
            // Additive noise affects quiet intervals most. Require the power
            // contours to covary and weight the change-rate error by both
            // signals. A locally different 100 ms interval can still veto it.
            double sumA=0,sumB=0,aa=0,ab=0,bb=0,bandA=0,bandB=0,local=0;
            int n=a.Length/2;
            for(int j=0;j<n;j++){
                int x=2*j,y=2*(j+shift);
                local+=a[x]-b[y]-gain;
                if(j>=10)local-=a[x-20]-b[y-20]-gain;
                if(j>=9&&Math.Abs(local)>(noisy?70:15))return false;
                double p=Power[a[x]],q=Power[b[y]];
                int delta=Math.Abs(a[x+1]-b[y+1]);
                sumA+=p;sumB+=q;aa+=p*p;ab+=p*q;bb+=q*q;
                bandA+=p*delta;bandB+=q*delta;
            }
            double covariance=n*ab-sumA*sumB;
            double vx=n*aa-sumA*sumA,vy=n*bb-sumB*sumB;
            return vx>0&&vy>0&&covariance>0&&covariance*covariance>.99*vx*vy&&
                bandA<=2*sumA&&bandB<=2*sumB;
        }
        // Ordinary comparisons allow 120 ms of offset. For a crop, a is
        // the shorter trace and every sample of it must be covered.
        static double Distance(byte[] a,byte[] b,bool crop=false){
            if(!crop&&Math.Abs(a.Length-b.Length)>24)return 100;
            double best=100;
            int last=crop?(b.Length-a.Length)/2:12;
            for(int shift=crop?0:-12;shift<=last;shift++){
                int start=Math.Max(0,-shift),end=Math.Min(a.Length/2,b.Length/2-shift);
                int active=0,edgesA=0,edgesB=0;
                double gain=0;
                for(int j=start;j<end;j++){
                    int x=j*2,y=(j+shift)*2;
                    if(j>start){
                        if(Math.Abs(Math.Min(70,(int)a[x])-Math.Min(70,(int)a[x-2]))>=4)edgesA++;
                        if(Math.Abs(Math.Min(70,(int)b[y])-Math.Min(70,(int)b[y-2]))>=4)edgesB++;
                    }
                    if(Math.Min(a[x],b[y])>60)continue;
                    gain+=a[x]-b[y];active++;
                }
                // No verdict for a flat tone or a handful of isolated peaks.
                if(active<Math.Max(32,(end-start)/5)||edgesA<6||edgesB<6)continue;
                // Remove a constant log gain over the actual overlap.
                gain/=active;double energy=0,band=0;int variationBias=0;
                for(int j=start;j<end;j++){
                    int x=j*2,y=(j+shift)*2;
                    if(Math.Min(a[x],b[y])>60)continue;
                    energy+=Math.Min(20,Math.Abs(a[x]-b[y]-gain));
                    band+=Math.Min(40,Math.Abs(a[x+1]-b[y+1]));
                    if(crop)variationBias+=a[x+1]-b[y+1];
                }
                if(crop){
                    // Only allow extra energy error when the difference
                    // signal also changed, as with a raised noise floor.
                    bool noisy=band>active; // more than one quantization step on average
                    // The discarded ends can have a different carrier. Only
                    // the measured overlap can confirm or contradict a crop.
                    if(Math.Abs(variationBias)<=8*active&&energy<=3*active&&(energy<=active||noisy)&&
                        ConsistentCrop(a,b,shift,gain,noisy))return 0;
                }else best=Math.Min(best,Math.Max(energy,band/2.0)/active);
            }
            return best;
        }
    }
}
