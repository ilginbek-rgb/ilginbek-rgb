using System;
using System.Windows;

namespace Tunek
{
    internal enum ContactSite { None, Body, Head, Beak, LeftWing, RightWing, Tail, Feet }

    // A hit on the last pixel says nothing about the path through empty
    // space before it. Bound the final continuous part of the chord by the
    // two projected poses. Only the renderer can report a contact.
    internal sealed class ContactSweep
    {
        // Edges relative to the cursor, in the same local coordinates at
        // each end. Translation of the bird and motion of the cursor both
        // affect entry time. Only cursor motion supplies stroke length.
        // Slots 1..7 are the ordinary sites. The folded halves occupy
        // their own wing slots. Extra patches can overlap, but each must
        // connect to the interval ending at the measured contact.
        internal const int Nape=(int)ContactSite.Feet+1,LeftBands=Nape+1,RightBands=LeftBands+3,OtherFoot=RightBands+3;
        internal const int Jaw=OtherFoot+1,BodyBands=Jaw+1,Diagonal=BodyBands+3,Count=2*Diagonal;
        internal static Point Oblique(Point p){return new Point(p.X+p.Y,p.Y-p.X);}
        readonly Rect[] prior=new Rect[Count];
        bool ready;
        internal void Clear(){if(ready)Array.Clear(prior,0,prior.Length);ready=false;}

        static bool Covers(ContactSite site,int index){
            if(site==ContactSite.None)return false;
            if(index==Nape)return site==ContactSite.Head;
            if(index>=BodyBands)return site==ContactSite.Body;
            if(index==Jaw)return site==ContactSite.Beak;
            if(index==OtherFoot)return site==ContactSite.Feet;
            if(index>=RightBands)return site==ContactSite.RightWing;
            if(index>=LeftBands)return site==ContactSite.LeftWing;
            return index==(int)site;
        }

        // Run time backwards from the measured hit (0) to the prior
        // frame (1). Intersect the axial and diagonal support planes.
        struct Interval {
            internal double From,To;
            bool Clip(double now,double before){
                if(now>=0&&before>=0)return true;
                if(now<0&&before<0)return false;
                double t=now/(now-before);
                if(now<0)From=Math.Max(From,t);else To=Math.Min(To,t);
                return From<=To;
            }
            internal bool Measure(Rect current,Rect previous,Rect skew,Rect oldSkew){
                From=0;To=1;
                return !current.IsEmpty&&!previous.IsEmpty&&Inside(current,previous)&&
                    (skew.IsEmpty||oldSkew.IsEmpty||Inside(skew,oldSkew));
            }
            bool Inside(Rect current,Rect previous){
                return Clip(-current.Left,-previous.Left)&&Clip(current.Right,previous.Right)&&
                    Clip(-current.Top,-previous.Top)&&Clip(current.Bottom,previous.Bottom);
            }
        }
        readonly Interval[] windows=new Interval[4];

        internal double Observe(Rect[] parts,Point cursor,ContactSite hit){
            // Without projected bounds the caller supplies the stroke itself.
            if(parts==null){Clear();return 1;}
            if(parts.Length!=prior.Length){Clear();return 0;}
            int count=0;
            var skew=Oblique(cursor);
            for(int i=1;i<Diagonal;i++){
                var current=parts[i];var diagonal=parts[i+Diagonal];
                if(!current.IsEmpty)current.Offset(-cursor.X,-cursor.Y);
                if(!diagonal.IsEmpty)diagonal.Offset(-skew.X,-skew.Y);
                if(ready&&Covers(hit,i)&&windows[count].Measure(current,prior[i],diagonal,prior[i+Diagonal]))count++;
                prior[i]=current;prior[i+Diagonal]=diagonal;
            }
            ready=true;
            if(hit==ContactSite.None)return 1;
            // Keep only the connected interval ending at the hit. A wing
            // crossed earlier on the same line may be separated by air.
            double end=0;
            for(int pass=0;pass<count;pass++){
                double last=end;
                for(int j=0;j<count;j++)if(windows[j].From<=end+1e-12)
                    end=Math.Max(end,windows[j].To);
                if(last==end||end==1)break;
            }
            return end;
        }
    }

    // A position sample never represents a button press. Motion and distances
    // are scaled to the bird, so a change of monitor DPI does not change force.
    internal sealed class TouchSense
    {
        internal const double PressureDecay=1.15;
        internal ContactSite Site {get;private set;}
        internal double Travel {get;private set;}
        internal double ContactSpan {get;private set;}
        internal bool Entered {get;private set;}
        readonly ContactSweep sweep=new ContactSweep();
        internal Vector Step {get;private set;}
        internal double Pixel {get;private set;}
        internal double At {get{return last;}}
        Point previous;
        internal Point PreviousPoint {get{return previous;}}
        double last=Double.NegativeInfinity,previousGap,previousSize;
        internal bool ScaleChanged {get;private set;}
        double nearby;
        // A prediction can attenuate one region. Keep the other pressure
        // traces available until after that comparison. All decay together.
        readonly double[] pressure=new double[(int)ContactSite.Feet+1];
        readonly CursorPass pass=new CursorPass();
        double lastMotion=Double.NegativeInfinity;
        bool loaded;
        readonly double[] adaptation=new double[(int)ContactSite.Feet+1];
        readonly double[] lastStimulus=new double[(int)ContactSite.Feet+1];
        internal int Activity {get;private set;}
        int strongestRegion; // slot zero is ContactSite.None and stays silent
        internal int Strongest {get{return strongestRegion-1;}}

        internal void Clear(){
            Site=ContactSite.None;previous=new Point();last=Double.NegativeInfinity;
            Step=new Vector();Pixel=previousSize=0;ScaleChanged=false;
            pass.Clear();lastMotion=Double.NegativeInfinity;loaded=false;
            sweep.Clear();ContactSpan=0;Entered=false;
            Array.Clear(lastStimulus,0,lastStimulus.Length);
            nearby=previousGap=Travel=0;Activity=strongestRegion=0;
            Array.Clear(pressure,0,pressure.Length);
            Array.Clear(adaptation,0,adaptation.Length);
        }
        static double Trace(double value,double age,double duration){
            return age<0||age>12?0:value*Math.Exp(-age/duration);
        }
        internal double Pressure(double now){return Trace(pressure[strongestRegion],now-last,PressureDecay);}
        internal double Pressure(ContactSite site,double now){
            double value=pressure[(int)site];
            return value==0||now==last?value:Trace(value,now-last,PressureDecay);
        }
        internal int Dominant(double now){
            return Pressure(now)>Trace(nearby,now-last,.65)?Strongest:SensoryCircuit.Approach;
        }
        internal double Salience(double now,int predicted=-1,double familiarity=0){
            double approach=Trace(nearby,now-last,.65);
            double peak=pressure[strongestRegion];
            if(familiarity>0){
                double gain=1-.55*familiarity;
                if(predicted==SensoryCircuit.Approach)approach*=gain;
                else if(predicted>=0&&predicted==Strongest){
                    peak*=gain;
                    for(int i=1;i<pressure.Length;i++)
                        if(i!=strongestRegion)peak=Math.Max(peak,pressure[i]);
                }
            }
            return Math.Max(Trace(peak,now-last,PressureDecay),approach);
        }
        internal void Sample(Point point,double size,double gap,ContactSite site,double now,double? originGap=null,
            Rect[] parts=null,Point local=default(Point)){
            if(now==last)return;
            if(!(size>=1)||Double.IsInfinity(size)||now<last){Clear();return;}
            double dt=now-last;
            if(dt>SensoryTrace.MaxGap){
                Clear();last=now;previous=point;previousGap=gap;previousSize=size;Site=site;
                sweep.Observe(parts,local,site);
                return;
            }
            ScaleChanged=Math.Abs(size-previousSize)>1e-8*Math.Max(size,previousSize);
            previousSize=size;
            // Both endpoints must share a calibration to measure a stroke.
            // Already measured pressure continues to decay across this gap.
            if(ScaleChanged){pass.Clear();lastMotion=Double.NegativeInfinity;}
            var delta=ScaleChanged?new Vector():point-previous;
            Step=delta/size;
            // GetCursorInfo reports integer screen pixels. A subpixel sample
            // does not have that rounding uncertainty.
            Pixel=delta.X==Math.Round(delta.X)&&delta.Y==Math.Round(delta.Y)?1/size:0;
            double travel=delta.Length/size;
            Travel=travel;
            ContactSpan=sweep.Observe(parts,local,site);
            Entered=parts!=null&&site!=ContactSite.None&&(Site!=site||ContactSpan<1);
            if(ContactSpan<1&&ContactSpan*dt<=SensoryTrace.TimeTolerance)ContactSpan=0;
            nearby=Trace(nearby,dt,.65);
            double decay=Math.Exp(-dt/PressureDecay);
            for(int i=1;i<pressure.Length;i++)pressure[i]*=decay;
            Activity=0;
            if(site!=Site)loaded=false;
            // The new segment belongs to the surface at its endpoint.
            // CursorPass uses this region to delimit the measured chord.
            Site=site;
            bool continuing=now-lastMotion<=SensoryTrace.MaxGap&&pass.Fits(this,now);
            double distance=0;
            if(travel>0){
                if(!continuing)pass.Clear();
                distance=pass.Add(this,now,dt,ContactSpan);
                lastMotion=now;
            }else if(continuing){
                pass.Hold(this,now);
            }else if(pass.Length>0){
                // A later jump can land right on the extrapolated path.
                // A genuine pause in between already ended that pass.
                pass.Clear();lastMotion=Double.NegativeInfinity;
            }
            double startGap=originGap.GetValueOrDefault(previousGap);
            if(travel>0&&gap>=0&&gap<.8&&site==ContactSite.None&&
                previousGap<Double.PositiveInfinity&&startGap<Double.PositiveInfinity){
                // A one-pixel advance can span several redraws. Apply the
                // measured speed only to closure also explained by the cursor
                // against the current pose. A moving wing can close the rest.
                double inward=Life.Unit((Math.Min(previousGap,startGap)-gap)/travel);
                double approach=.36*(1-gap/.8)*Life.Unit(inward*pass.Speed/1.8);
                nearby=Math.Max(nearby,approach);
                if(approach>.035)Activity=1<<SensoryCircuit.Approach;
            }
            if(site!=ContactSite.None&&travel>0){
                int region=(int)site;
                // A repeated pixel is not evidence of rest while a later
                // sample still fits the same continuous motion.
                if(!continuing||!loaded)
                    adaptation[region]*=Math.Exp(-Math.Max(0,last-lastStimulus[region])/.45);
                double gain=site==ContactSite.Beak?1:site==ContactSite.Head?.86:.72;
                double onset=loaded?0:.48;
                // Pressure holds a peak even after the speed estimate improves.
                // Split an unresolved pixel between rest and measured travel.
                double brushing=pass.Unresolved?.5*pass.Rate:pass.Rate;
                double stimulus=gain*(onset+(1-onset)*brushing)*(1-.65*adaptation[region]);
                if(stimulus>=pressure[strongestRegion])strongestRegion=region;
                pressure[region]=Math.Max(pressure[region],stimulus);
                Activity=1<<(region-1);
                adaptation[region]=1-(1-adaptation[region])*Math.Exp(-distance/.8);
                lastStimulus[region]=now;loaded=true;
                // The receptor measured the full incoming velocity. Only
                // travel within the envelope is eligible for learning.
                if(ContactSpan<1){Step*=ContactSpan;Travel=Step.Length;}
            }
            previous=point;previousGap=gap;last=now;
        }
    }
}
