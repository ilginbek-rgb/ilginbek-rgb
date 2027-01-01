using System;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    public static partial class Checks
    {
        static void BodyProductFitChecks(bool coupled=false,bool directions=false){
            // Recompute the weighted normal equations from the original
            // rows. The fit itself only sees the running moments.
            const int count=160,n=7,width=28;
            int outputs=directions?42:coupled?21:n;
            var x=new double[count,width];var y=new double[count,outputs];
            var weights=new double[count];var a=new double[n];var b=new double[n];
            var rng=new Random(71003);BodyRegression fit=coupled?(BodyRegression)new BodyPairContext():new BodyProducts();
            if(directions)fit=new BodyDirectionContext();
            for(int t=0;t<count;t++){
                for(int i=0;i<n;i++){
                    a[i]=rng.NextDouble();b[i]=rng.NextDouble();
                    x[t,i]=a[i]*a[i];
                    if(directions&&rng.Next(3)==0)b[i]=a[i];
                    if(!coupled&&!directions)y[t,i]=b[i]*b[i];
                    for(int j=0;j<i;j++){
                        int index=i*(i-1)/2+j;
                        x[t,n+index]=x[t,i]*x[t,j];
                        if(directions){
                            double product=(a[i]-b[i])*(a[j]-b[j]);
                            y[t,2*index]=product>0?1:0;
                            y[t,2*index+1]=product<0?1:0;
                        }else if(coupled)y[t,index]=.5*(1+(x[t,i]-b[i]*b[i])*(x[t,j]-b[j]*b[j]));
                    }
                }
                weights[t]=.01+.05*rng.NextDouble();
                for(int j=0;j<t;j++)weights[j]*=1-weights[t];
                fit.Learn(a,b,weights[t]);
                if(!fit.Valid())throw new Exception("Invalid paired moments");
            }
            var frozen=fit.Freeze();double sum=weights.Sum();
            var centre=new double[width+outputs];
            for(int j=0;j<centre.Length;j++){
                for(int t=count-1;t>=0;t--)centre[j]+=weights[t]*(j<width?x[t,j]:y[t,j-width])/sum;
                if(!NearToe(centre[j],frozen.Centre[j]))throw new Exception("Paired centre");
            }
            for(int i=0;i<outputs;i++){
                var gradient=new double[width];
                for(int t=0;t<count;t++){
                    double end=centre[width+i];
                    for(int j=0;j<width;j++)end+=frozen.Slopes[i*width+j]*(x[t,j]-centre[j]);
                    for(int j=0;j<width;j++)gradient[j]+=weights[t]*(y[t,i]-end)*(x[t,j]-centre[j])/sum;
                    if(!directions&&t==count-1&&!(coupled?NearToe(frozen.JointChange(a,i),2*Life.Unit(end)-1):
                        NearToe(frozen.Change(a,i),x[t,i]-Life.Unit(end))))
                        throw new Exception("Wrong pair ordering at prediction");
                }
                for(int j=0;j<width;j++)
                    if(Math.Abs(gradient[j]-1e-10*frozen.Slopes[i*width+j])>1e-12)
                        throw new Exception("Pair slopes");
            }
            if(directions){
                for(int pair=0;pair<21;pair++){
                    var q=frozen.Direction(a,pair);
                    if(q.Same<0||q.Opposite<0||q.Still<0||!NearToe(q.Same+q.Opposite+q.Still,1))
                        throw new Exception("Invalid direction probabilities");
                }
                Check(frozen.Slopes.Length==1176,"42 yön göstergesinin 1.176 katsayısı bağımsız ağırlıklı denklemlerle doğrulandı");
                return;
            }
            if(coupled){
                Check(frozen.Slopes.Length==588,"21 birlikte değişimin 588 katsayısı bağımsız ağırlıklı denklemlerle doğrulandı");
                return;
            }
            double old=frozen.Change(a,5);
            fit.Learn(b,a,.31);
            Check(frozen.Change(a,5)==old&&Math.Abs(fit.Freeze().Change(a,5)-old)>1e-6,
                "196 katsayı doğrudan hesapla uyumlu, sonraki sonuç eski tahmine karışmıyor");
            fit.Mean[7]+=.001;
            Check(!fit.Valid(),"Çarpım ortalaması başlangıç kovaryansına uymuyorsa kayıt reddediliyor");
        }

        static void BodyProductStoreChecks(AffectiveMemory source){
            var doc=XDocument.Parse(BodyXml(source.Body));
            doc.Descendants("Coupling").Remove();doc.Descendants("PairContext").Remove();
            doc.Descendants("Products").Remove();doc.Descendants("AgainstProducts").Remove();
            var memory=new AffectiveMemory{Episodes=source.Episodes};
            using(var reader=doc.CreateReader())
                memory.Body=(BodyOutcomes)new XmlSerializer(typeof(BodyOutcomes)).Deserialize(reader);
            var model=memory.Body;
            var p=model.Predict(SoundCue);
            if(!memory.Valid()||model.Products!=null||(p.Joint&32)==0||p.Trusted!=0||
                model.Paths.Any(path=>path.AgainstProducts.Any(s=>s!=null)))
                throw new Exception("Unobserved pair history");
            var a=new double[7];var b=new double[7];a[5]=.5;b[5]=.25;
            memory.Observe(SoundCue,0,500,.7,1,default(OutcomeForecast),p,a,b);
            Check(memory.Valid()&&NearToe(model.Products.Mass,.7*.19)&&
                model.Paths.All(path=>path.AgainstProducts.All(s=>s==null)),
                "Eski kayıtta yedi değişkenli puanlar korunuyor, çarpımlara geçmiş başarı yazılmıyor");
            var saved=source.Body.Products;source.Body.Products=null;
            if(source.Valid())throw new Exception("Orphan product score");
            source.Body.Products=saved;
            var row=source.Body.Paths[0];
            row.AgainstProducts[5].Checks=row.AgainstContext[5].Checks+1;
            if(source.Valid())throw new Exception("Impossible comparison count");
        }

        static void BodyProductChecks(){
            BodyProductFitChecks();
            // Identical cues, stress and outcomes. Only the relationship
            // between thirst and fatigue varies. The other four levels
            // vary independently. The cue always predicts direction.
            for(int variant=0;variant<3;variant++){
                int linear=0,display=0,total=0;
                int linearDirection=0,pairDirection=0;
                double largest=0;
                for(int run=0;run<32;run++){
                    var m=new AffectiveMemory();var rng=new Random(84621+run);
                    var a=new double[7];var b=new double[7];
                    for(int t=0;t<320;t++){
                        int sign=2*rng.Next(2)-1,first=2*rng.Next(2)-1,other=2*rng.Next(2)-1;
                        double y=.28+.44*rng.NextDouble(),noise=rng.NextDouble();
                        int cue=sign==1?SoundCue:FaceCue;
                        foreach(int j in new[]{0,3,4,6})a[j]=b[j]=rng.NextDouble();
                        int second=variant==0?first*sign:variant==1?other:first*sign*(noise<.8?1:-1);
                        a[1]=b[1]=Math.Sqrt(.5+.18*first);
                        a[2]=b[2]=Math.Sqrt(.5+.18*second);
                        a[5]=Math.Sqrt(y);b[5]=Math.Sqrt(y-.18*sign);
                        var p=m.Body==null?null:m.Body.Predict(cue);
                        if(t>=100){
                            total++;
                            if(p!=null&&(p.Joint&32)!=0)linear++;
                            if(p!=null&&(p.Trusted&32)!=0){
                                if((p.Joint&32)==0||Math.Sign(p.Specific[5])!=sign)
                                    throw new Exception("Lost control or wrong sign");
                                display++;
                            }
                        }
                        m.Observe(cue,0,t,.7,1,default(OutcomeForecast),p,a,b);
                    }
                    if(!m.Valid()||m.Tone!=0||m.Activation!=0)throw new Exception("Invalid affect");
                    if(variant==0){
                        // Freeze once. Halve both distances from the centre
                        // of the training grid. No score or fit sees a probe.
                        var frozen=m.Body.Predict(SoundCue);
                        foreach(int u in new[]{-1,1})foreach(int v in new[]{-1,1}){
                            a[1]=Math.Sqrt(.5+.09*u);a[2]=Math.Sqrt(.5+.09*v);
                            double change=frozen.Products.Change(a,5);
                            if(Math.Sign(change)==u*v)pairDirection++;
                            if(Math.Sign(frozen.Context.Change(a,5))==u*v)linearDirection++;
                            largest=Math.Max(largest,Math.Abs(change-.045*u*v));
                        }
                    }
                    if(variant==1&&run==0)BodyProductStoreChecks(m);
                }
                Console.WriteLine("    Products {0} · linear {1} · paired {2} / {3}",variant,linear,display,total);
                if(variant==0){
                    Console.WriteLine("    New levels · linear {0} · paired {1} · deviation {2:R}",
                        linearDirection,pairDirection,largest);
                    Check(linearDirection==65&&pairDirection==128&&largest<.00001,
                        "Yeni düzeylerde yön korunuyor, çarpımın öngördüğü büyüklük dörtte bire iniyor");
                }
                Check(linear==total&&display==(variant==0?0:total),
                    new[]{"İki düzeyin birbiriyle ilişkisi yönü açıklıyorsa ipucuna özel tahmin gösterilmiyor",
                        "Bağımsız düzeylerde ipucunun yönü korunuyor",
                        "Birlikte kısmen bilgi veren iki düzey tek başına ipucunu bastırmıyor"}[variant]);
            }
            BodyPairShiftChecks();
        }

        static void BodyPairShiftChecks(){
            int reopened=0,carried=0,most=0,withheld=0;
            for(int run=0;run<32;run++){
                var m=new AffectiveMemory();var rng=new Random(27314+run);
                var a=new double[7];var b=new double[7];int carry=0;
                for(int t=0;t<960;t++){
                    int phase=t/320;
                    int sign=2*rng.Next(2)-1,side=2*rng.Next(2)-1,other=2*rng.Next(2)-1;
                    double y=.28+.44*rng.NextDouble();
                    int cue=sign==1?SoundCue:FaceCue;
                    a[1]=b[1]=Math.Sqrt(.5+.18*side);
                    a[2]=b[2]=Math.Sqrt(.5+.18*(phase==1?other:side*sign));
                    a[5]=Math.Sqrt(y);b[5]=Math.Sqrt(y-.18*sign);
                    var p=m.Body==null?null:m.Body.Predict(cue);
                    if(p!=null&&(p.Trusted&32)!=0){
                        if(phase==2){carry++;carried++;}
                        if(t%320>=240){
                            if(phase==1)reopened++;
                            else throw new Exception("Persistent cue advantage");
                        }
                    }else if(phase==1)withheld++;
                    m.Observe(cue,0,t,.7,1,default(OutcomeForecast),p,a,b);
                }
                most=Math.Max(most,carry);
            }
            Console.WriteLine("    Pair shift · final 80 {0} · withheld {1} · carried {2} · max {3}",
                reopened,withheld,carried,most);
            Check(reopened==2560&&carried==2281&&most==80&&withheld==296,
                "İlişki kopup geri geldiğinde eski beklentinin kaç gözlem boyunca sürdüğü ölçülüyor");
        }
    }
}
