using System;
using System.IO;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static float[] VisibleBands(float[] x,int mask){
            var view=x.ToArray();
            for(int k=0;k<16;k++)if((mask&(1<<k))==0)Array.Clear(view,k*8,8);
            return FaceModel.Normalize(view);
        }
        static float[] DenseUpdate(float[] old,float[] view,double eta){
            var next=view.ToArray();
            for(int i=0;i<next.Length;i++)next[i]=(float)(old[i]+eta*(view[i]-old[i]));
            return FaceModel.Normalize(next);
        }
        static double HiddenPower(float[] x){return x.Skip(64).Sum(v=>(double)v*v);}
        static void PartialLearningChecks(string dir){
            var original=BandTest(1);var changed=BandTest(0);
            var half=VisibleBands(original,255);var opposite=VisibleBands(changed,255);
            var b=Fresh();var p=SpeakerOwner(b);var recall=b.Attention.Recall;
            var identity=p.Vector.ToArray();int seed=b.Seed;var action=b.Action;
            for(int t=1;t<=24;t++){
                At(b,30+40*t);recall.See(b,p,p.Vector,half);
                At(b,31+40*t);recall.See(b,p,p.Vector,opposite);
            }
            Check(p.Engram.Encounters==25&&Near(FaceModel.Similarity(p.Engram.Pattern,original),1)&&
                Near(HiddenPower(p.Engram.Pattern),HiddenPower(original))&&
                identity.SequenceEqual(p.Vector)&&seed==b.Seed&&action==b.Action,
                "24 yarım görünüm gizli yönleri silmiyor, bir saniye sonraki görüntü yeni karşılaşma olmuyor");
            var saved=new Store(Path.Combine(dir,"kismi-yonler"));saved.Save(b);
            var loaded=Store.Read(saved.FileName).People.Single();
            Check(loaded.Engram.Pattern==null&&loaded.Engram.Encounters==25,
                "Kısmi öğrenmeden sonra yön hücreleri kayıt dönüşünde kilitli");
            loaded.Unlock();
            var before=loaded.Engram.Pattern;
            loaded.Engram.Learn(opposite,1019,1);
            Check(loaded.Engram.Pattern==before,"29 saniyelik tekrar kayıt dönüşünde de öğrenmeyi hızlandırmıyor");
            loaded.Engram.Learn(opposite,1020,1);p.Engram.Learn(opposite,1020,1);
            Check(loaded.Engram.Encounters==26&&loaded.Engram.Pattern.SequenceEqual(p.Engram.Pattern)&&
                !loaded.Engram.Pattern.SequenceEqual(before),"30 saniye sonra gelen yeni yönler kayıt dönüşünde aynı biçimde öğreniliyor");

            var trace=new VisualEngram();var tiny=VisibleBands(original,31);
            trace.Learn(tiny,0,1);trace.Learn(half,1,1);trace.Learn(tiny,31,1);
            Check(trace.Encounters==1&&trace.Last==1&&HiddenPower(trace.Pattern)==0,
                "Beş bölge ilk veya sonraki iz için yetmiyor, eksik ilk görünüm hayali hücre üretmiyor");
            trace.Learn(VisibleBands(original,65280),41,1);
            Check(trace.Encounters==2&&Near(HiddenPower(trace.Pattern),.5)&&
                FaceModel.Similarity(trace.Pattern,original)>.99999,
                "Tamamlayıcı iki ayrı yarı ilk kez görülünce ikisi de bellekte temsil ediliyor");
            var weak=VisibleBands(original,0xff80);for(int i=56;i<64;i++)weak[i]*=1e-12f;
            FaceModel.Normalize(weak);var joined=VisualEngram.Integrate(half,weak,.24);
            Check(HiddenPower(joined)>.4&&HiddenPower(joined)<.6&&Near(FaceModel.Similarity(joined,joined),1),
                "Tek ve çok zayıf ortak bölge yeni hücrelerin ölçeğini belirlemiyor");
            var full=original;
            for(int t=1;t<=64;t++){
                var view=t%3==0?original:changed;double eta=.24/Math.Sqrt(1+.04*t);
                var result=VisualEngram.Integrate(full,view,eta);
                if(!result.SequenceEqual(DenseUpdate(full,view,eta)))throw new Exception("Tam görünüm farkı "+t);
                full=result;
            }
            Check(true,"64 tam görünüm güncellemesi eski hesapla hücre hücre aynı");
            foreach(double contrast in new[]{.2,.5,1,2,5}){
                var first=original.ToArray();
                for(int i=0;i<64;i++)first[i]=(float)(first[i]*contrast);
                FaceModel.Normalize(first);var learned=first;
                for(int t=1;t<=24;t++)learned=VisualEngram.Integrate(learned,opposite,.24/Math.Sqrt(1+.04*t));
                double error;
                if(!Near(HiddenPower(first),HiddenPower(learned))||
                    !VisualRecall.CompareVisible(learned,opposite,out error)||error>.0001||
                    !learned.Skip(64).Zip(first.Skip(64),(a,c)=>Near(a,c)).All(x=>x))
                    throw new Exception("Kısmi yön değişimi "+contrast);
            }
            Check(true,"Beş kontrastta görünür bölge yeni yönü öğreniyor, gizli yarının yönleri ve ağırlığı korunuyor");
            BandOverlapStudy(original,changed);
        }
        // The false bands here are real nonzero input. They are not marked
        // as missing for the learner. Report regressions as well as means.
        static void BandOverlapStudy(float[] original,float[] other){
            foreach(int falseBands in new[]{0,1,3}){
                double denseLoss=0,loss=0,worst=0;int count=0,better=0,worse=0;
                var random=new Random(734612);
                for(int n=0;n<=16;n++)for(int run=0;run<24;run++){
                    int first=n<6?8:(16+n)/2,second=16-first+n;
                    var order=Enumerable.Range(0,16).OrderBy(i=>random.Next()).ToArray();
                    int maskA=order.Take(first).Sum(i=>1<<i),maskB=order.Skip(16-second).Sum(i=>1<<i);
                    var learned=VisibleBands(original,maskA);var dense=learned;
                    for(int t=1;t<=216;t++){
                        int mask=t%2==0?maskA:maskB;
                        var sample=VisibleBands(original,mask);
                        foreach(int i in order.Where(i=>(mask&(1<<i))==0).OrderBy(i=>random.Next()).Take(falseBands))
                            Array.Copy(other,8*i,sample,8*i,8);
                        FaceModel.Normalize(sample);double eta=.24/Math.Sqrt(1+.04*t);
                        dense=DenseUpdate(dense,sample,eta);
                        learned=VisualEngram.Integrate(learned,sample,eta);
                    }
                    double delta=1-FaceModel.Similarity(learned,original),baseline=1-FaceModel.Similarity(dense,original);
                    if(delta+1e-6<baseline)better++;
                    if(delta>baseline+1e-6)worse++;
                    denseLoss+=baseline;loss+=delta;worst=Math.Max(worst,delta);count++;
                }
                Console.WriteLine("Kısmi iz · {0} sahte bölgeye kadar · {1} dizi · eski {2:F7} · yeni {3:F7} · en yüksek {4:F7} · iyi {5} · kötü {6}",
                    falseBands,count,denseLoss/count,loss/count,worst,better,worse);
                Check(count==408&&loss<denseLoss&&worst<(falseBands==0?.00001:.15),
                    "0–16 ortak bölgede 216 gözlem sonrası ortalama yön hatası azaldı · ek yanlış bölge üst sınırı "+falseBands);
            }
        }
    }
}
