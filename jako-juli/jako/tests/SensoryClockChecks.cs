using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Replay the same observation times at many ages, up to 70 years.
        // The offsets are in seconds and the controls flank each boundary
        // by one microsecond. No repeated addition of frame intervals.
        static void SensoryClockChecks(){
            int duplicate=0,gap=0,coincident=0,deadline=0,reading=0,count=0,offBoundary=0;
            foreach(double start in new[]{0.0,.02,.1,1,3.17,10,32,60,101,1024,3600,86400,86400.19,
                1e6,1e7,1e8,1e9,2209032000.0})
            for(int channel=0;channel<SensoryCircuit.Channels;channel++)
            foreach(int side in new[]{-1,0,1}){
                int old=duplicate+gap+coincident+deadline+reading;
                double shift=side*.000001,zero=start+.1;
                int next=(channel+1)%SensoryCircuit.Channels;
                foreach(int kind in new[]{0,1,2,3}){
                    var net=new SensoryCircuit();var seq=new SensoryTrace();
                    seq.Sample(net,start,0,1);seq.Sample(net,zero,1<<channel,1);
                    double delay=kind==0?(channel==FaceCue?1.5:.65):kind==1?.4:kind==2?.1:5;
                    if(kind==0||kind==3){
                        int pieces=kind==0?8:25;
                        for(int j=1;j<pieces;j++)seq.Sample(net,start+(.1+j*delay/pieces),0,1);
                    }
                    double stamp=start+(.1+delay+shift);
                    int target=kind==0?channel:next;
                    seq.Sample(net,stamp,1<<target,1);
                    seq.Sample(net,stamp,1<<target,1);
                    seq.Sample(net,stamp+.15,0,1);
                    var row=net.Find(-1,channel);bool learned=row!=null&&row.Weights.Sum()>.01;
                    if(row!=null&&row.Trials!=1)throw new Exception("Aynı uyarı iki iz bıraktı");
                    if(kind==0&&learned!=(side>0))duplicate++;
                    if(kind==1&&learned!=(side<=0))gap++;
                    if(kind==2&&learned!=(side>=0))coincident++;
                    if(kind==3&&(learned!=(side<=0)||row==null))deadline++;
                }
                var c=new SensoryCircuit();var t=new SensoryTrace();
                c.Update(-1,channel,new SensoryPulse(next,.25),1);
                t.Sample(c,start,0,1);t.Sample(c,zero,1<<channel,1);
                double read=start+(.2+shift);t.Sample(c,read,0,1);
                if((t.Prediction(next,read)>.01)!=(side>=0))reading++;
                if(side!=0)offBoundary+=duplicate+gap+coincident+deadline+reading-old;
                count++;
            }
            Console.WriteLine("    Saat · {0} dizi, tekrar {1}, kesinti {2}, ortak {3}, süre sonu {4}, okuma {5}, yan kontroller {6}",
                count,duplicate,gap,coincident,deadline,reading,offBoundary);
            Check(count==540&&duplicate+gap+coincident+deadline+reading==0,
                "On duyunun zaman sınırları farklı yaşlarda ve iki yandaki birer mikrosaniyede aynı kalıyor");
        }
    }
}
