using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public enum Food { Pelet, Sebze, Meyve, Ceviz }
    public enum BirdSex { Unknown, Male, Female }
    public enum Place { Tunek, Yemlik, Suluk, Oyuncak, Bulusma }
    public enum Act { Bakiniyor, Yuruyor, Ucuyor, Tirmaniyor, Yiyor, Iciyor, Dinleniyor, Uyuyor, Taranıyor, Oynuyor, Sesleniyor, Izliyor, YasamiSonaErdi }

    public sealed class Diet
    {
        public readonly double KJ, Water, Protein, Fat, Fibre, Digestibility, Serving;
        Diet(double kj, double water, double protein, double fat, double fibre, double digest, double portion)
        { KJ=kj; Water=water; Protein=protein; Fat=fat; Fibre=fibre; Digestibility=digest; Serving=portion; }
        public static readonly Diet[] Types = {
            new Diet(15, .10, .15, .06, .045, .79, 10),
            new Diet(1.7, .87, .022, .004, .032, .68, 5),
            new Diet(2.4, .83, .009, .004, .023, .75, 4),
            new Diet(27.4, .041, .152, .652, .067, .79, .5)
        };
    }

    public class Trace { public double At, X, Feces, Urate, Liquid; }
    public class Note { public double At; public string Text; }
    public class Bird
    {
        public int Version = 1;
        public string Id = Guid.NewGuid().ToString("N"), Name = "Jako", Screen = "";
        // Position in the Windows desktop, independent of display renumbering.
        // Older saves have no slot and start on the leftmost display.
        public int ScreenSlot {get;set;}
        public BirdSex Sex {get;set;}
        public long SavedUtc;
        public bool Paused, Muted, Unassisted, SimpleTraces, RigView;
        public int Speed = 1, Seed = 3709, DayOffset = 10*3600;
        public double Time, Fraction, Energy = 65.815, Reserve = 370, Water = 20;
        // While Advance drains whole seconds, Fraction still includes unprocessed life steps.
        internal double ObservedFraction {get{return Fraction<1?Fraction:0;}}
        internal double ObservationTime {get{return Time+ObservedFraction;}}
        internal readonly StressWindow RecentStress=new StressWindow();
        public double Fatigue=.29, Stress=.42, Trust=.09, Social=.40, Boldness=.48;
        public double LastBond=-3600, PlayUntil=-1, LastPractice=-3600;
        public double[] Bowl = {15,4,1}, Crop = new double[3], Stomach = new double[3],
                        Intestine = new double[3], Taste = {.5,.5,.5};
        public double WaterBowl=28, GutWater, Feces, Urate, Liquid, LastDrop, Eaten, Drunk;
        // Optional v1 extension. Store checks every public field as a
        // mandatory legacy element before it deserializes properties.
        WaterLedger waterBook=new WaterLedger();
        public WaterLedger WaterBook {get{return waterBook;}set{waterBook=value;}}
        public bool ShouldSerializeWaterBook(){return WaterBook.Last>0;}
        public bool DrinkingAway {get;set;}
        public bool ShouldSerializeDrinkingAway(){return DrinkingAway;}
        public int DropCount, Dirt;
        public Place Station=Place.Tunek, Target=Place.Tunek;
        public Act Action=Act.Bakiniyor;
        public int Duration=6, Elapsed;
        public Food Meal;
        [XmlIgnore] internal double Nuts {get{return Bowl.Length>3?Bowl[3]:0;}}
        public List<Trace> Traces = new List<Trace>();
        public List<Note> Notes = new List<Note>();
        public List<Motif> Sounds = new List<Motif>();
        public Brain Mind=new Brain();
        FeedingCare feeding=new FeedingCare();
        public FeedingCare Feeding {get{return feeding;}set{feeding=value;}}
        VitalState vitals=new VitalState();
        public VitalState Vitals {get{return vitals;}set{vitals=value;}}
        ReproductiveState reproduction=new ReproductiveState();
        public ReproductiveState Reproduction {get{return reproduction;}set{reproduction=value;}}
        string traitIdentity;
        Aptitudes traits;
        readonly WorkingMemory attention=new WorkingMemory();
        internal readonly RoomTravel Room=new RoomTravel();
        [XmlIgnore] public WorkingMemory Attention {get{return attention;}}
        [XmlIgnore] public Aptitudes Traits {
            get {
                if(traits==null||traitIdentity!=Id){traits=new Aptitudes(Id);traitIdentity=Id;}
                return traits;
            }
        }
        [XmlIgnore] public Person VisiblePerson {get;internal set;}
        public double ExploreNeed=.52, Friendship=.08, VisitUntil=-1, NextVisit=-1, GuestCall=-1000, ReplyDue=-1;
        public int Visits, ScreenEncounters, VocalMotif;
        public string FriendName="", FriendId=Guid.NewGuid().ToString("N");
        [XmlIgnore] public bool PersonSeen {get;set;}
        [XmlIgnore] public double FaceX {get;set;}
        [XmlIgnore] public double FaceY {get;set;}
        double cameraBrightness=.5;
        [XmlIgnore] public double Brightness {get{return cameraBrightness;}set{cameraBrightness=value;}}
        [XmlIgnore] public double FaceArea {get;set;}
        [XmlIgnore] public double NextSocialNotice {get;set;}
        [XmlIgnore] public bool ScreenBird {get;set;}
        [XmlIgnore] public bool ScreenLeft {get;set;}
        [XmlIgnore] public bool HasCompanion {get{return ScreenBird;}}

        public string Caregiver="";
        public List<Person> People=new List<Person>();
        [XmlIgnore] public double PersonTrust {get;set;}
        public double ReturnUntil=-1;
        public int Returns,OfflineMeals;
        [XmlIgnore] public bool OwnerVisible {get;set;}
        public int Introductions;
        public double ToyAffinity=.38;
        public int[] CareHours=new int[24];
        [XmlIgnore] public double AgeDays {get {return 365.25+Time/86400;}}
        [XmlIgnore] public bool Adult {get {return Sex==BirdSex.Male?ReproductiveState.Maturation(this)>=1:AgeDays>=4*365.25;}}
        [XmlIgnore] public string Stage {get {return Adult?"Erişkin":AgeDays>=2*365.25?"Olgunlaşıyor":"Genç";}}
        [XmlIgnore] public double Condition {get {return Life.Unit(Reserve/740);}}
        [XmlIgnore] public double Mass {get {return 380+(Reserve-370)/35+Crop.Sum()+Stomach.Sum()+Intestine.Sum()+GutWater+Water-20;}}
        [XmlIgnore] public double Hour {get {return ((Time+DayOffset)%86400)/3600;}}
        [XmlIgnore] public double ReserveSurplus {get{return Life.Unit((Reserve-370)/370);}}
        [XmlIgnore] public double Hunger {get {return Life.Unit(1-Energy/140-(Crop.Sum()+Stomach.Sum()*.7+Intestine.Sum()*.35)/7-.22*ReserveSurplus);}}
        [XmlIgnore] public double Thirst {get {return Life.Unit(1-(Water+GutWater*.8)/28);}}
        [XmlIgnore] public double Curiosity {get {return Life.Unit(.34+Boldness*.6-Stress*.25-Fatigue*.18);}}
        [XmlIgnore] public double SleepNeed {get {return Mind.Sleep.Pressure;}}
        [XmlIgnore] public double Health {get {return Vitals.Alive?Life.Unit(1-.45*Math.Abs(Condition-.5)-.35*Thirst-.2*Fatigue-.45*Vitals.Illness-Vitals.EnergyDamage-Vitals.FluidDamage):0;}}
        [XmlIgnore] public double FeatherCycle {get {return (AgeDays%365.25)/365.25;}}
        [XmlIgnore] public double Molt {get {return Math.Max(0,1-Math.Abs(FeatherCycle-.62)/.12);}}
        [XmlIgnore] public bool Moving {get {return Action==Act.Yuruyor||Action==Act.Ucuyor||Action==Act.Tirmaniyor;}}
        public static Bird Create()
        {
            var s=new Bird{Sex=BirdSex.Male};
            s.Seed=BitConverter.ToInt32(Guid.NewGuid().ToByteArray(),0)&0x7fffffff;
            s.Boldness=.3+.4*Life.Roll(s);
            s.DayOffset=(int)DateTime.Now.TimeOfDay.TotalSeconds;
            Life.Log(s,"Yeni tüneğini inceliyor.");
            return s;
        }
    }

    public static class Life
    {
        public static double Unit(double v) {return Math.Max(0,Math.Min(1,v));}
        public static double Roll(Bird s)
        {
            s.Seed=(int)((1664525L*s.Seed+1013904223)&0x7fffffff);
            return s.Seed/2147483648.0;
        }
        public static void AddNote(List<Note> list, double at, string text, int limit)
        {
            if(list.Count>=limit) list.RemoveAt(0);
            list.Add(new Note {At=at, Text=text});
        }
        public static void Log(Bird s,string text) {AddNote(s.Notes,s.Time,text,100);}
        public static double X(Place p)
        {return p==Place.Yemlik?.21:p==Place.Suluk?.75:p==Place.Oyuncak?.70:p==Place.Bulusma?.53:.47;}
        public static double Position(Bird s,double fraction)
        {
            double from=s.Mind.Travel.From(s.Station);
            if(!s.Moving) return from;
            double t=Unit((s.Elapsed+fraction)/s.Duration);
            t=s.Action==Act.Ucuyor?s.Mind.Travel.Motor.Path(s).Travel(t):t*t*(3-2*t);
            return from+(s.Mind.Travel.To(s.Target)-from)*t;
        }
        public static void Advance(Bird s,double seconds)
        {Advance(s,seconds,false);}
        static void Advance(Bird s,double seconds,bool away)
        {
            if(!s.Vitals.Alive||s.Paused||seconds<=0) return;
            s.Fraction+=seconds;
            while(s.Fraction>=1&&s.Vitals.Alive) {s.Fraction--; Step(s,away);}
            if(!s.Vitals.Alive)s.Fraction=0;
        }
        public static void Offline(Bird s,DateTime now)
        {
            if(s.SavedUtc<=0||s.Paused) return;
            double away=Math.Max(0,(now-new DateTime(s.SavedUtc,DateTimeKind.Utc)).TotalSeconds);
            AdvanceAway(s,away);
        }
        public static void AdvanceAway(Bird s,double away)
        {
            if(!s.Vitals.Alive||s.Paused||away<=0)return;
            s.RecentStress.Clear();
            s.PersonSeen=s.ScreenBird=s.OwnerVisible=false;s.VisiblePerson=null;s.PersonTrust=0;
            s.FaceX=s.FaceY=s.FaceArea=0;s.Attention.Clear();
            s.Mind.Signals.Rest();
            s.Mind.Feathers.Contact.Clear();
            double elapsed=0;
            while(elapsed<away&&s.Vitals.Alive){
                if(!s.Feeding.Manual&&(!s.Unassisted||elapsed>=3600)){
                    if(s.Dirt>12){s.Dirt=0;s.Traces.Clear();}
                }
                double chunk=Math.Min(1800,away-elapsed);
                Advance(s,chunk,true);elapsed+=chunk;
            }
            if(s.Vitals.Alive&&away>=1800)Log(s,String.Format("Yokluğunda {0:0.0} saat geçirdi. Son seçimi · {1}",away/3600,s.Mind.Reason));
        }
        static void Set(Bird s,Act action,int duration)
        {
            s.Action=action; s.Duration=duration; s.Elapsed=0;
            s.DrinkingAway=action==Act.Iciyor&&s.Room.AtOtherWater;
            if(s.Moving)s.Attention.Flock.InterruptApproach();
        }
        public static int JourneySeconds(Place from,Place to)
        {
            if(from==to)return 0;
            double distance=Math.Abs(X(from)-X(to));
            if(to==Place.Oyuncak&&distance<.3)return 6;
            return distance>.34?2:Math.Max(2,(int)Math.Round(2+8*distance));
        }
        static void Visit(Bird s,Place goal,Act activity,int duration)
        {
            var movement=s.Mind.Travel;
            movement.GoalGrip=null;
            int crossing=s.Room.Begin(s,goal,activity);
            if(crossing>0){
                s.Target=goal;s.Mind.Travel.Active=-1;s.Mind.Travel.Motor.Pending=null;
                Set(s,Act.Ucuyor,crossing);return;
            }
            if(activity==Act.Iciyor&&s.Room.AtOtherWater){Set(s,activity,duration);return;}
            movement.GoalGrip=s.Room.LocalGrip(s,goal,activity);
            bool fixedSite=activity==Act.Yiyor||activity==Act.Iciyor||activity==Act.Oynuyor;
            if(s.Station==goal&&!movement.GoalGrip.HasValue&&!fixedSite){Set(s,activity,duration);return;}
            double distance=Math.Abs(movement.From(s.Station)-movement.To(goal));
            if(distance<.0001){movement.GoalGrip=null;Set(s,activity,duration);return;}
            s.Target=goal;
            var travel=s.Mind.Travel.Begin(s,goal);
            if(travel==Act.Bakiniyor){movement.GoalGrip=null;Set(s,Act.Bakiniyor,1);return;}
            Set(s,travel,travel==Act.Ucuyor?FlightMotor.ResidentSeconds(distance):TravelLearning.Duration(travel,distance));
            if(travel==Act.Ucuyor){
                int crossingSeconds=s.Room.ResidentOverflight(s);
                if(crossingSeconds>0)s.Duration=crossingSeconds;
                else s.Mind.Travel.Motor.Launch(s);
            }
        }
        static void Choose(Bird s)
        {
            s.Mind.Learn(s);s.Mind.Decide(s);
            if(!s.Mind.Acting){Set(s,Act.Bakiniyor,1);return;}
            s.Mind.Perching.Choose(s);s.Mind.Travel.ChooseDestination(s);Perform(s);
        }
        public static void ObserveBird(Bird s,bool visible)
        {
            if(!s.Vitals.Alive||s.ScreenBird==visible)return;
            s.Attention.ScreenChanged(s,visible);
            if(visible)s.Attention.Language.Mark(s,Surrounding.OtherBird);
            s.ScreenBird=visible;
            if(visible){s.ScreenEncounters++;Log(s,"Ekranda bir papağan gördü.");}
        }
        public static void ObservePerson(Bird s,bool seen,Person person)
        {
            if(!s.Vitals.Alive)return;
            s.VisiblePerson=seen?person:null;
            ObservePerson(s,seen,person!=null&&person.Owner,person!=null?person.Trust:0);
        }
        public static void ObservePerson(Bird s,bool seen,bool owner,double trust)
        {
            if(!s.Vitals.Alive)return;
            if(seen&&!s.PersonSeen)s.Attention.Language.Mark(s,Surrounding.Arrival);
            bool known=seen&&(owner||trust>0);
            bool recognized=known&&(!s.PersonSeen||(!s.OwnerVisible&&s.PersonTrust<=0));
            s.PersonSeen=seen;s.OwnerVisible=seen&&owner;s.PersonTrust=seen?trust:0;
            s.Attention.Language.PersonChanged(s);
            if(recognized&&!s.Paused&&s.Time>=s.NextSocialNotice&&
                (s.Action==Act.Bakiniyor||(s.Action==Act.Dinleniyor&&!s.Mind.Sleep.SleepDominant))){
                s.NextSocialNotice=s.Time+30;Choose(s);
            }
        }
        static void Perform(Bird s)
        {
            switch(s.Mind.Intention){
                case Intent.Eat:
                    if(s.Station==Place.Yemlik){
                        int food=s.Feeding.SelectFood(s);
                        if(food<0){Set(s,Act.Bakiniyor,1);break;}
                        s.Meal=(Food)food;
                    }
                    Visit(s,Place.Yemlik,Act.Yiyor,0);break;
                case Intent.Drink: Visit(s,Place.Suluk,Act.Iciyor,0);break;
                case Intent.Rest: Visit(s,s.Mind.Perching.For(s.Room.Abroad?s.Station:Place.Tunek),Act.Dinleniyor,0);break;
                case Intent.Sleep: Choose(s);break; // Resume a legacy trip to a sleeping perch.
                case Intent.Play: Visit(s,Place.Oyuncak,Act.Oynuyor,0);break;
                case Intent.Meet:
                    if(s.Attention.SocialFocus.Peer(s)){
                        var goal=Brain.MeetingPlace(s,s.Station);
                        if(s.Mind.ApproachFromHere(s,goal))Visit(s,goal,Act.Izliyor,0);
                        else Set(s,Act.Izliyor,0);
                        if(s.Moving)s.Attention.Flock.BeginAction(s,SocialCircuit.Approach);
                        else Log(s,"Ekranda gördüğü papağana dönüp onu izliyor.");
                    }
                    else if(s.PersonSeen&&s.VisiblePerson!=null)Visit(s,Place.Bulusma,Act.Izliyor,0);
                    else Set(s,s.PersonSeen?Act.Izliyor:Act.Bakiniyor,0);
                    break;
                case Intent.Preen:s.Mind.Feathers.Orient();Set(s,Act.Taranıyor,FeatherSense.CareSeconds);break;
                case Intent.Call:
                    var word=s.Mind.Language.Choose(s,true,true);s.VocalMotif=0;
                    if(word!=null)Acoustics.Practice(s,word);
                    Set(s,Act.Sesleniyor,3);
                    break;
                case Intent.Imitate:
                    if(Acoustics.Rehearse(s)!=null)Set(s,Act.Sesleniyor,3);else Set(s,Act.Bakiniyor,1);break;
                default:Visit(s,s.Mind.Perching.For(s.Mind.Travel.ExploreSite<0?s.Station:(Place)s.Mind.Travel.ExploreSite),Act.Bakiniyor,0);break;
            }
        }
        static void Step(Bird s,bool away)
        {
            s.Time++;
            s.Mind.Sleep.Tick(s,away);
            if(s.Feeding.Stock(s)&&away)s.OfflineMeals++;
            s.Mind.Feathers.Tick(s);
            s.Attention.Tick(s,deferLanguage:true);
            s.Mind.Waking.SenseExploration(s);
            if(s.Action==Act.Izliyor){
                if(s.Attention.SocialFocus.Peer(s))s.Social=Unit(s.Social-(s.Attention.Flock.Focus>=0?.002+.009*s.Attention.Flock.Interest:.007));
                else if(s.PersonSeen)s.Social=Unit(s.Social-.0025-.006*s.PersonTrust);
            }
            if(s.Action==Act.Sesleniyor)s.Social=Unit(s.Social-(s.HasCompanion?(s.Attention.Flock.Focus>=0?.004+.016*Math.Max(0,s.Attention.Flock.ReplyBias):.021):.002));
            bool rest=s.Action==Act.Uyuyor||s.Action==Act.Dinleniyor;
            double effort=s.Action==Act.Ucuyor?4:s.Moving||s.Action==Act.Oynuyor?1.6:rest?.72:1;
            double illness=s.Vitals.Illness;
            s.Fatigue=Unit(s.Fatigue+(rest?-.00010*(1-.65*illness):.000028*(1+illness))*effort);
            double pattern=s.Attention.PatternAlert(s.Time-1),word=s.Attention.Language.Alert(s.Time-1);
            double arousal=Math.Max(0,Math.Max(pattern,word)-.65);
            double baseline=(.17+.16*(1-s.Trust)+.20*illness-s.Stress)*.00008;
            double rise=.003*arousal*(1-s.Stress);
            s.Stress=Unit(s.Stress+baseline+rise);
            if(!away)s.RecentStress.Step(s.Time,baseline,rise,pattern,word);
            s.Social=Unit(s.Social+.000009);
            double cost=.0034*(effort+.08*s.Molt)*(1+.22*illness);
            double surplus=s.ReserveSurplus;
            double release=Math.Min(s.Reserve,Math.Max(0,45+55*surplus-s.Energy)*.00018);
            double store=Math.Min(Math.Max(0,900-s.Reserve+release),Math.Max(0,s.Energy-85-50*surplus)*.0004);
            s.Energy=Math.Max(0,s.Energy-cost+release-store);
            s.Reserve=Math.Max(0,Math.Min(900,s.Reserve+store-release));
            s.Water=Math.Max(0,s.Water-.00024*effort);
            if(s.Action==Act.Yiyor && s.Station==Place.Yemlik && s.Room.CanReachHome) {
                int i=(int)s.Meal;
                double bite=Math.Min(Math.Max(0,5-s.Crop.Sum()),Math.Min(s.Bowl[i],FeedingPose.Mouthful(s,s.Elapsed)));
                s.Bowl[i]-=bite; s.Crop[i]+=bite; s.Eaten+=bite;
                if(bite>0){
                    s.Feeding.Swallowed(i,bite);
                    s.Attention.Language.Ingested(Surrounding.Food,s.Time);
                }
                s.Taste[i]=Unit(s.Taste[i]+bite*.002*(1-s.Taste[i]));
                if(s.Elapsed<=2&&bite>0) Log(s,s.Meal+" yemeye başladı.");
            }
            if(s.Action==Act.Iciyor && (s.DrinkingAway||s.Station==Place.Suluk&&s.Room.CanReachHome)) {
                double wanted=Math.Min(Math.Max(0,3.6-s.GutWater),FeedingPose.Mouthful(s,s.Elapsed));
                double sip=s.DrinkingAway?(away?0:s.Room.Sip(s,wanted)):Math.Min(s.WaterBowl,wanted);
                if(!s.DrinkingAway)s.WaterBowl-=sip;
                s.GutWater+=sip; s.Drunk+=sip;
                if(sip>0)s.Attention.Language.Ingested(Surrounding.Water,s.Time);
                if(s.Elapsed<=2&&sip>0) Log(s,"Suluktan içiyor.");
            }
            // Intake is dated at this body step. Finish the speech window
            // after both bowls have reported, even on a fractional update.
            if(s.Action!=Act.Uyuyor)s.Attention.Language.Tick(s);
            Digest(s,effort);
            s.Vitals.Tick(s,rest);
            if(!s.Vitals.Alive)return;
            s.Reproduction.Tick(s);
            if(!away&&s.Action!=Act.Uyuyor)
                s.Attention.Sequence.Relief.Course.Sample(s.Time,s.Stress,
                    s.RecentStress.SignedRise(s.Time),s.RecentStress.Peak(s.Time));
            if(!s.Moving&&s.Mind.Sleep.SleepDominant){
                if(s.Action!=Act.Uyuyor){
                    s.Mind.Learn(s);s.Mind.Signals.Rest();
                    s.Mind.Reason="Uyku devresinin etkinliği baskın.";
                }
                s.Mind.Acting=false;s.Mind.Intention=Intent.Sleep;
                s.Action=Act.Uyuyor;s.Duration=s.Elapsed=0;
                return;
            }
            if(s.Action==Act.Uyuyor){s.Mind.Acting=false;Choose(s);return;}
            if(s.Time%DriveCircuit.EvidencePeriod==0)s.Mind.SampleBody(s);
            if(s.Duration==0&&WakingCircuit.Sustained(s.Action)){
                if(s.Elapsed<Int32.MaxValue)s.Elapsed++;
                if(s.Mind.Waking.Reorient(s))Choose(s);
                return;
            }
            if(++s.Elapsed>=s.Duration) {
                if(s.Moving){
                    if(!away&&s.Room.Travelling){
                        s.Elapsed=s.Duration;
                        return;
                    }
                    if(s.Room.Blocked){
                        // Reach the same decision point as a completed recovery
                        // without initiating a flight from an intact foothold.
                        if(!away&&s.Room.RetainResidentGrip(s))Choose(s);
                        else s.Room.Recover(s);
                        return;
                    }
                    FinishMove(s);
                }else Choose(s);
            }
        }
        internal static void AfterRoomFrame(Bird s){
            if(!s.Room.Travelling||!s.Moving)return;
            if(s.Room.Stalled){s.Room.Recover(s);return;}
            if(s.Room.LegProgress(s)<1)return;
            if(s.Room.Blocked){
                if(s.Room.RetainResidentGrip(s))Choose(s);
                else s.Room.Recover(s);
            }else if(s.Room.Touchdown)FinishMove(s);
        }
        static void FinishMove(Bird s){
            s.Mind.Travel.Arrive(s);s.Station=s.Target;
            if(s.Room.Arrive(s))Choose(s);
            else if(s.Mind.Intention==Intent.Drink&&s.Station==Place.Suluk&&
                (s.Room.AtOtherWater||s.Room.CanReachHome))Set(s,Act.Iciyor,0);
            else if(s.Mind.Intention==Intent.Meet)Set(s,s.HasCompanion||s.PersonSeen?Act.Izliyor:Act.Bakiniyor,0);
            else Perform(s);
        }
        static void Digest(Bird s,double effort)
        {
            for(int i=0;i<s.Crop.Length;i++){
                var f=Diet.Types[i];
                double a=s.Crop[i]/330, b=s.Stomach[i]/440, c=s.Intestine[i]/620;
                s.Crop[i]-=a; s.Stomach[i]+=a-b; s.Intestine[i]+=b-c;
                s.Energy+=c*f.KJ*f.Digestibility;
                s.Feces+=c*(1-f.Water)*(1-f.Digestibility);
                s.Urate+=c*f.Protein*f.Digestibility*.18;
                s.GutWater+=c*f.Water;
            }
            double absorb=s.GutWater/110;
            s.GutWater-=absorb; s.Water+=absorb*.88; s.Liquid+=absorb*.12;
            double excess=Math.Max(0,s.Water-24)*.0005;
            s.Water-=excess; s.Liquid+=excess;
            if(PerchHabit.Urgency(s)>=1) {
                s.Mind.Perching.Relieved(s);
                if(s.Traces.Count>=24) s.Traces.RemoveAt(0);
                s.Traces.Add(new Trace {At=s.Time,X=Position(s,0),Feces=s.Feces,Urate=s.Urate,Liquid=s.Liquid});
                s.Feces=s.Urate=s.Liquid=0; s.LastDrop=s.Time; s.DropCount++; s.Dirt++;
                Log(s,"Tüneğin altında yeni bir iz var.");
            }
        }
        public static void Care(Bird s,string reason)
        {
            if(!s.Vitals.Alive)return;
            if(s.Time-s.LastBond>=900) {
                s.Trust=Unit(s.Trust+.004*(1-s.Trust));double before=s.Stress;s.Stress=Unit(s.Stress-.016);
                s.RecentStress.Care(s.Time,s.Stress-before);
                s.Social=Unit(s.Social-.035);s.LastBond=s.Time;
                s.CareHours[(int)s.Hour]++;
            }
            Log(s,reason);
        }
        public static void Fill(Bird s,Food f)
        {
            if(!s.Vitals.Alive)return;
            int i=(int)f;if(i<0||i>=s.Bowl.Length)return;
            double room=Math.Max(0,40-s.Bowl.Sum());
            if(room<=.001) return;
            s.Bowl[i]+=Math.Min(room,Diet.Types[i].Serving);s.Attention.Refilled(s,Place.Yemlik);s.Attention.Language.Mark(s,Surrounding.Food); Care(s,f+" eklendi.");
        }
        public static void FillWater(Bird s)
        {if(s.Vitals.Alive&&s.WaterBowl<39.999){s.WaterBowl=40;s.Attention.Refilled(s,Place.Suluk);s.Attention.Language.Mark(s,Surrounding.Water);Care(s,"Su tazelendi.");}}
        public static void Play(Bird s)
        {
            if(!s.Vitals.Alive)return;
            s.Attention.Language.Mark(s,Surrounding.Play);
            s.PlayUntil=s.Time+90;Care(s,"Halka ile oyuna davet edildi.");
        }
        public static void Clean(Bird s) {if(s.Dirt>0){s.Dirt=0;s.Traces.Clear();Care(s,"Tünek temizlendi.");}}
    }
}
