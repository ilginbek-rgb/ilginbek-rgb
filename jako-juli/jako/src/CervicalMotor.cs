using System;

namespace Tunek
{
    // Targets come from posture and attention. Joint position and velocity survive target changes.
    internal sealed class CervicalMotor
    {
        sealed class Joint
        {
            double position,speed,positive,negative;
            bool ready;
            public void Transport(double delta){if(ready)position-=delta;}
            public double Track(double target,double dt,double maximum,double acceleration){
                if(!ready){position=target;ready=true;return position;}
                // Opposing motor pools receive position and velocity feedback.
                // The same short integration step is used across render rates.
                // No jump to the target or reset of the velocity at a crossing.
                int count=(int)Math.Ceiling(dt/.002);
                if(count<=0)return position;
                double h=dt/count,activation=1-Math.Exp(-h/.007);
                for(int i=0;i<count;i++){
                    double error=target-position;
                    double stopSpeed=Math.Sqrt(1.35*acceleration*Math.Abs(error));
                    double desired=Math.Sign(error)*Math.Min(maximum,Math.Min(stopSpeed,26*Math.Abs(error)));
                    double drive=Math.Tanh((desired-speed)/(.016*acceleration));
                    positive+=activation*(Math.Max(0,drive)-positive);
                    negative+=activation*(Math.Max(0,-drive)-negative);
                    double next=speed+h*acceleration*(positive-negative);
                    position+=.5*h*(speed+next);speed=next;
                }
                return position;
            }
        }
        readonly Joint torsoYaw=new Joint(),torsoPitch=new Joint(),bank=new Joint();
        readonly Joint turn=new Joint(),tilt=new Joint(),roll=new Joint(),extension=new Joint();
        double last=Double.NaN,dt,priorPitch,priorBank,priorTurn;
        bool hasFrame;
        // Angular displacement of the supporting trunk in the head's moving axes.
        // A nod of the trunk is mostly a roll of the skull when looking sideways.
        internal static void LocalMotion(double turnDegrees,double pitch,double bank,out double nod,out double roll){
            double r=turnDegrees*Math.PI/180,c=Math.Cos(r),s=Math.Sin(r);
            nod=c*pitch-s*bank;roll=s*pitch+c*bank;
        }
        public void Body(BirdMotion m,double now){
            // A stalled render loop must not display a whole turn in the first returning frame.
            dt=0;
            if(!Double.IsNaN(now)&&!Double.IsInfinity(now)&&(Double.IsNaN(last)||now>last)){
                if(!Double.IsNaN(last))dt=Math.Min(.05,now-last);
                last=now;
            }
            if(Double.IsNaN(last))return;
            m.Yaw=torsoYaw.Track(m.Yaw,dt,190,1150);
        }
        public void Head(BirdMotion m,Bird b){
            if(Double.IsNaN(last))return;
            bool flying=b.Action==Act.Ucuyor,care=b.Action==Act.Taranıyor||b.Action==Act.Uyuyor;
            m.Pitch=torsoPitch.Track(m.Pitch,dt,160,1200);m.Lean=bank.Track(m.Lean,dt,110,900);
            // Regulate the direction in the room so a turning body can move beneath a steady gaze.
            // Anatomical turns across the back travel through the available cervical range.
            double worldTurn=turn.Track(m.Yaw+m.HeadTurn,dt,flying?350:care?222:275,flying?3800:care?1750:2400);
            m.HeadTurn=Math.Max(-140,Math.Min(140,worldTurn-m.Yaw));
            if(hasFrame){
                double nod,rock;
                LocalMotion(.5*(priorTurn+m.HeadTurn),m.Pitch-priorPitch,m.Lean-priorBank,out nod,out rock);
                tilt.Transport(nod);roll.Transport(rock);
            }
            priorPitch=m.Pitch;priorBank=m.Lean;priorTurn=m.HeadTurn;hasFrame=true;
            m.HeadTilt=tilt.Track(m.HeadTilt,dt,186,2100);
            m.HeadRoll=roll.Track(m.HeadRoll,dt,120,1050);
            m.HeadReach=extension.Track(m.HeadReach,dt,1.35,12);
        }
    }
}
