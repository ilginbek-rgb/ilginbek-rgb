using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void BodyContextFitChecks(){
            // Check the fitted coefficients against the normal equations
            // summed directly over the original examples, in another order.
            const int count=96,n=BodyOutcomes.Size;
            var data=new double[count,2*n];var weights=new double[count];
            var before=new double[n];var after=new double[n];
            var rng=new Random(38041);
            var model=new BodyContext();
            for(int t=0;t<count;t++){
                for(int i=0;i<n;i++){
                    before[i]=rng.NextDouble();after[i]=rng.NextDouble();
                    data[t,i]=before[i]*before[i];data[t,n+i]=after[i]*after[i];
                }
                double rate=.02+.3*rng.NextDouble();
                for(int j=0;j<t;j++)weights[j]*=1-rate;
                weights[t]=rate;
                model.Learn(before,after,rate);
                if(!model.Valid())throw new Exception("Invalid joint state");
                if(model.Mass<.35&&model.Freeze()!=null)throw new Exception("Premature estimate");
            }
            var fit=model.Freeze();double total=weights.Sum();
            if(fit==null||!NearToe(total,model.Mass))throw new Exception("Missing context fit");
            var means=new double[2*n];
            for(int i=0;i<means.Length;i++){
                for(int t=count-1;t>=0;t--)means[i]+=weights[t]*data[t,i]/total;
                if(!NearToe(means[i],fit.Centre[i]))throw new Exception("Drifted centre");
            }
            for(int output=0;output<n;output++)for(int column=0;column<n;column++){
                double dot=0;
                for(int t=count-1;t>=0;t--){
                    double error=data[t,n+output]-means[n+output];
                    for(int i=0;i<n;i++)error-=fit.Slopes[output*n+i]*(data[t,i]-means[i]);
                    dot+=weights[t]*(data[t,column]-means[column])*error/total;
                }
                if(!(Math.Abs(dot-1e-10*fit.Slopes[output*n+column])<1e-12))
                    throw new Exception("Joint prediction residual");
            }
            var expected=fit.Change(before,5);
            model.Learn(after,before,.31);
            Check(fit.Change(before,5)==expected&&Math.Abs(model.Freeze().Change(before,5)-expected)>1e-6,
                "49 katsayı ayrı ağırlıklı hesapla uyumlu, başlangıç öngörüsü sonraki olayla değişmiyor");
            // Individually admissible pairwise values can still be
            // incompatible as a whole. Three mutually opposite variables
            // with unit absolute correlation are impossible.
            var bad=new BodyContext{Mass=.8};
            for(int i=0;i<3;i++)bad.Mean[i]=.5;
            bad.Covariance[0]=bad.Covariance[2]=bad.Covariance[5]=.25;
            bad.Covariance[1]=bad.Covariance[3]=bad.Covariance[4]=-.25;
            if(bad.Valid())throw new Exception("Impossible joint covariance");
            model.Covariance[8]=double.NaN;
            if(model.Valid())throw new Exception("Invalid moment");
            model.Covariance=new double[2];
            Check(!model.Valid(),"Beden belleğinde bozuk veya birbiriyle bağdaşmayan ölçüler reddediliyor");
        }

        // Keep the cue and direction paired throughout. Only the relation
        // to the body changes. Check for both recovery and carry-over.
        static void BodyContextShiftChecks(){
            int reopened=0,retained=0,most=0,mostJoint=0;
            for(int run=0;run<64;run++){
                var m=new AffectiveMemory();var rng=new Random(21541+run);
                var a=new double[7];var b=new double[7];
                int carried=0,linear=0;
                for(int t=0;t<960;t++){
                    int phase=t/320,sign=rng.Next(2)==0?1:-1;
                    int cue=sign==1?SoundCue:FaceCue;
                    double level=phase==1?(rng.Next(2)==1?1:-1):sign;
                    double offset=rng.NextDouble()*.4-.2;
                    double y=.3+.4*rng.NextDouble();
                    a[1]=b[1]=Math.Sqrt(.5+.1*level+offset);
                    a[2]=b[2]=Math.Sqrt(.5+.1*level-offset);
                    a[5]=Math.Sqrt(y);b[5]=Math.Sqrt(y-.2*sign);
                    var p=m.Body==null?null:m.Body.Predict(cue);
                    if(p!=null&&phase==2&&(p.Joint&32)!=0)linear++;
                    if(p!=null&&(p.Trusted&32)!=0){
                        if((p.Joint&32)==0)throw new Exception("Lost linear control");
                        if(phase==2)carried++;
                        if(t%320>=240){
                            if(phase==1)reopened++;
                            else if(phase==2)retained++;
                            else throw new Exception("Unexplained initial indication");
                        }
                    }
                    m.Observe(cue,0,t,.7,1,default(OutcomeForecast),p,a,b);
                }
                most=Math.Max(most,carried);
                mostJoint=Math.Max(mostJoint,linear);
                if(!m.Valid())throw new Exception("Invalid transition history");
            }
            Console.WriteLine("    Context shift · recovered {0} · retained {1} · most carried {2} · linear {3}",reopened,retained,most,mostJoint);
            Check(reopened==64*80&&retained==0&&mostJoint==86&&most==80,
                "Başlangıç ilişkisi değişince güven yeniden kazanılıyor ve karşı kanıt biriktikçe geri çekiliyor");
        }

        static void BodyContextChecks(){
            BodyContextFitChecks();
            BodyContextShiftChecks();
            // Repeat exactly the same cues, initial stress and outcomes.
            // Change only what the other initial levels disclose. In
            // layout 1 neither of the two linear predictors suffices alone.
            for(int layout=0;layout<3;layout++){
                int own=0,shown=0,matched=0,total=0;
                for(int run=0;run<64;run++){
                    var m=new AffectiveMemory();var rng=new Random(58147+run);
                    var a=new double[7];var b=new double[7];
                    for(int t=0;t<320;t++){
                        int sign=rng.Next(2)==0?1:-1;
                        int cue=sign==1?SoundCue:FaceCue;
                        double independent=rng.Next(2)==0?1:-1;
                        double offset=rng.NextDouble()*.4-.2;
                        double level=layout==2?independent:sign;
                        double y=.3+.4*rng.NextDouble();
                        a[1]=b[1]=Math.Sqrt(.5+.1*level+(layout==0?0:offset));
                        a[2]=b[2]=Math.Sqrt(.5+.1*level-(layout==0?0:offset));
                        a[5]=Math.Sqrt(y);b[5]=Math.Sqrt(y-.2*sign);
                        var p=m.Body==null?null:m.Body.Predict(cue);
                        if(t>=100){
                            total++;
                            if(p!=null&&(p.OwnStart&32)!=0)own++;
                            if(p!=null&&(p.Trusted&32)!=0){
                                shown++;if(Math.Sign(p.Specific[5])==sign)matched++;
                            }
                        }
                        m.Observe(cue,0,t,.7,1,default(OutcomeForecast),p,a,b);
                    }
                    if(!m.Valid())throw new Exception("Invalid context history");
                }
                Console.WriteLine("    Context {0} · one {1} · joint {2}/{3} · matched {4}",layout,own,shown,total,matched);
                Check(own==total&&shown==(layout==2?total:0)&&matched==shown,
                    new[]{"Ortak başlangıç bilgisi duyusal ipucuyla karışmıyor",
                        "Susuzluk ve yorgunluk birlikte stres değişimini açıklıyorsa ipucuna bağlanmıyor",
                        "Bağımsız beden düzeylerinde duyusal örüntünün doğru yönü korunuyor"}[layout]);
            }
        }
    }
}
