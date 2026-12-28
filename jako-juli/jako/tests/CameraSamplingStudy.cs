using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Offline counterfactual only. Given capture times, what fraction of
        // possible onsets of a duration-d object allow two consecutive views?
        // A pair at a,b covers onsets in [b-d,a]. Merge overlapping intervals.
        static double ObservableFraction(List<int> times,int duration){
            int limit=6000-duration,covered=0,end=0;
            for(int i=1;i<times.Count;i++){
                int left=Math.Max(end,times[i]-duration),right=Math.Min(limit,times[i-1]);
                covered+=Math.Max(0,right-left);
                end=Math.Max(end,right);
            }
            return (double)covered/limit;
        }
        sealed class SamplingCounts {
            public int Seen,Missed,Empty,FalsePositive,LostPresent,LostEmpty,LostOther;
            public int Lost{get{return LostPresent+LostEmpty;}}
            public void Count(bool actual,bool hit,bool other,bool accepted){
                if(!accepted){
                    if(actual)LostPresent++;else LostEmpty++;
                    if(other)LostOther++;
                }else if(actual){if(hit)Seen++;else Missed++;}
                else if(hit)FalsePositive++;else Empty++;
            }
            public override string ToString(){
                return String.Format("olumlu {0}, yanlış yokluk {1}, boş {2}, yanlış olumlu {3}, dışarıda {4}/{5}, diğer nesne kaybı {6}",
                    Seen,Missed,Empty,FalsePositive,LostPresent,LostEmpty,LostOther);
            }
        }
        static SamplingCounts[] SamplingRun(string mode){
            var counts=Enumerable.Range(0,4).Select(_=>new SamplingCounts()).ToArray();
            for(int i=0;i<128;i++)foreach(bool actual in new[]{true,false}){
                // Preserve the pooled distribution of capture times even when
                // difficulty and presence are deliberately confounded.
                bool slow=mode=="slow-present"?actual:mode=="fast-present"?!actual:i%2==0;
                var rng=new Random(611953+(i/2)*1009);
                int duration=mode=="short"?1500:3000;
                int onset=1+rng.Next(6000-duration);
                var b=Fresh();var scenes=b.Attention.Language;
                CoverageFrame(b,0);
                var item=scenes.Begin(b,"s");
                scenes.Recognized(b,item,new List<HeardWord>{Symbol('x')});
                var times=new List<int>();int next=1250,hints=0;
                for(int t=0;t<=6000;t+=rng.Next(220,271)){
                    if(t<next||mode=="gap"&&t>=1500&&t<=5500)continue;
                    int delay=slow?rng.Next(1700,2351):rng.Next(125,1176);
                    next=t+Math.Max(1250,delay);
                    bool shown=actual?t>=onset&&t<=onset+duration:
                        mode=="double-noise"?times.Count<2:i%4==0&&times.Count==0;
                    var objects=new List<RoomItem>{new RoomItem{Class=42,X=-.2}};
                    if(shown){hints++;objects.Add(new RoomItem{Class=41,X=.2});}
                    times.Add(t);At(b,CoverageOrigin+(t+delay)/1000.0);
                    CameraView(b,objects.ToArray(),delay/1000.0,TimeSpan.FromMilliseconds(20000+t));
                    scenes.Tick(b);
                }
                At(b,CoverageOrigin+10);scenes.Tick(b);
                var pool=b.Mind.Language.ReceptivePool;
                bool eligible=pool.Windows[2]==1,hit=pool.Present[TrendCue]==1,other=pool.Present[TrendCue+1]==1;
                if(eligible!=other||pool.Windows[0]!=1)throw new Exception("Bağımsız nesne veya sözcük gözlemi tutarsız");
                counts[0].Count(actual,hit,other,eligible);
                counts[1].Count(actual,hit,other,eligible&&hints!=1);
                counts[2].Count(actual,hit,other,eligible&&times.Count(t=>t>=3500)>=2);
                counts[3].Count(actual,hit,other,eligible&&ObservableFraction(times,3000)>=.5);
            }
            Console.WriteLine("    Görsel örnekleme · {0} · mevcut {1} · tek kareyi ele {2} · son aralık {3} · süre kapsamı {4}",
                mode,counts[0],counts[1],counts[2],counts[3]);
            return counts;
        }
        static void CameraSamplingStudy(){
            Check(Near(ObservableFraction(new List<int>{1000,2000,3000,4000,5000},3000),1)&&
                Near(ObservableFraction(new List<int>{1000,3000,5000},3000),2.0/3)&&
                ObservableFraction(new List<int>{1000,3500},1500)==0,
                "Yakalama aralıkları birleşirken örtüşen süre bir kez sayılıyor");
            var paired=SamplingRun("paired");var shortView=SamplingRun("short");
            var slow=SamplingRun("slow-present");var fast=SamplingRun("fast-present");
            var gap=SamplingRun("gap");var noise=SamplingRun("double-noise");
            Check(paired[0].FalsePositive==0&&paired[0].Lost==0&&paired[0].Empty==128&&
                paired[3].LostPresent==paired[3].LostEmpty&&shortView[3].Lost==paired[3].Lost&&
                shortView[0].Missed>paired[0].Missed&&paired[3].LostOther==paired[3].Lost&&paired[3].LostOther>0,
                "Eşlenik zaman çizelgesinde sınıflar eşit elense bile kısa görünüm ve ikinci nesne kaybı ayrı ölçülüyor");
            Check(slow[3].Lost==fast[3].Lost&&slow[3].Lost==paired[3].Lost&&
                slow[3].LostPresent==fast[3].LostEmpty&&slow[3].LostPresent>slow[3].LostEmpty,
                "Aynı toplam zaman dağılımında yavaşlık nesneye bağlıysa yalnız zamana göre eleme de yanlı");
            Check(gap[0].Lost==256&&gap[0].FalsePositive==0&&gap[0].Missed==0&&noise[0].FalsePositive>0,
                "Kesinti yokluk sayılmıyor, ardışık iki hatalı saptama ise tek kare denetimini aşabiliyor");
        }
    }
}
