using System;
using System.Collections.Generic;

namespace Tunek
{
    // Outcome statistics for sensory onsets. No action identifiers or motor outputs.
    // Both moments have the same learning rate, with zero as the initial prior.
    public sealed class AffectiveMemory
    {
        const int Count=SensoryCircuit.Channels;
        public double[] Mean=new double[Count],Second=new double[Count],Evidence=new double[Count];
        public double Tone,Activation,Updated;
        public int Episodes;
        public OutcomeCalibration Calibration;
        public BodyOutcomes Body;
        internal OutcomeForecast Forecast(int cue){
            if(cue<0||cue>=Count||Evidence[cue]<.35)return new OutcomeForecast();
            double support=0,total=0;
            for(int i=0;i<Count;i++)if(i!=cue){support+=Evidence[i];total+=Mean[i];}
            if(support<.35)return new OutcomeForecast();
            return new OutcomeForecast{Available=true,Cue=cue,Specific=Mean[cue]/Evidence[cue],Other=total/support};
        }

        // A silence deadline can fall between consecutive observations.
        // Keep only the overwritten gain inputs from that short interval,
        // never a sensor sample. This transient history is not serialized.
        struct Change {
            internal int Cue;
            internal double At,Previous,Mean,Consistency,Tone,Activation;
        }
        readonly List<Change> recent=new List<Change>();

        static double MoodAt(double tone,double age){return tone*Math.Exp(-Math.Max(0,age)/240);}
        static double ArousalAt(double activation,double age){return activation*Math.Exp(-Math.Max(0,age)/30);}
        internal double Mood(double now){return MoodAt(Tone,now-Updated);}
        internal double Arousal(double now){return ArousalAt(Activation,now-Updated);}
        internal double Reliability(int cue){
            // Mean and Second include an unused zero prior. Spread is a
            // property of observed outcomes only. Compute evidence times
            // their standard deviation without dividing by sparse support.
            double evidence=Evidence[cue];
            double dispersion=Math.Sqrt(Math.Max(0,evidence*Second[cue]-Mean[cue]*Mean[cue]));
            return Math.Max(0,evidence-dispersion);
        }
        internal double Gain(int cue,double now){
            // A consistent history reduces plasticity. A mismatch with the
            // current state reopens it, without rewarding any particular choice.
            // Let consistency influence later learning gradually. A single
            // observation has no spread but provides little support.
            double consistent=Evidence[cue]*Reliability(cue),mean=Mean[cue];
            double at=Updated,tone=Tone,activation=Activation;
            if(at-now>SensoryTrace.MaxGap)return 1;
            for(int i=recent.Count-1;at-now>SensoryTrace.TimeTolerance&&i>=0;i--){
                var before=recent[i];
                at=before.Previous;tone=before.Tone;activation=before.Activation;
                if(before.Cue==cue){mean=before.Mean;consistent=before.Consistency;}
            }
            if(at-now>SensoryTrace.TimeTolerance)return 1;
            double mismatch=.5*Math.Abs(MoodAt(tone,now-at)-mean);
            return 1+.22*ArousalAt(activation,now-at)+consistent*(.24*mismatch-.16);
        }
        internal void Observe(int cue,double outcome,double now,double credit,double plasticity,OutcomeForecast forecast=default(OutcomeForecast),
            BodyPrediction prediction=null,double[] beforeBody=null,double[] afterBody=null){
            if(cue<0||cue>=Count||!(now>=Updated&&now<=1e12)||!SensoryTrace.Finite(outcome)||
                !SensoryTrace.Finite(credit)||!SensoryTrace.Finite(plasticity)||credit<=0||plasticity<=0)return;
            while(recent.Count>0&&now-recent[0].At>SensoryTrace.MaxGap)recent.RemoveAt(0);
            recent.Add(new Change{At=now,Previous=Updated,Cue=cue,Mean=Mean[cue],
                Consistency=Evidence[cue]*Reliability(cue),Tone=Tone,Activation=Activation});
            double weight=Life.Unit(credit),rate=Math.Min(.35,.19*weight*plasticity);
            BodyOutcomes.Record(this,cue,prediction,beforeBody,afterBody,rate,weight);
            double value=Math.Tanh(outcome);
            if(forecast.Available&&forecast.Cue==cue){
                if(Calibration==null)Calibration=new OutcomeCalibration();
                Calibration.Score(forecast,value,weight);
            }
            double surprise=Math.Abs(value-Mean[cue]);
            double mood=Mood(now),arousal=Arousal(now);
            Tone=mood+.25*weight*(value-mood);
            Activation=arousal+.37*weight*(Math.Min(1,surprise)-arousal);
            Mean[cue]+=rate*(value-Mean[cue]);
            Second[cue]+=rate*(value*value-Second[cue]);
            Evidence[cue]+=rate*(1-Evidence[cue]);
            Updated=now;Episodes=Math.Min(1000000000,Episodes+1);
        }
        internal bool Valid(){
            if(Calibration!=null&&!Calibration.Valid()||Body!=null&&!Body.Valid(Episodes))return false;
            if(Mean==null||Second==null||Evidence==null||Mean.Length!=Count||Second.Length!=Count||Evidence.Length!=Count||
                !(Math.Abs(Tone)<=1&&Activation>=0&&Activation<=1&&Updated>=0&&Updated<=1e12&&Episodes>=0&&Episodes<=1000000000))return false;
            for(int i=0;i<Count;i++)
                if(!(Math.Abs(Mean[i])<=1&&Second[i]>=0&&Second[i]<=1&&Evidence[i]>=0&&Evidence[i]<=1&&
                    Second[i]<=Evidence[i]+1e-10&&Mean[i]*Mean[i]<=Second[i]*Evidence[i]+1e-10))return false;
            return true;
        }
    }
}
