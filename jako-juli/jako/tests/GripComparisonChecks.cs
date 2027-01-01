using System;
using System.Linq;
using System.Windows;

namespace Tunek
{
    internal sealed partial class RoomTravel
    {
        // Isolated fixture. The projected pose is out of register for one
        // sample, so the plantar circuit must lose its interpolation anchor.
        internal void BracketGrip(double at,bool displaced){
            displayed=displaced?new Vector(5,0):new Vector();
            if(displaced)lastRailShift=new RailShiftReading{Sequence=1,At=at,Offset=displayed};
        }
    }

    public static partial class Checks
    {
        static void GripComparisonChecks(){
            // Closed form for a 100 ms ramp through the first filter. Sum
            // its past values with exponential weights for the second one.
            double r=Math.Exp(-1.0/12),s=Math.Exp(-1.0/60);
            Func<int,double> strain=n=>.5+.0025*(n-r*(1-Math.Pow(r,n))/(1-r));
            double slow=.5*Math.Pow(s,100);
            for(int i=1;i<=100;i++)slow+=(1-s)*Math.Pow(s,100-i)*strain(i);
            var change=new RoomTravel.RailShiftReading{At=10.14,Sequence=1};
            int cases=0;
            foreach(int foot in new[]{0,1})foreach(int repeats in new[]{1,8})
            foreach(var ticks in new[]{new[]{0,100},new[]{0,50,100},new[]{0,7,32,55,96,100},
                Enumerable.Range(0,11).Select(i=>10*i).ToArray()})
            foreach(double after in new[]{.75,.50,.60,.875}){
                var rig=new ClosingRig(foot);rig.Edge(.10);rig.Read(1,1);
                var bird=rig.State;bird.Action=Act.Dinleniyor;
                var trace=new GripContinuity();var units=new PlantarAfferents();
                var pads=new double[24];
                Action<double,double> set=(share,magnitude)=>{
                    for(int i=0;i<24;i++)pads[i]=magnitude*(i/12==foot?share:1-share);
                };
                foreach(int tick in ticks){
                    double t=10+tick/1000.0;
                    set(.5+.0025*tick,1);
                    for(int i=0;i<repeats;i++){
                        units.Observe(t,pads);
                        trace.Observe(bird,rig.Pose,pads,t,null,units);
                    }
                }
                if(units.ElapsedMs!=100)throw new Exception("Pressure clock");
                units.Clear();
                trace.Observe(bird,rig.Pose,null,change.At,change);
                set(after,.5);
                units.Observe(10.2,pads);
                for(int i=0;i<repeats;i++)trace.Observe(bird,rig.Pose,pads,10.2,change,units);
                var pair=trace.Across(change).Value;
                if(Math.Abs(pair.Redistributed-Math.Abs(.75-after))>1e-10||
                    Math.Abs(pair.TissueError.Value-Math.Abs(strain(100)-after))>1e-10||
                    Math.Abs(pair.ReferenceError.Value-Math.Abs(slow-after))>1e-10||
                    !Near(pair.Span,.1)||units.ElapsedMs!=0||trace.Error.HasValue||
                    ticks.Length==2&&!Near(pair.ProfileError,Math.Abs(.5-after)))
                    throw new Exception("Contact and prediction differ");
                if(foot==0&&ticks.Length==2&&repeats==1)
                    Console.WriteLine("    Grip {0:F3} · measured {1:F6} · profile {2:F6} · tissue {3:F6} · slow {4:F6}",
                        after,pair.Redistributed,pair.ProfileError,pair.TissueError,pair.ReferenceError);
                trace.Observe(bird,rig.Pose,null,10.2,change);
                if(trace.Across(change).HasValue)throw new Exception("Missing endpoint");
                cases++;
            }
            Check(cases==64,"Dört örnekleme düzeninde iki ölçüm arasındaki fark, doku ve uyum izlerinin tahmin hatalarından ayrılıyor");
            ContinuousGripRecall(strain(100),slow);
            MissingGripHistory(change);
            ProductionGripGap();
        }

        static void ContinuousGripRecall(double tissue,double slow){
            var rig=new ClosingRig(0);rig.Edge(.10);rig.Read(1,1);
            var b=rig.State;b.Action=Act.Dinleniyor;
            var units=new PlantarAfferents();var trace=new GripContinuity();
            var p=new double[24];
            Action<double,double> read=(t,x)=>{
                for(int i=0;i<24;i++)p[i]=i<12?x:1-x;
                units.Observe(t,p);
                trace.Observe(b,rig.Pose,p,t,null,units);
            };
            foreach(double x in new[]{.5,.6,.75,.875}){
                trace.Clear();units.Clear();
                read(20,.5);read(20.1,.75);
                if(trace.Latest.Value.TissueError.HasValue)throw new Exception("Unobserved onset");
                read(20.14,x);
                var pair=trace.Latest.Value;
                for(int i=0;i<8;i++)read(20.14,x);
                if(!pair.Equals(trace.Latest.Value)||!Near(pair.Span,.04)||
                    !Near(pair.Redistributed,Math.Abs(x-.75))||!Near(pair.TissueError.Value,Math.Abs(x-tissue))||
                    !Near(pair.ReferenceError.Value,Math.Abs(x-slow))||units.ElapsedMs!=140||
                    CareReading.GripComparisonLine(pair,false).Contains("Düzeltme"))throw new Exception("Look-ahead in pressure recall");
                read(20.30,x);
                if(trace.Latest.HasValue)throw new Exception("Stale pressure recall");
            }
            Check(true,"Kesintisiz tutuşta sonraki basınç yalnız önceki doku izleriyle karşılaştırılıyor, yinelenen kare ve boşluk ayrılıyor");
        }

        static void MissingGripHistory(RoomTravel.RailShiftReading change){
            var rig=new ClosingRig(1);rig.Edge(.1);rig.Read(1,1);rig.State.Action=Act.Dinleniyor;
            var p=Enumerable.Repeat(.25,24).ToArray();
            for(int mode=0;mode<4;mode++){
                var trace=new GripContinuity();var units=new PlantarAfferents();
                units.Observe(10,p);
                trace.Observe(rig.State,rig.Pose,p,10,null,units);
                if(mode==0)units.Observe(10.09,p);
                if(mode==1)units.Observe(10.11,p);
                if(mode==2){units.Clear();units.Observe(10.1,p);}
                if(mode==3&&!units.ObserveBins(units.Generation,0,100,new[]{p}))throw new Exception("Bin");
                trace.Observe(rig.State,rig.Pose,p,10.1,null,units);
                trace.Observe(rig.State,rig.Pose,null,change.At,change);
                trace.Observe(rig.State,rig.Pose,p,10.2,change);
                var pair=trace.Across(change).Value;
                if(pair.TissueError.HasValue||pair.ReferenceError.HasValue||pair.Redistributed!=0||
                    CareReading.GripComparisonLine(pair).Contains("doku izi"))throw new Exception("Unobserved tissue");
            }
            Check(true,"Eski, ilerideki, yeni başlatılan veya aralık ortalamasıyla biten devreden doku tahmini alınmıyor");
        }

        static void ProductionGripGap(){
            var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;var utc=CameraEpoch;
            b.Action=Act.Dinleniyor;b.Station=b.Target=Place.Tunek;
            var intention=b.Mind.Intention;var seed=b.Seed;
            foreach(var f in m.Feet){f.X=f.RightSide?.105:-.105;f.Grip=1;}
            Action<double,double> sample=(t,left)=>{
                At(b,t);m.Feet[0].Load=left;m.Feet[1].Load=1-left;
                soles.Observe(b,m,utc);
            };
            sample(50,.5);sample(50.10,.75);
            b.Room.BracketGrip(50.14,true);sample(50.14,.20);
            bool missing=!soles.Current(50.14)&&soles.Afferents.ElapsedMs==0;
            b.Room.BracketGrip(50.20,false);sample(50.20,.75);
            var comparison=soles.Continuity.Across(b.Room.RecentRailShift(50.20).Value).Value;
            Func<bool,string> read=fresh=>CareReading.Read(b,utc,new CareSignals(),fresh,false,utc,0,false,false,utc,0).FootDetail;
            string panel=read(true);
            Check(missing&&comparison.Redistributed==0&&comparison.TissueError>0&&
                comparison.ReferenceError>comparison.TissueError&&comparison.ProfileError>comparison.ReferenceError&&
                panel.Contains("doku izi")&&panel.Contains("yavaş uyum izi")&&panel.Contains("dağılım farkı %0,0")&&
                read(true)==panel&&!read(false).Contains("doku izi")&&soles.Afferents.ElapsedMs==0&&
                b.Mind.Travel.Grips.All(g=>g.Transfers==0)&&b.Mind.Intention==intention&&b.Seed==seed&&
                b.Action==Act.Dinleniyor&&b.Target==Place.Tunek,
                "Gerçek temas hattında ölçüm arası doldurulmuyor, panelin okunması atım, adım ya da karar üretmiyor");
            sample(50.24,.75);sample(50.28,.6);
            var current=soles.Continuity.Latest;
            Check(current.HasValue&&current.Value.TissueError.HasValue&&read(true).Contains("Son tutuş ·")&&
                soles.Continuity.Across(b.Room.RecentRailShift(50.28).Value).Value.Equals(comparison),
                "Yeni tutuşun doku tahmini önceki konum düzeltmesinin karşılaştırmasını değiştirmiyor");
        }
    }
}
