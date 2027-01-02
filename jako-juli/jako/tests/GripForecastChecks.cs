using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class ForecastGrip
        {
            internal readonly ClosingRig Rig=new ClosingRig(0);
            internal readonly GripContinuity Trace=new GripContinuity();
            internal readonly PlantarAfferents Units=new PlantarAfferents();
            internal GripForecast Memory {get{return Trace.Forecast;}}
            internal readonly double[] Pads=new double[24];

            internal ForecastGrip(){
                Rig.Edge(.1);Rig.Read(1,1);Rig.State.Action=Act.Dinleniyor;
            }
            internal void Read(int ms,double share,int repeats=1,bool within=false){
                for(int i=0;i<24;i++)Pads[i]=(within?i%12<6:i<12)?share:1-share;
                double at=10+ms/1000.0;
                for(int i=0;i<repeats;i++){
                    Units.Observe(at,Pads,Memory.Input);
                    Trace.Observe(Rig.State,Rig.Pose,Pads,at,null,Units);
                }
            }
        }

        // All three histories have the same 44/56 split at the boundaries.
        // Reverse the slope within each interval without changing that split.
        static GripForecast.Trial[] GripCurve(int mode,int schedule,int repeats){
            var g=new ForecastGrip();g.Read(0,.5);
            var rows=new List<GripForecast.Trial>();
            int prior=0;double share=.5;
            for(int n=1;n<=97;n++){
                int sign=n%2==1?1:-1;
                double centre=.5+.06*sign;
                double half=.16*sign*(mode==0||mode==2&&n<=48?1:-1);
                foreach(int edge in new[]{-1,1}){
                    int end=250*n+50*edge;
                    double target=centre+edge*half;
                    // Irregular deliveries deliberately miss every boundary.
                    int[] points=schedule==0?Enumerable.Range(1,(end-prior)/50).Select(k=>50*k).ToArray():
                        schedule==1?Enumerable.Range(1,(end-prior)/10).Select(k=>10*k).ToArray():
                        end-prior==100?new[]{9,32,67,100}:end-prior==150?new[]{42,110,150}:new[]{62,147,200};
                    foreach(var dt in points){
                        g.Read(prior+dt,share+(target-share)*dt/(end-prior),repeats);
                        var score=g.Memory.Latest;
                        if(!score.HasValue||rows.Count>0&&rows.Last().Tick==score.Value.Tick)continue;
                        var t=score.Value;
                        if(t.Prior!=rows.Count||t.Tick!=(rows.Count+2)*250||
                            !Near(t.HoldError,.12)||!Near(t.IssueDelay,schedule==2?.017:0)||
                            !Near(t.OutcomeDelay,t.IssueDelay)||t.Issued.Fast<0||t.Issued.Slow<0||t.Issued.Hold<0)
                            throw new Exception("Sequence or source clock");
                        rows.Add(t);
                    }
                    prior=end;share=target;
                }
            }
            if(rows.Count!=96||g.Memory.Examples!=96)throw new Exception("Unconfirmed score");
            if(mode==0&&schedule!=2)FirstNewGrip(g,schedule==0?1:-1);
            return rows.ToArray();
        }

        // Change which pads carry the signal and its excursion. Break the
        // physical trace between grips. Test only the very first forecast.
        static void FirstNewGrip(ForecastGrip g,int direction){
            var weights=g.Memory.Weights;
            g.Trace.Observe(g.Rig.State,g.Rig.Pose,null,34.31,null);
            g.Units.Clear();
            int prior=0;double share=.5;
            g.Read(24320,.5,1,true);
            foreach(int n in new[]{1,2})foreach(int edge in new[]{-1,1}){
                double target=.5+(n==1?1:-1)*(.045+direction*edge*.125);
                int end=n*250+edge*50;
                for(int t=prior+50;t<=end;t+=50){
                    g.Read(24320+t,share+(target-share)*(t-prior)/(end-prior),1,true);
                    if(!Near(g.Pads.Take(12).Sum(),g.Pads.Skip(12).Sum()))throw new Exception("Foot totals changed");
                }
                prior=end;share=target;
            }
            var first=g.Memory.Latest.Value;
            Console.WriteLine("    First new grip {0} · learned {1:F6} · equal {2:F6} · held {3:F6}",
                direction,first.Error,first.EqualError,first.HoldError);
            Check(first.Prior==96&&first.Issued.Equals(weights)&&Near(first.HoldError,.09)&&
                Near(first.Error,direction==1?.01646244:.15246010)&&
                (direction==1?first.Error<first.EqualError:first.Error>first.EqualError),
                "İlk yeni tutuşta iki ayağın toplamları eşit, parmak dağılımı değişiyor · yön "+direction);
        }

        static void GripForecastChecks(){
            RelayTransferChecks();
            GripMomentChecks();
            ToeTimeFitChecks();
            ToeTimeBranchChecks();
            OpposedPressureChecks();
            GripOppositionStudy();
            OppositionNoise();
            GripCentreChecks();
            GripHistoryChecks();
            int paths=0;
            for(int mode=0;mode<3;mode++){
                var rows=GripCurve(mode,0,1);
                foreach(int schedule in new[]{1,2}){
                    var other=GripCurve(mode,schedule,schedule==1?1:8);
                    for(int i=0;i<rows.Length;i++){
                        var a=rows[i];var b=other[i];
                        var ra=a.Relays.Value;var rb=b.Relays.Value;
                        var left=a.History.Value;var right=b.History.Value;
                        if(left.Profile.Prior!=right.Profile.Prior||!NearToe(left.Profile.Weight,right.Profile.Weight)||
                            !NearToe(left.Profile.Error,right.Profile.Error)||!NearToe(left.Profile.CountError,right.Profile.CountError)||
                            !NearToe(left.Profile.FirstFoot,right.Profile.FirstFoot))
                            throw new Exception("Tonic profile changed with delivery");
                        if(left.Prior!=right.Prior||!NearToe(left.Last,right.Last)||!NearToe(left.Previous,right.Previous)||
                            !NearToe(left.MeanError,right.MeanError)||!NearToe(left.TrendError,right.TrendError)||
                            !NearToe(left.FirstFoot,right.FirstFoot)||!NearToe(left.Error,right.Error))
                            throw new Exception("Pressure history changed with delivery");
                        var ca=ra.OpposedTime;var cb=rb.OpposedTime;
                        if(ca.Distinct!=cb.Distinct||ca.Prior!=cb.Prior||!NearToe(ca.Error,cb.Error)||
                            !NearToe(ca.SlowGain,cb.SlowGain)||!NearToe(ca.RecentGain,cb.RecentGain))
                            throw new Exception("Opposing channel centres moved with delivery");
                        if(ra.QuadraticPrior!=rb.QuadraticPrior||!NearToe(ra.QuadraticGain,rb.QuadraticGain)||
                            !NearToe(ra.FullLevel,rb.FullLevel)||!NearToe(ra.FullTime,rb.FullTime)||
                            !NearToe(ra.MatchedError,rb.MatchedError)||!NearToe(ra.QuadraticError,rb.QuadraticError))
                            throw new Exception("Quadratic clock moved with delivery");
                        if(ra.MomentPrior!=rb.MomentPrior||!NearToe(ra.LevelGain,rb.LevelGain)||
                            !NearToe(ra.MomentGain,rb.MomentGain)||!NearToe(ra.MomentError,rb.MomentError))
                            throw new Exception("Within-window timing moved with delivery");
                        if(ra.Prior!=rb.Prior||!NearToe(ra.TimingGain,rb.TimingGain)||!NearToe(ra.JointGain,rb.JointGain)||
                            !NearToe(ra.CountGain,rb.CountGain)||!NearToe(ra.TimedError,rb.TimedError)||
                            !NearToe(ra.CountError,rb.CountError)||!NearToe(ra.TissueError,rb.TissueError))
                            throw new Exception("Relay window moved with delivery");
                        if(Math.Abs(a.Error-b.Error)>1e-10||Math.Abs(a.EqualError-b.EqualError)>1e-10||
                            Math.Abs(a.Issued.Fast-b.Issued.Fast)>1e-10||Math.Abs(a.Issued.Slow-b.Issued.Slow)>1e-10)
                            throw new Exception("Sampling changed the fit");
                    }
                    if(CareReading.GripForecastLine(other.Last()).Contains("ara değer")!=(schedule==2))
                        throw new Exception("Interpolation label");
                    paths++;
                }
                var last=rows.Last();
                if(!Near(rows[0].Error,rows[0].EqualError)||!Near(rows[0].Issued.Hold,1.0/3)||
                    (mode==0?(!Near(last.Issued.Fast,.2038164)||!Near(last.Error,.0001639)):
                        (!Near(last.Issued.Hold,1)||!Near(last.Error,.12))))throw new Exception("Unexpected mixture");
                if(mode==2&&(!Near(rows[48].Error,.1636455)||rows[48].Error<=rows[48].EqualError||
                    rows[48].Error<=rows[48].HoldError))throw new Exception("Reversal did not expose old weights");
                Console.WriteLine("    Mixture {0} · last H/F/S {1:F6}/{2:F6}/{3:F6} · error {4:F6} · equal {5:F6} · hold {6:F6} · 49th {7:F6}",
                    mode,last.Issued.Hold,last.Issued.Fast,last.Issued.Slow,last.Error,last.EqualError,last.HoldError,rows[48].Error);
            }
            Check(paths==6,"Üç ayrı yük eğrisinde 20 Hz, 100 Hz ve sekiz tekrarlı düzensiz ölçümlerde 96 tahminin her biri aynı");
            InterruptedForecasts();
            ObservedGripForecast(.22,10,false);
            ObservedGripForecast(.45,10,true);
            ObservedGripForecast(.32,8,true);
            ObservedGripForecast(.4,4,true);
        }

        static void InterruptedForecasts(){
            int blocked=0;
            for(int mode=0;mode<10;mode++){
                var g=new ForecastGrip();
                for(int ms=0;ms<=500;ms+=50)g.Read(ms,.35+.0006*ms,3);
                if(g.Memory.Examples!=0||g.Memory.Latest.HasValue)throw new Exception("Premature learning");
                var b=g.Rig.State;var pose=g.Rig.Pose;
                switch(mode){
                    case 0:g.Read(500,.25);break;
                    case 1:
                        for(int i=0;i<24;i++)g.Pads[i]*=.5;
                        g.Units.Observe(10.5,g.Pads,g.Memory.Input);
                        g.Trace.Observe(b,pose,g.Pads,10.5,null,g.Units);break;
                    case 2:g.Trace.Observe(b,pose,null,10.52,null);break;
                    case 3:b.Room.Blocked=true;break;
                    case 4:b.Room.Abroad=false;break;
                    case 5:pose.Feet[1].Lift=.1;break;
                    case 6:g.Units.Clear();break;
                    case 7:g.Trace.Observe(b,pose,g.Pads,10.52,
                        new RoomTravel.RailShiftReading{At=10.52,Sequence=1},g.Units);break;
                    case 8:b.Paused=true;break;
                }
                g.Read(mode==9?630:550,.5);
                if(g.Memory.Examples!=0||g.Memory.RelayExamples!=0||g.Memory.MomentExamples!=0||
                    g.Memory.QuadraticExamples!=0||g.Memory.OpposedExamples!=0||g.Memory.OpposedTimeExamples!=0||g.Memory.Latest.HasValue||
                    !Near(g.Memory.Weights.Hold,1.0/3))
                    throw new Exception("Learning across invalid contact "+mode);
                blocked++;
            }
            var flat=new ForecastGrip();
            for(int t=0;t<=1600;t+=50)flat.Read(t,.5,8);
            var quiet=flat.Memory.Latest.Value.History.Value;
            Check(!quiet.Profile.Distinct&&quiet.Profile.Prior==0&&quiet.Profile.Error==quiet.Error&&
                blocked==10&&flat.Memory.Examples==0&&flat.Memory.RelayExamples==0&&
                flat.Memory.QuadraticExamples==0&&flat.Memory.OpposedExamples==0&&flat.Memory.OpposedTimeExamples==0&&flat.Memory.Latest.HasValue,
                "Aynı andaki yük düzeltmesi, destek kaybı ve kesintiler bekleyen öğrenmeyi iptal ediyor, aynı tahminler kanıt eklemiyor");
        }

        static void ObservedGripForecast(double amplitude,int period,bool signal){
            var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;var utc=CameraEpoch;
            b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
            var intention=b.Mind.Intention;var seed=b.Seed;
            var comparison=new PlantarAfferents();var pads=new double[24];
            foreach(var f in m.Feet){f.X=f.RightSide?.105:-.105;f.Grip=1;}
            for(int i=0;i<=31;i++){
                double share=.5+amplitude*Math.Sin(2*Math.PI*i/period+.4);
                At(b,100+i*.05);m.Feet[0].Load=share;m.Feet[1].Load=1-share;
                for(int side=0;side<2;side++)PlantarSense.ReadPads(m.Feet[side],pads,side*12);
                comparison.Observe(b.ObservationTime,pads);
                soles.Observe(b,m,utc);
            }
            var forecast=soles.Continuity.Forecast;
            long relayCount=forecast.RelayExamples;
            long moments=forecast.MomentExamples;
            long squared=forecast.QuadraticExamples,opposed=forecast.OpposedExamples,centres=forecast.OpposedTimeExamples;
            var score=forecast.Latest.Value;
            Func<bool,string> read=fresh=>CareReading.Read(b,utc,new CareSignals(),fresh,false,utc,0,false,false,utc,0).FootDetail;
            string panel=read(true);
            for(int i=0;i<16;i++){
                soles.Observe(b,m,utc);
                if(read(true)!=panel)throw new Exception("Repeated sample");
            }
            var h=score.History.Value;
            Check(score.Revision.HasValue&&panel.Contains("Hedef ölçümden")&&!read(false).Contains("Hedef ölçümden"),
                "İkinci tahmin ölçüm aralığıyla birlikte yalnızca güncel karşılaştırmada görünüyor");
            Check(panel.Contains("Sürekli basınç sinyali")==(h.Profile.Distinct&&h.Profile.Prior>0)&&
                !read(false).Contains("Sürekli basınç sinyali"),
                "Sürekli basınç atımlarının zamanına bağlı hata yalnızca güncel tahminde gösteriliyor");
            Check(panel.Contains("Aynı tutuşta yük değişimi")==(h.Prior>0)&&!read(false).Contains("Aynı tutuşta yük değişimi"),
                "Tutuş geçmişi ancak doğrulanmış ve güncel tahminle gösteriliyor");
            var timing=score.Relays.Value.OpposedTime;
            Check(forecast.OpposedTimeExamples==centres&&panel.Contains("ortalama zamanı")==timing.Distinct&&
                !read(false).Contains("ortalama zamanı")&&(period!=4||timing.Distinct&&timing.Prior>0),
                "İki yönlü atımların zamanı yalnızca ayırt edici ve güncel olduğunda gösteriliyor");
            var pair=score.Relays.Value.Opposition;
            Check(forecast.OpposedExamples==opposed&&panel.Contains("Aynı parmakta")==pair.Distinct&&
                !read(false).Contains("Aynı parmakta")&&(period!=8||pair.Distinct&&pair.Prior>0),
                "Ayak geometrisinden gelen karşıt sinyaller yalnızca güncel ölçümde gösteriliyor, okumak geçmişi arttırmıyor");
            bool same=comparison.ElapsedMs==soles.Afferents.ElapsedMs;
            for(int i=0;i<24;i++)
                same&=comparison.Strain(i)==soles.Afferents.Strain(i)&&comparison.Reference(i)==soles.Afferents.Reference(i);
            for(int side=0;side<2;side++)for(int channel=0;channel<PlantarAfferents.Channels;channel++)
                same&=comparison.Pulses(side,channel)==soles.Afferents.Pulses(side,channel);
            Check(same&&forecast.Examples==5&&score.Prior==4&&score.Equals(forecast.Latest.Value)&&
                score.Relays.HasValue&&forecast.RelayExamples==relayCount&&forecast.MomentExamples==moments&&(moments>0)==signal&&
                forecast.QuadraticExamples==squared&&panel.Contains("ortasına uzaklığı")==score.Relays.Value.HasQuadratic&&
                !read(false).Contains("ortasına uzaklığı")&&
                panel.Contains("8 parmağa")&&!read(false).Contains("8 parmağa")&&
                panel.Contains("Pencere içindeki atım")==signal&&!read(false).Contains("Pencere içindeki atım")&&
                panel.Contains("parmakları ayırt etmiyor")!=signal&&
                panel.Contains("250 ms aralıklı tutuş tahmini")&&!read(false).Contains("250 ms aralıklı tutuş tahmini")&&
                b.Mind.Travel.Grips.All(g=>g.Transfers==0)&&b.Mind.Intention==intention&&b.Seed==seed&&
                b.Action==Act.Dinleniyor&&b.Target==Place.Tunek,
                "Basınç tahmini doku izlerini, on kanalın atım sayısını ve kararları değiştirmiyor, panel tekrar öğrenmiyor");
            b.Room.BracketGrip(101.6,true);At(b,101.6);soles.Observe(b,m,utc);
            Check(forecast.Examples==5&&!forecast.Latest.HasValue&&!read(true).Contains("250 ms aralıklı tutuş tahmini"),
                "Kaymada eski tahmin gizleniyor, doğrulanan örnekler korunuyor");
            soles.Clear();
            Check(forecast.Examples==0&&forecast.RelayExamples==0&&forecast.MomentExamples==0&&
                forecast.QuadraticExamples==0&&forecast.OpposedExamples==0&&forecast.OpposedTimeExamples==0&&!forecast.Latest.HasValue,
                "Duyu oturumu temizlenince geçici tutuş bağlantıları kaldırılıyor");
        }
    }
}
