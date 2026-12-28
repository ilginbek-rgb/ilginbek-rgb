using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Isolated pressure and feather inputs. No command to the living
        // session, no camera or microphone and no live memory files.
        sealed class SupportRig
        {
            public readonly Bird State=Fresh();
            public readonly BirdMotion Pose=new BirdMotion();
            readonly CervicalMotor neck=new CervicalMotor();
            readonly GazeMotion gaze=new GazeMotion();
            public SupportRig(){
                State.Action=Act.Uyuyor;State.Room.Abroad=true;
                State.Mind.Sleep.SleepCell.RateHz=30;
            }
            public void Frame(double t,int edge){
                At(State,t);Pose.Sample(State,t,false);
                if(State.Room.Abroad)foreach(var foot in Pose.Feet){
                    foot.RemoteX=Pose.X;foot.RemoteWeight=1;foot.RemoteRadius=.085;
                    foot.RemoteLeft=Pose.X-(edge<0?.115:.6);
                    foot.RemoteRight=Pose.X+(edge>0?.115:.6);
                }
                neck.Body(Pose,t);gaze.Update(State,Pose,t);neck.Head(Pose,State);
                State.Attention.Soles.Observe(State,Pose);
                if(!Near(Pose.Feet[0].Load+Pose.Feet[1].Load,1))
                    throw new Exception("Toplam destek yükü değişti");
                var body=FeedingPose.BodyTransform(Pose);
                for(int i=0;i<2;i++){
                    var f=Pose.Feet[i];
                    if(f.Load<0||f.Load>1||f.Grip<0||f.Grip>1||
                        f.Load>0&&(f.Lift>0||f.Grip<.99999)||
                        (f.Palm-body.Transform(FootPose.Hip(i))).Length>2*FootPose.LegLink+1e-8)
                        throw new Exception("Yük, kavrama veya bacak erişimi bozuldu");
                    if(!Near(f.X,Pose.X+(2*i-1)*FlightPath.FootOffset))
                        throw new Exception("Denge hareketi dal üzerindeki tutuşu kaydırdı");
                }
            }
        }

        // Independent integral of the effort difference during a load
        // transfer on two fully flexed feet. Contact strength stays fixed.
        static double RampEffort(double left,double right,double share,double target){
            const int count=512;
            double sum=0;
            for(int i=0;i<=count;i++){
                double u=i/(double)count,r=share+(target-share)*u;
                double drive=r*r/(.2+right)-(1-r)*(1-r)/(.2+left);
                int weight=i==0||i==count?1:i%2==0?2:4;
                sum+=weight*Math.Exp(-4*(1-u)/45)*drive;
            }
            return 4*sum/(3*count*45);
        }
        static void LoadIntegrationChecks(){
            int cases=0;
            foreach(int edge in new[]{-1,0,1})foreach(int direction in new[]{-1,0,1})
            foreach(int hz in new[]{10,16,24,30,60,120})foreach(bool jitter in new[]{true,false}){
                var b=Fresh();var m=new BirdMotion();var soles=b.Attention.Soles;var p=soles.Posture;
                var seed=b.Seed;var decision=b.Mind.Intention;var action=b.Action;var goal=b.Target;
                m.Sample(b,0,false);b.Room.Abroad=true;
                foreach(var f in m.Feet){
                    f.Lift=0;f.Grip=1;f.RemoteX=m.X;f.RemoteWeight=1;f.RemoteRadius=.085;
                    f.RemoteLeft=m.X-(edge<0?.114:.7);f.RemoteRight=m.X+(edge>0?.114:.7);
                }
                double start=direction==0?.7:.5-.4*direction,end=start+.8*direction;
                double t=0,left=0,right=0;
                for(int n=0;;n++){
                    At(b,100+t);
                    m.Feet[1].Load=start+(end-start)*(t/4);m.Feet[0].Load=1-m.Feet[1].Load;
                    soles.Observe(b,m);
                    if(n==0){left=p.Left;right=p.Right;}
                    if(!p.Bilateral||!Near(left,p.Left)||!Near(right,p.Right))
                        throw new Exception("Destek rampasında temas değişti");
                    double once=p.Fatigue;soles.Observe(b,m);
                    if(p.Fatigue!=once)throw new Exception("Aynı taban ölçümü tekrar birikti");
                    if(t>=4)break;
                    t=Math.Min(4,t+(jitter?1+.2*Math.Sin(1.7*n):1)/hz);
                }
                double expected=RampEffort(left,right,start,end);
                if(Math.Abs(p.Fatigue-expected)>1e-11||seed!=b.Seed||decision!=b.Mind.Intention||
                    goal!=b.Target||action!=b.Action||b.Mind.Travel.Grips.Any(g=>g.Transfers!=0))
                    throw new Exception("Destek yükü süreyle uyuşmuyor "+hz+" "+p.Fatigue+" "+expected);
                At(b,104.25);soles.Observe(b,m);
                if(p.Fatigue!=0)throw new Exception("Eksik zaman aralığı yük olarak işlendi");
                At(b,104.35);soles.Observe(b,m);
                double hold=end*end/(.2+right)-(1-end)*(1-end)/(.2+left);
                if(Math.Abs(p.Fatigue-hold*(1-Math.Exp(-.1/45)))>1e-12)
                    throw new Exception("Yeni tutuşa eski yük taşındı");
                cases++;
            }
            Check(cases==108,"108 yük aktarımında iki ayağın efor farkı süre hesabıyla uyuşuyor, ölçüm boşluğu ek yük oluşturmuyor");
        }

        static void RestingBalanceChecks(){
            LoadIntegrationChecks();
            int cases=0;
            foreach(int edge in new[]{-1,0,1})foreach(int feather in new[]{-1,0,1}){
                var r=new SupportRig();var b=r.State;var pose=r.Pose;
                int seed=b.Seed;var intention=b.Mind.Intention;var target=b.Target;
                if(feather!=0)b.Mind.Feathers.Afferent[feather<0?1:0]=.6;
                r.Frame(100,edge);
                if(pose.Feet.Any(f=>f.Lift!=0||f.Load!=.5)||pose.HeadTurn!=0)
                    throw new Exception("Duyumdan önce bir taraf seçildi");
                for(int i=1;i<=240;i++)r.Frame(100+i/30.0,edge);
                if(edge==0?!Near(pose.Feet[1].Load,.5):pose.Feet[edge<0?0:1].Lift<.1)
                    throw new Exception("Daldaki temas değişimi yüke yansımadı");
                if(feather==0?Math.Abs(pose.HeadTurn)>.01:feather*pose.HeadTurn<60)
                    throw new Exception("Boyun geri bildirimi destek ayağına kilitlendi");
                if(b.Seed!=seed||b.Mind.Intention!=intention||b.Target!=target||b.Action!=Act.Uyuyor||
                    b.Mind.Sleep.SleepCell.RateHz!=30||pose.Blink!=1||b.Mind.Travel.Grips.Any(g=>g.Transfers!=0))
                    throw new Exception("Duruş seçimi davranışa veya adım belleğine yazdı");
                cases++;
            }
            Check(cases==9,"Aynalı destek ve omuz duyularında baş iki yöne dönebiliyor, dengeli durumda iki ayak da yük taşıyor");
            var balanced=new SupportRig();
            balanced.State.Mind.Feathers.Afferent[1]=1e-8;
            for(int i=0;i<=3000;i++)balanced.Frame(100+i/10.0,0);
            Check(Math.Abs(balanced.Pose.HeadTurn)<.01&&Near(balanced.Pose.Feet[0].Load,.5)&&
                balanced.State.Attention.Soles.Posture.Fatigue<1e-6,
                "Beş dakikada sayısal gürültü tek tarafa dönüş veya yük devri üretmiyor");
            SupportChanges();
            SupportRates();
            HeldGripExpectation();
        }

        static void SupportChanges(){
            var r=new SupportRig();var b=r.State;var m=r.Pose;
            for(int i=0;i<=120;i++)r.Frame(100+i/30.0,-1);
            double lift=m.Feet[0].Lift;double tone=b.Attention.Soles.Posture.Fatigue;
            for(int i=0;i<150;i++)r.Frame(104,-1);
            Check(lift>.1&&Near(m.Feet[0].Lift,lift)&&tone>0&&Near(b.Attention.Soles.Posture.Fatigue,tone),
                "Aynı duruşun yinelenmesi kas yorgunluğunu ve ayak yüksekliğini artırmıyor");
            bool seated=false;
            for(int i=1;i<=240;i++){
                r.Frame(104+i/30.0,1);
                if(m.Feet.All(f=>f.Lift==0&&f.Grip==1))seated=true;
                if(!seated&&m.Feet[0].Load>0)throw new Exception("Havadaki ayağa ağırlık aktarıldı");
            }
            Check(seated&&m.Feet[1].Lift>.1&&b.Mind.Travel.Grips.All(g=>g.Transfers==0),
                "Destek değişince serbest ayak yeniden kavrıyor, yük aktarımı yürüme sayılmıyor");
            b.Room.Blocked=true;
            for(int i=1;i<=120;i++)r.Frame(112+i/30.0,1);
            Check(!b.Attention.Soles.Current(116)&&m.Feet.All(f=>f.Lift==0&&Math.Abs(f.Load-.5)<.001),
                "Kaybolan dal ölçümü tek taraflı tutuşa kanıt oluşturmuyor");
            b.Room.Blocked=false;
            for(int i=1;i<=120;i++)r.Frame(116+i/30.0,1);
            b.Action=Act.Bakiniyor;
            for(int i=1;i<=120;i++)r.Frame(120+i/30.0,1);
            Check(!m.RestingSupport&&m.Feet.All(f=>f.Lift==0&&f.Grip==1)&&b.Mind.Travel.Grips.All(g=>g.Transfers==0),
                "Uyanık dengeye dönerken taban yeniden temas ediyor ve sahte adım kaydedilmiyor");
        }

        static void SupportRates(){
            int paths=0;double angle=0,load=0;
            foreach(double x in new[]{.02,.04065,.22,.34843,.50,.70,.80186,.97}){
                double? first=null,share=null;
                foreach(int hz in new[]{15,25,30,60,120}){
                    var r=new SupportRig();r.State.Room.Abroad=false;r.State.Mind.Travel.RestGrip=x;
                    for(int i=0;i<=10*hz;i++)r.Frame(100+i/(double)hz,0);
                    var m=r.Pose;
                    if(first.HasValue){
                        angle=Math.Max(angle,Math.Abs(first.Value-m.HeadTurn));
                        load=Math.Max(load,Math.Abs(share.Value-m.Feet[0].Load));
                    }else{first=m.HeadTurn;share=m.Feet[0].Load;}
                    paths++;
                }
            }
            Console.WriteLine("    Uyku dengesi · {0} yol · baş farkı {1:F3}° · yük farkı {2:F6}",paths,angle,load);
            Check(paths==40&&angle<1&&load<.01,"15–120 kare/sn aralığında süre aynıyken baş ve yük aktarımı yakın kalıyor");
        }

        static void HeldGripExpectation(){
            var b=Fresh();var m=new BirdMotion();var sense=new PosturalSense();
            var memory=b.Mind.Travel.Grips[0];
            var cue=Enumerable.Repeat(.30,12).ToArray();
            memory.Learn(cue,new double[12],Enumerable.Repeat(.40,12).ToArray());
            m.Sample(b,0,false);
            var signals=Enumerable.Repeat(.15,24).ToArray();
            sense.Observe(b,m,signals,0);double original=sense.Left;
            m.Feet[0].Load=0;m.Feet[0].Lift=.12;m.Feet[1].Load=1;
            Array.Clear(signals,0,12);Array.Copy(cue,0,signals,12,12);
            sense.Observe(b,m,signals,.05);double held=sense.Left;
            for(int i=2;i<100;i++)sense.Observe(b,m,signals,i*.05);
            Check(held>original&&held<1.2&&Near(held,sense.Left)&&memory.Transfers==1,
                "Bilinen karşı tutuş havadaki ayak için yalnız bir kez beklenti sağlıyor, ölçüm yerine öğrenilmiyor");
        }
    }
}
