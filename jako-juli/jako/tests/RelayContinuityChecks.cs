using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static DriveConnections RelayProbe(){
            var d=new DriveConnections();
            d.Synapses[8]=1;d.DelayedSynapses[16]=1;
            return d;
        }
        static void AdvanceRelay(DriveConnections d,double seconds){
            double age=seconds/32;
            d.Propagate(0,age,Math.Exp(-age));
        }
        // A partially withdrawn impulse should have the same remaining
        // time course as a weaker impulse of exactly the same age.
        static void RelayContinuityChecks(){
            int residuals=0,partialErrors=0,previewErrors=0,returns=0,reductions=0,probes=0;
            double largest=0,ageError=0;
            foreach(double strength in new[]{.0625,.125,.25,.5,.75,1.0})
            foreach(double age in new[]{4.0,8,12,16,20,24,28,32,36,40,44,48,56,64,96})
            foreach(double fraction in new[]{.125,.25,.5,.75,1.0,1.25}){
                var d=RelayProbe();d.Activate(0,strength);
                double dt=age/32,decay=Math.Exp(-dt);
                double loss=strength*decay*fraction;
                var preview=new double[8];
                d.Preview(0,dt,decay,-loss,preview);
                AdvanceRelay(d,age);d.Activate(0,-loss);
                var reference=RelayProbe();reference.Activate(0,strength*Math.Max(0,1-fraction));
                AdvanceRelay(reference,age);
                double error=Math.Max(Math.Abs(reference.Input(8)-d.Input(8)),Math.Abs(reference.Input(16)-d.Input(16)));
                if(fraction<1){
                    reductions++;ageError=Math.Max(ageError,error);
                    if(error>1e-10)partialErrors++;
                }
                if(!Near(preview[1],reference.Input(8))||!Near(preview[2],reference.Input(16)))previewErrors++;
                probes++;
                foreach(double gap in new[]{0.0,4,8,16,32})foreach(double next in new[]{.025,.1,.2,.4}){
                    var actual=RelayProbe();actual.Activate(0,strength);AdvanceRelay(actual,age);actual.Activate(0,-loss);
                    var ideal=RelayProbe();ideal.Activate(0,strength*Math.Max(0,1-fraction));
                    AdvanceRelay(ideal,age+gap);ideal.Activate(0,next);
                    var forecast=new double[8];
                    actual.Preview(0,gap/32,Math.Exp(-gap/32),next,forecast);
                    AdvanceRelay(actual,gap);actual.Activate(0,next);
                    error=Math.Max(Math.Abs(actual.Input(8)-ideal.Input(8)),Math.Abs(actual.Input(16)-ideal.Input(16)));
                    if(fraction>=1){
                        returns++;largest=Math.Max(largest,error);
                        if(error>1e-10)residuals++;
                    }
                    if(!Near(forecast[1],ideal.Input(8))||!Near(forecast[2],ideal.Input(16)))previewErrors++;
                    probes++;
                }
            }
            int wrongCredit=0,missingCredit=0,links=0;
            foreach(int sign in new[]{-1,1})foreach(int effect in new[]{-1,1})for(int source=0;source<8;source++){
                int dest=(source+1)%8,link=dest*8+source;
                var c=new DriveCircuit();
                for(int t=0;t<=44;t+=4){
                    var input=Enumerable.Repeat(.4,8).ToArray();
                    if(t>=4&&t<36)input[source]+=.09*sign;
                    if(t>=40)input[source]+=.018*sign;
                    if(t==44)input[dest]+=.18*effect;
                    c.Observe(input,t,1);
                }
                var branch=sign>0?c:c.Falling;
                if(Math.Abs(branch.DelayedSynapses[link])>1e-10)wrongCredit++;
                if(branch.Synapses[link]*effect<=0)missingCredit++;
                if(!c.Valid())throw new Exception("Aktarım ağı geçersiz");
                links++;
            }
            Console.WriteLine("    Aktarım · tam {0}/{1} en büyük {2:F6}, kısmi {3}/{4} en büyük {5:F6}, ara {6}/{7}, yanlış geç {8}/{9}, eksik erken {10}",
                residuals,returns,largest,partialErrors,reductions,ageError,previewErrors,probes,wrongCredit,links,missingCredit);
            Check(residuals==0&&returns==3600,"Tükenmiş bir uyarının gecikmesi sonraki zayıf uyarıya taşınmıyor");
            Check(partialErrors==0&&reductions==360,"Kısmi geri çekilme kalan uyarının yaşını ve tepki zamanını koruyor");
            Check(previewErrors==0&&probes==11340,"Ara okuma ve kalıcı adım aynı 11.340 zaman ve şiddet örneğinde uyuşuyor");
            Check(wrongCredit==0&&missingCredit==0&&links==32,
                "Sekiz kaynakta, iki yönde ve iki farklı sonuçta yeni ipucu eski gecikmeye bağlantı yazmıyor");
            RelayScaleChecks();
            RelayIsolationChecks();
        }
        static void RelayScaleChecks(){
            int saturated=0,ordinary=0;
            double largest=0;
            foreach(double strength in new[]{.0625,.125,.25,.5,.75,1.0})
            foreach(double age in new[]{4.0,8,12,16,20,24,28,32,36,40,44,48,56,64,96})
            foreach(double burst in new[]{.125,.25,.5,.75,.875,1.0}){
                var actual=RelayProbe();actual.Activate(0,strength);
                // A second circuit receives two smaller inputs. Their
                // relative contributions match, but their total never clips.
                double decay=Math.Exp(-age/32),scale=Math.Max(1,strength*decay+burst);
                if(scale>1)saturated++;else ordinary++;
                var reference=RelayProbe();reference.Activate(0,strength/scale);
                AdvanceRelay(reference,age);reference.Activate(0,burst/scale);
                var prediction=new double[8];
                actual.Preview(0,age/32,decay,burst,prediction);
                largest=Math.Max(largest,Math.Max(Math.Abs(prediction[1]-reference.Input(8)),
                    Math.Abs(prediction[2]-reference.Input(16))));
                AdvanceRelay(actual,age);actual.Activate(0,burst);
                for(int i=0;i<=10;i++){
                    largest=Math.Max(largest,Math.Max(Math.Abs(actual.Input(8)-reference.Input(8)),
                        Math.Abs(actual.Input(16)-reference.Input(16))));
                    AdvanceRelay(actual,4);AdvanceRelay(reference,4);
                }
            }
            Console.WriteLine("    Üst sınır · {0} doygun, {1} olağan, 40 saniyede en büyük sapma {2:E2}",saturated,ordinary,largest);
            Check(saturated==168&&ordinary==372&&largest<1e-10,
                "Etkinlik üst sınırına gelince iki uyarının göreli zamanı korunuyor");
        }
        static void RelayIsolationChecks(){
            var trained=SampledHistory(4,64);
            var before=LearnedState(trained);
            var random=new Random(50527);
            foreach(var branch in new DriveConnections[]{trained,trained.Falling}){
                var control=new DriveConnections();CopyConnections(branch,control);
                branch.ClearActivity();
                for(int i=0;i<512;i++){
                    int source=i%8;
                    double delta=random.NextDouble()*2-1;
                    double dt=.125*random.NextDouble(),decay=Math.Exp(-dt);
                    for(int repeat=0;repeat<8;repeat++){
                        var preview=new double[8];
                        branch.Preview(source,dt,decay,delta,preview);
                    }
                    foreach(var d in new[]{branch,control}){
                        d.Propagate(source,dt,decay);d.Activate(source,delta);
                    }
                    for(int row=0;row<8;row++)if(branch.Input(row*8)!=control.Input(row*8))
                        throw new Exception("Ön okuma sonraki etkinliği değiştirdi");
                }
            }
            trained.Rest();
            Check(before.Any(x=>Math.Abs(x)>.01)&&before.SequenceEqual(LearnedState(trained))&&trained.Valid(),
                "8192 ara okuma, geri çekilme, doygunluk ve dinlenme 768 öğrenilmiş değeri değiştirmiyor");
        }
    }
}
