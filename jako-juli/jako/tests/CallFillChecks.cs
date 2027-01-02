using System;
using System.Globalization;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class FillScore {
            internal double Before,After;
            internal int Count,Supported;
            internal void Note(CallShift.Trial step){
                var previous=step.Magnitude??step.Duration??step.Timing.Value;
                var fit=step.Fill;
                Count++;Before+=previous.Error;After+=fit.HasValue?fit.Value.Error:previous.Error;
                if(!fit.HasValue)return;
                var v=fit.Value;
                if(v.Prior!=previous.Prior||!(v.Contrast>0&&v.Contrast<=1&&v.Share>=0&&v.Share<=1&&
                    v.Error>=0&&v.Error<=1+1e-10))throw new Exception("Invalid clip fraction");
                Supported++;
            }
            internal void Show(string name){
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "    FILL {0} n={1} support={2} previous={3:F7} extra={4:F7}",
                    name,Count,Supported,Before/Count,After/Count));
            }
        }

        // Two equal clips before a step. Keep spectra, direction and
        // third durations paired across the coupled and shuffled arms.
        static void FillTransfer(){
            foreach(string mode in new[]{"coupled","shuffle","reverse","stretch","fixed"}){
                var all=new FillScore();var ends=new FillScore();var first=new FillScore();var second=new FillScore();
                var halfBefore=new FillScore();var halfAfter=new FillScore();
                int wins=0;
                for(int seed=0;seed<64;seed++){
                    var score=new FillScore();
                    var m=new CallTransition();var rng=new Random(31863+seed);
                    var other=new Random(154077+seed);
                    double onset=0;
                    for(int n=0;n<112;n++){
                        int centre=(n<64?3:8)+rng.Next(3);
                        bool up=rng.Next(2)==1;
                        bool longer=mode=="shuffle"?other.Next(2)==1:up;
                        if(mode=="reverse"&&n>=64)longer=!longer;
                        // A half-second clip switches from the larger
                        // fraction during training to the smaller one.
                        double scale=mode=="stretch"&&n>=64?4:1;
                        for(int pos=0;pos<3;pos++){
                            int band=pos<2?centre:centre+(up?1:-1);
                            bool wide=pos==2?rng.Next(2)==1:longer;
                            double length=scale*(mode=="fixed"?.25:wide?.5:.125);
                            var clip=new PeerListening{Start=onset,At=onset+length};
                            m.Observe(clip,SequenceShape(band,band,band),clip.At+.125);
                            onset+=scale;
                            if(mode=="stretch"&&pos==2&&n==63&&longer)
                                halfBefore.Note(m.Latest.Value.Shift.Value);
                            if(n<64)continue;
                            var step=m.Latest.Value.Shift.Value;
                            all.Note(step);score.Note(step);
                            if(pos==2){
                                ends.Note(step);
                                if(n==64)first.Note(step);
                                if(n==65){
                                    second.Note(step);
                                    if(mode=="stretch"&&!longer)halfAfter.Note(step);
                                }
                            }
                        }
                    }
                    if(score.After<score.Before-1e-10)wins++;
                }
                all.Show(mode+" wins="+wins);ends.Show(mode+" endings");first.Show(mode+" first");
                second.Show(mode+" second");
                bool ok=all.Count==9216&&ends.Count==3072&&first.Count==64;
                if(mode=="coupled")ok&=wins>48&&ends.After<ends.Before&&first.After<first.Before;
                // The first ending straddles the tempo change. An onset
                // contrast outside the training span must fall back.
                if(mode=="stretch"){
                    halfBefore.Show("500 ms last training");halfAfter.Show("500 ms second transfer");
                    ok&=first.Supported==0&&first.After==first.Before&&second.Count==64&&
                        second.After<second.Before&&wins>48&&ends.After<ends.Before&&
                        halfBefore.After<halfBefore.Before&&halfAfter.After<halfAfter.Before;
                }
                if(mode=="fixed")ok&=all.Supported==0&&all.After==all.Before;
                if(mode=="shuffle")ok&=Math.Abs(all.After-all.Before)<.01*all.Count;
                if(mode=="reverse")ok&=first.After>first.Before&&ends.After<ends.Before;
                Check(ok,"Kesit payı · "+mode+" · 64 dizide yeni bantlara aktarım ve ilk tahmin");
            }
        }

        static CallShift.TimingTrial FillClock(double finalStart,double finalLength,int copies){
            var m=new CallTransition();
            for(int i=0;i<99;i++){
                double onset=i==98?finalStart:4200000+i;
                double length=i==98?finalLength:i%3==2?.25:i%6<3?.125:.5;
                int band=i%3==2?(i%6==2?3:5):4;
                var code=SequenceShape(band,band,band);
                var exposure=SequenceClip(1+i*copies);
                exposure.DeviceTime=new WordClock(onset+length,0,0,length);
                for(int j=0;j<copies;j++)m.Observe(exposure,code,exposure.At+.1,()=>onset+length+.1);
            }
            var value=m.Latest.Value.Shift.Value.Fill.Value;
            if(value.Prior!=95||m.Timed!=96||value.Share<=0||value.Contrast!=.125)
                throw new Exception("Fraction included wrong interval");
            m.Interrupt();
            var tone=SequenceShape(2,4,4);
            for(int i=1;i<=3;i++)m.Observe(SequenceClip(i),tone,i+.1);
            if(m.Timed!=96||m.Latest.Value.Shift.Value.Fill.HasValue)throw new Exception("Crossed an interruption");
            m.Clear();
            for(int i=1;i<=8;i++)m.Observe(SequenceClip(i),tone,i+.1);
            if(m.Timed!=5||m.Latest.Value.Shift.Value.Fill.HasValue)throw new Exception("Stale clip fraction");
            return value;
        }

        static void FillRank(){
            var shape=SequenceVector(SequenceShape(4,4,4),false);
            var prior=new CallShift.SpacingMemory();var limited=new CallShift.SpacingMemory();
            for(int i=0;i<80;i++){
                double d=(i%5-2)*.2,x=(i%7-3)*.125;
                double f=.4+.2*x*x+.1*d+.1*Math.Abs(d);
                prior.Issue(shape,shape,shape,1-x,1+x,d,f);
                prior.Complete(shape,shape,shape);
                if(prior.Fill.HasValue)throw new Exception("Redundant fraction received credit");
                limited.Issue(shape,shape,shape,1,1,d,.3+.2*(i%2));
                limited.Complete(shape,shape,shape);
            }
            bool constantTempo=limited.Fill.HasValue;
            limited.Issue(shape,shape,shape,1,2,.2,.3);
            limited.Complete(shape,shape,shape);
            Check(constantTempo&&!limited.Fill.HasValue,
                "Sabit tempoda ek bilgi ayrılıyor, önceki değişkenlerle açıklanan pay ve destek dışı sorgu eleniyor");
        }

        static void CallFillChecks(){
            var a=FillClock(4200098,.125,1);var b=FillClock(4200102,.625,4);
            Check(a.Equals(b),"Kesit payı · tekrarlı teslim ve tahmin edilen sesin zamanı önceki kanıtı değiştirmiyor");
            FillRank();
            FillTransfer();
        }
    }
}
