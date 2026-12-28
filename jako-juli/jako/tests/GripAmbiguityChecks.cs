using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Two tactile histories with opposite colour associations. The
        // support pressure or the preceding pressure lies between them.
        static double GripBoundary(bool paired,int side,bool reverse,double offset,out bool assigned,bool replace=false){
            var bird=Fresh();var pose=new BirdMotion();var step=new GripTransfer();
            var seed=bird.Seed;var action=bird.Action;var intent=bird.Mind.Intention;
            var map=bird.Mind.Travel.Grips[side];
            var moving=pose.Feet[side];var support=pose.Feet[1-side];
            Func<double,double[]> pads=x=>Enumerable.Repeat(x,GripMemory.Pads).ToArray();
            double radius=paired?1.0/256:1.0/64;
            map.Transfers=128;map.CueMean=pads(.5);map.TouchMean=pads(.5);
            if(paired)map.Fields.Add(new GripMemory.Field{Samples=128,Centre=pads(.5),Result=pads(.5)});
            foreach(int sign in new[]{-1,1}){
                var colour=new GripColour();var context=new GripContext();
                var raw=pads(0);var baseline=pads(.5);
                for(int n=0;n<64;n++){
                    var t=new GripTone{RedGreen=(n%2==0?1:-1)*2.0/9};
                    var observed=pads(.5+sign*t.RedGreen);
                    if(paired){
                        double weight;
                        bool ready=context.Forecast(t,raw,out weight);
                        context.Learn(t,baseline,ready?raw:null,observed);
                    }else{
                        colour.Predict(t,baseline,raw);
                        colour.Learn(t,baseline,raw,observed);
                    }
                }
                var centre=pads(.5+sign*radius);
                if(paired)map.Sequences.Add(new GripSequence{Samples=64,Previous=centre,
                    Support=pads(.5),Result=baseline,Context=context});
                else map.Fields.Add(new GripMemory.Field{Samples=64,Centre=centre,Result=baseline,Colour=colour});
            }
            if(reverse){map.Fields.Reverse();map.Sequences.Reverse();}
            if(!map.Valid())throw new Exception("Tutuş geçmişi geçersiz");
            var signals=new double[2*GripMemory.Pads];
            double query=.5+offset*radius;
            Func<int,double,double?> read=(tick,value)=>{
                for(int i=0;i<GripMemory.Pads;i++){
                    signals[side*GripMemory.Pads+i]=moving.Load*value;
                    signals[(1-side)*GripMemory.Pads+i]=support.Load*(paired?.5:query);
                }
                return step.Observe(bird,side,pose,signals,.04*tick,CameraEpoch.AddMilliseconds(40*tick));
            };
            support.X=side==1?-.105:.105;moving.X=-support.X;
            moving.Grip=support.Grip=1;moving.Load=support.Load=.5;
            read(0,paired?query:.5);
            moving.Lift=.09;moving.Load=moving.Grip=0;support.Load=1;
            var at=CameraEpoch.AddMilliseconds(40);
            var view=GripSurfaceView(at,support.Palm,0xC86496);
            if(side==0){view.Eyes.RightPalm=support.Palm;view.Eyes.LeftPalm=null;}
            if(!bird.Mind.Vision.Spatial.Receive(view,at))throw new Exception("Ölçüm göz ağına ulaşmadı");
            read(1,0);
            double result=step.Expected(0).Value;
            if(replace){
                var original=map.Fields[1].Colour;
                map.Fields[1].Colour=map.Fields[0].Colour;
                map.Fields[0].Colour=original;
            }
            moving.Lift=0;moving.Grip=1;moving.Load=support.Load=.5;
            var error=read(2,.64);
            if(!error.HasValue||!Near(error.Value,Math.Abs(result-.64))||!map.Valid()||
                bird.Seed!=seed||bird.Action!=action||bird.Mind.Intention!=intent)
                throw new Exception("Tutuşun donmuş tahmini, kaydı veya niyet değişti");
            assigned=paired?map.Sequences.Any(g=>g.Samples!=64||g.Context.Sightings!=64):
                map.Fields.Any(f=>f.Samples!=64||f.Colour.Sightings!=64);
            if(replace&&(map.Fields[1].Colour.Compared!=63||map.Fields[1].Colour.Sightings!=65))
                throw new Exception("Yeni renk izi önceki tahminin puanını devraldı");
            return result;
        }

        static void GripAmbiguityChecks(){
            foreach(bool paired in new[]{false,true})foreach(int side in new[]{0,1}){
                bool a,b;
                double left=GripBoundary(paired,side,false,0,out a);
                double right=GripBoundary(paired,side,true,0,out b);
                Console.WriteLine("    Tutuş sınırı · çift {0}, ayak {1}, iki sıra {2:F6} / {3:F6}",paired,side,left,right);
                Check(!a&&!b&&Near(left,.5)&&Near(right,.5),
                    "Tutuş sınırı · eşit uzaklıkta kayıt sırası renk kanıtı seçmiyor · çift "+paired+" · ayak "+side);
                double low=GripBoundary(paired,side,false,-1,out a);
                double high=GripBoundary(paired,side,false,1,out b);
                Check(a&&b&&low<.32&&high>.68,
                    "Belirgin iki basınç örüntüsünün zıt renk ilişkileri korunuyor · çift "+paired+" · ayak "+side);
                double below=GripBoundary(paired,side,true,-.0001,out a);
                double above=GripBoundary(paired,side,false,.0001,out b);
                Console.WriteLine("    Sınırın iki yanında {0:F6} / {1:F6}",below,above);
                Check(a&&b&&below<above&&above-below<.001,
                    "Tutuş sınırı · küçük basınç farkı beklentiyi birden tersine çevirmiyor · çift "+paired+" · ayak "+side);
            }
            bool recorded;
            double prior=GripBoundary(false,1,false,1,out recorded);
            double replaced=GripBoundary(false,1,false,1,out recorded,true);
            Check(recorded&&Near(prior,replaced),"Değiştirilen renk izi ölçümü alıyor, kendisine ait olmayan tahminle puanlanmıyor");

            var map=new GripMemory{Transfers=8};
            var cue=Enumerable.Repeat(.5,GripMemory.Pads).ToArray();
            foreach(double x in new[]{.5,.5,.5+1e-16})
                map.Fields.Add(new GripMemory.Field{Centre=Enumerable.Repeat(x,GripMemory.Pads).ToArray(),Samples=2,Result=cue});
            var expected=new double[GripMemory.Pads];
            for(int i=0;i<16;i++){
                map.Forecast(cue,expected);
                map.Learn(cue,expected,cue);
                map.Fields.Reverse();
            }
            Check(map.Valid()&&map.Transfers==8&&map.Fields.Count==3&&map.Fields.All(f=>f.Samples==2),
                "Aynı merkezdeki belirsiz temaslar yeni kayıt üretmiyor ve eski genel kanıtı değiştirmiyor");
        }
    }
}
