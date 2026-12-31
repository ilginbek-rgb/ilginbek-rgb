using System;
using System.Linq;

namespace Tunek
{
    public sealed class TravelLearning
    {
        public FlightMotor Motor=new FlightMotor();
        public GripMemory[] Grips={new GripMemory(),new GripMemory()};
        public bool ShouldSerializeGrips(){return Grips.Any(g=>g.Transfers>0);}
        public LandingTouch[] Touchdowns={new LandingTouch(),new LandingTouch()};
        public GripInterval GripTiming;
        public bool ShouldSerializeTouchdowns(){return Touchdowns.Any(t=>t.Contacts>0);}
        public FlightTiming Timing=new FlightTiming();
        // Distances here start at a measured in-flight correction. These
        // estimates never enter the choice of perch or the launch clock.
        public FlightTiming CrossingTiming=new FlightTiming();
        public bool ShouldSerializeCrossingTiming(){return CrossingTiming.Evidence.Any(x=>x>0);}
        public int[] Experience=new int[6];
        public double[] Seconds=new double[6],FatigueCost=new double[6],EnergyCost=new double[6];
        public int Active=-1,ExploreSite=-1;
        public double? RestGrip,GoalGrip;
        internal double From(Place station){return RestGrip??Life.X(station);}
        internal double To(Place goal){return GoalGrip??Life.X(goal);}
        internal static bool ValidGrip(double? grip){return !grip.HasValue||grip>=0&&grip<=1;}
        public double StartTime,StartFatigue,StartEnergy,LastExplore=-3600;
        static int Bin(double distance){return distance<.17?0:distance<.34?1:2;}
        internal double ExpectedSeconds(Place from,Place goal)
        {
            if(from==goal)return 0;
            double distance=Math.Abs(Life.X(from)-Life.X(goal));
            if(goal==Place.Oyuncak&&distance<.18)return Duration(Act.Tirmaniyor,distance);
            return ExpectedSpan(distance,Life.JourneySeconds(from,goal));
        }
        internal double ExpectedSpan(double distance,double? initial=null){
            int walk=Bin(distance),fly=walk+3;
            // A small prior covers untried routes. Observed times include the mixture
            // of walking and flying the bird actually chose for this distance.
            double prior=initial??(distance>.34?FlightMotor.ResidentSeconds(distance):Duration(Act.Yuruyor,distance));
            return (3*prior+Experience[walk]*Seconds[walk]+Experience[fly]*Seconds[fly])/(3+Experience[walk]+Experience[fly]);
        }
        internal static int Duration(Act gait,double distance){return gait==Act.Tirmaniyor?6:gait==Act.Ucuyor?(distance>.42?3:2):Math.Max(2,(int)Math.Round(2+10*distance));}
        internal Act Begin(Bird s,Place goal){
            Motor.Pending=null;
            double distance=Math.Abs(To(goal)-From(s.Station));int walk=Bin(distance),fly=walk+3;
            Active=-1;if(goal==Place.Oyuncak&&distance<.18)return Act.Tirmaniyor;
            double secondsWalking=Experience[walk]>0?Seconds[walk]:Duration(Act.Yuruyor,distance);
            double secondsFlying=Experience[fly]>0?Seconds[fly]:Duration(Act.Ucuyor,distance);
            double urgency=Math.Max(s.Hunger,s.Thirst);
            var gait=MotorPool.Alternatives(s,2);
            double span=Math.Abs(AviaryGeometry.WorldX(To(goal))-AviaryGeometry.WorldX(From(s.Station)));
            double reach=span/(span+2*FlightPath.FootOffset);
            gait.Project(0,1-reach);gait.Project(1,reach);
            gait.Project(0,urgency,1/(1+secondsWalking));
            gait.Project(1,urgency,1/(1+secondsFlying));
            gait.Project(0,s.Fatigue);gait.Project(1,s.Fatigue,-1);gait.Project(1,s.Stress,-1);
            gait.Project(0,FatigueCost[walk]+EnergyCost[walk],-1);
            gait.Project(1,FatigueCost[fly]+EnergyCost[fly],-1);
            gait.Project(1,Motor.ExpectedMiss(s,goal)*span/FlightPath.FootOffset,-1);
            // Both gaits need a load-bearing endpoint. A foot already
            // planted at that exact grip leaves no motor solution this step.
            int fired=s.Room.OccupiedFoothold(goal,GoalGrip,DateTime.UtcNow)?-1:gait.Recruit(s);
            if(fired<0)return Act.Bakiniyor;
            bool flying=fired==1;
            Active=flying?fly:walk;StartTime=s.Time;StartFatigue=s.Fatigue;StartEnergy=s.Energy;
            return flying?Act.Ucuyor:Act.Yuruyor;
        }
        internal void Arrive(Bird s){
            Motor.Complete(s);RestGrip=GoalGrip;GoalGrip=null;
            if(Active<0)return;int i=Active;Active=-1;
            double duration=s.Time-StartTime;if(duration<1||duration>60)return;
            double rate=Experience[i]==0?1:.22;
            Seconds[i]+=rate*(duration-Seconds[i]);
            FatigueCost[i]+=rate*(Math.Max(0,s.Fatigue-StartFatigue)-FatigueCost[i]);
            EnergyCost[i]+=rate*(Math.Max(0,Math.Min(2,StartEnergy-s.Energy))-EnergyCost[i]);
            if(Experience[i]<1000000)Experience[i]++;
        }
        internal void ChooseDestination(Bird s){
            ExploreSite=-1;s.Room.ClearChoice();
            if(s.Mind.Intention!=Intent.Look||s.Mind.Perching.Destination>=0)return;
            double recovery=1-.96*Math.Exp(-Math.Max(0,s.Time-LastExplore)/75);
            var orient=MotorPool.Alternatives(s,2);
            orient.Project(0,s.Fatigue);orient.Project(0,Math.Max(s.Hunger,s.Thirst));
            orient.Project(0,1-recovery);
            orient.Project(1,s.Curiosity*s.ExploreNeed*recovery);
            orient.Project(1,s.Stress,-1);
            if(orient.Recruit(s)!=1)return;
            var options=Enum.GetValues(typeof(Place)).Cast<Place>().Where(p=>p!=s.Station).ToArray();
            int site;
            if(!s.Room.ChooseOutside(s,options.Length,out site)){
                if(site<0)return;
                ExploreSite=(int)options[site];
            }
            LastExplore=s.Time;
        }
        public bool Valid(){return Grips!=null&&Grips.Length==2&&Grips.All(g=>g!=null&&g.Valid())&&
            CrossingTiming!=null&&CrossingTiming.Valid()&&
            (GripTiming==null||GripTiming.Valid())&&
            Touchdowns!=null&&Touchdowns.Length==2&&Touchdowns.All(t=>t!=null&&t.Valid())&&
            ValidGrip(RestGrip)&&ValidGrip(GoalGrip)&&Timing!=null&&Timing.Valid()&&Motor!=null&&Motor.Valid()&&Active>=-1&&Active<6&&ExploreSite>=-1&&ExploreSite<5&&Experience!=null&&Experience.Length==6&&Experience.All(x=>x>=0&&x<=1000000)
            &&Seconds!=null&&Seconds.Length==6&&Seconds.All(x=>x>=0&&x<=60)&&FatigueCost!=null&&FatigueCost.Length==6&&FatigueCost.All(x=>x>=0&&x<=1)
            &&EnergyCost!=null&&EnergyCost.Length==6&&EnergyCost.All(x=>x>=0&&x<=2)&&StartTime>=0&&StartTime<=1e12&&LastExplore>=-3600&&LastExplore<=1e12&&StartEnergy>=0&&StartEnergy<=1e12&&StartFatigue>=0&&StartFatigue<=1;}
    }
}
