using System;
using System.Collections.Generic;
using System.Globalization;

namespace Tunek
{
    // Read-only attribution of the existing body equation, in simulation seconds.
    // No audio, words, identities or decisions are stored here.
    internal sealed class StressWindow
    {
        internal struct Change {
            public int Seconds;
            public double Baseline,Sound,Word,Both,Care;
            public double Total {get{return Baseline+Sound+Word+Both+Care;}}
        }
        struct Bucket {internal long At;internal Change Change;internal double Peak;}
        readonly Bucket[] samples=new Bucket[60];
        long last=-1;
        internal void Clear(){Array.Clear(samples,0,samples.Length);last=-1;}
        int Slot(double now){
            long at=(long)now;
            if(at<last)Clear();
            int i=(int)(at%samples.Length);
            if(samples[i].At!=at)samples[i]=new Bucket{At=at};
            last=at;return i;
        }
        internal void Step(double now,double baseline,double rise,double sound,double word){
            int i=Slot(now);
            if(samples[i].Change.Seconds!=0)return;
            samples[i].Change.Seconds=1;samples[i].Change.Baseline=baseline;
            // This is the stronger internal alert before multiplication
            // by the remaining stress range. It is not microphone volume.
            if(rise>0&&sound!=word&&sound>=0&&sound<=1&&word>=0&&word<=1)
                samples[i].Peak=Math.Max(sound,word);
            if(sound>word)samples[i].Change.Sound=rise;
            else if(word>sound)samples[i].Change.Word=rise;
            else samples[i].Change.Both=rise;
        }
        internal void Care(double now,double delta){samples[Slot(now)].Change.Care+=delta;}
        // A tie stays unattributed. Reading a missing second must not
        // allocate a slot, move the clock or reuse an earlier bucket.
        Bucket Recorded(double now){
            if(!(now>=0&&now<=last&&now==Math.Floor(now)))return default(Bucket);
            var sample=samples[(int)((long)now%samples.Length)];
            return sample.At==now?sample:default(Bucket);
        }
        internal double SignedRise(double now){
            var sample=Recorded(now).Change;
            return sample.Sound-sample.Word;
        }
        internal double Peak(double now){return Recorded(now).Peak;}
        internal Change Read(double now){
            var value=new Change();
            foreach(var s in samples){
                if(s.At>now||now-s.At>=samples.Length)continue;
                value.Seconds+=s.Change.Seconds;value.Baseline+=s.Change.Baseline;
                value.Sound+=s.Change.Sound;value.Word+=s.Change.Word;
                value.Both+=s.Change.Both;value.Care+=s.Change.Care;
            }
            return value;
        }
        internal string Describe(double now){
            var change=Read(now);
            if(change.Seconds==0)return "";
            var parts=new List<string>();
            var culture=CultureInfo.GetCultureInfo("tr-TR");
            Action<string,double> add=(name,value)=>{
                if(Math.Abs(value)>=.00005)parts.Add(name+" "+(100*value).ToString("+0.00;-0.00;0.00",culture));
            };
            add("dengeye dönüş",change.Baseline);add("ses örüntüsü",change.Sound);
            add("sözcük yeniliği",change.Word);add("eşit ses ve sözcük sinyali",change.Both);add("sosyal temas veya bakım",change.Care);
            string total=(100*change.Total).ToString("+0.00;-0.00;0.00",culture);
            return "Stres değişimi · "+change.Seconds+" sn · net "+total+" puan"+
                (parts.Count==0?"":"  ("+String.Join(" · ",parts)+")");
        }
    }
}
