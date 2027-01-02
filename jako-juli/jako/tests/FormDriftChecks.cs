using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        sealed class DriftRow {
            internal DateTime At;
            internal double X,Y,Observed,Other,Error;
        }

        // Recompute the fit at each query from confirmed rows, including
        // the losses of their original, out-of-sample predictions.
        static void DriftReference(DateTime at){
            var fit=new FormMemory.DriftFit();var rng=new Random(110715);
            var history=new List<DriftRow>();
            int used=0,held=0;
            double error=0;
            for(int i=0;i<640;i++){
                double dt=i%127==120?240:.25+1.5*rng.NextDouble();
                at=at.AddSeconds(dt);
                double x=8*rng.NextDouble()-4,y=8*rng.NextDouble()-4;
                double sign=i/128%2==0?1:-1;
                double u=sign*x+.8*rng.NextDouble()-.4,v=sign*y+.8*rng.NextDouble()-.4;
                double n=0,s=0,p=0,c=0,b=0,e=0,recent=0;
                foreach(var r in history){
                    double w=Math.Exp((r.At-at).TotalSeconds/45);
                    n+=w;s+=w*w;
                    p+=w*(r.X*r.X+r.Y*r.Y);c+=w*(r.X*r.Observed+r.Y*r.Other);
                    double baseline=r.Observed*r.Observed+r.Other*r.Other;
                    b+=w*baseline;e+=w*r.Error;
                    recent+=Math.Exp((r.At-at).TotalSeconds/5)*(baseline-r.Error);
                }
                bool direct=i%4!=3;
                double scale=n<1?0:Math.Max(-1,Math.Min(1,n*c/(n*p+4*b)));
                double loss=Math.Pow(u-scale*x,2)+Math.Pow(v-scale*y,2);
                bool reliable=n>=1&&n*n>=6*s&&e<b&&recent>0;
                var guess=fit.Compare(at,x,y,u,v,direct);
                if(guess.Reliable!=reliable)throw new Exception("Confidence differs at "+i);
                error=Math.Max(error,Math.Abs(guess.Gain-scale));
                error=Math.Max(error,Math.Abs(guess.Estimated-Math.Sqrt(loss)));
                if(reliable)used++;
                if(direct)history.Add(new DriftRow{At=at,X=x,Y=y,Observed=u,Other=v,Error=loss});
                else held++;
            }
            Console.WriteLine("    Drift batch {0} direct {1} possible {2} reliable {3} max {4:E5}",640,history.Count,held,used,error);
            Check(used>100&&used<640&&error<1e-11,
                "Konum tahmininde eski hata, bekleme süresi ve yalnız doğrulanan örnekler bağımsız hesapla uyuşuyor");
        }

        static void DriftPractice(TurnViews views,FormMemory memory,int at,EyeEvidence.Sample first,
            EyeEvidence.Sample middle,EyeEvidence.Sample last,bool redraw=false){
            views.Read(memory,at,at,first);
            if(redraw)views.Read(memory,at+90,at,first);
            views.Read(memory,at+200,at+200,middle);
            if(redraw)views.Read(memory,at+350,at+200,middle);
            views.Read(memory,at+400,at+400,last);
            views.Read(memory,at+500,at+500);
        }

        static void DriftLimits(DateTime at){
            var v=new TurnViews(at);var f=new SpatialFrame(EyeSample(0),at);
            int supported=0,opposed=0,neutral=0;
            for(int mode=0;mode<14;mode++){
                var a=TurnCode(f,174);var b=TurnCode(f,174);var c=TurnCode(f,174);
                a.Area.X-=3;c.Area.X+=3;
                bool mesh=mode==7||mode==8;
                a.External=b.External=c.External=mesh;
                var m=v.Learn(b);
                string before=TurnXml(m);
                for(int i=0;i<16;i++){
                    // Repeated frames, previously inferred turns and
                    // partial silhouettes must not teach the displacement.
                    if(mode==9&&i>=5)break;
                    var end=mode==1||mode==3||(mode==4&&i%2==0)?a:c;
                    if(mode==5)end=i<9?a:c;
                    if(mode==10)end=b;
                    if(mode==12)end=TurnCode(f,6);
                    if(mode==13)end=TurnCode(f,174);
                    if(mode==12||mode==13)end.Area.X+=3;
                    if(mode==13)end.AcrossGap=GapView(a);
                    DriftPractice(v,m,30000+600*i,a,mode==12?TurnCode(f,0):b,end,mode==6||mode==9);
                }
                if(mode==8){
                    var stamp=at.AddMilliseconds(40600);
                    var other=new SpatialFrame(EyeSample(0),stamp){MeshSession="two",MeshAt=stamp,Evidence=new EyeEvidence()};
                    m.Observe(other,140.6);
                }
                var x=TurnCode(f,174);var y=TurnCode(f,0);var z=TurnCode(f,6);
                x.Area.Y-=3;z.Area.Y+=mode==2||mode==3?-3:3;
                if(mode==8)x.External=y.External=z.External=true;
                int t=mode==11?350000:41000;
                v.Read(m,t,t,x);v.Read(m,t+200,t+200,y);v.Read(m,t+400,t+400,z);
                int support=m.TurnSupported,conflict=m.TurnConflicted;
                int expected=mode==0||mode==3||mode==6?1:mode==1||mode==2?-1:0;
                if(m.PossibleTurn!=1||support-conflict!=expected||m.Familiar!=0||TurnXml(m)!=before)
                    throw new Exception("Unmatched position probe "+mode+" "+m.PossibleTurn+" "+support+" "+conflict);
                v.Read(m,t+450,t+400,z);
                if(m.TurnSupported!=support||m.TurnConflicted!=conflict)
                    throw new Exception("Position changed on redraw");
                supported+=support;opposed+=conflict;neutral+=1-support-conflict;
                m.Break();
                if(m.TurnSupported+m.TurnConflicted!=0)throw new Exception("Evidence after break");
            }
            Check(supported==3&&opposed==2&&neutral==9,
                "Olası dönüşler, ekran tekrarları, örtü, az kanıt ve başka kaynak yeni hareket kanıtı sağlamıyor");
        }

        static void DriftClock(DateTime at){
            var v=new TurnViews(at);var f=new SpatialFrame(EyeSample(0),at);
            int supported=0;
            for(int mode=0;mode<5;mode++){
                var a=TurnCode(f,174);var b=TurnCode(f,174);var c=TurnCode(f,174);
                a.Area.X-=3;c.Area.X+=3;
                var m=v.Learn(b);
                for(int i=0;i<16;i++){
                    int t=30000+600*i;
                    v.Read(m,t,t,a);
                    if(mode==1)v.Read(m,t+20,t+20,c);
                    v.Read(m,t+200,t+200,b);
                    if(mode==1)v.Read(m,t+290,t+290,a);
                    if(mode==2)v.Read(m,t+300,t+300);
                    if(mode==3)v.Read(m,t+300,t+300,b,b);
                    if(mode==4)v.Read(m,t+300,t+300,c);
                    v.Read(m,t+400,mode==4?t+300:t+400,c);
                    v.Read(m,t+500,t+500);
                }
                // The second displacement takes twice as long. Arrival
                // times alone suggest very different speeds.
                var x=TurnCode(f,174);var y=TurnCode(f,178);var z=TurnCode(f,6);
                x.Area.Y-=2;z.Area.Y+=4;
                v.Read(m,41000,41000,x);v.Read(m,41500,41200,y);v.Read(m,41650,41600,z);
                if(m.PossibleTurn!=1||m.TurnConflicted!=0||m.TurnSupported!=(mode<=1?1:0))
                    throw new Exception("Acquisition clock "+mode+" "+m.TurnSupported+" "+m.PossibleTurn);
                supported+=m.TurnSupported;
            }
            Check(supported==2,"Konumda ölçüm saati kullanılıyor. Kesinti ve kopya adımı bozuyor, erken kareler yeni kanıt sayılmıyor");
        }

        // Same pixels in the final capture. Start either side of the
        // middle image. Learn from horizontal motion, test on vertical.
        static void DriftOvals(DateTime at){
            var v=new TurnViews(at);var f=new SpatialFrame(EyeSample(0),at);
            var rng=new Random(55027);var extra=new Random(55447);
            int total=0,same=0,usable=0;
            int[] turns=new int[6],direct=new int[6],good=new int[6],bad=new int[6];
            foreach(double aspect in new[]{.16,.22,.33,.85})for(int n=0;n<256;n++){
                double angle=Math.PI*rng.NextDouble();
                double change=(n%2==0?1:-1)*Math.PI*(7+n%9)/180;
                double p=rng.NextDouble(),q=rng.NextDouble();
                var a=AxisOval(f,angle,16,aspect,p,q);
                var b=AxisOval(f,angle+change,16,aspect,rng.NextDouble(),rng.NextDouble());
                double rx=rng.NextDouble(),ry=rng.NextDouble();
                var x=AxisOval(f,angle,12,aspect,rx,ry,0,-3);
                var y=AxisOval(f,angle+change,12,aspect,rng.NextDouble(),rng.NextDouble(),0,3);
                if(a==null||b==null||x==null||y==null)continue;
                var reverse=AxisOval(f,angle,12,aspect,rx,ry,0,3);
                var mid=AxisOval(f,angle+change/2,12,aspect,extra.NextDouble(),extra.NextDouble());
                var start=AxisOval(f,angle,16,aspect,p,q,-3,0);
                var end=AxisOval(f,angle,16,aspect,p,q,3,0);
                total++;if(mid!=null)usable++;
                for(int mode=0;mode<6;mode++){
                    var memory=v.Learn(a);
                    for(int i=0;i<16;i++){
                        var last=mode<2?end:mode<4?start:i%2==0?end:start;
                        DriftPractice(v,memory,30000+600*i,start,a,last);
                    }
                    v.Read(memory,41000,41000,mode%2==0?x:reverse);
                    if(mid==null)v.Read(memory,41200,41200);
                    else v.Read(memory,41200,41200,mid);
                    v.Read(memory,41400,41400,y);
                    direct[mode]+=memory.Familiar;turns[mode]+=memory.PossibleTurn;
                    good[mode]+=memory.TurnSupported;bad[mode]+=memory.TurnConflicted;
                    if(memory.Patterns.Count==1&&memory.Patterns[0].Pattern.Visits==2)same++;
                    if(memory.TurnSupported+memory.TurnConflicted>memory.PossibleTurn)
                        throw new Exception("Motion assigned a new identity");
                }
            }
            for(int i=0;i<6;i++)Console.WriteLine("    Drift oval {0} n {1} middle {2} direct {3} turn {4} support {5} conflict {6}",
                i,total,usable,direct[i],turns[i],good[i],bad[i]);
            for(int i=0;i<6;i++)if(turns[i]!=329||direct[i]!=480)
                throw new Exception("Changed angular or direct recognition");
            Check(total==991&&same==6*total&&good[0]>300&&good[3]>300&&bad[1]>300&&bad[2]>300&&
                bad[0]+bad[3]+good[1]+good[2]+good[4]+good[5]+bad[4]+bad[5]==0,
                "Yatay örneklerden sonra aynı son elipsin dikey hareketi yön geçmişine göre farklı değerlendiriliyor");
        }
        // Change direction and clock, keep all predictions including
        // abstentions. Use the last centre whenever the fit is untrusted.
        enum DriftMode { Steady, Reversed, Mixed, Stopped }
        static void DriftAdaptation(DateTime start,DriftMode mode){
            const int runs=64,train=48,test=96;
            double hold=0,constant=0,adjusted=0,longOnly=0,first=0,last=0;
            int better=0,worse=0,quiet=0;
            for(int i=0;i<runs;i++){
                var fit=new FormMemory.DriftFit();var rng=new Random(710644+i);
                var time=start;
                double n=0,squares=0,advantage=0;
                for(int j=0;j<train+test;j++){
                    int ms=700+rng.Next(1100);
                    time=time.AddMilliseconds(ms);
                    double motion=1.5+1.5*rng.NextDouble();
                    double scale=.6+.9*rng.NextDouble();
                    double dx=motion*scale*(rng.Next(2)==0?1:-1);
                    double sign=rng.Next(2)==0?1:-1;
                    double factor=.7;
                    if(mode==DriftMode.Mixed)factor*=sign;
                    else if(j>=train&&mode==DriftMode.Reversed)factor=-.7;
                    else if(j>=train&&mode==DriftMode.Stopped)factor=0;
                    double x=dx*factor+.6*rng.NextDouble()-.3,y=.6*rng.NextDouble()-.3;
                    var row=j<train?fit.Compare(time,dx,0,x,y,true):fit.Compare(time,0,dx,y,x,true);
                    // Evaluate a control which omits only the recent loss comparison.
                    double age=Math.Exp(-ms/45000.0);
                    double baseLoss=x*x+y*y,estimate=row.Estimated*row.Estimated;
                    bool use=n*age>=1&&n*n>=6*squares&&advantage>0;
                    n=n*age+1;squares=squares*age*age+1;
                    advantage=age*advantage+baseLoss-estimate;
                    if(j<train)continue;
                    longOnly+=use?estimate:baseLoss;
                    double loss=row.Reliable?estimate:baseLoss;
                    hold+=baseLoss;constant+=(x-dx)*(x-dx)+y*y;adjusted+=loss;
                    if(j<train+8)first+=loss-baseLoss;
                    if(j>=train+test-8)last+=loss-baseLoss;
                    if(!row.Reliable)quiet++;
                    if(row.Evidence>0)better++;
                    if(row.Evidence<0)worse++;
                }
            }
            int count=runs*test;
            first/=8*runs;last/=8*runs;
            Console.WriteLine("    Drift {0} n {1} hold {2:F6} constant {3:F6} learned {4:F6} first {5:F6} last {6:F6} neutral {7} support {8} conflict {9} slow {10:F6}",
                mode,count,hold/count,constant/count,adjusted/count,first,last,quiet,better,worse,longOnly/count);
            if(mode==DriftMode.Steady)Check(adjusted<constant&&adjusted<hold&&better>worse,
                "Hız ilişkisi korunduğunda yön değişse de öğrenilen tahmin son konumu ve sabit hızı geçiyor");
            if(mode==DriftMode.Reversed)Check(first>0&&last<0&&worse>0&&better>0&&adjusted<longOnly,
                "Önceki hareket beklentisi yön ilişkisi tersine dönünce önce yanıltıyor, sonra uyum sağlıyor");
            if(mode==DriftMode.Mixed)Check(quiet>count/2,
                "Düzensiz yön değişiminde eski konum çoğu kez daha güvenilir kalıyor");
            if(mode==DriftMode.Stopped)Check(adjusted>hold&&first>last&&adjusted<longOnly,
                "Hareket durduğunda önceki hız belleğinin yanılma maliyeti saklanmıyor");
        }
        static void FormDriftChecks(DateTime at){
            DriftReference(at);DriftLimits(at);DriftClock(at);DriftOvals(at);
            foreach(DriftMode mode in Enum.GetValues(typeof(DriftMode)))DriftAdaptation(at,mode);
        }
    }
}
