using System;

namespace Tunek
{
    // Visual attention lives in the current sensor session. Animation never writes to the brain's random stream.
    sealed class GazeMotion:AviaryGeometry
    {
        readonly PerchControl balance=new PerchControl();
        double clock=Double.NaN,nextBlink,blinkStart=-10,adaptation;
        double fixX,fixY,turn,tilt,roll,eyeX,eyeY,engaged,closeness,approach;
        bool sawFace;
        double pupil=1,pinStart=-10,previousAlert;
        uint seed;
        public double Blink {get;private set;}
        double Noise(){seed=1664525u*seed+1013904223u;return (seed>>8)/16777216.0;}
        static double Follow(double from,double to,double speed,double dt){return Mix(from,to,1-Math.Exp(-speed*dt));}
        public void Update(Bird bird,BirdMotion m,double now){
            if(Double.IsNaN(clock)||now<clock||now-clock>1){
                seed=2166136261;foreach(char c in bird.Id)seed=(seed^c)*16777619u;
                nextBlink=now+1.4+3.1*Noise();blinkStart=now-2;adaptation=0;
                engaged=turn=tilt=roll=eyeX=eyeY=closeness=approach=0;sawFace=false;clock=now;pupil=1;pinStart=now-10;previousAlert=0;
            }
            double dt=Math.Max(0,now-clock);clock=now;
            bool asleep=bird.Action==Act.Uyuyor,flight=bird.Action==Act.Ucuyor;
            var objectTarget=bird.Attention.Language.AttendedObject(bird,now);
            bool lookingAtObject=objectTarget!=null&&(bird.Action==Act.Bakiniyor||bird.Action==Act.Dinleniyor||bird.Action==Act.Izliyor&&!bird.ScreenBird&&bird.VisiblePerson==null);
            bool available=(bird.PersonSeen||lookingAtObject)&&!asleep&&!flight;
            double targetX=lookingAtObject?objectTarget.X:bird.FaceX,targetY=lookingAtObject?objectTarget.Y:bird.FaceY;
            bool observing=bird.Action==Act.Bakiniyor||bird.Action==Act.Dinleniyor;
            var destination=observing?bird.Attention.ExpectedPlace(now):null;
            if(observing){
                double search=bird.Attention.Search(bird,now);
                if(destination.HasValue){
                    double targetBearing=(WorldX(Life.X(destination.Value))-m.X)*48;
                    m.HeadTurn=Mix(m.HeadTurn,Math.Max(-66,Math.Min(66,targetBearing-m.Yaw*.58)),.75);
                    m.HeadTilt+=9;
                }else if(search>0){
                    double searchTurn=bird.Attention.ScreenX*68-m.Yaw*.7;
                    m.HeadTilt=Mix(m.HeadTilt,-bird.Attention.ScreenY*22,search);
                    m.HeadTurn=Mix(m.HeadTurn,Math.Max(-74,Math.Min(74,searchTurn)),search);
                }
            }
            bool watchesPeer=bird.Action==Act.Izliyor&&bird.Attention.SocialFocus.Peer(bird);
            if(watchesPeer){
                m.HeadTurn=Math.Max(-55,Math.Min(55,bird.Attention.ScreenX*68-m.Yaw*.7));
                m.HeadTilt-=bird.Attention.ScreenY*22;
            }
            bool familiar=!lookingAtObject&&(bird.OwnerVisible||bird.PersonTrust>0);
            double trust=Clamp(bird.PersonTrust);
            bool arrived=available&&!sawFace;
            double size=Math.Sqrt(Math.Max(0,bird.FaceArea));
            if(arrived){fixX=targetX;fixY=targetY;closeness=size;}
            approach=Follow(approach,available?Clamp((size-closeness)*5):0,11,dt);
            closeness=Follow(closeness,size,2.1,dt);
            double shift=available?Life.Unit(4*(Math.Abs(fixX-targetX)+Math.Abs(fixY-targetY))):0;
            if(available){
                fixX=Follow(fixX,targetX,10+25*shift,dt);fixY=Follow(fixY,targetY,10+25*shift,dt);
            }
            double activation=bird.Attention.BodySense.Activation(now);
            double tone=bird.Attention.BodySense.Tone(now);
            double arousal=Life.Unit(activation+.3*bird.Mind.Senses.Affect.Arousal(now));
            adaptation=Follow(adaptation,available?1-shift:0,available?.18+3*shift:1.5,dt);
            balance.Apply(bird,m,now,engaged,arousal,tone);
            sawFace=available;
            double soundAlert=bird.Attention.Alert(now);
            if(!asleep&&!flight&&now-pinStart>2&&(arrived||soundAlert>.65&&previousAlert<.35)&&Noise()<.54)
                pinStart=now;
            previousAlert=soundAlert;
            double pinAge=now-pinStart;
            double pulse=!asleep&&pinAge<.9?Math.Pow(Math.Sin(Math.PI*pinAge/.47),2)*Math.Exp(-pinAge*2.1):0;
            double pupilTarget=1.30-.6*Clamp(bird.Brightness)-.21*pulse+.14*arousal;
            pupil=Follow(pupil,pupilTarget,pupilTarget<pupil?10:4,dt);
            m.Pupil=pupil;
            double focus=available?Life.Unit(1-adaptation*(.61-.20*trust)+.24*arousal+.12*tone):0;
            if(bird.Action==Act.Yiyor||bird.Action==Act.Iciyor||bird.Action==Act.Taranıyor)focus*=.23;
            if(bird.Moving)focus*=.55;
            if(destination.HasValue)focus*=.26;
            if(watchesPeer)focus=0;
            engaged=Follow(engaged,focus,focus>engaged?6.6:4.7,dt);
            double side=m.Yaw<0?-1:1;
            double bearing=Math.Atan(fixX*.91)*180/Math.PI;
            double lateral=side*(lookingAtObject?24:familiar?28+9*trust:42);
            double desiredTurn=Math.Max(-73,Math.Min(73,bearing+lateral-m.Yaw));
            turn=Follow(turn,desiredTurn,7.8,dt);
            tilt=Follow(tilt,-6-fixY*17,7.3,dt);
            roll=Follow(roll,side*(familiar?6+4*trust:2.5),4.8,dt);
            eyeX=Follow(eyeX,Math.Max(-1,Math.Min(1,(desiredTurn-turn)/24+fixX*.32)),23,dt);
            eyeY=Follow(eyeY,Math.Max(-1,Math.Min(1,fixY*.67+(-6-fixY*17-tilt)/26)),20,dt);
            if(now>=nextBlink){blinkStart=now;nextBlink=now+2.7+4.4*Noise();}
            double age=now-blinkStart;
            double blink=Smooth(0,.068,age)*(1-Smooth(.078,.19,age));
            Blink=asleep?1:blink;
            double attention=engaged*(asleep?0:flight?1-m.Spread:1)*(1-m.Dip);
            if(bird.Action==Act.Taranıyor)attention*=1-AviaryGeometry.Smooth(.22,.56,FeatherSense.Stroke(bird.Elapsed+bird.ObservedFraction));
            m.EyeX=eyeX*attention;m.EyeY=eyeY*attention;m.Blink=Blink;
            m.HeadTurn=Mix(m.HeadTurn,turn,attention);m.HeadTilt=Mix(m.HeadTilt,tilt,attention);m.HeadRoll=Mix(m.HeadRoll,roll,attention);
            if(observing||bird.Action==Act.Izliyor){
                m.HeadReach+=.035*soundAlert;m.HeadTilt-=7*soundAlert;
            }
            // Shift weight about planted feet. An approaching unfamiliar person gets more space.
            if(lookingAtObject)return;
            m.Pitch+=attention*(familiar?2.4+2*trust:-3.8-8*approach);
            m.HeadReach+=attention*(familiar?.022*trust:-.012-.024*approach);
            m.FeatherLift+=attention*(familiar?.007+.010*trust:.004)*(1-.70*approach);
        }
    }
}
