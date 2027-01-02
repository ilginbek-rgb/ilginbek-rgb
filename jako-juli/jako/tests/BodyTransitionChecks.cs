using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static double TransitionMass(List<int> row){
            double sum=0;
            for(int i=0;i<row.Count;i++)sum+=Math.Pow(.95,i);
            return sum;
        }
        // Direct reconstruction from the individual episodes. The online
        // observer has only discounted totals for nine predecessor pairs.
        static void VerifyTransition(List<int> row,BodyDirections.Distribution actual,double common){
            double factor=common/TransitionMass(row);
            for(int sign=-1;sign<=1;sign++){
                double count=.5;
                for(int i=0;i<row.Count;i++)
                    if(row[i]==sign)count+=factor*Math.Pow(.95,row.Count-1-i);
                double p=sign<0?actual.Opposite:sign>0?actual.Same:actual.Still;
                if(!NearToe(count/(common+1.5),p))throw new Exception("Unmatched predecessor probabilities");
            }
        }
        static void TransitionClockChecks(){
            var order=new BodyOrder();var rng=new Random(51879);
            var rows=Enumerable.Range(0,15).Select(i=>new List<int>()).ToArray();
            int first=-1,last=-1,seen=0,skipped=0,unseen=0;
            int bit=1<<12;
            var a=new double[7];var b=new double[7];
            a[2]=a[5]=.5;b[2]=.25;
            for(int n=0;n<480;n++){
                int cue=rng.Next(3),sign=rng.Next(3);
                double onset=n*2;
                var f=order.Freeze(cue,onset);
                if((last<0)!=(f==null))throw new Exception("Joined across an interruption");
                var matched=rows[12+cue];
                var history=first<0?null:rows[3*first+last];
                bool fallback=history!=null&&history.Count==0;
                if(fallback)history=rows[9+last];
                double common=history==null?0:Math.Min(TransitionMass(matched),TransitionMass(history));
                if((common>0)!=(f!=null&&(f.TransitionComparable&bit)!=0))
                    throw new Exception("Incomplete transition accepted");
                if(common>0){
                    seen|=1<<(3*first+last);
                    if(fallback)unseen++;
                    if(((f.UnseenTransition&bit)!=0)!=fallback||fallback&&(f.TransitionSupported&bit)!=0)
                        throw new Exception("Previously unseen transition reported as supported");
                    VerifyTransition(matched,f.TransitionCue[12],common);
                    VerifyTransition(history,f.Transition[12],common);
                }
                if(n%31==19||n%41==11){
                    if(n%31==19)order.Interrupt();
                    else order.Observe(cue,onset,onset+1,f,a,null);
                    first=last=-1;skipped++;continue;
                }
                b[5]=.5-.25*(sign-1);
                order.Observe(cue,onset,onset+1,f,a,b);
                if(common>0){
                    VerifyTransition(matched,f.TransitionCue[12],common);
                    VerifyTransition(history,f.Transition[12],common);
                }
                if(first>=0){
                    rows[3*first+last].Add(sign-1);
                    rows[9+last].Add(sign-1);
                    matched.Add(sign-1);
                }
                first=last;last=sign;
                if(order.Freeze(cue,onset+1)!=null)throw new Exception("Outcome available before onset");
            }
            Check(seen==511&&skipped>0&&unseen>0,
                "Dokuz geçişin ağırlığı tek tek gözlemlerden doğrulanıyor, eksik veri ve kesintiler zinciri kırıyor");
        }

        static void TransitionChecks(){
            TransitionClockChecks();
            var a=new OrderResult();var b=new OrderResult();
            if(OrderReplay(1,694815,4,1,a,1,3)!=OrderReplay(1,694815,40,4,b,1,3)||
                a.Shown!=b.Shown||a.Hits!=b.Hits||a.Unseen!=b.Unseen||
                a.Transition!=b.Transition||a.CueMatched!=b.CueMatched)
                throw new Exception("Timing changed transition memory");
            Check(true,"4 ve 40 Hz, yinelenen okumalar ve tek gözlem aynı geçiş puanını ve beden kaydını veriyor");

            for(int layout=0;layout<5;layout++){
                var r=new OrderResult();
                for(int run=0;run<12;run++)OrderReplay(layout,728640+run,4,1,r,1,run%6);
                Console.WriteLine("    Two signs {0} · n {1} cue {2:F6} history {3:F6} run {4}/{5} after {6}/{7} new {8}",
                    layout,r.All,r.CueMatched/r.All,r.Transition/r.All,r.RunHits,r.AfterRun,r.Hits,r.Shown,r.Unseen);
                if(r.All!=2160||r.Shown>r.AfterRun)throw new Exception("Unmatched comparison");
                switch(layout){
                    case 0:
                        Check(r.RunHits==1440&&r.AfterRun==1440&&r.Shown==0&&r.Unseen==0&&NearToe(r.CueMatched,r.Transition),
                            "Her değişim tek gözlem sürse de iki önceki ölçümle açıklanan sıra duyuma mal edilmiyor");
                        break;
                    case 1:
                        Check(r.Hits==r.Shown&&r.Shown>.85*r.AfterRun&&r.Shown>0&&r.Unseen>0,
                            "Sıra karışınca korunan bağ bağımsız gözlemlerle yeniden destekleniyor");
                        break;
                    case 2:
                        Check(r.AfterRun>0&&r.Shown==0&&r.Transition<r.CueMatched,
                            "Beden sırası sürerken duyumlar karışırsa geçmişin açıkladığı örüntü ayırt ediliyor");
                        break;
                    case 3:
                        Check(r.Shown>r.All/4&&r.Shown-r.Hits<r.AfterRun-r.RunHits&&r.Early==0,
                            "Bağ tersine döndüğünde ilk yirmi gözlemde ek iddia yok, sonraki yanlış sayısı düşüyor");
                        break;
                    default:
                        Check(r.AfterRun>0&&r.Shown<r.AfterRun/3,
                            "Bağımsız karıştırmada önceki iki gözlemle karşılaştırma sıklık iddialarını azaltıyor");
                        break;
                }
            }
        }
    }
}
