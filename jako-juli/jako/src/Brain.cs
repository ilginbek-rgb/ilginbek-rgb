using System;
using System.Linq;

namespace Tunek
{
    public enum Intent { Eat, Drink, Rest, Sleep, Look, Preen, Play, Meet, Call, Imitate }

    public sealed class Brain
    {
        const int D=8,N=10;
        static readonly string[] MotorNames={"yeme","içme","dinlenme","uyku","bakınma","tüy bakımı",
            "oyun","sosyal yönelme","çağrı","ses taklidi"};
        public double[] Effects=new double[N*D], ContextWeights=new double[N*D], Before=new double[D], Recurrent=new double[D];
        public LanguageMemory Language=new LanguageMemory();
        public VisualLearning Vision=new VisualLearning();
        public PeerMemory Peers=new PeerMemory();
        public PerchHabit Perching=new PerchHabit();
        public TravelLearning Travel=new TravelLearning();
        public DriveCircuit Signals=new DriveCircuit();
        public SensoryCircuit Senses=new SensoryCircuit();
        public FeatherSense Feathers=new FeatherSense();
        public SleepCircuit Sleep=new SleepCircuit();
        public int[] Experience=new int[N];
        public double[] BoutSeconds=new double[N];
        public Intent Intention=Intent.Look;
        public bool Acting;
        public double LastChoice;
        public string Reason="Yeni çevresini tanıyor.";
        public WakingCircuit Waking=new WakingCircuit();
        static double[] Drives(Bird s)
        {
            return new[]{s.Hunger,s.Thirst,s.Fatigue,s.SleepNeed,s.Social,Life.Unit(s.Stress+.32*(1-s.Stress)*s.Mind.Feathers.Sensation),s.ExploreNeed,
                (s.Sounds.Any(a=>a.Ready(s.Time))||s.Mind.Language.Ready(s))?Life.Unit(.24+(s.Time-s.LastPractice)/1400):0};
        }
        bool Possible(Bird s,int i)
        {
            switch((Intent)i){
                case Intent.Sleep:return false; // The sleep circuit owns this state.
                case Intent.Eat:return s.Bowl.Sum()>.01&&s.Crop.Sum()<5;
                case Intent.Drink:return s.GutWater<3.6&&(s.WaterBowl>.01&&s.Room.LandingAvailable(Place.Suluk)||
                    s.Room.WaterGrip(s,DateTime.UtcNow).HasValue);
                case Intent.Meet:return s.HasCompanion||s.PersonSeen;
                case Intent.Imitate:return (s.Sounds.Any(a=>a.Ready(s.Time))||s.Mind.Language.Ready(s))&&s.Time-s.LastPractice>=60;
                default:return true;
            }
        }
        internal static Place MeetingPlace(Bird bird,Place from){
            if(bird.Attention.SocialFocus.Peer(bird)){
                if(bird.Room.Abroad&&!bird.Room.PeerOnHome(DateTime.UtcNow))return from;
                return bird.Attention.Flock.NearestPerch??from;
            }
            return bird.VisiblePerson!=null?Place.Bulusma:from;
        }
        internal bool ApproachFromHere(Bird bird,Place goal){
            var flock=bird.Attention.Flock;
            double travel=bird.Room.ExpectedTravel(bird,goal);
            if(travel<=0)return false;
            var pool=MotorPool.Alternatives(bird,2);
            pool.Project(1,flock.ApproachValue);
            pool.Project(1,bird.Social*flock.Familiarity);
            pool.Project(1,travel/(travel+8)*(bird.Fatigue+bird.Stress),-1);
            pool.Project(0,flock.Interest);
            return pool.Recruit(bird)==1;
        }
        internal void SampleBody(Bird s,double[] measurements=null)
        {
            if(s.Action==Act.Uyuyor){Signals.Rest();return;}
            var input=measurements??Drives(s);
            double pressure=s.Attention.Touch.Pressure(s.ObservationTime);
            Signals.Observe(input,s.Time,s.Traits.LearningRate);
            // Reuse the existing body readout without training the stress
            // pathway on an external stimulus or its passive disappearance.
            double modulation=s.Attention.BodySense.Activation(s.ObservationTime);
            double tone=s.Attention.BodySense.Tone(s.ObservationTime);
            double gain=1+.24*modulation-.18*tone;
            Signals.SensoryInput(5,.32*(1-input[5])*Life.Unit(pressure*gain));
        }
        public Intent Decide(Bird s)
        {
            s.Attention.SocialFocus.Sample(s);
            var d=Drives(s);
            SampleBody(s,d);
            var receptors=(double[])d.Clone();
            var forecast=new double[D];
            for(int k=0;k<D;k++)forecast[k]=Signals.ExpectedChange(k);
            // A recent movement of the ring excites the common exploration
            // receptor. Its axons reach both orienting and manipulation.
            if(s.PlayUntil>=90){
                double age=Math.Max(0,s.Time-(s.PlayUntil-90));
                receptors[6]+=(1-receptors[6])*Math.Exp(-age/16);
            }
            var pool=Waking.Motors;
            pool.Open(s.Time);
            var sequence=s.Attention.Sequence;
            sequence.Prepare(s.ObservationTime,s.Attention.Salience(s.ObservationTime));
            for(int i=0;i<N;i++){
                if(!Possible(s,i))continue;
                pool.Enable(i);
                Waking.BodyInput(this,i,receptors,forecast);
                pool.Project(i,sequence.Value(Senses,i));
                pool.Project(i,Feathers.ExpectedRelief(i));
                if(i!=(int)Intent.Eat&&i!=(int)Intent.Drink){
                    // Visceral afferents also recruit inhibitory interneurons
                    // on competing, non-ingestive motor populations.
                    pool.Project(i,Math.Pow(d[0],4),-1);
                    pool.Project(i,Math.Pow(d[1],4),-1);
                }
            }
            pool.Project((int)Intent.Eat,s.ReserveSurplus,-1);
            pool.Project((int)Intent.Eat,s.Crop.Sum()/5,-1);
            pool.Project((int)Intent.Drink,s.GutWater/3.6,-1);
            pool.Project((int)Intent.Look,s.Attention.Language.VisualInterest(s));
            pool.Project((int)Intent.Look,s.Attention.Alert(s.Time));
            pool.Project((int)Intent.Look,s.Attention.Search(s,s.Time));
            pool.Project((int)Intent.Imitate,Language.Opportunity(s));
            if(s.Attention.SocialFocus.Peer(s)){
                var flock=s.Attention.Flock;
                pool.Project((int)Intent.Meet,s.Curiosity*(1-flock.Familiarity));
                pool.Project((int)Intent.Meet,flock.Interest);
                pool.Project((int)Intent.Meet,flock.ApproachValue);
                double travel=s.Room.ExpectedTravel(s,MeetingPlace(s,s.Station));
                pool.Project((int)Intent.Meet,travel/(travel+8),-(s.Fatigue+s.Stress));
                pool.Project((int)Intent.Call,flock.CallValue);
            }else if(s.PersonSeen){
                pool.Project((int)Intent.Meet,s.PersonTrust*s.Social);
                if(s.VisiblePerson!=null)pool.Project((int)Intent.Call,s.VisiblePerson.ResponseBias());
                if(s.Time<s.ReturnUntil)pool.Project((int)Intent.Call,s.PersonTrust);
            }
            int fired=pool.Recruit(s);
            if(fired<0){Acting=false;Reason="Bu örnekte motor nöronu ateşlemedi.";return Intention;}
            Intent choice=(Intent)fired;
            Intention=choice;Before=d;Acting=true;LastChoice=s.Time;Feathers.Begin();
            sequence.Selected((int)choice,s.ObservationTime,s,d);
            for(int k=0;k<D;k++)Recurrent[k]=.8*Recurrent[k]+.2*d[k];
            Reason="Ateşlenen motor yolu · "+MotorNames[fired];
            return choice;
        }
        public void Learn(Bird s)
        {
            if(!Acting)return;
            var after=Drives(s);int i=(int)Intention;Experience[i]++;
            Feathers.Learn(i);
            double duration=s.Time-LastChoice;
            if(duration>=1&&duration<=1100)BoutSeconds[i]=BoutSeconds[i]<=0?duration:BoutSeconds[i]+.16*(duration-BoutSeconds[i]);
            double rate=.09*s.Traits.LearningRate/Math.Sqrt(1+Experience[i]*.008),error=0,relief=0;
            for(int k=0;k<D;k++){
                int j=i*D+k;double change=Before[k]-after[k];
                // An EWMA of sensorimotor effects and a contextual reward-prediction error.
                double residual=change-Effects[j];
                // Experienced relief and prediction error can have opposite signs.
                // Exclude the practice clock and exploration timer from bodily load.
                if(k<6)relief+=change*(Before[k]+after[k]);
                error+=Before[k]*residual;
                Effects[j]=Math.Max(-.3,Math.Min(.4,Effects[j]+rate*residual));
            }
            s.Attention.Sequence.Outcome(Senses,i,s.ObservationTime,error,s.Traits.LearningRate,relief,s,
                OpposedLoad.Measure(Before,after));
            for(int k=0;k<D;k++){
                int j=i*D+k;
                ContextWeights[j]=Math.Max(-.18,Math.Min(.18,ContextWeights[j]*.998+.012*error*Before[k]));
            }
            if(Intention==Intent.Meet)s.Boldness=Life.Unit(s.Boldness+.002*(Before[5]-after[5]));
            Acting=false;
        }
        public bool Valid(){return Waking!=null&&Waking.Valid()&&Sleep!=null&&Sleep.Valid()&&Feathers!=null&&Feathers.Valid()&&Signals!=null&&Signals.Valid()&&Senses!=null&&Senses.Valid()&&Effects.Length==N*D&&ContextWeights.Length==N*D&&Before.Length==D&&Recurrent.Length==D&&Experience.Length==N&&BoutSeconds!=null&&BoutSeconds.Length==N&&BoutSeconds.All(x=>x>=0&&x<=1100)&&
            Effects.Concat(ContextWeights).Concat(Before).Concat(Recurrent).All(x=>!Double.IsNaN(x)&&Math.Abs(x)<=2);}
    }
}
