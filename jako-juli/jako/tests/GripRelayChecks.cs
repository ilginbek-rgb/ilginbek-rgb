using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Sixty-four complete grips followed by one previously unused
        // spatial pattern. The outcome changes only AFTER the issue tick.
        static GripRelay.Trial NewToePattern(int mapping,int direction,bool later,int duration){
            var g=new ForecastGrip();
            var mass=new double[2];var sum=new double[2];
            for(int n=0;n<=64;n++){
                bool novel=n==64;
                bool late=novel?later:n%4==0||n%4==3;
                int phase=late?1:-1,start=late?130:5,width=novel?duration:30;
                double change=novel?.22:.30;
                int sign=mapping==0?(n%2==1?1:-1):phase*mapping;
                double after=.5+.1*sign*(novel?direction:1);
                int offset=650*n;
                g.Units.Clear();
                for(int t=0;t<=250;t+=5)g.Read(offset+t,.5+(t>start&&t<=start+width?change:0),1,novel);
                var input=g.Memory.Input;
                if(g.Memory.RelayExamples!=n||g.Memory.Latest.HasValue||input.Tick!=250)
                    throw new Exception("Stale trial");
                int pulses=novel?(duration==10?0:duration==30?2:4):4;
                for(int i=0;i<8;i++){
                    int side=(novel?i%4<2:i<4)?1:-1;
                    var rise=g.Units.DigitAt(input.Delivered,i/4,i%4,1).Value;
                    var fall=g.Units.DigitAt(input.Delivered,i/4,i%4,2).Value;
                    if(rise.Pulses+fall.Pulses!=pulses||input.Balance[i]!=side*pulses||input.Phase[i]!=phase*side*pulses||
                        !NearToe(input.Pressure[3*i],1.0/24))
                        throw new Exception("Cue intensity or onset mismatch");
                }
                for(int t=300;t<=500;t+=50)g.Read(offset+t,after,1,novel);
                if(g.Memory.RelayExamples!=n||g.Memory.Latest.HasValue)throw new Exception("Unconfirmed score");
                g.Read(offset+550,after,1,novel);
                var score=g.Memory.Latest.Value.Relays.Value;
                // With +/-4 pulses the two groups are orthogonal after
                // rotation. Ridge 1 on each coefficient gives 1/2 per group.
                double early=sum[0]/(.5+mass[0]),recent=sum[1]/(.5+mass[1]);
                double count=(sum[0]+sum[1])/(1+mass[0]+mass[1]);
                if(score.Prior!=n||!NearToe(score.TimingGain,.5*(recent-early))||
                    !NearToe(score.JointGain,.5*(recent+early))||!NearToe(score.CountGain,count)||
                    !NearToe(score.HoldError,.1)||!NearToe(score.CountError,Math.Abs(after-.5-4*pulses*count))||
                    !NearToe(score.TimedError,Math.Abs(after-.5-4*pulses*(late?recent:early))))
                    throw new Exception("Issued predictions disagree with independent grouped fit");
                if(novel)return score;
                // At the next forecast the latest observation has unit weight.
                for(int k=0;k<2;k++){mass[k]*=.95;sum[k]*=.95;}
                mass[late?1:0]+=128;sum[late?1:0]+=.8*sign;
                g.Trace.Observe(g.Rig.State,g.Rig.Pose,null,10+(offset+570)*.001,null);
            }
            throw new Exception("No new grip");
        }

        static void RelayTransferChecks(){
            foreach(int duration in new[]{10,30,50})foreach(int direction in new[]{1,-1}){
                double held=0,tissue=0,count=0,timed=0;
                foreach(int mapping in new[]{1,-1})foreach(bool late in new[]{false,true}){
                    var a=NewToePattern(mapping,direction,late,duration);
                    if(Math.Sign(a.TimingGain)!=mapping||a.Prior!=64)throw new Exception("Mapping direction");
                    held+=a.HoldError/4;tissue+=a.TissueError/4;count+=a.CountError/4;timed+=a.TimedError/4;
                }
                Console.WriteLine("    Relay width {0} · direction {1} · held {2:F8} · tissue {3:F8} · count {4:F8} · timed {5:F8}",
                    duration,direction,held,tissue,count,timed);
                if(!NearToe(held,.1)||!NearToe(count,.1)||Math.Abs(timed-(.1-direction*(duration-10)*.0025))>.00005)
                    throw new Exception("Unsupported transfer effect");
            }
            double control=0;
            foreach(bool late in new[]{false,true})foreach(int direction in new[]{1,-1}){
                var test=NewToePattern(0,direction,late,50);
                if(Math.Abs(test.TimingGain)>.0004||Math.Abs(test.TimedError-.1)>.008)
                    throw new Exception("Unpaired control");
                control+=test.TimedError/4;
            }
            Check(NearToe(control,.1),"İlk yeni tutuşta atım sayısı aynıyken zamanlama iki yönde de öğreniliyor, ilişkisiz sırada avantaj yok");

            var g=new ForecastGrip();
            for(int t=0;t<=800;t+=50){
                if(t==100)g.Rig.Pose.Feet[1].Lift=.1;
                if(t==150)g.Rig.Pose.Feet[1].Lift=0;
                g.Read(t,t%200==0?.8:.2);
                if(t==550&&(g.Memory.Latest.Value.Relays.HasValue||g.Memory.RelayExamples!=0))
                    throw new Exception("An input window crossed the support gap");
            }
            Check(g.Memory.Latest.Value.Relays.Value.Prior==0,
                "Destek kesintisinden sonra iki ayağın tek tutuşta geçirdiği ilk tam 250 ms bekleniyor");
            RelayBoundaryChecks();
        }

        static void RelayBoundaryChecks(){
            // Same informative first window, then either a valid reading
            // or a correction of the outcome at the same instant.
            foreach(bool corrected in new[]{false,true}){
                var g=new ForecastGrip();
                for(int t=0;t<=250;t+=5)g.Read(t,t>5&&t<=35?.8:.5,4);
                for(int t=300;t<=500;t+=50)g.Read(t,.6,4);
                if(corrected)g.Read(500,.65);
                g.Read(550,.6);
                if(g.Memory.RelayExamples!=(corrected?0:1)||g.Memory.Latest.HasValue==corrected)
                    throw new Exception("Correction learned");
            }
            Check(true,"Aynı andaki yük düzeltmesi bekleyen sinirsel öğrenmeyi iptal ediyor, yinelenen kareler örnek eklemiyor");

            var relay=new GripRelay();var fit=new GripRelay.Fit();
            var start=new GripForecast.Sample();var end=new GripForecast.Sample();
            for(int i=0;i<8;i++){
                start.Pressure[3*i]=.125;end.Pressure[3*i]=i<4?.25:0;
                start.Balance[i]=start.Phase[i]=i<4?1:-1;
            }
            relay.Issue(start,default(GripForecast.Mixture),fit);
            relay.Score(end,ref fit);
            for(int i=0;i<8;i++)start.Balance[i]=start.Phase[i]=i<4?18:-6;
            relay.Issue(start,default(GripForecast.Mixture),fit);
            var clipped=relay.Score(end,ref fit);
            for(int i=0;i<8;i++)start.Balance[i]=start.Phase[i]=4;
            relay.Issue(start,default(GripForecast.Mixture),fit);
            var common=relay.Score(end,ref fit);
            Check(NearToe(clipped.TimedError,0)&&NearToe(clipped.CountError,0)&&fit.Examples==2&&
                NearToe(common.TimedError,.5)&&NearToe(common.CountError,.5),
                "Aşırı tahminler geçerli paylara dönüşüyor, tüm parmaklardaki ortak atım değişimi yükü kaydırmıyor");
        }
    }
}
