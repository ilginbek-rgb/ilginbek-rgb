using System;

namespace Tunek
{
    // Proprioception is sampled from the finished pose, after the neck
    // dynamics and the measured local or remote support have been applied.
    // No contact, position or prediction is carried to a different perch.
    internal sealed class PosturalSense
    {
        const double EffortSeconds=45;
        sealed class Sole
        {
            internal readonly double[] Pads=new double[GripMemory.Pads];
            readonly double[] predicted=new double[GripMemory.Pads];
            internal double Strength,Effort;
            double previousLoad;
            internal bool Known,Measured,Held;
            internal void Clear(){Known=Measured=Held=false;Strength=Effort=previousLoad=0;}

            static double Support(double[] pads){
                // Opposing toes must both carry pressure. The harmonic
                // mean penalises concentrating a grip on a single digit.
                double inverse=0;
                for(int digit=0;digit<4;digit++){
                    int k=3*digit;
                    double contact=pads[k]+pads[k+1]+pads[k+2];
                    if(contact<=1e-8)return 0;
                    inverse+=1/contact;
                }
                return 4/inverse;
            }
            // Eight point Gauss-Legendre on [0,1]. Only the settling part
            // of a measured compression departs from a linear load ramp.
            static readonly double[] nodes={.0198550717512319,.101666761293187,.237233795041836,.408282678752175};
            static readonly double[] weights={.0506142681451881,.111190517226687,.156853322938944,.181341891689181};
            static double ElasticWork(double h,double k,double start,double slope,double change){
                if(change==0||k<=0)return 0;
                double sum=0,amplitude=change/(1-Math.Exp(-k));
                for(int i=0;i<nodes.Length;i++)for(int j=0;j<2;j++){
                    double u=j==0?nodes[i]:1-nodes[i];
                    double extra=amplitude*(1-Math.Exp(-k*u));
                    sum+=weights[i]*Math.Exp(-h*(1-u))*extra*(2*(start+u*slope)+extra);
                }
                return h*sum;
            }
            internal void Read(FootPose foot,double[] signals,int offset,double dt,double transfer,double rate){
                Measured=foot.Load>=.015&&foot.Lift==0&&foot.Grip>=.999;
                if(Measured){
                    for(int i=0;i<Pads.Length;i++)Pads[i]=Life.Unit(signals[offset+i]/foot.Load);
                    Strength=Support(Pads);Known=true;Held=false;
                }
                // The load at the end of a frame did not act for its entire
                // duration. Integrate the square of a linear change between
                // consecutive support-normalised loads under the same decay.
                double scale=Math.Sqrt(.2+Strength),load=foot.Load/scale;
                if(dt>0){
                    // An impact first measured at this endpoint adds no
                    // work before it. Keep the independent muscle ramp.
                    double change=transfer/scale;
                    double h=dt/EffortSeconds,d=load-previousLoad-change;
                    // Moments of h exp(-h(1-u)) on [0,1]. Current limits h
                    // to less than .0028. Series avoid cancellation at 0.
                    double w2=h*(1.0/3-h*(1.0/12-h*(1.0/60-h*(1.0/360-h/2520))));
                    double w1=.5*h*(1-w2),w0=h*(1-w1);
                    Effort+=w0*(previousLoad*previousLoad-Effort)+d*(2*previousLoad*w1+d*w2);
                    if(rate>0)Effort+=ElasticWork(h,rate*dt,previousLoad,d,change);
                }
                previousLoad=load;
            }
            internal void Unloaded(GripMemory memory,Sole bearing){
                // Retain the last independent measurement. When a familiar
                // opposing grip predicts this foot, blend that expectation
                // once, never feeding it back as a new measured contact.
                if(!Known||Measured||Held||!bearing.Measured)return;
                Held=true;
                bool linked;
                if(memory.Forecast(bearing.Pads,predicted,out linked)&&linked)
                    Strength+=.35*(Support(predicted)-Strength);
            }
        }

        readonly Sole left=new Sole(),right=new Sole();
        double last=double.NegativeInfinity,x,radius,incline,leftRoom,rightRoom;
        double quietSince=double.NegativeInfinity,lastQuiet,savedLeft,savedRight;
        bool remote;
        internal double Load,Neck,Slope;
        internal bool Bilateral {get{return left.Known&&right.Known&&(left.Measured||right.Measured);}}
        internal double Left {get{return left.Strength;}}
        internal double Right {get{return right.Strength;}}
        internal double Fatigue {get{return right.Effort-left.Effort;}}
        internal void Clear(){
            left.Clear();right.Clear();last=double.NegativeInfinity;Load=Neck=Slope=0;
            quietSince=double.NegativeInfinity;
        }
        bool SameGrip(Bird b,BirdMotion m,double now,double at){
            return now>=at&&now-at<=.125+SensoryTrace.TimeTolerance&&!b.Moving&&
                !b.Room.Travelling&&!remote&&!b.Room.Abroad&&Math.Abs(m.X-x)<FootPose.TipPad&&
                b.Room.HasFootReference(m)&&(m.Feet[0].Load>0||m.Feet[1].Load>0);
        }
        // A single unconfirmed wing projection invalidates current pressure,
        // not the effort already spent at this grip. Save only the slow
        // integrals. No toe sample, prediction or new work spans the gap.
        internal void Obscured(Bird b,BirdMotion m,double now){
            if(double.IsNegativeInfinity(quietSince)){
                if(!SameGrip(b,m,now,last)){Clear();return;}
                savedLeft=left.Effort;savedRight=right.Effort;
                double start=last;
                Clear();quietSince=start;
            }else if(!SameGrip(b,m,now,lastQuiet)||now-quietSince>3){Clear();return;}
            lastQuiet=now;
        }
        internal bool Current(Bird b,BirdMotion m,double now){
            return now>=last&&now-last<=.125+SensoryTrace.TimeTolerance&&remote==b.Room.Abroad&&
                Math.Abs(m.X-x)<FootPose.TipPad&&b.Room.HasFootReference(m)&&
                (!remote||Math.Abs(m.Feet[0].RemoteRadius-radius)<FootPose.TipPad&&
                    Math.Abs(m.Feet[0].RemoteSlope-incline)*FlightPath.FootOffset<FootPose.TipPad&&
                    Math.Abs(Edge(m.Feet[0])-leftRoom)<FootPose.TipPad&&
                    Math.Abs(Edge(m.Feet[1])-rightRoom)<FootPose.TipPad);
        }
        static double Edge(FootPose f){
            double gap=f.RightSide?f.RemoteRight-f.X:f.X-f.RemoteLeft;
            return Math.Min(FootPose.DigitSpan+FootPose.DigitRadius,gap);
        }
        internal void Observe(Bird b,BirdMotion m,double[] signals,double now){
            if(b.Moving||b.Room.Travelling){Clear();return;}
            if(now-quietSince<=3&&SameGrip(b,m,now,lastQuiet)){
                double keep=Math.Exp(-(now-quietSince)/EffortSeconds);
                left.Effort=savedLeft*keep;right.Effort=savedRight*keep;
                quietSince=double.NegativeInfinity;
            }else if(!Current(b,m,now))Clear();
            double dt=Double.IsNegativeInfinity(last)?0:now-last;
            var transfer=m.SampledAt==now?b.Room.ShoulderPressure(last,now):default(RoomTravel.ShoulderTransfer);
            x=m.X;remote=b.Room.Abroad;last=now;
            radius=m.Feet[0].RemoteRadius;incline=m.Feet[0].RemoteSlope;
            leftRoom=Edge(m.Feet[0]);rightRoom=Edge(m.Feet[1]);
            left.Read(m.Feet[0],signals,0,dt,-transfer.Amount,transfer.Rate);
            right.Read(m.Feet[1],signals,GripMemory.Pads,dt,transfer.Amount,transfer.Rate);
            left.Unloaded(b.Mind.Travel.Grips[0],right);
            right.Unloaded(b.Mind.Travel.Grips[1],left);
            Load=m.Feet[1].Load-m.Feet[0].Load;
            Neck=m.HeadTurn;
            if(left.Measured&&right.Measured){
                var span=m.Feet[1].Palm-m.Feet[0].Palm;
                Slope=span.Y/Math.Max(FootPose.TipPad,span.Length);
            }
        }
    }

    // Symmetric opponent pools. Shared excitation, recurrent activation
    // and reciprocal inhibition have no preferred side. All constants are
    // simulation parameters, not measured African grey neuron properties.
    internal sealed class RestingBalance:AviaryGeometry
    {
        sealed class Pair
        {
            double left,right;
            internal double Tone {get;private set;}
            internal void Clear(){left=right=Tone=0;}
            internal void Prime(double tension){
                Tone=Math.Max(-1,Math.Min(1,tension));
                left=Math.Max(0,-Tone);right=Math.Max(0,Tone);
            }
            internal void Step(double dt,double excitation,double drive,double effort){
                double a=excitation*Math.Tanh(Math.Max(0,.14-drive+1.25*left-.83*right));
                double b=excitation*Math.Tanh(Math.Max(0,.14+drive+1.25*right-.83*left));
                double response=1-Math.Exp(-dt/.16);
                left+=response*(a-left);right+=response*(b-right);
                Tone+=(1-Math.Exp(-dt/effort))*(right-left-Tone);
            }
        }
        readonly Pair leg=new Pair(),neck=new Pair();
        double relaxation;
        bool active;
        internal void Clear(){leg.Clear();neck.Clear();relaxation=0;active=false;}

        // Map muscle tension to pressure, then release the unloaded digits.
        // The inverse path seats the palm and closes the grip before loading.
        static void Flex(FootPose f,double withdrawal){
            double release=Smooth(.48,.60,withdrawal);
            double flex=Smooth(.60,.90,withdrawal);
            f.Tuck=flex;
            f.Lift=1.2*FootPose.LegLink*flex;
            f.Grip=1-release+.55*flex;
        }
        internal bool Apply(Bird b,BirdMotion m,double now,double dt,double arousal){
            bool asleep=b.Action==Act.Uyuyor;
            if(!asleep&&relaxation<.001){Clear();return false;}
            var soles=b.Attention.Soles.Posture;
            var feathers=b.Mind.Feathers;
            var sleep=b.Mind.Sleep;
            double depth=Life.Unit((sleep.SleepCell.RateHz-sleep.WakeCell.RateHz)/30);
            double rest=asleep?(.72+.28*depth)*(1-.24*arousal):0;
            bool observed=soles.Current(b,m,now);
            double total=soles.Left+soles.Right;
            double support=observed&&soles.Bilateral?Smooth(.20,.90,Math.Max(soles.Left,soles.Right)):0;
            if(asleep&&!active&&observed){
                neck.Prime(soles.Neck/140);
                leg.Prime(.32*soles.Load);
            }
            active=true;
            double difference=2*(soles.Right-soles.Left)/(.15+total);
            double balance=difference+.18*soles.Load-.30*soles.Fatigue;
            // Around symmetric support the loop gain stays below one.
            // A rounding error cannot grow into a unilateral contraction.
            support*=.25+.75*Smooth(0,.075,Math.Abs(difference)+.17*Math.Abs(soles.Load));
            double skin=feathers.Afferent[0]-feathers.Afferent[1]+feathers.Slip[0]-feathers.Slip[1];
            // Spindle feedback follows the achieved neck angle. Gravity
            // acts along the support gradient, independently of leg tone.
            double slope=observed?soles.Slope*Math.Cos(m.Yaw*Math.PI/180):0;
            int steps=(int)Math.Ceiling(dt/.01);
            for(int i=0;i<steps;i++){
                double h=dt/steps;
                relaxation+=(1-Math.Exp(-h/.38))*(rest-relaxation);
                leg.Step(h,rest*support,balance,.34);
                // Correct an efference copy with the last achieved angle.
                // Repeated renders do not add feedback or advance the pools.
                double angle=140*neck.Tone;
                if(observed)angle+=.30*(soles.Neck-angle);
                double spindle=Math.Sin(angle*Math.PI/180);
                double turn=.48*skin+.36*spindle-.55*slope;
                double gain=.19+.73*Smooth(.08,.80,Math.Abs(spindle)+Math.Abs(skin));
                neck.Step(h,rest*gain,turn,.50);
            }
            m.RestingSupport=true;
            double share=Smooth(-.48,.48,leg.Tone);
            m.Feet[0].Load=1-share;m.Feet[1].Load=share;
            Flex(m.Feet[0],leg.Tone);Flex(m.Feet[1],-leg.Tone);
            // Shift the body above the centre of pressure, not the perch.
            // Neck torque is independent of which foot happens to be free.
            double weight=2*share-1;
            m.BodyLead+=FlightPath.FootOffset*weight;
            m.HeadTurn+=140*neck.Tone;
            var bill=FeedingPose.Hook-FeedingPose.Neck;
            m.HeadTilt+=relaxation*Math.Atan2(bill.Y,bill.Z)*180/Math.PI;
            return true;
        }
    }
}
