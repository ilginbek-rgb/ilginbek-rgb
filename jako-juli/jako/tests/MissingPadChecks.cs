using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void MissingPadChecks(){
            var utc=new DateTime(2026,1,1,0,0,0,DateTimeKind.Utc);
            var b=Fresh();
            var pose=new BirdMotion();
            b.Room.Abroad=true;
            var soles=b.Attention.Soles;
            var units=soles.Afferents;
            Action<double> sample=t=>{At(b,t);soles.Observe(b,pose,utc);};
            foreach(var f in pose.Feet){
                f.X=f.RemoteX=f.RightSide?.105:-.105;f.RemoteWeight=1;f.RemoteRadius=.085;
                f.RemoteLeft=-.5;f.RemoteRight=.5;f.Load=.5;f.Grip=1;
            }
            sample(0);sample(.125);
            pose.Feet[0].Lift=double.NaN;
            sample(.25);
            Check(!units.Ready(.25)&&units.ElapsedMs==0&&units.Pulses(0,2)==0,
                "Geçersiz ayak yüksekliği yük boşalması gibi okunmuyor");
            pose.Feet[0].Lift=0;
            sample(.25);sample(.375);
            bool early=units.Ready(.375)||units.ElapsedMs!=125;
            sample(.5);
            Check(!early&&units.Ready(.5)&&units.Pulses(0,0)>0&&units.Pulses(0,2)==0,
                "Aynı andaki onarım yalnızca yeni pencereyi başlatıyor");

            int count=0;
            foreach(var side in new[]{0,1}){
                foreach(var corrupt in new Action<FootPose>[] {
                    f=>f.Lift=double.PositiveInfinity, f=>f.Grip=double.NaN,
                    f=>f.X=double.NaN, f=>f.ReleaseShift=new Vector3D(0,double.NaN,0),
                    f=>f.Load=double.NegativeInfinity, f=>f.Load=double.NaN,
                    f=>f.RemoteSlope=double.NaN, f=>f.Suspension=double.NaN
                }){
                    var f=pose.Feet[side];
                    double t=1+count;
                    sample(t);sample(t+.125);sample(t+.25);
                    if(!units.Ready(t+.25))throw new Exception("Invalid baseline");
                    corrupt(f);
                    sample(t+.25);
                    if(units.Ready(t+.25)||units.ElapsedMs!=0||units.Transmission(0,0)!=0)
                        throw new Exception("False zero at duplicate "+count);
                    f.X=f.RemoteX;f.Suspension=f.RemoteSlope=f.Lift=0;
                    f.ReleaseShift=new Vector3D();f.Load=.5;f.Grip=1;
                    count++;
                }
            }
            Check(count==16,"İki ayakta 16 bozuk ölçüm aynı andaki geçerli iletimi kesiyor");
            foreach(var f in pose.Feet){f.Load=0;f.X=double.NaN;}
            sample(22);sample(22.125);sample(22.25);
            Check(units.Ready(22.25)&&units.Pulses(0,0)==0&&units.Pulses(1,0)==0,
                "İki ayakta da ölçülmüş sıfır için dalın konumu gerekmiyor");
        }
    }
}
