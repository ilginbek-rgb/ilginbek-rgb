using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Literal row deletion also removes a row as a partner. A single
        // close match with several partners must not survive its own loss.
        static bool LocalOrders(double[] distances){
            for(int omit=0;omit<6;omit++){
                bool below=false,above=false;
                for(int i=0;i<3;i++)for(int j=3;j<6;j++){
                    if(i==omit||j==omit||Math.Abs(distances[i]-distances[j])>.13)continue;
                    if(distances[i]<=distances[j])below=true;
                    if(distances[i]>=distances[j])above=true;
                }
                if(!below||!above)return false;
            }
            return true;
        }

        static void LocalDistanceChecks(){
            var rows=new List<VoiceConfidence.Sample>();
            var distances=new double[6];
            double[] values={.04,.12,.19,.38};
            int compared=0;
            for(int code=0;code<4096;code++){
                rows.Clear();
                var support=new CueMatch.LengthSupport();
                for(int i=0,k=code;i<6;i++,k/=4){
                    distances[i]=values[k%4];
                    var trial=new TrialError();int count=0;double error=0;
                    TrialError.Observe(trial,i<3?.06:.82,12,ref count,ref error);
                    var sample=new VoiceConfidence.Sample{At=10+i,X=i<3?0:.14,Outcome=trial,
                        Match=new CueMatch{Measured=true,Distance=distances[i]}};
                    rows.Add(sample);support.Include(sample,.1,.07);
                }
                bool high,stable;double mean,boundary;
                if(!CueMatch.TryInterval(rows,null,0,0,out mean,out high,out stable,out boundary)||
                    stable!=LocalOrders(distances)||stable!=support.Independent)
                    throw new Exception("Yerel akustik karşılaştırma "+code);
                compared++;
            }
            Check(compared==4096,"4.096 dizide iki süre hesabı da her karşılaşmayı sırayla dışarıda bırakan yerel karşılaştırmayla uyuşuyor");

            int slopes=0,intervals=0;
            foreach(bool reverse in new[]{true,false})foreach(bool invert in new[]{true,false})
            foreach(var mode in new[]{DistanceSeries.Aligned,DistanceSeries.One,DistanceSeries.Two,
                DistanceSeries.Prior,DistanceSeries.PastOnly,DistanceSeries.Crossed}){
                var linear=new MatchHistory();var curved=new MatchHistory();
                for(int i=0;i<48;i++){
                    bool cross=mode==DistanceSeries.One&&i==37||mode==DistanceSeries.Two&&(i==36||i==37)||
                        mode==DistanceSeries.Prior&&(i==12||i==37)||mode==DistanceSeries.PastOnly&&(i==12||i==13)||
                        mode==DistanceSeries.Crossed&&i/4%2==1;
                    bool brief=i%2==0;
                    int dx=i%6*6-15;bool edge=Math.Abs(dx)>6;
                    // In the first history the middle group has no nearby
                    // partner. In the second it has partners in one order.
                    double a=brief^reverse^cross?(i/2%2==0?.045:.381):.212;
                    double b=edge^reverse^cross?(i/6%2==0?.041:.378):.129;
                    var first=new TrialError();var second=new TrialError();
                    for(int j=0;j<(cross?9:1);j++){
                        linear.Review(linear.Probe(brief?95:312,a),(brief^invert)?.82:.06,first);
                        curved.Review(curved.Probe(181+dx,b),(edge^invert)?.82:.06,second);
                    }
                }
                bool enough=mode==DistanceSeries.Two||mode==DistanceSeries.Crossed;
                foreach(bool brief in new[]{true,false}){
                    var q=linear.Probe(brief?106:295,brief^reverse?.212:.045);
                    double actual=linear.Memory.Estimate(q,linear.Prior);
                    if(linear.Checks==48&&!q.Match.Supported&&!q.UseInterval&&Math.Abs(q.Forecast-linear.Prior)>.12&&
                        (enough?Math.Abs(actual-((brief^invert)?.82:.06))<.2:Near(actual,linear.Prior)))slopes++;
                }
                var middle=curved.Probe(181,reverse?.129:.041);
                double result=curved.Memory.Estimate(middle,curved.Prior);
                // Only an already observed local crossing can be
                // corroborated by the older interval window.
                bool confirmed=enough||mode==DistanceSeries.Prior;
                if(curved.Checks==48&&middle.InInterval&&!middle.Match.Supported&&middle.UseInterval==confirmed&&
                    (confirmed?Math.Abs(result-(invert?.82:.06))<.1:Near(result,curved.Prior)))intervals++;
            }
            Check(slopes==48,"Akustik aralığın boş ortası ve tek karşılaşmanın tekrarları süreye dayanak oluşturmuyor");
            Check(intervals==24,"Süre aralığında eski örnek ancak yakın sesler arasında gözlenmiş geçişi doğrulayabiliyor");

            int corrected=0;
            foreach(bool reverse in new[]{true,false})foreach(bool invert in new[]{true,false}){
                var h=new MatchHistory();var edit=new TrialError();
                for(int i=0;i<48;i++){
                    bool brief=i%2==0;
                    double d=brief^reverse^(i==36||i==38)?(i/2%2==0?.045:.381):.212;
                    h.Review(h.Probe(brief?95:312,d),(brief^invert^(i==36))?.82:.06,i==36?edit:null);
                }
                var frozen=h.Probe(106,reverse?.045:.212);double prior=h.Prior;
                for(int k=0;k<8;k++)h.Review(h.Probe(312,.17),invert?.06:.82,edit);
                double baseline=h.Prior;
                var revised=h.Probe(106,reverse?.045:.212);
                for(int k=0;k<30;k++)h.Review(h.Probe(95,.25),invert?.82:.06,edit);
                if(h.Checks==48&&h.Memory.Count==24&&Near(h.Memory.Estimate(frozen,prior),prior)&&
                    (h.Memory.Estimate(revised,baseline)-baseline)*(invert?-1:1)>.2&&
                    Near(h.Estimate(106,reverse?.045:.212),h.Prior))corrected++;
            }
            Check(corrected==4,"Yakın bir sesin sonucu düzeltilince süre desteği yeniden hesaplanıyor, eski tahmin değişmiyor");
        }
    }
}
