using System;
using Shear=Tunek.HeatWaterBalance.ShearTrace;
using Impact=Tunek.HeatWaterBalance.ObliqueContact;

namespace Tunek
{
    public static partial class Checks
    {
        static void GainHistory(int seed,Shear.RelayGain history,bool wide){
            // Repeat identical loads in each block. Only sensitivity
            // changes, and only after the reference block has ended.
            for(int block=0;block<5;block++){
                var rng=new Random(seed);
                double spread=block==0||!wide?0:.5;
                for(int i=0;i<64;i++){
                    int serial=block*64+i+1;
                    double entry=.17+.16*rng.NextDouble();
                    double start=35+rng.NextDouble()*4,centre=rng.NextDouble();
                    bool roll=i%2==0;
                    var m=new Impact(entry,-.15,1,.25+.75*rng.NextDouble(),.01025,.13,-.05,
                        .2+.4*rng.NextDouble(),.25,2,roll?2:0,roll ? .13 : 0);
                    double gain=history.Value;
                    var a=SiteRecord(m,start,centre-.125,.001,null,spread,gain);
                    var b=SiteRecord(m,start,centre+.125,.001,null,spread,gain);
                    if(!history.Observe(serial,a,b)||history.Observe(serial,b,a))
                        throw new Exception("Gain evidence missing or duplicated");
                    if((serial<64&&history.Reference!=0)||(serial>=64&&history.Reference<=0)||
                        (serial<=64||serial%16!=0)&&gain!=history.Value)
                        throw new Exception("Gain clock advanced early");
                }
            }
        }

        static void GainTransfer(){
            const int runs=16;
            var idle=new Shear(true,24);
            for(int t=0;t<250;t++)idle.Observe(0);
            var quiet=ShearBudget(idle,0);
            var fixedSlide=new SiteSeries();var scaledSlide=new SiteSeries();
            var fixedRoll=new SiteSeries();var scaledRoll=new SiteSeries();
            double min=2,max=.5,total=0,drift=0;
            for(int run=0;run<runs;run++){
                var history=new Shear.RelayGain();
                var control=new Shear.RelayGain();
                GainHistory(8264+run,history,true);
                GainHistory(8264+run,control,false);
                if(control.Reference!=history.Reference)throw new Exception("Future sensitivity changed the past");
                drift=Math.Max(drift,Math.Abs(control.Value-1));
                double g=history.Value;
                min=Math.Min(min,g);max=Math.Max(max,g);total+=g;
                var rng=new Random(1952+run);
                // No further gain updates. Use a new pitch, new phases
                // and changed incoming speeds on a moving support.
                for(int i=0;i<64;i++){
                    double speed=170+160*rng.NextDouble(),gap=speed*(.004+.003*rng.NextDouble());
                    var entry=SwitchedEntry(gap,speed,0,i%2==0?-400:400,.003);
                    double start=32+entry[0],phase=rng.NextDouble();
                    double bounce=.25+.75*rng.NextDouble(),friction=.2+.4*rng.NextDouble();
                    var slide=new Impact(entry[1]*.001,-.15,1,bounce,.01025,.13,-.05,friction,.25,2);
                    var roll=new Impact(entry[1]*.001,-.15,1,bounce,.01025,.13,-.05,friction,.25,2,2,.13);
                    fixedSlide.Score(slide,start,phase,.00135,.5,quiet);
                    scaledSlide.Score(slide,start,phase,.00135,.5,quiet,g);
                    fixedRoll.Score(roll,start,phase,.00135,.5,quiet);
                    scaledRoll.Score(roll,start,phase,.00135,.5,quiet,g);
                }
            }
            Console.WriteLine("    Population gain mean {0:F7} range {1:F7} to {2:F7} control deviation {3:F7}",
                total/runs,min,max,drift);
            fixedSlide.Show(.00135,false,.5);scaledSlide.Show(.00135,false,.5);
            fixedRoll.Show(.00135,true,.5);scaledRoll.Show(.00135,true,.5);
            Check(min>1&&max<2&&drift<min-1&&fixedSlide.FromRelease==1024&&scaledSlide.FromRelease==1024&&
                fixedSlide.Positive==458&&fixedSlide.Negative==34&&scaledSlide.Positive==476&&scaledSlide.Negative==231&&
                scaledSlide.Missing<fixedSlide.Missing&&scaledSlide.Cost>fixedSlide.Cost,
                "Önceki salım ve aktarım oranıyla öğrenilen kazanç sessiz bölge sayısını azaltırken ters işaretleri artırabiliyor");
            Check(fixedRoll.Positive+fixedRoll.Negative==137&&scaledRoll.Positive+scaledRoll.Negative==249&&
                fixedRoll.FromRelease==scaledRoll.FromRelease&&fixedRoll.ReleaseOpposite==scaledRoll.ReleaseOpposite,
                "Kaymasız kontrolün salımı aynı kalırken aktarım kazancı yanıltıcı sıra sayısını artırabiliyor");
        }
    }
}
