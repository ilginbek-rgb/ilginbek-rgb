using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static SensoryCircuit OneStampInputs(int first,params int[] parts){
            var net=new SensoryCircuit();var trace=new SensoryTrace();
            for(int i=0;i<=40;i++){
                double now=100+i*.05;
                if(i==20){
                    foreach(int mask in parts)trace.Sample(net,now,mask,1);
                }else trace.Sample(net,now,i==10?1<<first:0,1);
            }
            return net;
        }
        static void CoincidentInputChecks(){
            int cases=0;
            for(int a=0;a<SensoryCircuit.Channels;a++)
            for(int b=0;b<SensoryCircuit.Channels;b++)
            for(int c=0;c<SensoryCircuit.Channels;c++){
                if(a==b||a==c||b==c)continue;
                int x=1<<b,y=1<<c;
                var reference=OneStampInputs(a,x);
                if(reference.Paths.Single().Trials!=1||reference.Find(-1,a).Weights[b]<=0||
                    !SensoryWeights(reference).SequenceEqual(SensoryWeights(OneStampInputs(a,0,x)))||
                    !SensoryWeights(reference).SequenceEqual(SensoryWeights(OneStampInputs(a,x,x,0,x)))||
                    OneStampInputs(a,x|y).Paths.Count!=0||OneStampInputs(a,x,y).Paths.Count!=0||
                    OneStampInputs(a,y,x).Paths.Count!=0||OneStampInputs(a,0,x,x|y,y).Paths.Count!=0)
                    throw new Exception("Aynı zamanın parçaları duyusal sırayı değiştirdi "+a+" / "+b+" / "+c);
                cases++;
            }
            Check(cases==720,"720 üçlüde aynı andaki farklı duyumlar sıra üretmiyor, boş ilk bildirim tek duyumu gizlemiyor");
            CoincidentInputEdges();
            FragmentedInputHistories();
            CoincidentSensorFrame();
            IndependentOutcomeChecks();
        }

        static void CoincidentInputEdges(){
            int edges=0,gains=0,breaks=0;
            foreach(double start in new[]{10.0,1023.25,86400.19,2209032000.0})
            for(int ch=0;ch<SensoryCircuit.Channels;ch++){
                int a=1<<ch,other=(ch+1)%SensoryCircuit.Channels,b=1<<other;
                foreach(int side in new[]{-1,0,1}){
                    var net=new SensoryCircuit();var s=new SensoryTrace();
                    s.Sample(net,start,0,1);
                    s.Sample(net,start+.1,0,1);s.Sample(net,start+.1,a,1);
                    double t=start+(.2+side*.000001);
                    s.Sample(net,t,0,1);s.Sample(net,t,b,1);s.Sample(net,t,b,1);
                    s.Sample(net,t+.15,0,1);
                    if(net.Paths.Count!=(side<0?0:1)||side>=0&&net.Find(-1,ch).Weights[other]<=0)
                        throw new Exception("Parçalı başlangıçta 100 ms sınırı değişti");
                    edges++;
                }
                foreach(string kind in new[]{"first","gap","rollback","masked","afterMask","nan","infinite",
                    "rate","negativeRate","maskedNaN"}){
                    var net=new SensoryCircuit();var s=new SensoryTrace();
                    s.Sample(net,start,0,1);
                    if(kind=="first")s.Sample(net,start,a,1);
                    s.Sample(net,start+.1,a,1);s.Sample(net,start+.24,0,1);
                    switch(kind){
                        case "gap":s.Sample(net,start+1,0,1);s.Sample(net,start+1,b,1);break;
                        case "rollback":s.Sample(net,start+.18,0,1);break;
                        case "masked":s.OwnVoice(start+.5);break;
                        case "afterMask":s.OwnVoice(start+.3);s.Sample(net,start+.3,a,1);break;
                        case "nan":s.Sample(net,double.NaN,a,1);break;
                        case "infinite":s.Sample(net,double.PositiveInfinity,a,1);break;
                        case "maskedNaN":s.OwnVoice(double.NaN);break;
                    }
                    double end=start+(kind=="gap"?1.1:.5);
                    s.Sample(net,end,b,kind=="rate"?double.NaN:kind=="negativeRate"?-1:1);
                    s.Sample(net,end+.15,0,1);
                    if(!net.Valid()||net.Paths.Count!=0)throw new Exception("Kesilmiş kanal kanıt üretti "+kind);
                    int fresh=(ch+3)%SensoryCircuit.Channels;
                    s.Sample(net,end+.3,1<<fresh,1);s.Sample(net,end+.45,0,1);
                    s.Sample(net,end+.6,1<<((ch+2)%SensoryCircuit.Channels),1);
                    s.Sample(net,end+.75,0,1);
                    if(!net.Valid()||net.Find(-1,fresh)==null)throw new Exception("Kesintiden sonra kanıt alınamadı "+kind);
                    breaks++;
                }
                var snapshots=new double[2][];
                for(int mode=0;mode<2;mode++){
                    var net=new SensoryCircuit();var s=new SensoryTrace();
                    for(int i=0;i<8;i++)net.Affect.Observe(ch,.85,start-9+i,1,1);
                    s.Sample(net,start,0,1);s.Sample(net,start+.1,a,1);s.Sample(net,start+.24,0,1);
                    s.Sample(net,start+.5,mode==0?b:0,.7);
                    net.Affect.Observe(ch,-1.3,start+.5,.9,1);
                    s.Sample(net,start+.5,b,1.8);s.Sample(net,start+.6,0,1.8);
                    if(net.Paths.Count!=1||net.Affect.Episodes!=9)throw new Exception("Parçalı kazançta gözlem kaybı");
                    snapshots[mode]=SensoryWeights(net);
                }
                if(!snapshots[0].SequenceEqual(snapshots[1]))throw new Exception("Sonraki sonuç ilk gözlemin kazancına karıştı");
                gains++;
            }
            Check(edges==120&&gains==40&&breaks==400,
                "Parçalı gözlemde 100 ms eşiği, ilk öğrenme hızı, kesinti ve kendi sesi sırasında maskeleme korunuyor");
        }

        static void FragmentedInputHistories(){
            var random=new Random(16061);int compared=0;
            for(int run=0;run<128;run++){
                var one=new SensoryCircuit();var parts=new SensoryCircuit();
                var a=new SensoryTrace();var b=new SensoryTrace();
                double at=run%2==0?10:2209032000.0;
                for(int i=0;i<360;i++){
                    at+=i%149==148?.6:.05*(1+random.Next(5));
                    if(i%113==112){a.OwnVoice(at);b.OwnVoice(at);b.Sample(parts,at,1<<SoundCue,1);continue;}
                    int mask=0;
                    for(int j=0;j<SensoryCircuit.Channels;j++)if(random.Next(19)==0)mask|=1<<j;
                    double rate=.75+random.NextDouble()*.5;
                    a.Sample(one,at,mask,rate);
                    b.Sample(parts,at,0,rate);
                    for(int j=SensoryCircuit.Channels-1;j>=0;j--)if((mask&(1<<j))!=0)
                        b.Sample(parts,at,1<<j,1.7);
                    b.Sample(parts,at,mask,.5);
                    if(a.Surprise(at)!=b.Surprise(at)||a.Prediction(i%10,at)!=b.Prediction(i%10,at))
                        throw new Exception("Bölünmüş giriş beklentiyi değiştirdi");
                    compared++;
                }
                if(!one.Valid()||!parts.Valid()||one.Paths.Count==0||
                    !SensoryWeights(one).SequenceEqual(SensoryWeights(parts)))
                    throw new Exception("Bölünmüş geçmişin bağları farklı "+run);
            }
            Check(compared==45696,"128 karışık geçmişte 45696 gözlemin tahmini, şaşırma düzeyi ve bağları teslim biçiminden bağımsız");
        }

        static void CoincidentSensorFrame(){
            int orders=0;
            foreach(bool soundFirst in new[]{false,true}){
                var b=Fresh();var attention=b.Attention;var seed=b.Seed;var action=b.Action;
                for(int i=0;i<=40;i++){
                    At(b,100+i*.05);
                    if(i==20){
                        b.PersonSeen=!soundFirst;
                        attention.ObserveSenses(b,true,soundFirst);
                        b.PersonSeen=true;attention.ObserveSenses(b,true,!soundFirst);
                    }else{
                        b.PersonSeen=false;attention.ObserveSenses(b,true,i==10);
                    }
                }
                // The first sound is still refractory. Only the new face
                // onset may be learned, irrespective of callback order.
                var net=b.Mind.Senses;
                if(net.Paths.Count!=1||net.Find(-1,SoundCue).Weights[FaceCue]<=0||
                    b.Action!=action||b.Seed!=seed||b.VocalMotif!=0||b.People.Count!=0)
                    throw new Exception("Aynı çerçevedeki yüz ve yinelenen ses karıştı");
                orders++;
            }
            Check(orders==2,"Alıcıda yinelenen sesin yanındaki yeni yüz iki teslim sırasında da algılanıyor, seçim değişmiyor");
        }

        static void IndependentOutcomeChecks(){
            int cases=0;
            foreach(string fault in new[]{"none","residual","relief","rate","salience","resultTime","choiceTime"})
            foreach(double value in new[]{double.NaN,double.NegativeInfinity,double.PositiveInfinity})
            for(int channel=0;channel<SensoryCircuit.Channels;channel++){
                var net=new SensoryCircuit();var trace=new SensoryTrace();
                for(int i=0;i<=20;i++){
                    double at=200+i*.05;
                    trace.Sample(net,at,i==5?1<<channel:0,1);
                    if(i==10){
                        trace.Prepare(at,fault=="salience"?value:.6);
                        trace.Selected(3,fault=="choiceTime"?value:at);
                    }
                }
                trace.Outcome(net,3,fault=="resultTime"?value:201,fault=="residual"?value:.14,
                    fault=="rate"?value:1,fault=="relief"?value:-.6);
                trace.Outcome(net,3,201,-.15,1,.7);
                bool residual=fault=="none"||fault=="relief",relief=fault=="none"||fault=="residual";
                var mem=net.Affect;
                if(!net.Valid()||net.Consequences.Count(x=>x!=0)!=(residual?1:0)||
                    (net.Consequences[channel*SensoryCircuit.Choices+3]>0)!=residual||
                    mem.Episodes!=(relief?1:0)||(mem.Mean[channel]<0)!=relief)
                    throw new Exception("Eksik sonuç diğer ölçümü etkiledi "+fault+" / "+channel);
                double gain=mem.Gain(channel,201);int count=mem.Episodes;
                mem.Observe(channel,value,201.1,1,1);
                mem.Observe(channel,.8,value,1,1);
                mem.Observe(channel,.8,201.1,value,1);
                mem.Observe(channel,.8,201.1,1,value);
                if(!net.Valid()||mem.Episodes!=count||mem.Gain(channel,201)!=gain)
                    throw new Exception("Geçersiz sonuç duygusal geçmişe karıştı");
                cases++;
            }
            Check(cases==210,"210 ölçümde eksik tahmin hatası ve beden sonucu birbirini bozmuyor, tekrar ek kanıt olmuyor");
        }
    }
}
