using System;
using System.Linq;

namespace Tunek
{
    // Paired cutaneous inputs and primary follicles. All clocks run in simulated seconds.
    public sealed class FeatherSense
    {
        public const int Primaries=10;
        public double[] Length=Enumerable.Repeat(1.0,2*Primaries).ToArray();
        public double[] Wear=new double[2*Primaries];
        public double[] Displacement=new double[2], Afferent=new double[2], Relief=new double[10];
        // Filtered receptor activity persists. A pair of poses cannot span a restart.
        public double[] Pressure=new double[2],Slip=new double[2];
        public FeatherPrediction[] TouchPrediction={new FeatherPrediction(),new FeatherPrediction()};
        internal readonly FeatherContact Contact=new FeatherContact();
        internal const int CareSeconds=22;
        const double SensoryRate=.15;
        public double[] SensoryStep=new double[2],HeldInput=new double[2],ExpectedAfferent=new double[2];
        public bool Forecasting;
        public double Before, FlightLoad;
        public double TotalBefore=-1;
        public int Replacements, ContactSide;
        public FeatherSense()
        {
            for(int i=0;i<Primaries;i++){
                Wear[i]=.93-.084*i;
                Wear[i+Primaries]=Wear[i]-.006;
            }
        }
        public double Sensation {get{return Math.Max(Afferent[0],Afferent[1]);}}
        internal double ExpectedRelief(int action){return 3*Sensation*Relief[action];}
        internal void Begin(){
            Before=Sensation;TotalBefore=Afferent[0]+Afferent[1];Forecasting=Before>=.015;
            for(int wing=0;wing<2;wing++){
                ExpectedAfferent[wing]=Afferent[wing];
                // Invert the sensory filter's last step using only its two observed readings.
                // Forecast the residual settling in the absence of further motor input.
                HeldInput[wing]=Life.Unit(Afferent[wing]+(1-SensoryRate)/SensoryRate*SensoryStep[wing]);
            }
        }
        internal void Learn(int action)
        {
            if(Before<.015)return;
            // Preserve a unilateral signal's scale. Equal initial loads contribute equally.
            // An action already in progress in an older save has only the peak baseline.
            double expected=Forecasting?ExpectedAfferent[0]+ExpectedAfferent[1]:TotalBefore;
            double change=TotalBefore<0?Before-Sensation:
                Math.Max(-1,Math.Min(1,Before*(expected-(Afferent[0]+Afferent[1]))/TotalBefore));
            Relief[action]+=.20*Math.Min(1,4*Before)*(change-Relief[action]);
            Before=0;TotalBefore=-1;Forecasting=false;
        }
        internal void Orient()
        {
            if(Math.Abs(Afferent[0]-Afferent[1])>.008)ContactSide=Afferent[1]>Afferent[0]?1:0;
        }
        internal static double Stroke(double elapsed)
        {
            return Life.Unit(elapsed/2)*(.62+.38*Math.Cos(elapsed*2.7));
        }
        internal static double BrushTurn(double stroke){return 101+31*stroke;}
        internal static double BrushTilt(double stroke){return 14+12.5*stroke;}
        internal void Tick(Bird b)
        {
            bool flying=b.Action==Act.Ucuyor;
            if(flying)FlightLoad++;
            int changedWings=0;
            if(b.Time%3600==0){
                changedWings=GrowHour(b.Molt,FlightLoad);FlightLoad=0;
            }
            bool measured=Contact.CompleteInterval()&&!flying;
            for(int wing=0;wing<2;wing++){
                var touch=Contact.Take(wing);
                if(!Contact.Tracking&&b.Action==Act.Taranıyor&&wing==ContactSide)
                    touch=FeatherContact.Estimate(b.Elapsed);
                Pressure[wing]+=.36*(Life.Unit(touch.Load)-Pressure[wing]);
                Slip[wing]=1-Math.Exp(-touch.Travel/.05);
                double strain=Displacement[wing],priorStrain=strain,priorSignal=Afferent[wing];
                strain+=flying?.0023*(1-strain):.000001*(.055-strain);
                // Only tangential motion under load can straighten a displaced vane.
                if(touch.Travel>0)strain*=Math.Exp(-3.2*touch.Travel);
                Displacement[wing]=Life.Unit(strain);
                SensoryStep[wing]=SensoryRate*(Displacement[wing]-Afferent[wing]);
                Afferent[wing]+=SensoryStep[wing];
                // A follicle change can confound the outcome on its own wing.
                // The opposite tract still has its independently measured signal.
                bool clear=measured&&(changedWings&(1<<wing))==0;
                TouchPrediction[wing].Observe(clear,touch,priorStrain,priorSignal,Afferent[wing],SensoryRate);
                if(Forecasting)ExpectedAfferent[wing]+=SensoryRate*(HeldInput[wing]-ExpectedAfferent[wing]);
            }
        }
        internal int GrowHour(double molt,double flightSeconds)
        {
            int changedWings=0;
            for(int wing=0;wing<2;wing++){
                int begin=wing*Primaries,oldest=begin;
                double precedingStrain=Displacement[wing];
                bool open=true;
                for(int j=begin;j<begin+Primaries;j++){
                    if(Length[j]<1){
                        Length[j]=Math.Min(1,Length[j]+1.0/(24*45));
                        Displacement[wing]=Life.Unit(Displacement[wing]+.005*(1-Length[j]));
                    }else{
                        Wear[j]=Math.Min(1,Wear[j]+(1+.40*molt+.20*flightSeconds/3600)/(24*365.25));
                    }
                    if(Length[j]<.70)open=false;
                    if(Wear[j]>Wear[oldest])oldest=j;
                }
                if(open&&Wear[oldest]>=1){
                    Length[oldest]=0;Wear[oldest]=0;Replacements++;
                    Displacement[wing]=Life.Unit(Displacement[wing]+.08);
                }
                // A growing or newly shed follicle also signals during quiet observation.
                // Its measured input reaches both paths, including when it follows a choice.
                if(Forecasting)HeldInput[wing]=Life.Unit(HeldInput[wing]+(Displacement[wing]-precedingStrain));
                if(Displacement[wing]!=precedingStrain)changedWings|=1<<wing;
            }
            return changedWings;
        }
        static bool UnitArray(double[] a,int n){return a!=null&&a.Length==n&&a.All(x=>x>=0&&x<=1);}
        public bool Valid()
        {
            return UnitArray(Length,20)&&UnitArray(Wear,20)&&UnitArray(Displacement,2)&&UnitArray(Afferent,2)&&
                SensoryStep!=null&&SensoryStep.Length==2&&SensoryStep.All(x=>Math.Abs(x)<=SensoryRate+1e-12)&&
                UnitArray(HeldInput,2)&&UnitArray(ExpectedAfferent,2)&&UnitArray(Pressure,2)&&UnitArray(Slip,2)&&
                TouchPrediction!=null&&TouchPrediction.Length==2&&TouchPrediction.All(x=>x!=null&&x.Valid())&&
                Relief!=null&&Relief.Length==10&&Relief.All(x=>Math.Abs(x)<=1)&&Before>=0&&Before<=1&&
                (TotalBefore==-1||TotalBefore>=Before&&TotalBefore<=2*Before)&&
                FlightLoad>=0&&FlightLoad<=3600&&Replacements>=0&&(ContactSide==0||ContactSide==1);
        }
    }
}
