using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PaceSample(FlightTiming m,int index,int cue,double span,double seconds,bool dense=false,int fault=0){
            double scale=dense?143:71,t=100+index*30;
            var start=new Point(-1210,304);
            var delta=new Vector((index%2==0?.8:-.8)*span*scale,.6*span*scale);
            var end=start+delta;
            var trace=new FlightTimingTrace(start,end,scale,t,m,cue);
            int frames=(int)Math.Ceiling(seconds*(dense?45:12));
            double duration=seconds/.95;
            for(int i=1;i<=frames;i++){
                if(fault==1&&i<=frames/2)continue;
                double f=i/(double)frames;
                var location=start+delta*(fault==2?.8*f:f);
                var target=fault==3&&i==4?end+new Vector(0,8):end;
                for(int r=0;r<(dense?7:1);r++)trace.Observe(location,target,t+duration*f);
            }
            trace.Finish(m,t+duration,1);trace.Finish(m,t+duration,1);
        }
        static void PaceTimingChecks(string dir){
            var bird=Fresh();var m=bird.Mind.Travel.Timing;var dense=new FlightTiming();
            var seed=bird.Seed;var action=bird.Action;var intent=bird.Mind.Intention;
            for(int i=0;i<80;i++){
                int cue=i%2==0?3:4;
                // The two nearby ranges have different nominal times. The
                // reverse ordering below rules out an imposed faster path.
                double span=cue==3?(i%4==0?3.1:4.9):(i%4==1?5.5:7.1);
                double seconds=cue==3?3.4:2.1;
                PaceSample(m,i,cue,span,seconds);
                PaceSample(dense,i,cue,span,seconds,true);
                if(i<6&&m.RoomEstimate(span,cue,false)!=m.Estimate(span,FlightPath.Contact*cue))
                    throw new Exception("Tek uçuş kendi beklentisini doğruladı");
            }
            var near=m.Pace.Single(p=>p.Cue==3);
            double expected=m.RoomEstimate(4.5,3,false),weight=near.Approach.Checks;
            Check(m.Valid()&&Math.Abs(expected-3.4)<.02&&Math.Abs(m.RoomEstimate(6.7,4,true)-2.1)<.02&&
                Near(m.RoomEstimate(8.7,5,false),m.Estimate(8.7,FlightPath.Contact*5)),
                "İki süre grubunda ters ilişki yeni mesafelere aktarılıyor, görülmeyen sürede önceki hesap korunuyor");
            Check(dense.Valid()&&Near(dense.RoomEstimate(4.5,3,false),expected)&&
                Near(dense.Pace.Single(p=>p.Cue==3).Explore.Loss,near.Explore.Loss)&&
                Near(weight,(1-Math.Pow(.95,39))/.05)&&Near(dense.Pace.Single(p=>p.Cue==3).Approach.Checks,weight),
                "İki ölçekte daha sık ve yinelenen kareler ile ikinci iniş bildirimi karşılaştırma sayısını artırmıyor");
            for(int i=1;i<=3;i++)PaceSample(m,100+i,3,4,3.8,false,i);
            PaceSample(m,104,3,4,16.3);
            for(int i=0;i<80;i++)m.RoomEstimate(4.5,3,i%2==0);
            Check(near.Approach.Checks==weight&&expected==m.RoomEstimate(4.5,3,false)&&
                seed==bird.Seed&&action==bird.Action&&intent==bird.Mind.Intention,
                "Kopan ölçüm, yarım iniş, kayan hedef, zaman aşımı ve salt okuma yeni uçuş veya karar üretmiyor");
            var store=new Store(Path.Combine(dir,"tempo"));store.Save(bird);
            var copy=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(copy.Valid()&&Near(copy.RoomEstimate(4.5,3,false),expected)&&
                Near(copy.Pace.Single(p=>p.Cue==3).Approach.Checks,weight),
                "Bağımsız uçuşlarda doğrulanan süre bilgisi kayıttan dönebiliyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("Timing").Elements("Pace").Remove();xml.Save(store.FileName);
            var old=Store.Read(store.FileName).Mind.Travel.Timing;
            Check(old.Valid()&&old.Pace.Count==0&&Near(old.RoomEstimate(4.5,3,false),m.Estimate(4.5,FlightPath.Contact*3)),
                "Eski kayıttan tempo örneği üretilmiyor ve önceki mesafe öğrenimi kaybolmuyor");
            PaceSample(m,105,3,4,10);
            double single=near.Mean;
            PaceSample(m,106,3,4,10);
            Check(single>3.4&&single<3.5&&near.Mean>6,
                "Tek gecikmenin etkisi sınırlı, önceki gecikme yeni uçuşu öngörünce uyum hızlanıyor");
            for(int i=0;i<45;i++)PaceSample(m,107+i,3,4,2.1);
            Check(m.RoomEstimate(4,3,false)<2.24&&m.Valid(),"Sonraki geçişlerde yeni süre önceki beklentiyi düzeltebiliyor");
            copy.Pace.Add(copy.Pace[0]);
            if(copy.Valid())throw new Exception("Yinelenen tempo geçerli sayıldı");
            copy.Pace.RemoveAt(copy.Pace.Count-1);copy.Pace[0].Explore.Loss=double.NaN;
            Check(!copy.Valid(),"Çift kayıt ve sonlu olmayan uçuş hatası reddediliyor");
            PaceForecastSnapshot();
            PaceRoomTransfer();
            MidflightTimingChecks(Path.Combine(dir,"ucusta-sure"));
        }
        static void PaceForecastSnapshot(){
            var m=new FlightTiming();
            PaceSample(m,1,3,4,2);
            var first=m.BeforeFlight(4,3);var member=m.Pace.Single();
            var trace=new FlightTimingTrace(new Point(),new Point(400,0),100,0,m,3);
            member.Mean=5;m.Seconds[2]=6;
            for(int i=1;i<=20;i++)trace.Observe(new Point(i*20,0),new Point(400,0),.2*i);
            trace.Finish(m,4,1);
            double a=first.Approach-3.8,b=first.Alternative.Value-3.8;
            Check(Near(member.Approach.Advantage,(a*a-b*b)/(1+a*a+b*b))&&
                Near(member.Approach.Loss,b*b/(1+a*a+b*b)),
                "Ölçüm tamamlandığında yalnız kalkıştan önceki tahminler puanlanıyor");
        }
        static void PaceRoomTransfer(){
            var m=new FlightTiming();double raw=0,learned=0;
            for(int i=0;i<42;i++){
                Rect body;var b=SharedTimingRoute(out body);b.Mind.Travel.Timing=m;var room=b.Room;
                var feet=new Point(-740,210);double length=i<40?(i%2==0?300:470):i==40?360:495;
                var delta=feet-new Vector(length,0)-room.Candidate(room.SeenAt).Value;
                room.Peer.Left+=delta;room.Peer.Right+=delta;
                var obstacle=room.Peer.Body;obstacle.Offset(delta);room.Seen=room.Peer.Body=obstacle;
                double estimate=room.ExpectedTravel(b,Place.Tunek);
                double baseline=m.Estimate(length/100,FlightPath.Contact*3);
                b.Duration=room.Begin(b,Place.Tunek,Act.Izliyor);b.Action=Act.Ucuyor;
                if(b.Duration!=3)throw new Exception("Öngörü yol süresini değiştirdi");
                // This horizontal, unobstructed path lets us time the
                // crossing directly, independently of both learned means.
                double last=0,crossed=-1;
                for(int frame=0;frame<b.Duration*25;frame++){
                    double age=frame/25.0;b.Elapsed=(int)age;b.Time=b.Elapsed;b.Fraction=age-b.Elapsed;
                    double along=-room.Position(b,body).X;
                    if(last<.95*length&&along>=.95*length)crossed=age-(along-.95*length)/(along-last)/25;
                    last=along;
                }
                b.Time=b.Duration;b.Fraction=0;room.Arrive(b);
                if(crossed<=0||!room.Abroad||m.Pace.Count!=1||m.Pace[0].Cue!=3)throw new Exception("Dal geçişi ölçülmedi");
                if(i>=40){
                    raw+=Math.Abs(baseline-crossed);
                    learned+=Math.Abs(estimate-crossed);
                }
            }
            Check(learned<.005&&learned<raw*.1,"İki farklı uzunlukta öğrenilen yaklaşma süresi daha önce uçulmayan iki yola aktarılıyor");
        }
    }
}
