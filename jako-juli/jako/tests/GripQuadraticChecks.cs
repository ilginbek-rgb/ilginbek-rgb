using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Recreate both weighted least squares problems from the individual
        // toe rows. Givens rotations never build the model's normal matrix.
        static double[] ToeTimeQr(List<double[][]> history,int columns,double retain=.95){
            var triangle=new double[columns,columns+1];
            for(int i=0;i<columns;i++)triangle[i,i]=1;
            var v=new double[columns+1];
            for(int at=0;at<history.Count;at++){
                double w=Math.Pow(retain,.5*(history.Count-1-at));
                foreach(var row in history[at]){
                    for(int i=0;i<columns;i++)v[i]=w*row[i];
                    v[columns]=w*row[row.Length-1];
                    for(int i=0;i<columns;i++){
                        double a=triangle[i,i],b=v[i],norm=Math.Sqrt(a*a+b*b);
                        for(int j=i;j<=columns;j++){
                            double old=triangle[i,j];
                            triangle[i,j]=(a*old+b*v[j])/norm;
                            v[j]=(a*v[j]-b*old)/norm;
                        }
                    }
                }
            }
            var answer=new double[columns];
            for(int i=columns-1;i>=0;i--){
                double y=triangle[i,columns];
                for(int j=i+1;j<columns;j++)y-=triangle[i,j]*answer[j];
                answer[i]=y/triangle[i,i];
            }
            return answer;
        }

        static void ToeTimeFitChecks(){
            var history=new List<double[][]>();
            var fit=new GripRelay.Fit();var random=new Random(8731);
            double diff=0;
            for(int t=0;t<=100;t++){
                var a=ToeTimeQr(history,2);var b=ToeTimeQr(history,3);
                var actual=fit.Issue();
                if(actual.QuadraticPrior!=history.Count)throw new Exception("Mismatched toe histories");
                diff=Math.Max(diff,Math.Max(Math.Abs(a[0]-actual.MatchedLevel),Math.Abs(a[1]-actual.MatchedTime)));
                diff=Math.Max(diff,Math.Max(Math.Abs(b[0]-actual.FullLevel),Math.Abs(b[1]-actual.FullTime)));
                diff=Math.Max(diff,Math.Abs(b[2]-actual.QuadraticGain));
                if(t==100)break;
                var block=new double[8][];var update=new GripRelay.Fit();
                for(int toe=0;toe<8;toe++){
                    double x=t%5==0?0:random.Next(-20,21);
                    double m=t%5==0?0:t<20?2*x:random.Next(-22,23);
                    double z=t%10==0?0:t%5==0?toe-3.5:t<20?3*x:random.Next(-25,26);
                    double y=random.NextDouble()-.5;
                    block[toe]=new[]{x,m,z,y};
                    update.Add(x,0,m,y,z);
                }
                fit.Learn(update);
                if(t%10!=0)history.Add(block);
            }
            double mean=0,linear=0,square=0;
            for(int t=1;t<=250;t++){
                int k=2*t-251;double q=(3*k*k-62499)*GripRelay.QuadraticScale;
                mean+=q;linear+=k*q;square+=q*q;
            }
            Console.WriteLine("    Toe QR · 101 fits max error {0:E6}",diff);
            Check(diff<1e-10&&fit.QuadraticExamples==90&&fit.MomentExamples==80&&
                NearToe(mean,0)&&NearToe(linear,0)&&NearToe(square,250),
                "İki ve üç değişkenli tutuş tahminleri aynı geçmişten bağımsız QR hesabıyla elde ediliyor");

            // Two spikes per toe, one in each half, the same time sum.
            // Compare a wide pair with a narrow pair on the same foot.
            var input=new GripForecast.Sample();var outcome=new GripForecast.Sample();
            for(int i=0;i<24;i++){
                input.Pressure[i]=input.Fast[i]=input.Slow[i]=1.0/24;
                outcome.Pressure[i]=(i/3%2==0?.58:.42)/12;
            }
            for(int d=0;d<8;d++){
                int k=d%2==0?129:51; // ticks 61 and 190, or 100 and 151
                input.Balance[d]=2;input.Quadratic[d]=2*(3*k*k-62499);
            }
            var reader=new GripRelay();var fresh=new GripRelay.Fit();
            GripRelay.Trial last=new GripRelay.Trial();
            for(int i=0;i<10;i++){
                reader.Issue(input,new GripForecast.Mixture(0,0),fresh);
                last=reader.Score(outcome,ref fresh);
                if(last.HasCount||last.HasMoment||last.HasPhase||!last.HasQuadratic||last.QuadraticPrior!=i||
                    !NearToe(last.HoldError,last.MatchedError)||!NearToe(last.HoldError,.08))
                    throw new Exception("Unexpected evidence in a matched doublet");
            }
            string line=CareReading.GripForecastLine(new GripForecast.Trial{Relays=last});
            double contrast=3*(129*129-51*51)*GripRelay.QuadraticScale;
            double evidence=8*contrast*contrast*(1-Math.Pow(.95,9))/.05;
            Check(NearToe(last.QuadraticError,.08/(1+evidence))&&last.MomentPrior==0&&last.Prior==0&&
                line.Contains("ortasına uzaklığı")&&!line.Contains("ayırt etmiyor"),
                "Sayı ve zaman toplamı eşitken yalnızca merkeze uzaklık değişiyorsa da tutuş geçmişi oluşuyor");

            // Reverse the pressure association after 32 observations.
            // The input stays the same throughout. Check the crossover
            // against a geometric sum, before learning each outcome.
            int crossover=-1;double first=0;
            for(int prior=10;prior<=64;prior++){
                bool reverse=prior>=32;
                for(int i=0;i<24;i++)outcome.Pressure[i]=((i/3%2==0)^reverse ? .58 : .42)/12;
                reader.Issue(input,new GripForecast.Mixture(0,0),fresh);
                last=reader.Score(outcome,ref fresh);
                double all=(1-Math.Pow(.95,prior))/.05;
                double recent=(1-Math.Pow(.95,Math.Max(0,prior-32)))/.05;
                double gain=8*contrast*contrast;
                double expected=.08*gain*(all-2*recent)/(1+gain*all);
                if(last.QuadraticPrior!=prior||!NearToe(last.QuadraticError,Math.Abs((reverse?-.08:.08)-expected)))
                    throw new Exception("Time course of grip reassociation");
                if(prior==32)first=last.QuadraticError;
                if(reverse&&crossover<0&&last.QuadraticError<last.MatchedError)crossover=prior-32;
            }
            Console.WriteLine("    Toe reversal · first {0:F9} crossed after {1} final {2:F9}",first,crossover,last.QuadraticError);
            Check(crossover==12&&first>.15&&last.QuadraticError<.03,
                "İlişki tersine döndüğünde yeni sonuçlar eski bağın yönünü 12 güncellemede değiştirdi");
        }
    }
}
