using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // The last landing supplies the prior pressure. The opposite foot
        // stays put. Neither pressure nor colour alone resolves the outcome.
        static double ContextStride(int mode,string dir){
            var b=Fresh();var soles=b.Attention.Soles;var map=b.Mind.Travel.Grips[1];
            var pose=new BirdMotion();var a=pose.Feet[0];var z=pose.Feet[1];
            int sample=0,seed=b.Seed;var action=b.Action;
            var stamp=CameraEpoch;var random=new Random(846921);
            Action next=()=>{
                sample++;b.Time=120+sample/25;b.Fraction=.04*(sample%25);
                stamp=CameraEpoch.AddMilliseconds(40*sample);
            };
            double total=0;bool prior=false;
            var forecast=new double[GripMemory.Pads];
            for(int n=0;n<160;n++){
                bool red=random.Next(2)==1,independent=random.Next(2)==1;
                bool reverse=mode==1||mode==4&&n<64;
                bool far=mode==2?independent:(prior!=red)!=reverse;
                a.X=-.105;z.X=prior?.38:.105;a.Load=z.Load=.5;a.Grip=z.Grip=1;z.Lift=0;
                next();soles.Observe(b,pose,stamp);
                a.Load=1;z.Lift=.09;z.Grip=z.Load=0;next();
                int rgb=n<128?(red?0xE65A14:0x145AE6):(red?0xD75818:0x1858D7);
                var frame=GripSurfaceView(stamp,a.Palm,rgb,mode==3);
                if(!b.Mind.Vision.Spatial.Receive(frame,stamp))throw new Exception("Taban görüntüsü ulaşmadı");
                soles.Observe(b,pose,stamp);
                for(int k=0;k<forecast.Length;k++)
                    forecast[k]=soles.Expected(1,k/3,k%3)??-1;
                for(int k=0;k<4;k++)soles.Observe(b,pose,stamp);
                if(mode==0){
                    next();b.Mind.Vision.Spatial.Receive(GripSurfaceView(stamp,a.Palm,0x33A055),stamp);
                    soles.Observe(b,pose,stamp);
                    for(int k=0;k<forecast.Length;k++)
                        if(forecast[k]!=(soles.Expected(1,k/3,k%3)??-1))
                            throw new Exception("Yeni görüntü önceki tahmini değiştirdi");
                }
                // Disarm learning before the 32 held-out contacts.
                if(n>=128)soles.Clear();
                a.Load=z.Load=.5;z.Lift=0;z.Grip=1;prior=far;z.X=far?.38:.105;
                next();soles.Observe(b,pose,stamp);
                if(n>=128)for(int k=0;k<forecast.Length;k++)
                    total+=Math.Abs(forecast[k]-soles.Signal(1,k/3,k%3)/z.Load);
            }
            if(map.Transfers!=128||map.Sequences.Count!=2||b.Seed!=seed||b.Action!=action||!map.Valid()||
                map.Sequences.Any(g=>mode==3?g.Context!=null:g.Context==null||g.Context.Sightings!=g.Samples))
                throw new Exception("Kavrama kaydı, görsel kanıt sayısı veya karar durumu değişti");
            if(mode==0){
                var store=new Store(dir);store.Save(b);var restored=Store.Read(store.FileName);
                var saved=restored.Mind.Travel.Grips[1];
                Check(saved.Valid()&&SameGripSequences(map,saved)&&saved.Sequences.Zip(map.Sequences,(u,v)=>
                    u.Context.Links.SequenceEqual(v.Context.Links)&&u.Context.Mean.SequenceEqual(v.Context.Mean)&&
                    u.Context.Checks==v.Context.Checks&&u.Context.Sightings==v.Context.Sightings).All(x=>x)&&
                    restored.Mind.Vision.Spatial.Last==null,"Tutuşun ortak bağlantıları görüntü taşımadan kayıttan dönüyor");
                var group=saved.Sequences.First();var context=group.Context;
                context.Sightings++;bool invalid=!saved.Valid();context.Sightings--;
                double cross=context.Cross;context.Cross=1;invalid&=!saved.Valid();context.Cross=cross;
                context.Links[0]=double.NaN;invalid&=!saved.Valid();group.Context=null;
                Check(invalid&&saved.Valid(),"Fazla ve tutarsız ortak kanıt reddediliyor, eski basınç dizisi geçerli kalıyor");
            }
            return total/(32*GripMemory.Pads);
        }

        static void GripContextChecks(string dir){
            var error=Enumerable.Range(0,5).Select(m=>ContextStride(m,dir)).ToArray();
            Console.WriteLine("    Ortak tutuş · düz / ters / bağımsız / örtülü / değişen {0}",
                String.Join(" / ",error.Select(x=>x.ToString("F6"))));
            Check(error[3]>.005&&Math.Max(error[0],error[1])<.2*error[3],
                "Önceki yük ile yeni rengin birlikte ayırdığı iki ters ilişki yeni tonlara aktarılıyor");
            Check(error[2]>.7*error[3]&&error[2]<1.3*error[3]&&error[4]<.3*error[3],
                "Bağımsız renkte yapay başarı yok, yön değiştiren ilişki yeniden öğrenilebiliyor");

            var model=new GripContext();var baseline=Enumerable.Repeat(.5,GripMemory.Pads).ToArray();
            var result=new double[GripMemory.Pads];double weight;
            for(int i=0;i<60;i++){
                var tone=new GripTone{RedGreen=i%2==0?.2:-.2};
                bool eligible=model.Forecast(tone,result,out weight);
                if(i<7&&weight!=0)throw new Exception("Yeterli karşılaştırma olmadan etkinleşti");
                var observed=Enumerable.Repeat(.5+tone.RedGreen,GripMemory.Pads).ToArray();
                model.Learn(tone,baseline,eligible?result:null,observed);
                if(!model.Valid(i+1))throw new Exception("Ortak bağlantı geçersiz");
            }
            Check(model.Forecast(new GripTone{RedGreen=.16},result,out weight)&&weight>.9&&
                !model.Forecast(new GripTone{RedGreen=.8},result,out weight)&&
                !model.Forecast(new GripTone{RedGreen=model.Red,BlueYellow=.02},result,out weight)&&weight==0,
                "Desteklenmeyen renk yönü ve uç değer ortak tahminin dışında kalıyor");
        }
    }
}
