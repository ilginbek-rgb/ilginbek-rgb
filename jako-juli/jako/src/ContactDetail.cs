using System;

namespace Tunek
{
    // Narrow, overlapping speed fields for one skin region or the face
    // input. They learn outcomes, never an action or a preferred speed.
    public sealed class ContactDetail
    {
        const int Spans=16;
        public double[] Mean=new double[Spans+1],Mass=new double[Spans+1];
        // Keep the original XML elements. A prior save has one pooled
        // comparison and no information about where it was earned.
        readonly ContactConfidence pooled=new ContactConfidence();
        public double Evidence {get{return pooled.Evidence;}set{pooled.Evidence=value;}}
        public double Squares {get{return pooled.Squares;}set{pooled.Squares=value;}}
        public double BroadLoss {get{return pooled.BroadLoss;}set{pooled.BroadLoss=value;}}
        public double FineLoss {get{return pooled.FineLoss;}set{pooled.FineLoss=value;}}
        public double GapSecond {get{return pooled.GapSecond;}set{pooled.GapSecond=value;}}
        public ContactCorrection Errors;
        public ContactConfidence[] Fields;

        internal double Influence {get{return pooled.Influence;}}

        double Confidence(int i,double shared){
            var field=Fields==null?null:Fields[i];
            // A well tested distinction need not vanish because other
            // speeds stopped being informative. A sparse field defers to
            // the common estimate. Never add the same evidence twice.
            return field==null?shared:Math.Max(shared,field.Evidence*field.Influence);
        }
        void CompareAt(int i,double rate,double change,double broadLoss,double fineLoss,double fine,double value){
            if(!(rate>0))return;
            var field=Fields==null?null:Fields[i];
            // Only a supported change of speed can establish a field
            // comparison. At an established field, a new outcome at the
            // same speed can still correct a previously poor prediction.
            double comparison=rate*change;
            if(comparison>0){
                if(Fields==null)Fields=new ContactConfidence[Spans+1];
                if(field==null)field=Fields[i]=new ContactConfidence();
                field.Score(comparison,broadLoss,fineLoss);
            }
            // The paired comparison runs at 1/8 of the learning step.
            // Recent errors use twice that underlying step, capped at
            // 0.64 before weighting by activation and previous support.
            if(field!=null)field.Calibrate(16*rate,fine,value);
        }
        double Discount(int i,double prediction){
            var field=Fields[i];
            return field==null?0:field.Discount(prediction);
        }
        // The two active fields share a single unit of activation. Outside
        // their experienced range the original forecast stays intact.
        double Correction(int i,double right,double broad){
            return (1-right)*Mass[i]*(Mean[i]-broad)+right*Mass[i+1]*(Mean[i+1]-broad);
        }
        internal double Adjust(double speed,double broad){
            double x=Spans*speed;
            int i=Math.Min(Spans-1,(int)x);
            double shared=Influence,right=x-i;
            double a=Confidence(i,shared),b=Confidence(i+1,shared);
            double raw=a==b?broad+a*Correction(i,right,broad):
                broad+(1-right)*a*Mass[i]*(Mean[i]-broad)+right*b*Mass[i+1]*(Mean[i+1]-broad);
            if(Fields==null||raw==0)return raw;
            // Read only. Neither the stored means nor exposure counts
            // change when an uncertain forecast is attenuated.
            double discount=(1-right)*Discount(i,raw)+right*Discount(i+1,raw);
            return raw*(1-discount);
        }
        void Update(int i,double value,double rate,double limit,double adjustment){
            if(rate<=0)return;
            // A correction changes only the estimate, never the number
            // of exposures. The first outcome still sets an empty mean.
            Mass[i]+=rate*(1-Mass[i]);
            double gain=rate/Mass[i];
            gain+=adjustment*(adjustment>0?Math.Max(0,limit-gain):gain*(1-gain));
            Mean[i]+=gain*(value-Mean[i]);
        }
        double ExtraMass(int i){
            // The broad model already has centers at 0, 1/2 and 1.
            // Their exposure alone cannot validate a finer subdivision.
            return i%(Spans/2)==0?0:Mass[i];
        }
        internal void Observe(double speed,double value,double broad,double step,ContactTransfer history){
            double x=Spans*speed;
            // Integrating the same stroke at another frame rate can leave
            // a rounding residue at a knot. Do not initialize a new field.
            if(Math.Abs(x-Math.Round(x))<=Spans*1e-12)x=Math.Round(x);
            int i=Math.Min(Spans-1,(int)x);
            double right=x-i,left=1-right,adjustment=0;
            if(history.Mass>0){
                // Score the two forecasts on exactly the same encounter,
                // before changing either one. Holding one speed cannot
                // establish whether a finer distinction is informative.
                double low=left*ExtraMass(i),high=right*ExtraMass(i+1);
                double distance=Math.Abs(speed-history.LastSpeed);
                double change=distance<=1e-12?0:Math.Min(1,Spans*distance);
                double fine=broad+Correction(i,right,broad);
                double a=(broad-value)*(broad-value),b=(fine-value)*(fine-value);
                // A new outcome at the same speed tells us about a local
                // mistake even though it cannot validate speed transfer.
                double support=left*Mass[i]+right*Mass[i+1];
                double error=(value-fine)*support;
                if(support==0)Errors=null;
                else if(Errors==null)Errors=new ContactCorrection{Last=error};
                else adjustment=Errors.Observe(error,support,change,Evidence>0?FineLoss/Evidence:0,step);
                // Partition the same comparison according to prior support.
                // An unvisited field neither gains nor loses local evidence.
                pooled.Score(step/8*(low+high)*change,a,b);
                CompareAt(i,step/8*low,change,a,b,fine,value);
                CompareAt(i+1,step/8*high,change,a,b,fine,value);
            }else Errors=null;
            // Normalize the extra gain over both active fields. Two
            // half-activations must not halve the speed of correction.
            double limit=Math.Min(.5,3*step)/(left*left+right*right);
            Update(i,value,step*left,limit*left,adjustment);
            Update(i+1,value,step*right,limit*right,adjustment);
        }
        internal bool Valid(int episodes,double slow,double middle,double fast){
            if(episodes<=0||Mass==null||Mean==null||Mass.Length!=Spans+1||Mean.Length!=Mass.Length)return false;
            if(Fields!=null&&Fields.Length!=Mass.Length)return false;
            double total=0,extra=0,maximum=0,compared=0;
            for(int i=0;i<Mass.Length;i++){
                if(!(Mass[i]>=0&&Mass[i]<=1&&Math.Abs(Mean[i])<=1&&(Mass[i]>0||Mean[i]==0)))return false;
                // A narrow field cannot have been exposed without the
                // broader fields covering it. The largest slope ratio is 8.
                double limit=i<Spans/2?slow:i>Spans/2?fast:middle;
                if(i>0&&i<Spans)limit=Math.Min(limit,middle);
                if(Mass[i]>Spans/2*limit+1e-10)return false;
                total+=Mass[i];extra+=ExtraMass(i);
                maximum=Math.Max(maximum,Mass[i]);
                if(Fields==null||Fields[i]==null)continue;
                var field=Fields[i];
                if(!field.Valid(episodes,Mass[i])||field.Evidence<=0||ExtraMass(i)<=0||
                    field.Evidence>Math.Min(ExtraMass(i),Evidence)+1e-10)return false;
                compared+=field.Evidence;
            }
            return (Errors==null||Errors.Valid(episodes,maximum))&&
                total<=.32*episodes+1e-10&&pooled.Valid(episodes)&&(extra>0||Evidence==0)&&
                (Fields==null||Evidence>0&&compared>0&&compared<=.04*(episodes-1)+1e-10);
        }
    }
}
