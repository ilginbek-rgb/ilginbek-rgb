using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void PadStepChecks(){
            var update=new LandingUpdate();
            var cue=new double[4];var weights=new double[12];var candidate=new double[12];
            var first=Enumerable.Repeat(.5,24).ToArray();
            var actual=(double[])first.Clone();
            int offset=12;
            // One pressure point carries information. Its neighbour never
            // changes. Both receive precisely the same number of contacts.
            Action<double> observe=slope=>{
                cue[0]=update.Pairs%2==0?.2:-.2;
                actual[offset]=.5+slope*cue[0];
                update.Predict(cue,first,offset,candidate,weights);
                update.Learn(cue,first,offset,candidate,actual);
            };
            observe(.8);
            Check(update.Confidence.Step(0)==.3&&update.Confidence.Step(1)==.3&&
                Math.Abs(update.Links[0]-.3*.16*.2/.0425)<1e-12,
                "İlk temasın hatası kendi öğrenme hızını belirlemiyor");
            for(int n=1;n<128;n++)observe(.8);
            var history=update.Confidence;
            double prior=update.Links[0],step=history.Step(0);
            Check(prior>.79&&step>0&&step<.1&&history.Step(1)==.3&&update.Links[4]==0,
                "Aynı sayıda inişte yalnız güvenilir basınç bağlantısı daha küçük adımlarla değişiyor");
            observe(-.8);
            double move=prior-update.Links[0],full=.3*(prior+.8)*.04/.0425;
            Check(Math.Abs(move-full*step/.3)<1e-12&&move>0&&move<full/3,
                "Tek aykırı ölçüm önceki basınç bağlantısını sınırlı değiştiriyor");
            double peak=step;
            for(int i=0;i<128;i++){peak=Math.Max(peak,history.Step(0));observe(-.8);}
            Check(peak>step*2&&update.Links[0]<-.79&&history.Step(0)<.1&&update.Valid(258),
                "Kalıcı değişimde bağlantı ters yönde yeniden öğreniliyor");
            Console.WriteLine("    Basınç adımı · {0:F6} · tek sapma {1:F6} / {2:F6} · en büyük adım {3:F6} · son {4:F6}",
                step,move,full,peak,update.Links[0]);

            // The old exact-equality check let a nearly closed grip at
            // 50, 120 or 240 Hz reach the training map during evaluation.
            foreach(int seed in new[]{1303,1307}){
                foreach(int side in new[]{0,1}){
                    var normal=LandingWidthScan(side,false,seed);
                    var shuffled=LandingWidthScan(side,true,seed);
                    double early=0,late=0,control=0,changed=0;
                    for(int i=0;i<normal.GetLength(0);i++){
                        early+=normal[i,3];late+=normal[i,4];
                        control+=shuffled[i,3];changed+=shuffled[i,4];
                    }
                    Check(early>0&&late<early*.7&&control>0&&Math.Abs(changed-control)<.05*control,
                        "Yeni dal uçları öğrenme kaydına sızmıyor, bağımsız ipucu ayrı ölçülüyor · "+seed+" · "+side);
                }
            }
        }
    }
}
