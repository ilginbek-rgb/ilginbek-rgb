using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void CloseCueChecks(){
            int timed=0;
            foreach(double gap in new[]{-15,-5,-1,-.001,0,.001,1,5,15})
            foreach(bool reverse in new[]{false,true}){
                var b=Fresh();var p=SpeakerOwner(b);b.Attention.Speaker.Enabled=false;
                var other=new Person{Vector=SpeechAxis(9).Cells};b.People.Add(other);
                var memory=b.Mind.Language;var scene=new double[LanguageMemory.Dimensions];
                var a=Symbol('a');var z=Symbol('z');
                foreach(double t in new[]{100.0,140.0,180.0,220.0}){
                    At(b,t);
                    if(gap==0)memory.Learn(b,new[]{a,z},scene,t,"deney",p);
                    else{
                        memory.Learn(b,new[]{gap>0?a:z},scene,t,"deney",p);
                        At(b,t+Math.Abs(gap));
                        memory.Learn(b,new[]{gap>0?z:a},scene,b.ObservationTime,"deney",p);
                    }
                }
                if(reverse)p.SoundLinks.Reverse();
                var recall=b.Attention.Recall;recall.Clear();b.VisiblePerson=null;b.PersonSeen=false;
                var numbers=p.SoundLinks.Select(l=>l.Number).ToArray();
                At(b,240);recall.Cue(b,240,10240,numbers);
                At(b,241);recall.See(b,other,other.Vector,BandTest(0),10241);
                At(b,280);recall.Cue(b,280,10280,numbers);
                double basis=p.SoundLinks.Max(l=>l.EvidenceAt(b,280))*4/6;
                if(p.Engram.Tests!=1||p.SoundLinks.Any(l=>Math.Abs(l.ReviewMass-.5)>.0001)||
                    Math.Abs(recall.Anticipation(280)/basis-8.0/9)>.00002)throw new Exception("Küçük saat farkı "+gap);
                timed++;
            }
            Check(timed==18,"Eşit geçmişli iki ipucunda 1 ms–15 s zaman farkı bütün hatayı son sözcüğe yüklemiyor");
            HeldOutCueChecks();
            DelayedCueCredit();
            PriorCueErrors();
        }

        // Evaluate on histories and relative signal gaps separate from the
        // original timing examples. Also measure spill onto a valid solo cue.
        static void HeldOutCueChecks(){
            int trials=0,errors=0;double priorPeak=0,newPeak=0,priorCost=0,newCost=0;
            foreach(int first in new[]{1,5,12,24})
            foreach(int second in new[]{0,2,6,19})
            foreach(double gap in new[]{0,1e-8,.0003,.008,.035,.066,.13,.18,.26,.4})
            foreach(bool swap in new[]{false,true})
            foreach(bool wrong in new[]{false,true}){
                Person p,rival;var b=LinkedCues(2,out p,out rival);var recall=b.Attention.Recall;
                var pair=p.SoundLinks.Where(l=>l.Pairings==4).ToArray();
                var x=pair[0];var y=pair[1];x.Probes=first;y.Probes=second;
                double sx=swap?1-gap:1,sy=swap?1:1-gap;x.Strength*=sx;y.Strength*=sy;
                if(swap){p.SoundLinks.Reverse();b.People.Reverse();}
                At(b,230);recall.Cue(b,230,230,new[]{x.Number,y.Number,x.Number});
                if(x.ReviewMass!=first||y.ReviewMass!=second||p.Engram.Tests!=0)throw new Exception("Gözlemden önce kanıt");
                var seen=wrong?rival:p;At(b,231);recall.See(b,seen,seen.Vector,BandTest(1),231);
                double wx=x.ReviewMass-first,wy=y.ReviewMass-second;
                if(p.Engram.Tests!=1||!Near(wx+wy,1)||wx<0||wy<0||rival.SoundLinks.Single().ReviewMass!=0||
                    p.SoundLinks.Single(l=>l.Pairings==2).ReviewMass!=0||gap==0&&!Near(wx,wy)||
                    gap>.20&&(swap?wx:wy)>0||gap<=1e-8&&Math.Abs(wx-wy)>.000001)
                    throw new Exception("Paylaşım "+first+" "+second+" "+gap+" "+swap);
                double lossX=x.PredictionError*x.ReviewMass/(x.ReviewMass+4);
                double lossY=y.PredictionError*y.ReviewMass/(y.ReviewMass+4);
                if(!wrong){
                    if(!Near(lossX+lossY,0))throw new Exception("Doğru görüntüye yanlış hata");
                }else{
                    double oldX=gap==0?.5:swap?0:1,oldY=1-oldX;
                    double priorX=oldX/Math.Min(12,first+oldX)*(first+oldX)/(first+oldX+4);
                    double priorY=oldY==0?0:oldY/Math.Min(12,second+oldY)*(second+oldY)/(second+oldY+4);
                    priorPeak+=Math.Max(sx*(1-priorX),sy*(1-priorY));newPeak+=Math.Max(sx*(1-lossX),sy*(1-lossY));
                    priorCost+=priorX;newCost+=lossX;errors++;
                }
                trials++;
            }
            Console.WriteLine("    Ortak yanlış beklenti {0:F6} → {1:F6}, geçerli tek bağdaki kayıp {2:F6} → {3:F6}",
                priorPeak/errors,newPeak/errors,priorCost/errors,newCost/errors);
            Check(trials==640&&errors==320&&newPeak<priorPeak&&newCost-priorCost<priorPeak-newPeak,
                "640 ayrı dizide ortak yanlış beklentideki azalma, tek sözcüğe taşınan ek kayıptan büyük");
        }

        static void DelayedCueCredit(){
            int frozen=0;
            foreach(bool change in new[]{false,true}){
                Person p,rival;var b=LinkedCues(2,out p,out rival);var recall=b.Attention.Recall;
                var pair=p.SoundLinks.Where(l=>l.Pairings==4).ToArray();var x=pair[0];var y=pair[1];
                y.Strength*=.9;
                At(b,230);recall.Cue(b,230,230,new[]{x.Number,y.Number});
                if(change){p.SoundLinks.Reverse();x.Strength*=.25;}
                At(b,231);recall.See(b,p,p.Vector,null,231);
                At(b,232);recall.See(b,p,p.Vector,BandTest(0),232);
                if(Near(x.ReviewMass,2.0/3)&&Near(y.ReviewMass,1.0/3)&&p.Engram.Tests==1)frozen++;
            }
            Check(frozen==2,"Görüntü netleşene kadar bağ güçleri değişse de ilk tahminin payları korunuyor");
        }

        static void PriorCueErrors(){
            var b=Fresh();int valid=0;
            foreach(int n in new[]{0,1,3,11,12,20,1000000000})
            foreach(double shared in new[]{0,.5})
            foreach(double error in new[]{0,.25,.9,1}){
                var link=new SoundLink{Strength=.8,Pairings=4,Updated=100,Probes=n,SharedProbes=shared,PredictionError=error};
                double estimate,unused;
                double before=link.RecallSignal(b,120,out estimate);
                if(link.ReviewMass!=n+shared||link.PredictionError!=error||estimate>before+1e-12)
                    throw new Exception("Varsayımsal sınama");
                link.Review(1,1);
                if(Near(estimate,link.RecallSignal(b,120,out unused)))valid++;
            }
            Check(valid==56,"Karşı örnek hesabı 56 farklı geçmişte kaydı değiştirmeden gerçek güncellemenin etkisini ölçüyor");
            Person p,rival;b=LinkedCues(2,out p,out rival);var recall=b.Attention.Recall;
            var pair=p.SoundLinks.Where(l=>l.Pairings==4).ToArray();
            var x=pair[0];var y=pair[1];x.Probes=2;x.PredictionError=1;x.Strength=.81;y.Strength=.486;
            At(b,230);recall.Cue(b,230,230,new[]{x.Number,y.Number});At(b,231);
            recall.See(b,p,p.Vector,BandTest(1),231);
            Check(p.Engram.Tests==1&&Near(x.SharedProbes,10.0/13)&&Near(y.SharedProbes,3.0/13)&&
                x.Probes==2&&Near(x.PredictionError,13.0/18)&&Near(y.PredictionError,0),
                "Yeni doğrulama geçmiş iki hatayı silmeden azaltıyor, ortak kanıt toplamı bir kalıyor");
        }
    }
}
