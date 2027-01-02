using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void NeighbourEdges(){
            var m=new StressCourse.StrengthNeighbours(.97);
            int refused=0;
            foreach(double bad in new[]{.65,1.001,double.NaN,double.NegativeInfinity}){
                try{m.Read(bad);}catch(ArgumentOutOfRangeException){refused++;}
                try{m.Record(bad,false,1,null);}catch(ArgumentOutOfRangeException){refused++;}
            }
            try{m.Record(.819,false,0,null);}catch(ArgumentOutOfRangeException){refused++;}
            try{m.Record(.819,false,1,double.NaN);}catch(ArgumentOutOfRangeException){refused++;}
            for(int i=0;i<64;i++)m.Record(i%2==0?.819:.821,i%2==1,.9,.0002);
            var tie=m.Read(.820);
            if(!tie.Mixed||!tie.Enough||Math.Abs(tie.Radius-.001)>1e-14||
                Math.Abs(tie.Mass-.9*(1-Math.Pow(.97,64))/.03)>1e-11||!tie.Bias.HasValue||
                m.Read(.819).Words!=0||m.Read(.821).Patterns!=0||m.Read(.831).Mass!=0)
                throw new Exception("Asymmetric tie or distant strength");
            for(int i=0;i<1280;i++)m.Record(1,false,.8,null);
            Check(refused==10&&m.Read(.82).Mass==0&&m.Read(1).Enough&&!m.Read(1).Bias.HasValue,
                "Eşit uzaklıktaki düzeyler birlikte sayılıyor, geçersiz değerler ve sönmüş izler ayrılıyor");
        }

        // A separate reference uses individual synthetic events sorted
        // afresh at each query. No aggregates or incremental updates.
        static void NeighbourHistory(){
            const int n=500;
            var rng=new Random(145332);
            var model=new StressCourse();
            var peaks=new double[n];var words=new bool[n];var weights=new double[n];
            var errors=new double?[n];var corrections=new StressCourse.Forecast?[n];
            double max=0;int comparisons=0,withheld=0,paired=0,scored=0;
            for(int i=0;i<n;i++){
                int level=i%5;
                peaks[i]=.821+.0007*level+.00008*(rng.NextDouble()-.5);
                weights[i]=.31+.69*rng.NextDouble();
                words[i]=i<240?level%2==0:rng.Next(2)==0;
                SignalSequence(model,8*i,.2+.39*rng.NextDouble(),peaks[i],words[i],rng.Next(2)==0,weights[i]);
                var row=model.Trend.Value;
                var forecast=row.Peak.GetValueOrDefault().Detail;
                if(!forecast.HasValue)continue;
                var f=forecast.Value;var z=f.Nearest;
                double sound=0,word=0,ss=0,ww=0,sw=0,sq=0,bias=0,radius=0;
                bool? inner=null;
                foreach(int j in Enumerable.Range(0,i).OrderBy(k=>Math.Abs(peaks[k]-peaks[i]))){
                    double w=weights[j]*Math.Pow(.97,(i-1-j)/10.0);
                    radius=Math.Abs(peaks[j]-peaks[i]);
                    if(words[j]){word+=w;ww+=w*w;}else{sound+=w;ss+=w*w;}
                    if(errors[j].HasValue){sw+=w;sq+=w*w;bias+=w*errors[j].Value;}
                    if(!inner.HasValue&&sound+word>=1&&(sound+word)*(sound+word)>=6*(ss+ww))
                        inner=Math.Min(sound,word)>=.5*(ss+ww)/(sound+word);
                    if(sound+word>=2&&(sound+word)*(sound+word)>=24*(ss+ww))break;
                }
                bool both=inner==true&&sound>=1&&word>=1&&sound*sound>=6*ss&&word*word>=6*ww;
                bool ready=sw>=1&&sw*sw>=6*sq;
                if(z.Mixed!=both||z.Bias.HasValue!=ready||f.Source.HasValue!=(both&&f.Candidate.HasValue)||
                    f.Correction.HasValue!=(ready&&!f.Source.HasValue))throw new Exception("Wrong local evidence");
                max=new[]{max,Math.Abs(z.Mass-sound-word),Math.Abs(z.Radius-radius),
                    Math.Abs(z.Patterns-(ss>0?sound*sound/ss:0)),Math.Abs(z.Words-(ww>0?word*word/ww:0)),
                    Math.Abs(z.Bias.GetValueOrDefault()-(ready?bias/(1+sw):0))}.Max();
                if(f.Candidate.HasValue&&!both)withheld++;
                if(f.Source.HasValue)paired++;
                if(f.Correction.HasValue){
                    var correction=f.Correction.Value;
                    double a=0,b=0,c=0,d=0;
                    for(int j=0;j<i;j++){
                        if(!corrections[j].HasValue)continue;
                        var p=corrections[j].Value;
                        double q=weights[j]*Math.Pow(.97,i-1-j),gap=p.WithCue-p.Start;
                        a+=q;b+=q*q;c+=q*gap*errors[j].Value;d+=q*gap*gap;
                    }
                    bool enough=a>=1&&a*a>=6*b;
                    double gain=enough?Math.Min(1,Math.Max(0,(c+.5e-12*a)/(d+1e-12*a))):.5;
                    if(correction.Comparable!=enough||correction.Start!=f.Body||f.Local!=correction.Adaptive)
                        throw new Exception("Local calibration changed");
                    max=Math.Max(max,Math.Abs(gain-correction.Share));
                    if(enough)scored++;
                }
                comparisons++;errors[i]=row.LastChange-f.Body;corrections[i]=f.Correction;
            }
            Console.WriteLine("    Neighbour history {0} withheld {1} paired {2} scored {3} max {4:E7}",
                comparisons,withheld,paired,scored,max);
            Check(comparisons>400&&withheld>50&&paired>50&&scored>50&&max<1e-9,
                "Yakın uyarılma düzeylerinin sayısı, hatası ve geçmişe dayalı ağırlığı tek tek hesapla uyuşuyor");
        }

        static int NeighbourSeries(int levels,bool jitter,bool linked,int train=240,bool randomOrder=false){
            const int runs=16,test=120;
            int candidate=0,outer=0,source=0,corrected=0,n=0;
            double prior=0,combined=0;
            for(int run=0;run<runs;run++){
                var m=new StressCourse();
                var rng=new Random(17040+run);
                var order=new Random(26519+run);
                for(int i=0;i<train+test;i++){
                    int k=randomOrder?order.Next(levels):i%levels;
                    double offset=.08*(rng.NextDouble()-.5);
                    double peak=.8205+.004*(k+(jitter?offset:0))/(levels-1);
                    bool coin=rng.Next(2)==0,word=linked?k%2==1:coin;
                    SignalSequence(m,8*i,.25+.22*rng.NextDouble(),peak,word,rng.NextDouble()<(word?.8:.2),.8);
                    if(i<train)continue;
                    var row=m.Trend.Value;
                    var q=row.Peak.Value;
                    var d=q.Detail.Value;
                    if(!d.Blend.Value.Comparable)throw new Exception("Unpaired query");
                    if(d.Candidate.HasValue)candidate++;
                    if(d.Candidate.HasValue&&d.Nearest.OuterMixed)outer++;
                    if(d.Source.HasValue)source++;
                    if(d.Correction.HasValue)corrected++;
                    prior+=Math.Pow((q.Blend.Value.Adaptive-row.LastChange)/TrendUnit,2);
                    combined+=Math.Pow((d.Blend.Value.Adaptive-row.LastChange)/TrendUnit,2);
                    n++;
                }
            }
            Console.WriteLine("    Neighbour levels {0} jitter {1} linked {2} candidate {3} outer {4} source {5}/{6} correction {7} earlier {8:F6} mix {9:F6} train {10} random {11}",
                levels,jitter,linked,candidate,outer,source,n,corrected,prior/n,combined/n,train,randomOrder);
            if(n!=runs*test||candidate<.9*n||source>outer||outer>candidate||source+corrected>n||
                (linked&&levels<=32&&source!=0)||(!linked&&source<.85*n))
                throw new Exception("Unexpected overlap at "+levels+" levels");
            return source;
        }
        static void StressNeighbourChecks(){
            NeighbourEdges();NeighbourHistory();
            foreach(int levels in new[]{4,8,16,32,64}){
                NeighbourSeries(levels,false,true);
                NeighbourSeries(levels,true,true);
                NeighbourSeries(levels,true,false);
            }
            int late=NeighbourSeries(64,true,true,960);
            int earlyRandom=NeighbourSeries(64,true,true,240,true);
            int lateRandom=NeighbourSeries(64,true,true,960,true);
            int separate=NeighbourSeries(64,true,false,960,true);
            Check(late==0&&lateRandom<=earlyRandom&&lateRandom<.2*separate,
                "Seyrek düzeyler yeniden görüldükçe kaynak ile güçlü uyarılmayı karıştıran karşılaştırmalar azalıyor");
        }
    }
}
