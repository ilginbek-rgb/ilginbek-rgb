using System;

namespace Tunek
{
    // Learn whether the shift between two calls helps predict the
    // next shift. The timing comparison also uses past onset intervals.
    internal sealed partial class CallShift
    {
        const int Bands=PeerCall.Bands,Parts=PeerCall.Phases,Size=Parts*Bands;
        const int Zero=Bands-1,Offsets=2*Bands-1;
        const double Retain=.95;
        internal struct Trial {
            internal long Prior;
            internal double ContextShare,OffsetShare,PooledError,RelativeError,Error;
            internal TimingTrial? Timing,Duration,Magnitude,Fill;
        }

        // Separate tables for the beginning, middle and end. The row
        // is the offset into the middle call and the column is the
        // offset out of it. One unit of evidence per part per triple.
        readonly double[] joint=new double[Parts*Offsets*Offsets];
        readonly double[] rows=new double[Parts*Offsets],moves=new double[Parts*Offsets];
        readonly double[] earlier=new double[Size],absolute=new double[Size];
        readonly double[] relative=new double[Size],pooled=new double[Size];
        bool pending;
        // First compare the conditioned offsets with the same offsets
        // pooled across incoming shifts. Then compare that mixture with
        // the original absolute-band forecast. Both gates use past errors.
        struct Gate {
            double power,cross;
            internal double Share {get{return Life.Unit(cross/(power+.0001));}}
            internal void Observe(double xx,double xy){
                power=Retain*power+xx;cross=Retain*cross+xy;
            }
        }
        readonly double[] baseline=new double[Size];
        double previousInterval;
        SpacingMemory spacing;
        internal long Timed {get{return spacing==null?0:spacing.Observations;}}
        Gate context,offset;
        double weight;
        Trial issued;
        internal long Triples {get;private set;}

        internal void Interrupt(){
            pending=false;previousInterval=0;
            if(spacing!=null)spacing.Interrupt();
            Array.Clear(baseline,0,Size);
            Array.Clear(earlier,0,Size);Array.Clear(absolute,0,Size);
            Array.Clear(relative,0,Size);Array.Clear(pooled,0,Size);
        }
        internal void Clear(){
            Interrupt();Triples=0;weight=0;context=offset=default(Gate);spacing=null;
            Array.Clear(joint,0,joint.Length);
            Array.Clear(rows,0,rows.Length);Array.Clear(moves,0,moves.Length);
        }

        // The middle band's share is used once, including when several
        // bands are active. Mixing two independent offset distributions
        // would pair arrivals at one band with departures from another.
        void Learn(double[] middle,double[] end){
            for(int i=0;i<joint.Length;i++)joint[i]*=Retain;
            for(int i=0;i<rows.Length;i++){rows[i]*=Retain;moves[i]*=Retain;}
            for(int p=0;p<Parts;p++){
                int start=p*Bands,part=p*Offsets;
                for(int j=0;j<Bands;j++){
                    double y=middle[start+j];
                    if(y==0)continue;
                    for(int i=0;i<Bands;i++){
                        double pair=earlier[start+i]*y;
                        if(pair==0)continue;
                        int row=part+Zero+j-i;
                        rows[row]+=pair;
                        for(int k=0;k<Bands;k++)
                            joint[row*Offsets+Zero+k-j]+=pair*end[start+k];
                    }
                    for(int k=0;k<Bands;k++)moves[part+Zero+k-j]+=y*end[start+k];
                }
            }
            weight=Retain*weight+1;
            if(Triples<long.MaxValue)Triples++;
        }

        // Each distribution gets one prior vote from its fallback.
        // Return out-of-range mass there too. No clipping or wrapping.
        internal void Issue(double[] first,double[] middle,double[] flat,double[] ordered,double orderShare,
            double interval=0,double lengthContrast=0,double fraction=0){
            double before=previousInterval;
            previousInterval=interval;
            pending=true;
            Array.Copy(first,earlier,Size);
            if(Triples==0)return;
            issued=new Trial{Prior=Triples,OffsetShare=offset.Share,ContextShare=context.Share};
            Array.Clear(relative,0,Size);Array.Clear(pooled,0,Size);
            for(int p=0;p<Parts;p++){
                int start=p*Bands,part=p*Offsets;
                double used=0,common=0;
                for(int j=0;j<Bands;j++){
                    double y=middle[start+j];
                    if(y==0)continue;
                    for(int i=0;i<Bands;i++){
                        if(first[start+i]==0)continue;
                        int row=part+Zero+j-i;
                        double scale=first[start+i]*y/(1+rows[row]);
                        for(int k=0;k<Bands;k++){
                            double vote=scale*joint[row*Offsets+Zero+k-j];
                            relative[start+k]+=vote;used+=vote;
                        }
                    }
                    for(int k=0;k<Bands;k++){
                        double vote=y*moves[part+Zero+k-j]/(1+weight);
                        pooled[start+k]+=vote;common+=vote;
                    }
                }
                for(int k=start;k<start+Bands;k++){
                    absolute[k]=(1-orderShare)*flat[k]+orderShare*ordered[k];
                    pooled[k]+=(1-common)*absolute[k];
                    relative[k]+=(1-used)*pooled[k];
                    double d=pooled[k]+issued.ContextShare*(relative[k]-pooled[k])-absolute[k];
                    baseline[k]=absolute[k]+issued.OffsetShare*d;
                }
            }
            if(before>0&&interval>0){
                if(spacing==null)spacing=new SpacingMemory();
                spacing.Issue(first,middle,baseline,before,interval,lengthContrast,fraction);
            }else if(spacing!=null)spacing.Interrupt();
        }

        // A missing first context cannot supply training data. The
        // first completed triple can train but cannot be scored.
        internal Trial? Complete(double[] middle,double[] end){
            if(!pending)return null;
            Trial? result=null;
            if(Triples>0){
                var t=issued;
                double xx=0,xy=0,cc=0,cy=0;
                for(int k=0;k<Size;k++){
                    double y=end[k]-absolute[k],c=relative[k]-pooled[k];
                    double d=pooled[k]+t.ContextShare*c-absolute[k];
                    t.PooledError+=Math.Abs(end[k]-pooled[k])/(2*Parts);
                    t.RelativeError+=Math.Abs(end[k]-relative[k])/(2*Parts);
                    t.Error+=Math.Abs(y-t.OffsetShare*d)/(2*Parts);
                    cc+=c*c;cy+=c*(end[k]-pooled[k]);
                    xx+=d*d;xy+=y*d;
                }
                context.Observe(cc,cy);offset.Observe(xx,xy);
                if(spacing!=null){
                    t.Timing=spacing.Complete(earlier,middle,end);
                    if(t.Timing.HasValue){
                        t.Duration=spacing.Duration;t.Magnitude=spacing.Magnitude;t.Fill=spacing.Fill;
                    }
                }
                result=t;
            }
            Learn(middle,end);
            pending=false;
            return result;
        }
    }
}
