using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Only one digit moves. The whole-foot traffic on each dynamic
        // channel is then an independent count and clock for that digit.
        static void CentreClockChecks(){
            var g=new ForecastGrip();
            var rng=new Random(49211);
            int uneven=0,single=0;
            for(int n=0;n<64;n++){
                int moving=n%8;
                g.Units.Clear();
                double p=.5;
                for(int t=0;t<=250;t++){
                    if(t>0&&t%40==7&&(n%4!=0||t==7))p=rng.Next(2)==0?.06:.94;
                    for(int i=0;i<24;i++)g.Pads[i]=i/3==moving?p:.5;
                    g.Units.Observe(10+(400*n+t)*.001,g.Pads,g.Memory.Input);
                }
                var x=g.Memory.Input;
                if(x.Tick!=250)throw new Exception("Missing input window");
                var total=new int[2];var time=new double[2];
                for(int c=0;c<2;c++)for(int t=1;t<=250;t++){
                    int spikes=g.Units.RawFoot(t,moving/4,c+1).RelayPulses;
                    total[c]+=spikes;time[c]+=(t-.5)*spikes;
                }
                int count=Math.Min(total[0],total[1]);
                if(count==0)single++;
                else if(total[0]!=total[1])uneven++;
                double centre=count==0?0:(time[0]/total[0]+time[1]/total[1])/250-1;
                if(x.Opposed[moving]!=count||!NearToe(x.OpposedTime[moving],centre))
                    throw new Exception("Channel centres did not have equal weight");
                for(int d=0;d<8;d++)if(d!=moving&&(x.Opposed[d]!=0||x.OpposedTime[d]!=0))
                    throw new Exception("A quiet digit inherited timing");
            }
            Check(uneven>0&&single>0,"64 duyusal aralıkta eşit olmayan atım sayıları ve tek yönlü giriş bağımsız zaman hesabıyla uyuşuyor");
        }

        static void CentreSubsetChecks(){
            var fit=new GripOpposition.Fit();var reader=new GripOpposition();
            var x=new[]{1,1,1,1,0,0,0,0};
            var centres=new[]{-.1,.1,.1,-.1,.9,.7,-.8,0};
            var start=Enumerable.Repeat(.125,8).ToArray();
            var pads=new double[24];
            pads[3]=pads[6]=.25;
            for(int i=4;i<8;i++)pads[3*i]=.125;
            for(int n=0;n<48;n++){
                reader.IssueTiming(x,centres,start,fit);
                reader.Score(pads,start,.25,ref fit);
            }
            // Larger contrast forces clipping on the two earlier toes.
            // A common delay and a change to an excluded toe are invisible.
            var wide=new[]{-.8,.6,.6,-.8,0,0,0,0};
            reader.IssueTiming(x,wide,start,fit);
            var expected=reader.Forecast.ToArray();
            var later=wide.Select(v=>v+.15).ToArray();later[6]=-.7;
            reader.IssueTiming(x,later,start,fit);
            if(!NearToe(expected.Sum(),1)||expected.Min()<0||expected[1]<.24||
                !expected.Zip(reader.Forecast,NearToe).All(v=>v)||expected.Skip(4).Any(v=>v!=.125))
                throw new Exception("Timing spread outside the active group");
            foreach(int n in new[]{0,1,4,8}){
                var active=Enumerable.Range(0,8).Select(i=>i<n?1:0).ToArray();
                var input=n<2?wide:Enumerable.Repeat(.27,8).ToArray();
                reader.IssueTiming(active,input,start,fit);
                var p=reader.Score(pads,start,.25,ref fit);
                if(p.Distinct||p.Error!=.25||fit.Examples!=48||!reader.Forecast.SequenceEqual(start))
                    throw new Exception("Common or missing timing supplied evidence");
            }
            Check(true,"Ortak gecikme iptal oluyor. Zamanı bilinmeyen parmakların yük payı sınırda da korunuyor");
        }

        static void CentreLifecycleChecks(){
            var g=new ForecastGrip();
            CentreInput(g,0,false,false,2);
            for(int t=300;t<=500;t+=50)g.Read(t,.58);
            g.Read(500,.42);g.Read(501,.42);
            if(g.Memory.Latest.HasValue||g.Memory.OpposedTimeExamples!=0)
                throw new Exception("A replaced observation counted");
            g.Units.Clear();CentreInput(g,650,false,false,1);
            for(int t=950;t<=1150;t+=50)g.Read(t,.58);
            g.Read(1151,.58);
            if(g.Memory.OpposedTimeExamples!=1)throw new Exception("Confirmation lost");
            g.Trace.Clear();
            Check(g.Memory.OpposedTimeExamples==0&&!g.Memory.Latest.HasValue,
                "Aynı andaki yük düzeltmesi bekleyen zaman bağlantısını siliyor. Temizlenen oturumda bağlantı kalmıyor");
        }

        // Test timing after the count fit, including an outcome predicted
        // by count alone. Rotate both contrasts independently between toes.
        static void CentreControls(){
            const int runs=48,train=48,tail=96;
            for(int mode=0;mode<3;mode++){
                double before=0,after=0;
                int better=0;
                for(int s=0;s<runs;s++){
                    var rng=new Random(7317+s*53);
                    var fit=new GripRelay.Fit();var relay=new GripRelay();
                    var x=new GripForecast.Sample();var y=new GripForecast.Sample();
                    for(int i=0;i<24;i++)x.Pressure[i]=x.Fast[i]=x.Slow[i]=1.0/24;
                    double gain=0;
                    for(int n=0;n<train+tail;n++){
                        int count=rng.Next(8),order=rng.Next(8);
                        for(int i=0;i<8;i++){
                            x.Opposed[i]=(i+count)%8<4?2:1;
                            x.OpposedTime[i]=(i+order)%8<4?.32:-.32;
                        }
                        relay.Issue(x,new GripForecast.Mixture(0,0),fit);
                        double noise=.1*(rng.NextDouble()-.5);
                        double link=mode==0?0:mode==2&&n>=train?-.04:.04;
                        for(int i=0;i<8;i++){
                            double shift=.06*(x.Opposed[i]-1.5)+(noise+link)*Math.Sign(x.OpposedTime[i]);
                            for(int p=0;p<3;p++)y.Pressure[3*i+p]=(.5+shift)/12;
                        }
                        var r=relay.Score(y,ref fit);
                        if(n<train)continue;
                        before+=r.Opposition.Error;after+=r.OpposedTime.Error;
                        gain+=r.Opposition.Error-r.OpposedTime.Error;
                    }
                    if(gain>0)better++;
                }
                double total=runs*tail;
                Console.WriteLine("    Centre control {0} better {1}/{2} counts {3:F9} plus timing {4:F9}",
                    mode,better,runs,before/total,after/total);
                Check(mode==0?Math.Abs(before-after)<.05*before:after<before,
                    "İki yönlü atımların zamanı · koşul "+mode+" · 48 dizide 4.608 sonraki tahmin sayıyla karşılaştırıldı");
            }
        }

        // A second test uses the application's foot geometry. No
        // relationship is imposed between the relay times and later load.
        static void CentreGeometry(){
            var history=new HistoryStats();
            int active=0,all=0,runs=0,useful=0,worse=0;
            double prior=0,withTime=0;
            foreach(double amplitude in new[]{.12,.24,.32,.4,.45}){
                int range=0;
                foreach(int period in new[]{3,4,5,6,7,8,9,10,12}){
                    var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;
                    b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
                    foreach(var f in m.Feet){f.X=f.RightSide?.105:-.105;f.Grip=1;}
                    double before=0,after=0;
                    long tick=0;
                    for(int i=0;i<=151;i++){
                        double share=.5+amplitude*Math.Sin(2*Math.PI*i/period+.4);
                        At(b,100+i*.05);m.Feet[0].Load=share;m.Feet[1].Load=1-share;
                        soles.Observe(b,m,CameraEpoch);
                        var score=soles.Continuity.Forecast.Latest;
                        if(!score.HasValue||score.Value.Tick==tick)continue;
                        tick=score.Value.Tick;
                        var r=score.Value.Relays.Value;
                        if(r.OpposedTime.Distinct)range++;
                        else if(r.Opposition.Error!=r.OpposedTime.Error)throw new Exception("Unobserved timing");
                        history.Note(score.Value);
                        all++;before+=r.Opposition.Error;after+=r.OpposedTime.Error;
                    }
                    history.End();
                    runs++;prior+=before;withTime+=after;
                    if(after<before-1e-10)useful++;
                    if(after>before+1e-10)worse++;
                }
                active+=range;
                Console.WriteLine("    Centre geometry amplitude {0} distinct {1}",amplitude,range);
            }
            Console.WriteLine("    Centre geometry runs {0} usable {1}/{2} improved {3} worse {4} error {5:F9}/{6:F9}",
                runs,active,all,useful,worse,prior/all,withTime/all);
            history.Report("grid",29);
            Check(all==runs*29&&active>0&&active<all&&useful>0&&worse>0,
                "45 yapay yük dizisinde ayak geometrisinin sağladığı zaman bilgisi ve tahmin hatası iki yönde de ölçüldü");
        }

        static void GripCentreChecks(){
            CentreClockChecks();
            CentreSubsetChecks();
            CentreLifecycleChecks();
            CentreTransferStudy();
            CentreControls();
            CentreGeometry();
        }
    }
}
