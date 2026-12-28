using System;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // Error evidence is local to one pad of the leading foot. The pressure
    // patterns themselves already belong to this foot and are not duplicated.
    public sealed class PressureTransfer
    {
        public class PadComparison : PairedForecastScore
        {
            internal const double ErrorFloor=.0001;
            [XmlAttribute] public double Loss;
            internal double Weight(){
                if(Checks<5)return 0;
                double gain=OutcomeCalibration.PairedAdvantage(Checks,WeightSquares,Advantage,GapSecond);
                return gain>0?gain/(gain+Loss+ErrorFloor*Checks):0;
            }
            internal void Compare(double other,double local){
                Record(other-local);
                Loss=.95*Loss+local;
            }
            internal bool Valid(long total){
                return Checks>=1&&ValidScore(Math.Min(20,total))&&WeightSquares<=Checks*Checks+1e-10&&
                    Math.Abs(WeightSquares-Checks*(2-.05*Checks)/1.95)<1e-9&&
                    GapSecond<=Checks&&Loss>=0&&Loss<=Checks&&
                    Advantage+Loss>=-1e-9&&Advantage+Loss<=Checks+1e-9;
            }
        }
        public sealed class Score : PadComparison
        {
            public PadComparison Context;
        }
        public Score[] Pads=new Score[GripMemory.Pads];
        internal bool Valid(long closures){
            if(closures<3||Pads==null||Pads.Length!=GripMemory.Pads)return false;
            // All three sensors of a digit see exactly the same completed trials.
            for(int i=0;i<Pads.Length;i++){
                var first=Pads[i-i%3];var score=Pads[i];
                if((first==null)!=(score==null)||score!=null&&
                    (first.Checks!=score.Checks||!score.Valid(closures-2)))return false;
                if(score==null)continue;
                var context=score.Context;
                if((first.Context==null)!=(context==null)||context!=null&&
                    (first.Context.Checks!=context.Checks||context.Checks>score.Checks+1e-10||
                    !context.Valid(closures-2)))return false;
            }
            return Pads.Any(p=>p!=null);
        }
    }

    // A neighbouring digit can be over an edge while this digit still has
    // familiar support. Keep the digit-only fit and separately test whether
    // the distribution across the foot resolves ambiguous local pressures.
    internal sealed class DigitTrial
    {
        const double Range=.024*.024,Ridge=.0015*.0015,Scale=.005*.005;
        readonly double[] local=new double[GripMemory.Pads],whole=new double[GripMemory.Pads];
        readonly double[] conditioned=new double[GripMemory.Pads],ordinary=new double[GripMemory.Pads];
        LandingPressure source;
        int ready,contexts;
        internal void Clear(){source=null;ready=contexts=0;}

        static double Weight(LandingPressure.Pattern pattern,double[] cue,int digit,bool context,out double x,out double y){
            x=pattern.Cue[digit]-cue[digit];
            y=.35*(pattern.Cue[digit+4]-cue[digit+4]);
            double distance=x*x+y*y;
            if(distance>=Range)return 0;
            double near=(1-distance/Range)/(1+distance/Scale);
            double weight=near*near*Math.Min(8,pattern.Samples);
            if(!context)return weight;
            // Compare each digit relative to this one. A common shift of
            // all four pressures must not count twice as new information.
            double sum=0;
            for(int d=0;d<4;d++){
                double dx=pattern.Cue[d]-cue[d]-x;
                double dy=.35*(pattern.Cue[d+4]-cue[d+4])-y;
                sum+=dx*dx+dy*dy;
            }
            return weight/(1+sum/(4*Scale));
        }

        static double Ramp(double x){
            x=Life.Unit(x);
            return x*x*(3-2*x);
        }
        double Interpolate(double[] cue,int digit,bool context,double[] output,out bool comparable){
            comparable=false;
            int offset=3*digit;
            double mass=0,u=0,v=0,xx=0,xy=0,yy=0;
            Array.Clear(output,offset,3);
            foreach(var pattern in source.Patterns){
                double x,y,w=Weight(pattern,cue,digit,context,out x,out y);
                if(w==0)continue;
                mass+=w;u+=w*x;v+=w*y;xx+=w*x*x;xy+=w*x*y;yy+=w*y*y;
            }
            const double minimum=.02;
            if(mass<=0)return 0;
            // Local linear fit in pressure and change per unit of flexion.
            // Solve the same regularized 2 by 2 system for all three pads.
            u/=mass;v/=mass;
            xx=xx/mass-u*u+Ridge;xy=xy/mass-u*v;yy=yy/mass-v*v+Ridge;
            double det=xx*yy-xy*xy;
            if(!(det>0))return 0;
            double a=(yy*u-xy*v)/det,b=(xx*v-xy*u)/det;
            double leverage=a*u+b*v;
            if(leverage>=16)return 0;
            // Keep the original region for scoring. Outside that region
            // attenuate earlier support over one regularized deviation
            // and taper to zero as the available kernel mass disappears.
            comparable=mass>=minimum&&leverage<=9;
            // A vanishingly weak sample must not suddenly expand the
            // admissible pressure range. Renormalize the positive part
            // of the local fit so each pad stays inside its measured range.
            double positive=0;
            foreach(var pattern in source.Patterns){
                double x,y,w=Weight(pattern,cue,digit,context,out x,out y);
                if(w==0)continue;
                double coefficient=w*(1-a*(x-u)-b*(y-v));
                if(coefficient<=0)continue;
                positive+=coefficient;
                for(int j=0;j<3;j++)output[offset+j]+=coefficient*pattern.FirstGrip[offset+j];
            }
            if(!(positive>0))return 0;
            for(int j=0;j<3;j++)output[offset+j]=Life.Unit(output[offset+j]/positive);
            return Ramp(mass/minimum)*Ramp((16-leverage)/(16-9));
        }

        bool DistinctFit(int digit){
            for(int i=3*digit;i<3*digit+3;i++)
                if(Math.Abs(conditioned[i]-local[i])>1e-10)return true;
            return false;
        }

        internal void Begin(LandingPressure prior,double[] cue,double[] estimate){
            Clear();
            if(prior.Patterns.Count<2)return;
            source=prior;
            for(int d=0;d<4;d++){
                bool localTest,contextTest;
                double localSupport=Interpolate(cue,d,false,local,out localTest);
                if(localSupport<=0)continue;
                if(localTest)ready|=1<<d;
                double contextSupport=Math.Min(localSupport,Interpolate(cue,d,true,conditioned,out contextTest));
                bool supported=contextSupport>0&&DistinctFit(d);
                if(supported&&localTest&&contextTest)contexts|=1<<d;
                for(int i=d*3;i<d*3+3;i++){
                    whole[i]=estimate[i];
                    var score=prior.Transfer==null?null:prior.Transfer.Pads[i];
                    if(score!=null)estimate[i]+=localSupport*score.Weight()*(local[i]-estimate[i]);
                    // Freeze the actual alternative before seeing the full grip.
                    ordinary[i]=estimate[i];
                    if(supported){
                        // One pad may distinguish the two fits while its
                        // neighbour cannot. Fade that neighbour's correction
                        // and credit together over one absolute error floor.
                        double extra=Math.Abs(conditioned[i]-local[i])/PressureTransfer.PadComparison.ErrorFloor;
                        if(extra<1)conditioned[i]=ordinary[i]+Ramp(extra)*(conditioned[i]-ordinary[i]);
                        if(score!=null&&score.Context!=null)
                            estimate[i]+=contextSupport*score.Context.Weight()*(conditioned[i]-ordinary[i]);
                    }
                }
            }
        }
        internal void Finish(LandingPressure target,double[] average,double[] result){
            if(ready==0||target!=source)return;
            if(target.Transfer==null)target.Transfer=new PressureTransfer();
            for(int i=0;i<local.Length;i++){
                if((ready&(1<<(i/3)))==0)continue;
                var pads=target.Transfer.Pads;
                if(pads[i]==null)pads[i]=new PressureTransfer.Score();
                double other=Math.Min(Math.Abs(whole[i]-result[i]),Math.Abs(average[i]-result[i]));
                pads[i].Compare(other,Math.Abs(local[i]-result[i]));
                if((contexts&(1<<(i/3)))==0)continue;
                if(pads[i].Context==null)pads[i].Context=new PressureTransfer.PadComparison();
                pads[i].Context.Compare(Math.Abs(ordinary[i]-result[i]),Math.Abs(conditioned[i]-result[i]));
            }
            Clear();
        }
    }
}
