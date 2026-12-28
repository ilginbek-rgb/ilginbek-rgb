using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Keep both bounds for the previous independent view of each word.
    // A competing patch may exclude one pair but leave another unresolved.
    internal struct HueObservation
    {
        internal readonly uint Seen,Possible;
        internal HueObservation(VisualField field,int count,uint unresolved){
            uint seen=0;
            if(unresolved!=uint.MaxValue)foreach(var code in field.Evidence.Values)
                for(int i=0;i<count;i++)if(code[VisualMap.Hue+i]==1)seen|=1u<<i;
            Seen=seen;
            Possible=seen|unresolved;
        }
        internal int Side(int low,int high){
            uint a=1u<<(low-VisualMap.Hue),b=1u<<(high-VisualMap.Hue);
            if((Seen&a)!=0&&(Possible&b)==0)return -1;
            if((Seen&b)!=0&&(Possible&a)==0)return 1;
            return 0;
        }
    }

    // Two learned shades may stand for the same spoken cue. A joint sighting
    // is not a substitution. A single lasting change is not bidirectional.
    public sealed class HueAlternation
    {
        [XmlAttribute] public int Low,High;
        [XmlAttribute] public double LowOnly,HighOnly,ToLow,ToHigh;

        internal static bool Close(VisualMap map,int a,int b){
            var x=map.Colours[a-VisualMap.Hue];var y=map.Colours[b-VisualMap.Hue];
            // Only neighbours whose recognition ranges overlap can compete.
            return x.Distance(y.Centre)<2*VisualMap.HueRadius;
        }
        internal void Record(HueObservation previous,HueObservation current,double decay){
            int before=previous.Side(Low,High),now=current.Side(Low,High);
            LowOnly=decay*LowOnly+(now<0?1:0);
            HighOnly=decay*HighOnly+(now>0?1:0);
            ToLow=decay*ToLow+(before>0&&now<0?1:0);
            ToHigh=decay*ToHigh+(before<0&&now>0?1:0);
        }
        internal bool Valid(VisualLinks links,VisualMap map){
            return Low>=VisualMap.Hue&&Low<High&&High<VisualMap.Hue+map.Colours.Count&&
                ToLow>=0&&ToHigh>=0&&ToLow<=LowOnly&&ToHigh<=HighOnly&&
                LowOnly<=links.Support[Low]+1e-6&&HighOnly<=links.Support[High]+1e-6&&
                LowOnly+HighOnly<=links.Mass+1e-6;
        }
    }

    public sealed partial class VisualLinks
    {
        public List<HueAlternation> Alternations;
        public bool ShouldSerializeAlternations(){return Alternations!=null&&Alternations.Count>0;}

        internal void ObserveAlternations(VisualField field,int word,VisualMap map,uint unresolved,double decay){
            var current=new HueObservation(field,map.Colours.Count,unresolved);
            var previous=field.History==null?default(HueObservation):field.History.ExchangeHues(word,current);
            // Both exclusions must hold in their own views. A later clear
            // measurement cannot eliminate a rival from an earlier tie.
            uint left=previous.Seen&~current.Possible,arrived=current.Seen&~previous.Possible;
            if(left!=0&&arrived!=0){
                for(int a=0;a<map.Colours.Count;a++)if((left&(1u<<a))!=0)
                    for(int b=0;b<map.Colours.Count;b++)if((arrived&(1u<<b))!=0){
                        int low=VisualMap.Hue+Math.Min(a,b),high=VisualMap.Hue+Math.Max(a,b);
                        if(!HueAlternation.Close(map,low,high))continue;
                        if(Alternations==null)Alternations=new List<HueAlternation>();
                        if(!Alternations.Exists(x=>x.Low==low&&x.High==high))
                            Alternations.Add(new HueAlternation{Low=low,High=high});
                    }
            }
            if(Alternations!=null)foreach(var pair in Alternations)pair.Record(previous,current,decay);
        }

        bool Diverse(int index){
            int j=index-VisualMap.Aspect;
            return Located[j]>=3&&Located[j]-Balance[j]>=.36*Located[j];
        }
        double Background(VisualLinks background,int i){
            double rate=background.Rate(i,true);
            return Shared==null?rate:Math.Max(rate,Shared[i]/Mass);
        }
        double CombinedScore(VisualLinks background,VisualMap map,HueAlternation pair){
            int a=pair.Low,b=pair.High;
            if(pair.ToLow<1.5||pair.ToHigh<1.5||pair.LowOnly<3||pair.HighOnly<3||
                !Diverse(a)||!Diverse(b)||!HueAlternation.Close(map,a,b)||
                background.Samples(a)<5||background.Samples(b)<5)return 0;
            // Use an upper bound for the background union. The numerator
            // has one credit at most per scene, even with many distractors.
            double x=pair.LowOnly/Mass,y=pair.HighOnly/Mass;
            double u=Background(background,a),v=Background(background,b);
            if(x<=u+.04||y<=v+.04)return 0;
            return (x+y)*(x+y-u-v);
        }
        bool ValidAlternations(VisualMap map){
            if(Alternations==null||Alternations.Count==0)return true;
            int n=map.Colours.Count;
            if(Alternations.Count>n*(n-1)/2)return false;
            var keys=new HashSet<int>();
            foreach(var pair in Alternations)
                if(pair==null||!pair.Valid(this,map)||!keys.Add(pair.Low*VisualMap.Width+pair.High))return false;
            return true;
        }
    }
}
