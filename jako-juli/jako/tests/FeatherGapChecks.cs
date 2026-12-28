using System;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static FeatherContact.Sample FeatherPoint(int wing,double y,double pressure=.75){
            // Put the tip on the outer compression ramp at the requested
            // pressure. A fixed X would impose a different load between frames.
            var sample=Shoulder(wing==0?-1:1,y,pressure>0?.022-.028*pressure:.03);
            if(!Near(sample.Pressure,pressure))throw new Exception("Test omzunda istenen basınç ölçülemedi");
            return sample;
        }

        static void FeatherGapChecks(){
            int windows=0,breaks=0;
            double dx=GreyMesh.Data.Profile.At(-1,.631,-.068)-GreyMesh.Data.Profile.At(-1,.630,-.068);
            double expectedTravel=.75*Math.Sqrt(.001*.001+dx*dx);
            foreach(double origin in new[]{7.0,31,63,1023,65535,131071,1073741823,2147483647,2209032000})
            for(int j=0;j<20;j++){
                double start=origin+.05*j;
                foreach(int side in new[]{-1,0,1})foreach(bool segment in new[]{false,true}){
                    double step=segment?.125+side*.000001:(.85+side*.000001)/8;
                    var receptor=new FeatherContact();
                    for(int i=0;i<=8;i++)receptor.Observe(start+i*step,FeatherPoint(0,i>5?.631:.63));
                    bool complete=receptor.CompleteInterval();var measured=receptor.Take(0);
                    bool expected=segment?side<=0:side>=0;
                    bool path=!segment||side<=0;
                    if(complete!=expected||!Near(measured.Travel,path?expectedTravel:0)||
                        !Near(measured.Load,path?.75*8*step:0)||receptor.Take(0).Load!=0||receptor.Take(1).Travel!=0)
                        throw new Exception("Tüy ölçüm sınırı "+start+" / "+segment+" / "+side);
                    var pred=new FeatherPrediction();var quiet=new FeatherContact.Reading();
                    pred.Observe(true,quiet,.6,.6,.6,.15);
                    pred.Observe(complete,measured,.6,.6,.56,.15);
                    pred.Observe(true,quiet,.6,.56,.54,.15);
                    if(pred.Bouts!=(expected?1:0)||!pred.Valid())throw new Exception("Eksik tüy dizisi öğrenildi");
                    windows++;
                }
                foreach(double fault in new[]{0.0,-.06,double.NaN,double.PositiveInfinity,double.NegativeInfinity}){
                    var r=new FeatherContact();
                    for(int i=0;i<=10;i++){
                        double stamp=start+i*.1;
                        r.Observe(stamp,FeatherPoint(0,i>5?.631:.63));
                        if(i==5)r.Observe(stamp+fault,FeatherPoint(1,.629));
                    }
                    bool duplicate=fault==0;
                    if(r.CompleteInterval()!=duplicate||!Near(r.Take(0).Travel,duplicate?expectedTravel:0)||
                        r.Take(1).Load!=0||!r.Tracking)throw new Exception("Kesintiden kayma üretildi");
                    for(int i=1;i<=10;i++)r.Observe(start+1+i*.1,FeatherPoint(0,.631));
                    if(!r.CompleteInterval()||!Near(r.Take(0).Load,.75))throw new Exception("Ölçüm geri dönmedi");
                    breaks++;
                }
            }
            Check(windows==1080&&breaks==900,
                "1080 tüy aralığı ve 900 saat dizisinde eşikler, tekrarlar, kopma ve toparlanma ayrılıyor");
            FeatherRebaseChecks();
            FeatherRecoveryChecks();
            ShoulderCoverageChecks();
            MidlineCoverageChecks();
        }
        static void MidlineCoverageChecks(){
            int paths=0;
            foreach(double angle in new[]{0.0,.62,Math.PI/2,2.4})foreach(double offset in new[]{-.10,0,.10})
            foreach(double extent in new[]{1.12,1.5})foreach(bool reverse in new[]{false,true}){
                Func<int,Point3D> point=side=>{
                    double radial=offset+extent*side;
                    return new Point3D(.30*side,.632+.14*radial*Math.Cos(angle),-.068+.18*radial*Math.Sin(angle));
                };
                var sensor=new FeatherContact();
                for(int i=0;i<=10;i++){
                    var sample=FeatherContact.At(point((i<5)!=reverse?-1:1),0);
                    if(sample.Pressure!=0)throw new Exception("Test uçlarının yüksüz kalması gerekiyor");
                    sensor.Observe(i*.1,sample);
                }
                var left=sensor.Take(0);var right=sensor.Take(1);
                if(sensor.CompleteInterval()!=(extent==1.5)||left.Load!=0||right.Load!=0||left.Travel!=0||right.Travel!=0)
                    throw new Exception("Omuzların arasından geçen yüksüz yol: "+angle+" / "+offset+" / "+extent);
                paths++;
            }
            Check(paths==48,"48 çapraz geçişte gaga iki omuz alanını da ıskaladığında yüksüz gözlem korunuyor, olası temas belirsiz kalıyor");
        }
        static void ShoulderCoverageChecks(){
            int paths=0;
            foreach(int side in new[]{-1,1})foreach(double offset in new[]{0.0,17.1})
            foreach(int mode in new[]{0,1,2,3}){
                var receptor=new FeatherContact();
                for(int i=0;i<=20;i++){
                    int sign=i<10?side:-side;
                    double x=mode==0?.14:.54;
                    double y=mode==1?.93:mode==3?(i<10?.45:.81):.63;
                    var point=new Point3D(sign*x,y,-.068);
                    var sample=FeatherContact.At(point,0);
                    if(sample.Pressure!=0)throw new Exception("Test ucunda omuz teması beklenmiyor");
                    receptor.Observe(offset+i*.05,sample);
                }
                if(receptor.CompleteInterval()!=(mode<2)||receptor.Take(0).Load!=0||receptor.Take(1).Travel!=0)
                    throw new Exception("Omuz geçişinin ölçülebilirliği "+mode);
                paths++;
            }
            Check(paths==16,"16 omuz geçişinde orta hattan ve tüy alanının dışından geçen gaga ayırt ediliyor, belirsiz geçiş temassız sayılmıyor");
        }

        static void FeatherRebaseChecks(){
            var r=new FeatherContact();r.Observe(double.NaN,FeatherPoint(0,.63));
            bool safe=r.Tracking&&!r.CompleteInterval();
            r.Observe(2000,FeatherPoint(0,.63));
            for(int i=0;i<10;i++)r.Observe(1+i*.1,FeatherPoint(0,.631));
            safe&=!r.CompleteInterval()&&r.Take(0).Load==0&&r.Tracking;
            for(int i=0;i<=10;i++)r.Observe(2+i*.1,FeatherPoint(0,.631));
            safe&=r.CompleteInterval()&&Near(r.Take(0).Load,.75);
            r.Clear();safe&=!r.Tracking;
            for(int i=0;i<=8;i++)r.Observe(10+i*(.125+1e-8),FeatherPoint(0,.63));
            safe&=!r.CompleteInterval()&&r.Take(0).Load==0;
            r.Clear();
            for(int i=0;i<=8;i++)r.Observe(10+i*(.85-1e-8)/8,FeatherPoint(0,.63));
            Check(safe&&!r.CompleteInterval(),
                "Canlı ölçüm kopunca çevrimdışı yol açılmıyor, saatin yeniden başlaması ve kısa saatte 10 ns fark korunuyor");
        }

        static void FeatherRecoveryChecks(){
            int runs=0;
            foreach(int wing in new[]{0,1})foreach(double start in new[]{7.95,131071.6,2147483647.25})
            foreach(string fault in new[]{"clean","duplicate","rollback","nan","infinity","position","pressure","wing","opened","opposite"}){
                var b=Fresh();var f=b.Mind.Feathers;int seed=b.Seed;var action=b.Action;
                b.Time=100;f.Displacement[wing]=f.Afferent[wing]=.75;
                bool complete=fault=="clean"||fault=="duplicate";
                for(int second=0;second<5;second++){
                    bool load=second==1||second==3;
                    for(int i=second==0?0:1;i<=10;i++){
                        double t=start+second+i*.1;
                        // Approach without lateral motion. The only loaded
                        // displacement is between samples five and six.
                        var sample=FeatherPoint(wing,load&&i>5?.631:.63,load&&i<10?.75:0);
                        f.Contact.Observe(t,sample);
                        if(second!=1||i!=5||fault=="clean")continue;
                        double stamp=t+.02;
                        switch(fault){
                            case "duplicate":stamp=t;sample=FeatherPoint(1-wing,.629);break;
                            case "rollback":stamp=t-.06;break;
                            case "nan":stamp=double.NaN;break;
                            case "infinity":stamp=double.PositiveInfinity;break;
                            case "position":sample.Tip.Y=double.NaN;break;
                            case "pressure":sample.Pressure=double.NaN;break;
                            case "wing":sample.Wing=2;break;
                            case "opened":sample.Folded=false;sample.Pressure=0;break;
                            case "opposite":sample=FeatherPoint(1-wing,.629,0);break;
                        }
                        f.Contact.Observe(stamp,sample);
                    }
                    b.Time++;f.Tick(b);
                    if(second==1&&((f.Slip[wing]>0)!=complete||f.Pressure[wing]<=0))
                        throw new Exception("Ölçülen basınç ve kesinti üzerinden kayma karıştı "+fault);
                    long expected=(second>=2&&complete?1:0)+(second>=4?1:0);
                    if(f.TouchPrediction[wing].Bouts!=expected||f.TouchPrediction[1-wing].Bouts!=0||
                        f.Slip[1-wing]!=0||f.Pressure[1-wing]!=0||!f.Valid()||b.Seed!=seed||b.Action!=action)
                        throw new Exception("Tüy duyusu toparlanma "+fault+" / "+second);
                }
                runs++;
            }
            Check(runs==60,"İki kanatta 60 yapay dizide kopan veya gözlenemeyen temas öğrenilmiyor, bağımsız sonraki temas yalnız bir kez öğreniliyor");
        }
    }
}
