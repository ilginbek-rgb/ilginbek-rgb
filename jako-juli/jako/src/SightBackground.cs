namespace Tunek
{
    // One session-local comparison per visual detector. The first
    // candidate uses the word and its position. The other seven ignore
    // both and predict a constant detection rate. No words or images here.
    internal sealed class SightBackground
    {
        const double Renewal=1.0/64;
        readonly double[] weights=new double[8];
        readonly int series;
        double latest=double.NegativeInfinity;
        internal SightBackground(int series){
            this.series=series;
            weights[0]=1;
        }

        // A detector can change across many words or just one. Let each
        // word and position track whether sharing has helped there. Only
        // the two competing forecasts receive evidence, never their blend.
        internal struct Trust {
            double share,latest;
            int series;
            bool known;
            internal double Weight(int camera,double at){
                return known&&camera==series&&at>latest&&SensoryTrace.Finite(at)?share:.5;
            }
            internal void Learn(double word,double shared,int camera,double at,bool hit){
                if(camera<0||!SensoryTrace.Finite(at)||known&&(camera<series||camera==series&&at<=latest))return;
                double prior=Weight(camera,at);
                double a=prior*(hit?shared:1-shared),b=(1-prior)*(hit?word:1-word);
                share=a+b>0?(1-Renewal)*(a/(a+b))+Renewal*.5:.5;
                latest=at;series=camera;known=true;
            }
        }

        // A new camera series has no inherited evidence. An older delivery
        // can still score its frozen forecast but cannot train this filter.
        internal double Predict(double word,int camera,double at){
            if(camera!=series||!SensoryTrace.Finite(at)||at<=latest)return word;
            double probability=weights[0]*word;
            for(int i=1;i<8;i++)probability+=weights[i]*(i/8.0);
            return Life.Unit(probability);
        }

        internal void Learn(double word,int camera,double at,bool hit){
            if(camera!=series||!SensoryTrace.Finite(at)||at<=latest)return;
            latest=at;
            // Each candidate is scored with its own likelihood. Use the
            // original forecast frozen at decoding, never the mixture or a
            // probability refitted on the outcome that just arrived.
            double mass=0;
            for(int i=0;i<8;i++){
                double p=i==0?word:i/8.0;
                weights[i]*=hit?p:1-p;
                mass+=weights[i];
            }
            // Return a small share to the prior after each clear result.
            // If a certain initial prediction failed, restart at the prior.
            for(int i=0;i<8;i++){
                double prior=i==0?7.0/8:i==4?1.0/16:1.0/96;
                weights[i]=mass>0?(1-Renewal)*(weights[i]/mass)+Renewal*prior:prior;
            }
        }

        internal static void Record(ref SightBackground[] models,int cue,double word,int series,double at,bool hit){
            if(series<0||!SensoryTrace.Finite(at))return;
            if(models==null)models=new SightBackground[LanguageMemory.Dimensions-LanguageMemory.ObjectStart];
            int i=cue-LanguageMemory.ObjectStart;
            if(models[i]==null||series>models[i].series)models[i]=new SightBackground(series);
            models[i].Learn(word,series,at,hit);
        }
    }
}
