using System;
using System.Linq;
using System.Xml.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void SetRadius(ClosingRig r,double radius){
            foreach(var foot in r.Pose.Feet)foot.RemoteRadius=radius;
        }
        static void ReadClosure(ClosingRig r,double a,double b,int repeats){
            r.Read(a,b);
            for(int i=1;i<repeats;i++)r.State.Attention.Soles.Observe(r.State,r.Pose);
        }
        static double[] ReadSole(ClosingRig r){
            return Enumerable.Range(0,12).Select(p=>
                r.State.Attention.Soles.Signal(r.First,p/3,p%3)/r.Pose.Feet[r.First].Load).ToArray();
        }
        static double[] CloseFirst(ClosingRig r,double first,double later,double radius,int repeats){
            SetRadius(r,radius);
            ReadClosure(r,0,0,repeats);
            ReadClosure(r,first,0,repeats);
            if(r.Trace.ClosingExpected(0).HasValue)throw new Exception("Parmaklar kapanmadan ikinci ölçüm geldi");
            ReadClosure(r,later,.28,repeats);
            if(!r.Trace.ClosingExpected(0).HasValue)return null;
            return Enumerable.Range(0,12).Select(p=>r.Trace.ClosingExpected(p).Value).ToArray();
        }
        // Two overlapping regions of the leading sole, before any separate
        // digit interpolation has been scored. Vary only the untested outcome.
        static void OverlappingClosures(){
            bool independent=true,credit=true,once=true;
            var trial=new PressureTrial();
            var cue=Enumerable.Repeat(.505,4).ToArray();
            foreach(int side in new[]{0,1})foreach(int samples in new[]{1,8}){
                double? previous=null;
                foreach(double pressure in new[]{.02,.92}){
                    var bank=new LandingPressure{Closures=16+samples,Mean=Enumerable.Repeat(.5,12).ToArray()};
                    var map=new LandingTouch{Pressure=bank};
                    var known=new LandingPressure.Pattern{Samples=16,FirstGrip=Enumerable.Repeat(.65,12).ToArray()};
                    var fresh=new LandingPressure.Pattern{Samples=samples,FirstGrip=Enumerable.Repeat(pressure,12).ToArray()};
                    for(int i=0;i<15;i++)known.Score(.15,0);
                    for(int d=0;d<4;d++){known.Cue[d]=.5;fresh.Cue[d]=.509;}
                    bank.Patterns.Add(known);bank.Patterns.Add(fresh);
                    var before=Enumerable.Range(0,24).Select(p=>p/12==side?.5:.2).ToArray();
                    var actual=Enumerable.Range(0,24).Select(p=>p/12==side?.325:.1).ToArray();
                    double checks=known.Checks;
                    trial.Begin(map,side,cue,.5,new double[4],true,before);
                    double guess=trial.Expected(0)??.5;
                    independent&=guess>.5&&guess<.65&&(!previous.HasValue||Near(guess,previous.Value))&&
                        Enumerable.Range(0,12).All(p=>trial.Expected(p)==guess);
                    previous=guess;
                    trial.Capture(actual,.5);
                    once&=fresh.Checks==0&&bank.Closures==16+samples;
                    trial.Capture(before,.5);
                    bool learned;
                    var error=trial.Finish(map,out learned);
                    credit&=fresh.Checks==1&&known.Checks==checks&&Near(fresh.Loss,Math.Abs(pressure-.65))&&
                        Near(fresh.Advantage,.15-fresh.Loss)&&fresh.Advantage<0;
                    once&=learned&&error.HasValue&&Near(error.Value,.65-guess)&&
                        !trial.Finish(map,out learned).HasValue&&!learned&&
                        bank.Closures==17+samples&&bank.Valid(bank.Closures);
                }
            }
            Check(independent,"Sınanmamış komşu kendi basıncını başka kavrayışın güveniyle tahmine katamıyor");
            Check(credit,"İki ayakta da yalnız eşleşen örüntünün önceden beklediği basınç puanlanıyor");
            Check(once,"İlk kavrayış bir kez ölçülüyor ve ortak tahminin hatası tek örüntünün kaybından ayrı kalıyor");
        }

        static void FirstGripContinuity(){
            int interrupted=0,complete=0;
            foreach(int side in new[]{0,1})foreach(int hz in LandingRates){
                var r=new ClosingRig(side);r.Edge(.07);
                var b=r.State;var lead=r.Pose.Feet[side];double x=lead.X;
                var action=b.Action;var target=b.Target;var intent=b.Mind.Intention;
                var pending=b.Mind.Travel.Motor.Pending;int seed=b.Seed;
                // Establish a non-zero reference. A different cylinder gives
                // a distinguishable slope even when the grip is interrupted.
                SetRadius(r,.065);
                r.Read(0,0,hz);r.Read(.35,0,hz);r.Read(.65,.3,hz);r.Read(.85,.5,hz);r.Read(1,1,hz);
                var prior=(double[])r.Map.Sensitivity.Clone();
                if(r.Map.Closures!=1||r.Map.Pressure.Closures!=1||prior.All(v=>v==0))
                    throw new Exception("İlk tam kavrayış ölçülemedi");
                SetRadius(r,.105);
                for(int n=0;n<6;n++){
                    r.Read(0,0,hz);r.Read(.35,0,hz);r.Read(.65,.3,hz);
                    switch(n){
                        case 0: lead.X+=.06;r.Read(.77,.5,hz);lead.X=x;break;
                        case 1: r.Read(.46,.5,hz);break;
                        case 2: lead.X+=.06;break; // Slip first visible at settlement.
                        case 3:
                            foreach(var f in r.Pose.Feet){
                                if(side==0)f.RemoteLeft=.01;else f.RemoteRight=-.01;
                            }
                            r.Read(.98,.7,hz);r.Edge(.07);break;
                        case 4: r.Read(.98,.5,hz);r.Read(.96,.65,hz);break;
                        case 5: r.Read(.002,.5,hz);break;
                    }
                    r.Read(1,1,hz);b.Attention.Soles.Observe(b,r.Pose);lead.X=x;
                    if(r.Map.Contacts!=n+2||r.Map.Closures!=1||r.Map.Pressure.Closures!=1||
                        !r.Map.Sensitivity.SequenceEqual(prior)||!r.Map.Valid())
                        throw new Exception("Kesilen kavrayış duyarlılığı değiştirdi · "+side+" / "+hz+" / "+n);
                    interrupted++;
                }
                // A release *after* full closure must not erase the first
                // grip. Wait for the second foot before committing either.
                r.Read(0,0,hz);r.Read(.35,0,hz);r.Read(.65,.3,hz);r.Read(1,.7,hz);
                if(r.Map.Closures!=1||!r.Map.Sensitivity.SequenceEqual(prior))
                    throw new Exception("Kavrayış iki ayak yerleşmeden öğrenildi");
                r.Read(.48,.81,hz);r.Read(1,1,hz);b.Attention.Soles.Observe(b,r.Pose);
                if(r.Map.Contacts!=8||r.Map.Closures!=2||r.Map.Pressure.Closures!=2||
                    r.Map.Sensitivity.SequenceEqual(prior)||!r.Map.Valid()||seed!=b.Seed||target!=b.Target||
                    intent!=b.Mind.Intention||action!=b.Action||pending!=b.Mind.Travel.Motor.Pending)
                    throw new Exception("İlk tam kavrayış kayboldu veya motor kararı değişti");
                complete++;
            }
            Check(interrupted==96,"96 kesik kavrayışta ilk temas korunuyor ve parmak duyarlılığı değişmiyor");
            Check(complete==16,"16 düzeltmeli inişte ilk tam kavrayış iki ayak yerleşince yalnız bir kez öğreniliyor");
        }

        static void InclinedSupportChecks(){
            int cases=0;
            foreach(int side in new[]{0,1})foreach(int sign in new[]{-1,1})foreach(int hz in LandingRates)
            foreach(string stage in new[]{"before second","between","drift","last","after","slight","translated"}){
                var r=new ClosingRig(side);r.Edge(.070);
                var b=r.State;var act=b.Action;var seed=b.Seed;var decision=b.Mind.Intention;
                var target=b.Target;var pending=b.Mind.Travel.Motor.Pending;
                Action<double> incline=value=>{foreach(var f in r.Pose.Feet)f.RemoteSlope=sign*value;};
                Action<double,double> read=(first,other)=>{
                    r.Read(first,other,hz);
                    for(int i=0;i<5;i++)b.Attention.Soles.Observe(b,r.Pose);
                };
                incline(.12);
                read(0,0);read(.35,0);read(.67,.31);read(.84,.6);read(1,1);
                var prior=(double[])r.Map.Sensitivity.Clone();
                read(0,0);read(.35,0);
                if(stage=="before second")incline(-.12);
                read(.67,.31);
                if(stage=="between")incline(-.12);
                if(stage=="slight")incline(.075);
                if(stage=="drift")incline(.03);
                if(stage=="translated")foreach(var f in r.Pose.Feet){
                    f.X+=.09;f.RemoteX+=.09;f.RemoteLeft+=.09;f.RemoteRight+=.09;
                }
                read(.84,.6);
                if(stage=="between")incline(.12);
                if(stage=="drift")incline(-.06);
                if(stage=="after")read(1,.75);
                if(stage=="last"||stage=="after")incline(-.12);
                read(1,1);
                bool steady=stage=="slight"||stage=="translated";
                int firstCount=steady||stage=="after"?2:1;
                if(!r.Map.Valid()||r.Map.Contacts!=2||r.Map.Closures!=firstCount||
                    r.Map.Pressure.Closures!=firstCount||firstCount==1&&!prior.SequenceEqual(r.Map.Sensitivity)||
                    r.Pairs!=(steady||stage=="before second"?1:0)||b.Action!=act||decision!=b.Mind.Intention||
                    seed!=b.Seed||target!=b.Target||pending!=b.Mind.Travel.Motor.Pending)
                    throw new Exception("Dalın yönü değişirken ayak basıncı · "+stage+" / "+hz+" / "+side);
                cases++;
            }
            Check(cases==224,"224 inişte dalın eğimi her ayağın yük almaya başladığı ana göre ayrı değerlendiriliyor");

            int edges=0;
            foreach(bool right in new[]{false,true})foreach(int sign in new[]{-1,1})
            foreach(bool narrow in new[]{false,true})foreach(bool first in new[]{false,true}){
                var foot=new FootPose{RightSide=right,RemoteWeight=1,RemoteRadius=.085,RemoteSlope=.15*sign,Load=1,Grip=1};
                var pads=new double[GripMemory.Pads];
                Action<bool> room=close=>{
                    foot.InwardRoom=close?.02:.1;
                    foot.RemoteLeft=close&&!right?-.035:-1;
                    foot.RemoteRight=close&&right?.035:1;
                    PlantarSense.ReadPads(foot,pads,0);
                    if(!LandingSupport.Bearing(foot,pads,0))throw new Exception("Destek basıncı eksik");
                };
                room(narrow&&first);
                var original=new LandingSupport(foot);
                foot.RemoteSlope*=-1;
                room(narrow&&!first);
                if(original.Holds(foot,pads,0)!=narrow)throw new Exception("Dal kenarında erişilemeyen parmak aralığı");
                edges++;
            }
            Check(edges==16,"Eğim karşılaştırmasında yalnız iki ölçümde de ahşap üzerinde kalan parmak açıklığı kullanılıyor");
        }

        static void LandingPressureChecks(string dir){
            PressureTransferChecks(System.IO.Path.Combine(dir,"parmak-aktarim"));
            OverlappingClosures();
            FirstGripContinuity();
            InclinedSupportChecks();
            for(int side=0;side<2;side++){
                var r=new ClosingRig(side);var many=new ClosingRig(side);var opposite=new ClosingRig(side);
                r.Edge(.4);many.Edge(.4);opposite.Edge(.4);
                var b=r.State;var t=r.Trace;var seed=b.Seed;var decision=b.Mind.Intention;
                var target=b.Target;var action=b.Action;var motor=b.Mind.Travel.Motor.Pending;
                var rng=new Random(75941+251*side);
                double initial=0,after=0,reverse=0;int tested=0;
                for(int n=0;n<150;n++){
                    double first=.23+.19*rng.NextDouble(),later=.56+.32*rng.NextDouble();
                    double radius=rng.Next(2)==0?.065:.105;
                    var estimate=CloseFirst(r,first,later,radius,1);
                    var repeated=CloseFirst(many,first,later,radius,9);
                    var inverse=CloseFirst(opposite,first,later,radius,1);
                    if((estimate==null)!=(repeated==null)||estimate!=null&&!estimate.SequenceEqual(repeated))
                        throw new Exception("Tekrarlanan ölçüm ayak beklentisini değiştirdi");
                    if(n<5&&estimate!=null)throw new Exception("İlk temasa kendi sonucu karıştı");
                    var early=Enumerable.Range(0,12).Select(p=>t.Expected(side*12+p)??0).ToArray();
                    SetRadius(opposite,radius<.08?.105:.065);
                    r.Read(1,1);ReadClosure(many,1,1,9);opposite.Read(1,1);
                    if(n>=70&&estimate!=null&&inverse!=null){
                        var observed=ReadSole(r);
                        initial+=PressureTrial.Error(early,observed);
                        after+=PressureTrial.Error(estimate,observed);
                        reverse+=PressureTrial.Error(inverse,ReadSole(opposite));
                        tested++;
                    }
                }
                var pressure=r.Map.Pressure;var duplicate=many.Map.Pressure;
                Check(tested>=70&&initial/tested>.02&&after/tested<.002&&reverse/tested<.002,
                    "Kapanma sırasında iki benzer ilk temas ayrılıyor, ters ilişki de deneyimden öğreniliyor · "+side);
                Check(pressure.Closures==150&&duplicate.Closures==150&&pressure.Patterns.Count==2&&
                    pressure.Patterns.Zip(duplicate.Patterns,(x,y)=>x.Samples==y.Samples&&x.Advantage==y.Advantage&&
                        x.FirstGrip.SequenceEqual(y.FirstGrip)&&x.Cue.SequenceEqual(y.Cue)).All(same=>same)&&
                    b.Seed==seed&&b.Mind.Intention==decision&&b.Target==target&&b.Action==action&&
                    b.Mind.Travel.Motor.Pending==motor,"Dokuz kez okunan kareler ek öğrenme veya motor kararı üretmiyor · "+side);
                var forecast=CloseFirst(r,.34,.64,.065,1);
                var earlyAtTouch=t.Expected(side*12);
                r.Read(.86,.43);
                Check(forecast!=null&&t.Expected(side*12)==earlyAtTouch&&
                    Enumerable.Range(0,12).All(p=>forecast[p]==t.ClosingExpected(p)),
                    "İlk temas ve ilk yeterli kapanma örnekleri sonraki karelerden önce sabitleniyor · "+side);
                r.Read(1,.73);var loaded=ReadSole(r);
                Check(!t.ClosingExpected(0).HasValue&&!t.ClosureError(r.Now).HasValue&&pressure.Closures==150,
                    "İlk tam kavrayış diğer ayak yerleşmeden kalıcı kanıt oluşturmuyor · "+side);
                SetRadius(r,.105);r.Read(.35,.91);r.Read(1,1);r.Read(1,1);
                var now=DateTime.UtcNow;
                Func<bool,bool> visible=fresh=>CareReading.Read(b,now,new CareSignals(),fresh,false,now,0,false,false,now,0)
                    .FootDetail.Contains("ilk tam kavrayışında");
                Check(pressure.Closures==151&&Near(t.ClosureError(r.Now).Value,PressureTrial.Error(forecast,loaded))&&
                    PressureTrial.Error(forecast,ReadSole(r))>.04&&visible(true)&&!visible(false)&&
                    !t.ClosureError(r.Now+3.01).HasValue,
                    "Düzeltme adımı ilk kavrayışın basıncını değiştirmiyor ve hata yalnız güncel panelde gösteriliyor · "+side);
                CloseFirst(r,.35,.65,.065,1);r.Read(1,.72);
                b.Room.Blocked=true;r.Read(1,.84);b.Room.Blocked=false;r.Read(1,1);
                CloseFirst(r,.35,.65,.065,1);r.Read(.56,.72);r.Read(1,1);
                CloseFirst(r,.35,.65,.065,1);r.Pose.Feet[side].X+=.06;
                r.Read(1,1);r.Pose.Feet[side].X-=.06;
                r.Read(0,0);r.Read(.37,0);r.Read(1,1);
                Check(pressure.Closures==151&&r.Map.Valid()&&!t.ClosureError(r.Now).HasValue,
                    "Engel, açılan parmak, kayan ayak ve atlanan ara ölçüm ilk kapanmaya eklenmiyor · "+side);
                if(side==0)CheckPressureRecord(r,dir);
            }
        }
        static void CheckPressureRecord(ClosingRig r,string dir){
            var sample=Fresh();var store=new Store(dir);
            sample.Mind.Travel.Touchdowns[0]=r.Map;
            store.Save(sample);var read=Store.Read(store.FileName);
            var copy=read.Mind.Travel.Touchdowns[0];var p=copy.Pressure.Patterns.First();
            var known=r.Map.Pressure.Patterns.First();
            Check(copy.Valid()&&p.FirstGrip.SequenceEqual(known.FirstGrip)&&p.Cue.SequenceEqual(known.Cue)&&
                p.Advantage==known.Advantage&&copy.Pressure.Mean.SequenceEqual(r.Map.Pressure.Mean)&&
                !read.Attention.Soles.Landing.ClosingExpected(0).HasValue,
                "Kapanma bağlantıları ve hata geçmişi korunuyor, geçici ayak ölçümü taşınmıyor");
            var xml=XDocument.Load(store.FileName);
            xml.Descendants("LandingTouch").Elements("Pressure").Remove();xml.Save(store.FileName);
            var legacy=Store.Read(store.FileName).Mind.Travel.Touchdowns[0];
            Check(legacy.Valid()&&legacy.Pressure==null&&legacy.Closures==copy.Closures&&legacy.Contacts==copy.Contacts,
                "Eski kayıttan kapanma anındaki basınçlar uydurulmuyor");
            p.Samples++;bool invalid=!copy.Valid();p.Samples--;
            double loss=p.Loss;p.Loss=double.NaN;invalid&=!copy.Valid();p.Loss=loss;
            p.Cue=new double[7];
            Check(invalid&&!copy.Valid(),"Yanlış sayılı, eksik veya sonlu olmayan kapanma belleği reddediliyor");
        }
    }
}
