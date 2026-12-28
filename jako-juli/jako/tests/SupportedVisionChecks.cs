using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static float[] ResidualView(float[] visible,float[] background,int mask,double amount){
            var sample=visible.ToArray();
            for(int i=0;i<sample.Length;i++)if((mask&(1<<(i/8)))==0)
                sample[i]=(float)(background[i]*amount);
            return FaceModel.Normalize(sample);
        }

        static void SupportedVisionChecks(){
            var x=BandTest(1);var y=BandTest(0);
            int cases=0,sparse=0,completed=0;
            double oldHidden=0,newHidden=0,maxError=0;
            foreach(double level in new[]{1e-12,1e-8,1e-6,1e-5,1e-4})
            for(int shift=0;shift<16;shift++){
                int half=0,five=0;
                for(int j=0;j<8;j++){
                    int bit=1<<((shift+j)%16);
                    half|=bit;if(j<5)five|=bit;
                }
                var weak=ResidualView(x,y,five,level);
                if(VisualEngram.Usable(weak)||VisualEngram.Integrate(null,weak,.24)!=null||
                    VisualEngram.Integrate(x,weak,.24)!=null)
                    throw new Exception("Beş yön ve kalıntı yeterli sayıldı");
                sparse++;
                foreach(bool flip in new[]{false,true}){
                    var sample=ResidualView(flip?y:x,y,half,level);
                    var copy=sample.ToArray();
                    var reference=VisibleBands(flip?y:x,half);
                    var first=VisualEngram.Integrate(null,sample,.24);
                    if(first==null||!VisualEngram.Usable(sample)||VisualEngram.VisibleMask(sample)!=half||
                        !Near(FaceModel.Similarity(first,reference),1))
                        throw new Exception("İlk yarım görünüm bozuldu");
                    foreach(double cue in new[]{0,.24,1}){
                        var clean=new float[128];var actual=new float[128];
                        VisualRecall.Complete(x,reference,cue,clean);
                        VisualRecall.Complete(x,sample,cue,actual);
                        for(int j=0;j<128;j++){
                            bool observed=(half&(1<<(j/8)))!=0;
                            if(observed?actual[j]!=sample[j]:first[j]!=0||Math.Abs(actual[j]-clean[j])>1e-6)
                                throw new Exception("Tamamlama eksik hücreyi ölçüm sandı");
                        }
                        completed++;
                    }
                    // Every band has a nonzero entry, so the former learner
                    // always followed the full-view branch on this input.
                    var old=x;var learned=x;
                    for(int t=1;t<=24;t++){
                        double eta=.24/Math.Sqrt(1+.04*t);
                        old=DenseUpdate(old,sample,eta);
                        learned=VisualEngram.Integrate(learned,sample,eta);
                    }
                    double err;
                    if(!VisualRecall.CompareVisible(reference,learned,out err)||!sample.SequenceEqual(copy))
                        throw new Exception("Açık bölge değerlendirmesi kayboldu");
                    maxError=Math.Max(maxError,err);
                    for(int j=0;j<128;j++)if((half&(1<<(j/8)))==0){
                        oldHidden+=(double)old[j]*old[j];newHidden+=(double)learned[j]*learned[j];
                        if(Math.Abs(learned[j]-x[j])>1e-6)throw new Exception("Görülmeyen bölge değişti");
                    }
                    cases++;
                }
            }
            Console.WriteLine("    Örtülü yarı · {0} dizi, eski {1:F8}, yeni {2:F8}, görünen hata en çok {3:F7}",
                cases,oldHidden/cases,newHidden/cases,maxError);
            Check(cases==160&&oldHidden/cases<.0001&&Near(newHidden/cases,.5)&&maxError<.0001,
                "24 karşılaşmada örtülü yarı korunuyor ve gözlenen yarıdaki yeni yön öğreniliyor");
            Check(sparse==80&&completed==480,
                "80 yetersiz örnek öğrenilmiyor, 480 tamamlamada görünen hücreler yerinde kalıyor");
            FaintOrientationChecks(x,y);
            SparseReviewChecks(x,y);
            InvalidVisualClocks(x,y);
        }

        // The stripe fixtures have eight strong upper cells in a unit-normalized
        // pattern. Check the lower half directly, independently of the matcher.
        static int VisibleStripeMask(float[] view,out int count){
            int mask=0;count=0;
            for(int k=64;k<128;k+=8){
                double power=0;
                for(int i=k;i<k+8;i++)power+=(double)view[i]*view[i];
                if(power>1e-7/16){mask|=1<<(k/8);count++;}
            }
            return mask;
        }
        static void FaintOrientationChecks(float[] original,float[] changed){
            var target=VisibleBands(changed,65280);var top=VisibleBands(original,255);
            int total=0,lowError=0,recovered=0,undercovered=0;
            foreach(double amplitude in new[]{8.2,8.25,8.3,8.35,8.4,8.5,8.75,9,9.5,10,11,13,17,25,70})
            for(int j=0;j<64;j++){
                var view=VisualEngram.Encode(TextureSample(Texture.Stripe,amplitude,new Random(j),Math.PI*2*j/64));
                double err;
                if(!GlobalOrientationComparison(target,view,out err))continue;
                int visible;int mask=VisibleStripeMask(view,out visible);
                // A hidden stripe was never observed. Score only changing
                // regions that were in the input, then present the full view.
                var observed=VisibleBands(changed,mask);var trace=original;
                for(int t=1;t<=24;t++)trace=VisualEngram.Integrate(trace,view,.24/Math.Sqrt(1+.04*t));
                bool comparable=VisualRecall.CompareVisible(observed,trace,out err);
                if(comparable!=(visible>=6))throw new Exception("Soluk yön, gözlenen alan sayısına göre karşılaştırılamadı");
                if(comparable){
                    if(err>.15||amplitude>=8.3&&err>=.03)throw new Exception("Görünen soluk yön belleğe geçmedi");
                    if(err<.03)lowError++;
                }else undercovered++;
                if(!VisualRecall.CompareVisible(top,trace,out err)||err>.001)
                    throw new Exception("Güçlü bölgenin yönü bozuldu");
                for(int t=25;t<=48;t++)trace=VisualEngram.Integrate(trace,changed,.24/Math.Sqrt(1+.04*t));
                if(FaceModel.Similarity(trace,changed)>.998)recovered++;
                total++;
            }
            Console.WriteLine("    Soluk yön · {0} karşılaştırma, {1} yetersiz alan, hata < 0,03 olan {2}, net görünümde öğrenen {3}",
                total-undercovered,undercovered,lowError,recovered);
            Check(total-undercovered>=792&&undercovered>0&&lowError>=778&&recovered==total,
                "Soluk ama düzenli yönler değerlendiriliyor, açık görüntü geri geldiğinde yön değişimi öğrenilebiliyor");
        }

        static void SparseReviewChecks(float[] x,float[] y){
            int n=0;
            foreach(double amount in new[]{1e-12,1e-6,1e-4})
            foreach(int count in new[]{1,3,5})
            foreach(bool change in new[]{false,true})
            foreach(bool later in new[]{true,false}){
                Person p;var b=WordExpectation(out p);var r=b.Attention.Recall;var link=p.SoundLinks.Single();
                var track=new object();var protectedView=p.Engram.ProtectedWeights;var pattern=p.Engram.Pattern;
                var expected=r.Activity.ToArray();int seed=b.Seed;var action=b.Action;var id=p.Vector.ToArray();
                var weak=ResidualView(change?x:y,y,(1<<count)-1,amount);
                At(b,151);r.See(b,p,p.Vector,weak,151,track);
                if(p.Engram.Tests!=0||link.Probes!=0||p.Engram.Pattern!=pattern||
                    p.Engram.ProtectedWeights!=protectedView||!expected.SequenceEqual(r.Activity))
                    throw new Exception("Kalıntı ilk karşılaşmayı tüketti");
                At(b,151.25);r.See(b,p,p.Vector,later?(change?y:x):weak,151.25,track);
                if(p.Engram.Encounters!=(later?2:1)||p.Engram.Tests!=(later?1:0)||link.Probes!=p.Engram.Tests||
                    !Near(p.Engram.Error,later&&change?4.0/7:0)||!id.SequenceEqual(p.Vector)||
                    b.Seed!=seed||b.Action!=action)
                    throw new Exception("Yetersiz görünüm sonraki sözcük sınamasına karıştı");
                n++;
            }
            Check(n==36,"36 ses–yüz dizisinde yetersiz ilk kare karşılaşmayı veya sözcük sınamasını tüketmiyor");
        }

        static void InvalidVisualClocks(float[] x,float[] y){
            var trace=new VisualEngram();trace.Learn(x,10,1);
            var pattern=trace.Pattern;var saved=trace.ProtectedWeights;
            foreach(double value in new[]{double.NaN,double.PositiveInfinity,double.NegativeInfinity,-1,0}){
                trace.Learn(y,value,1);trace.Learn(y,50,value);
            }
            if(trace.Encounters!=1||trace.Last!=10||trace.Pattern!=pattern||trace.ProtectedWeights!=saved)
                throw new Exception("Geçersiz ölçüm son güvenilir izi değiştirdi");
            trace.Learn(y,40,1);
            Check(trace.Encounters==2&&trace.Last==40&&trace.Pattern!=pattern,
                "Geçersiz saat ve öğrenme katsayısı bir sonraki geçerli görsel karşılaşmayı engellemiyor");
        }
    }
}
