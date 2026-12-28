using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Independent solution for a decaying receptor peak. Solve the
        // adaptation exactly, then integrate the level using exponential
        // midpoint steps of at most 0.1 ms. Production uses coupled RK4.
        struct PressureReference
        {
            double adaptation;
            internal double Level;
            internal void Advance(double peak,double dt){
                int n=Math.Max(1,(int)Math.Ceiling(dt*10000));
                double h=dt/n,p=Math.Exp(-h/2.3),a=Math.Exp(-h/4.2);
                double k=1.15/(2.1-1.15)*(a-p);
                double rise=1-Math.Exp(-h*10),fall=1-Math.Exp(-h*1.25);
                for(int j=0;j<n;j++){
                    adaptation=adaptation*a+peak*k;peak*=p;
                    double drive=peak*(1-.76*adaptation);
                    Level+=(drive-Level)*(drive>Level?rise:fall);
                    adaptation=adaptation*a+peak*k;peak*=p;
                }
            }
        }

        // Match the pressure onset and its timestamp, including at low
        // refresh rates. The second peak belongs to an independent surface.
        static double[] PressurePulseSeries(int hz,int region,double speed,bool again){
            var b=Fresh();var values=new double[82];double x=0;
            RegionalSample(b,0,0,ContactSite.None);
            for(int i=1;i<=4*hz;i++){
                double t=i/(double)hz;
                bool pulse=i==hz/2||again&&i==hz*3/2;
                if(pulse)x+=speed/hz;
                RegionalSample(b,t,x,pulse?(ContactSite)(i==hz/2?region:region%7+1):ContactSite.None);
                if(i%(hz/10)==0){
                    int k=i/(hz/10);
                    values[k]=b.Attention.BodySense.Activation(100+t);
                    values[k+41]=b.Attention.Touch.Pressure(100+t);
                }
            }
            // Both pulses have the same displacement and fall inside one
            // encounter. Only the single-pulse case identifies an outcome site.
            int expected=again?0:1;
            var episodes=b.Mind.Senses.Contact.Episodes;
            if(values[5]!=0||values[46]<=0||values[6]<=0||b.Seed!=77||b.Action!=Act.Bakiniyor||
                b.VocalMotif!=0||episodes.Sum()!=expected||episodes[region-1]!=expected)
                throw new Exception("Dokunma anı, öğrenme sayısı veya seçim değişti");
            return values;
        }
        static void PressureTimingChecks(){
            double max=0,error=0,pressure=0;int count=0;
            foreach(bool again in new[]{false,true})foreach(double speed in new[]{33.37,136.97,251.7})
            for(int region=1;region<=7;region++){
                var fine=PressurePulseSeries(2000,region,speed,again);
                foreach(int hz in new[]{10,20,30,40,60,80,100,120,240}){
                    var measured=PressurePulseSeries(hz,region,speed,again);
                    for(int i=5;i<=40;i++){
                        double e=Math.Abs(measured[i]-fine[i]);
                        max=Math.Max(max,e);error+=e;count++;
                        pressure=Math.Max(pressure,Math.Abs(measured[i+41]-fine[i+41]));
                    }
                }
            }
            Console.WriteLine("    Basınç tepesi · {0} ölçüm · giriş farkı {1:E3} · ortalama {2:E3} · en büyük {3:E3}",
                count,pressure,error/count,max);
            Check(count==13608&&pressure<1e-8&&max<.000005&&error/count<.000001,
                "Yedi bölgede aynı basınç 10–240 Hz ve 2.000 Hz saatlerinde aynı anda başlayıp benzer uyarılma oluşturuyor");
            IrregularPressureChecks();
            PhysicalStrokeChecks();
        }

        // Keep the physical path fixed, allowing sampling and pixel rounding
        // to change when contact is first delivered. Both filters receive
        // exactly the same coarse inputs. The reference is a 1 kHz path
        // followed by an independent numerical integration.
        static double[,] PhysicalStroke(int hz,int region,double speed,bool pixels,double phase){
            var b=Fresh();var z=new double[41,2];var reference=new PressureReference();
            double previous=0,adaptation=0,legacy=0,dt=1.0/hz;
            for(int i=0;i<=4*hz;i++){
                double t=i/(double)hz,x=100*speed*t;
                bool on=t>=.5+phase&&t<2+phase||t>=2.25+phase&&t<2.75+phase;
                RegionalSample(b,t,pixels?Math.Round(x):x,on?(ContactSite)region:ContactSite.None);
                if(hz==1000&&i>0)reference.Advance(previous,dt);
                double pressure=b.Attention.Touch.Pressure(100+t);
                double delta=Math.Max(0,pressure-previous);previous=pressure;
                adaptation+=(pressure-adaptation)*(1-Math.Exp(-dt/2.1));
                double drive=Life.Unit(pressure*(1-.76*adaptation)+.6*delta);
                legacy+=(drive-legacy)*(1-Math.Exp(-dt*(drive>legacy?10:1.25)));
                if(i%(hz/10)==0){
                    int k=i/(hz/10);
                    z[k,0]=hz==1000?reference.Level:b.Attention.BodySense.Activation(100+t);
                    z[k,1]=legacy;
                }
            }
            return z;
        }
        static void PhysicalStrokeChecks(){
            int count=0,worse=0;double legacy=0,current=0;
            foreach(bool pixels in new[]{false,true})foreach(double phase in new[]{0,.015,.045,.075}){
                double oldSum=0,newSum=0,oldPeak=0,newPeak=0;
                foreach(int region in new[]{1,2,3})foreach(double speed in new[]{.25,.6,1,2.5}){
                    var fine=PhysicalStroke(1000,region,speed,pixels,phase);
                    foreach(int hz in new[]{10,20,30,60,120,240}){
                        var coarse=PhysicalStroke(hz,region,speed,pixels,phase);
                        double before=0,after=0;
                        for(int i=5;i<=40;i++){
                            double oldError=Math.Abs(coarse[i,1]-fine[i,0]);
                            double newError=Math.Abs(coarse[i,0]-fine[i,0]);
                            before+=oldError;after+=newError;
                            oldPeak=Math.Max(oldPeak,oldError);newPeak=Math.Max(newPeak,newError);
                        }
                        if(after>before+.00001)worse++;
                        oldSum+=before;newSum+=after;count++;
                    }
                }
                // A contact arriving just after a boundary may first be
                // seen almost a whole interval late. Retain both peak errors.
                Console.WriteLine("    İmleç · piksel {0} · faz {1} · ortalama {2:F6}/{3:F6} · tepe {4:F6}/{5:F6}",
                    pixels,phase,oldSum/2592,newSum/2592,oldPeak,newPeak);
                if(!(newSum<oldSum))throw new Exception("Örnekleme evresinde ortalama hata arttı");
                legacy+=oldSum;current+=newSum;
            }
            Console.WriteLine("    İmleç · {0} iz · ortalama {1:F7}/{2:F7} · kötüleşen {3}",
                count,legacy/(36*count),current/(36*count),worse);
            Check(count==576&&current<.4*legacy&&worse<.05*count,
                "576 sürekli ve piksele yuvarlanmış yolda sekiz zamanlama grubunun her birinde ortalama hata azalıyor");
        }

        static void IrregularPressureChecks(){
            var rng=new Random(571);int count=0;double max=0;
            for(int run=0;run<192;run++){
                var b=Fresh();var control=Fresh();var s=b.Attention.BodySense;
                var reference=new PressureReference();
                double x=0,t=0,peak=0;
                var site=(ContactSite)(1+run%7);
                for(int j=0;j<40;j++){
                    double dt=.006+rng.NextDouble()*.32;
                    bool on=j%7<=2;
                    if(on)x+=dt*(15+255*rng.NextDouble());
                    var mid=reference;double offset=dt*rng.NextDouble();
                    mid.Advance(peak,offset);
                    double read=s.Activation(100+t+offset);
                    max=Math.Max(max,Math.Abs(read-mid.Level));
                    s.Activation(100+t+.39);s.Activation(100+t+.001);
                    reference.Advance(peak,dt);t+=dt;
                    RegionalSample(b,t,x,on?site:ContactSite.None);
                    RegionalSample(control,t,x,on?site:ContactSite.None);
                    peak=b.Attention.Touch.Pressure(100+t);
                    double actual=s.Activation(100+t);
                    if(actual!=control.Attention.BodySense.Activation(100+t)||!(actual>=0&&actual<=1))
                        throw new Exception("Ara okuma sonraki uyarılmayı etkiledi");
                    max=Math.Max(max,Math.Abs(actual-reference.Level));count++;
                }
                if(s.Activation(100+t+.401)!=0||s.Activation(100+t-.001)!=0||
                    !b.Mind.Senses.Contact.Weights.SequenceEqual(control.Mind.Senses.Contact.Weights)||
                    !b.Mind.Senses.Contact.Support.SequenceEqual(control.Mind.Senses.Contact.Support)||
                    !b.Mind.Senses.Contact.Episodes.SequenceEqual(control.Mind.Senses.Contact.Episodes))
                    throw new Exception("Temas penceresi veya öğrenme ara okumayla değişti");
            }
            Console.WriteLine("    Düzensiz basınç · {0} aralık · en büyük fark {1:E3}",count,max);
            Check(count==7680&&max<.000015,
                "192 düzensiz geçişte ara okuma dokunmayı pekiştirmiyor ve sönüm aralık boyunca izleniyor");
        }
    }
}
