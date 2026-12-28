using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // One entry per unordered comparison of detector classes in the monitored
    // period. No claim is made about uninstrumented earlier encounters or other
    // exemplars within a class. A read or a discarded frame cannot enter it.
    public sealed class PairTransferHistory
    {
        [XmlAttribute] public long Since;
        [XmlAttribute] public List<int> Pairs=new List<int>();
        static bool KeyValid(int key){
            int hi=key/VisualMap.Aspect,lo=key%VisualMap.Aspect;
            return lo>0&&lo<=hi&&hi<VisualMap.Aspect;
        }
        internal bool First(int key){
            if(!KeyValid(key))return false;
            int at=Pairs.BinarySearch(key);
            if(at>=0)return false;
            Pairs.Insert(~at,key);return true;
        }
        internal bool Valid(long clock){
            if(Since<1||Since>clock||Pairs==null||Pairs.Count>clock-Since+1)return false;
            for(int i=0;i<Pairs.Count;i++)if(!KeyValid(Pairs[i])||i>0&&Pairs[i]<=Pairs[i-1])return false;
            return true;
        }
    }

    // Test whether the worst-case allowance for missing speech has been
    // excessive. Keep only the paired error differences, not the examples.
    public sealed class PairGapCalibration
    {
        // Channels 0..3 have a differing companion property, 4..7 a
        // matching one. The companion is known at grading time only.
        [XmlAttribute] public int[] Tests=new int[8];
        [XmlAttribute] public double[] Savings=new double[8],Squares=new double[8];
        internal double Share(int i){
            // Same noise allowance as the receptive cue ensemble. Even
            // two perfect improvements cannot earn a positive share.
            double a=Savings[i],b=Savings[i+4];
            if(a<=0||b<=0)return 0;
            double gain=a+b-1.5*Math.Sqrt(Squares[i]+Squares[i+4]);
            // Evidence in a single combination cannot compensate for
            // a failure in the other, or keep stale support alive.
            double supported=Math.Max(0,Math.Min(gain,2*Math.Min(a,b)));
            return supported/(1+supported);
        }
        internal void Observe(int channel,bool otherMatched,bool hit,double guarded,double upper){
            const double keep=PairTransferEvidence.Retention;
            int i=otherMatched?channel+4:channel;
            int other=otherMatched?channel:channel+4;
            Savings[other]*=keep;Squares[other]*=keep*keep;
            double gain=0;
            if(upper>guarded){
                Tests[i]++;
                gain=(upper-guarded)*(2*(hit?1:-1)-guarded-upper);
            }
            Savings[i]=keep*Savings[i]+gain;
            Squares[i]=keep*keep*Squares[i]+gain*gain;
        }
        internal bool Valid(PairTransferEvidence history){
            if(Tests==null||Tests.Length!=8||Savings==null||Savings.Length!=8||Squares==null||Squares.Length!=8)return false;
            bool measured=false;
            const double keep=PairTransferEvidence.Retention;
            for(int i=0;i<8;i++){
                int n=Tests[i];
                int channel=i%4;
                if(n<0||n>history.Trials[channel]||i>=4&&n>history.Trials[channel]-Tests[channel])return false;
                double gain=Savings[i],squares=Squares[i];
                if(n==0){if(gain!=0||squares!=0)return false;continue;}
                measured=true;
                // A correct forecast saves at most one unit of squared
                // error. A wrong forecast can lose up to three.
                int wins=Math.Min(n,history.Correct[channel]),losses=Math.Min(n,history.Trials[channel]-history.Correct[channel]);
                double best=(1-Math.Pow(keep,wins))/(1-keep);
                double worst=3*(1-Math.Pow(keep,losses))/(1-keep);
                double rr=keep*keep;
                double limit=(1-Math.Pow(rr,n)+8*(1-Math.Pow(rr,losses)))/(1-rr);
                if(!(gain>=-worst-1e-10&&gain<=best+1e-10&&squares>=0&&squares<=limit+1e-10&&
                    gain*gain<=n*squares+1e-10&&(n>1||Math.Abs(gain*gain-squares)<1e-10)))return false;
            }
            return measured;
        }
    }

    // Only a prediction frozen before feedback is scored. Repeating familiar
    // pairs cannot repair failures on first presentations. New evidence of
    // transfer can repair them. These outputs are receptive expectations.
    public sealed class PairTransferEvidence
    {
        internal const double Retention=.85;
        public PairGapCalibration Calibration;
        internal void Compare(int i,bool otherMatched,bool hit,double guarded,double upper){
            if(Calibration==null){
                if(upper<=guarded)return;
                Calibration=new PairGapCalibration();
            }
            Calibration.Observe(i,otherMatched,hit,guarded,upper);
        }
        [XmlAttribute] public int[] Trials=new int[4],Correct=new int[4];
        [XmlAttribute] public double[] Recent=new double[4];
        // One bit per scored first presentation. The leading 1 marks
        // the start of measured order, which can postdate the counts.
        const int Window=24;
        const uint Marker=1u<<Window;
        const double EvidenceFloor=8;
        [XmlAttribute] public uint[] Order;
        // Two bits next to each scored first encounter: no clear second
        // word, or its earlier prediction of a difference / a match on
        // the other axis. Identities and visual outcomes are not stored here.
        [XmlAttribute] public ulong[] OtherCue;
        internal void Score(int i,bool hit,int context=0){
            Trials[i]++;if(hit)Correct[i]++;
            Recent[i]=Retention*Recent[i]+(hit?1:-1);
            if(Order==null)Order=new uint[4];
            uint bits=Order[i]==0?1u:Order[i];
            bits=(bits<<1)|(hit?1u:0u);
            Order[i]=bits>=2*Marker?Marker|(bits&(Marker-1)):bits;
            if(OtherCue==null){
                if(context==0)return;
                OtherCue=new ulong[4];
            }
            const ulong mask=(ulong)Marker*Marker-1;
            OtherCue[i]=((OtherCue[i]<<2)|(context==0?0UL:context>0?2UL:1UL))&mask;
        }

        // With a uniform prior on the hit rate, the likelihood of an
        // ordered binary sequence is 1 / ((n+1) * choose(n,h)). Compare
        // these integer denominators so identical fits tie in any order.
        static readonly double[,] Denominators=BuildDenominators();
        static double[,] BuildDenominators(){
            var values=new double[Window+1,Window+1];
            for(int n=0;n<=Window;n++){
                values[n,0]=n+1;
                for(int h=1;h<=n;h++)values[n,h]=values[n,h-1]*(n-h+1)/h;
            }
            return values;
        }
        struct HitRate {
            internal int Count,Hits;
            internal double Cost {get{return Denominators[Count,Hits];}}
            internal void Add(bool hit){Count++;if(hit)Hits++;}
        }

        // A temporary change can straddle the midpoint. If any single
        // interval versus its complement fits at least as well as splitting
        // by cue, the two explanations are not separated. This is a veto,
        // never a forecast. A prefix is already covered by its complement.
        static bool FitsInterval(uint order,HitRate all,double cueCost){
            for(int start=1;start<all.Count;start++){
                uint bits=order>>start;
                int hits=0;
                for(int n=1;n<=all.Count-start;n++,bits>>=1){
                    hits+=(int)(bits&1);
                    if(Denominators[n,hits]*Denominators[all.Count-n,all.Hits-hits]<=cueCost)return true;
                }
            }
            return false;
        }

        // Compare the two acoustic contexts with pooling and with a change
        // in success over time. Each alternative uses the same observations.
        // Neither the current scene nor a corrected forecast can be an input.
        internal double WithCue(int channel,int context,double strength){
            if(OtherCue==null||OtherCue[channel]==0||context==0||Order==null||strength<=0)return strength;
            ulong cues=OtherCue[channel];
            uint outcomes=Order[channel];
            // Reserve the most recent first attempt in this context.
            // Only a miss can support attenuation. Fit both rates using
            // strictly older evidence, leaving that attempt out.
            ulong wanted=context>0?2UL:1UL;
            while(outcomes>1&&(cues&3)!=wanted){cues>>=2;outcomes>>=1;}
            if(outcomes<=1||(outcomes&1)!=0)return strength;
            cues>>=2;outcomes>>=1;
            // A comparison with no identified companion still contributes
            // to Reliability and ages the window. It cannot move the split
            // between the two groups of comparable acoustic observations.
            int comparable=0;
            ulong remaining=cues;
            for(uint bits=outcomes;bits>1;bits>>=1,remaining>>=2)
                if((remaining&3)!=0)comparable++;
            var same=new HitRate();var other=new HitRate();var all=new HitRate();
            double temporal=1;uint measured=0;
            // Each half must independently contain both cues and show
            // poorer transfer with the requested cue.
            for(int half=1;half<=2;half++){
                var a=new HitRate();var b=new HitRate();var time=new HitRate();
                for(;outcomes>1&&all.Count<half*comparable/2;cues>>=2,outcomes>>=1){
                    ulong code=cues&3;
                    if(code==0)continue;
                    bool hit=(outcomes&1)!=0;
                    // Only comparable encounters enter the temporal control.
                    measured=(measured<<1)|(outcomes&1);
                    if(code==wanted){a.Add(hit);same.Add(hit);}
                    else{b.Add(hit);other.Add(hit);}
                    time.Add(hit);all.Add(hit);
                }
                if(a.Hits*b.Count>=b.Hits*a.Count)return strength;
                temporal*=time.Cost;
            }
            double split=same.Cost*other.Cost;
            double baseline=Math.Min(all.Cost,temporal);
            if(EvidenceFloor*split>=baseline||FitsInterval(measured,all,split))return strength;
            // Use the same two units of initial weight as Reliability.
            // Context may reduce a forecast but never supply its direction.
            double bound=Math.Max(0,(2.0*same.Hits-same.Count+2)/(same.Count+2));
            return strength-Math.Max(0,strength-bound)*(1-EvidenceFloor*split/baseline);
        }
        internal double Reliability(int i){
            int n=Trials[i];
            if(n==0)return 1;
            // Estimate the signed advantage on first encounters alone. Start
            // at the unrestricted ceiling with weight two, without recording
            // any fictitious encounters. Chance performance tends to zero.
            double stable=(2.0*Correct[i]-n+2)/(n+2.0);
            if(n<3)return stable;

            // Normalise the existing exponential trace, including its initial
            // transient. The sum of squared normalised weights gives the
            // sampling variance estimate for a weighted mean of +/-1 scores.
            double tail=Math.Pow(Retention,n);
            double recent=Recent[i]*(1-Retention)/(1-tail);
            recent=Math.Max(-1,Math.Min(1,recent));
            double squaredWeights=(1-Retention)*(1+tail)/((1+Retention)*(1-tail));
            double variance=(1-recent*recent)*squaredWeights/(1-squaredWeights);
            // Shrink short fluctuations toward the full history. A sustained
            // shift in either direction can outweigh even a long history.
            // Both estimates use the same trials, never add their counts.
            double shift=recent-stable;
            double reference=shift*shift<=variance?stable:recent-variance/shift;
            return Math.Max(0,RecentChange(i,reference));
        }

        // Compare one common success rate with a change at an unknown
        // boundary. Integrate each rate with a uniform beta prior. Moving
        // a result from prefix to suffix multiplies the evidence ratio by
        // its predictive probability in the suffix divided by that in the
        // remaining prefix. Only earlier first attempts participate.
        double RecentChange(int i,double reference){
            if(Order==null||Order[i]<2)return reference;
            // Hold the newest outcome out of both fits. Its only role in
            // the comparison is to check the forecasts on a later pair.
            int latest=(int)(Order[i]&1);
            int n=Trials[i]-1,wins=Correct[i]-latest,hits=0,locations=0;
            double odds=1,total=0,sum=0;
            uint bits=Order[i]>>1;
            for(int k=1;bits>1&&n-k>=4;k++,bits>>=1){
                bool hit=(bits&1)!=0;
                int same=hit?hits:k-1-hits;
                if(hit)hits++;
                int rest=hit?wins-hits:n-k-(wins-hits);
                odds*=(same+1.0)*(n-k+2)/((k+1.0)*(rest+1));
                if(k<3)continue;
                locations++;
                total+=odds;
                sum+=odds*(2*hits-k)/(k+2.0);
            }
            // Average over possible boundaries rather than selecting the
            // best-looking run. Weak evidence leaves the old estimate intact.
            if(total<=EvidenceFloor*locations)return reference;
            double local=sum/total,common=(2*wins-n)/(n+2.0);
            double y=2*latest-1;
            double gain=(y-common)*(y-common)-(y-local)*(y-local);
            // Help a lagging estimate catch up, never drag an estimate
            // back if the exponential trace has already moved farther.
            if(gain<=0||(local-reference)*(local-common)<=0)return reference;
            return reference+Math.Min(1,gain)*(1-EvidenceFloor*locations/total)*(local-reference);
        }

        bool ValidOrder(int i){
            ulong cues=OtherCue==null?0:OtherCue[i];
            if(Order==null||Order[i]==0)return cues==0;
            uint bits=Order[i];
            if(bits==1||bits>=2*Marker)return false;
            int hits=0,count=0;
            double trace=0,weight=1;
            while(bits>1){
                if((cues&3)==3)return false;
                cues>>=2;
                int hit=(int)(bits&1);
                count++;hits+=hit;
                trace+=weight*(2*hit-1);
                weight*=Retention;bits>>=1;
            }
            int remaining=Trials[i]-count,older=Correct[i]-hits;
            if(cues!=0||older<0||older>remaining)return false;
            // A legacy prefix may have any order compatible with its
            // totals. The largest trace puts all successes last.
            double common=1+Math.Pow(Retention,remaining);
            double high=(common-2*Math.Pow(Retention,older))/(1-Retention);
            double low=(2*Math.Pow(Retention,remaining-older)-common)/(1-Retention);
            return Recent[i]>=trace+weight*low-1e-8&&Recent[i]<=trace+weight*high+1e-8;
        }
        internal bool Valid(PairEnvironment env,int heard){
            if(env==null||env.Transfer==null||Trials==null||Correct==null||Recent==null||
                Trials.Length!=4||Correct.Length!=4||Recent.Length!=4||Order!=null&&Order.Length!=4||
                OtherCue!=null&&(Order==null||OtherCue.Length!=4))return false;
            int limit=Math.Min(heard,env.Transfer.Pairs.Count);
            for(int i=0;i<4;i++)if(Trials[i]<0||Trials[i]>limit||Correct[i]<0||Correct[i]>Trials[i]||!ValidOrder(i)||
                !(Recent[i]>=-Math.Min(Trials[i]-Correct[i],1/(1-Retention))-1e-8&&Recent[i]<=Math.Min(Correct[i],1/(1-Retention))+1e-8))return false;
            return Trials[0]+Trials[1]<=limit&&Trials[2]+Trials[3]<=limit&&
                (Calibration==null||env.Gaps!=null&&Calibration.Valid(this));
        }
    }
}
