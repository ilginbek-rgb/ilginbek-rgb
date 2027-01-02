using System;
using System.Collections.Generic;

namespace Tunek
{
    internal sealed partial class StressCourse
    {
        // Check overlap at the strength being queried. The width is
        // selected by pooled exposure alone, before inspecting labels.
        // Later stress only calibrates the forecast at earlier strengths.
        internal struct StrengthSupport {
            double sound,word,soundSquares,wordSquares;
            double scored,scoredSquares,error;
            internal double Radius;
            // Pooled across sources. Only errors against the body and
            // strength fit, computed before each outcome, enter here.
            internal double? Bias {
                get{return Ready(scored,scoredSquares)?(double?)(error/(1+scored)):null;}
            }
            internal double Mass {get{return sound+word;}}
            internal double Patterns {get{return soundSquares>0?sound*sound/soundSquares:0;}}
            internal double Words {get{return wordSquares>0?word*word/wordSquares:0;}}
            internal bool OuterMixed {get{return Ready(sound,soundSquares)&&Ready(word,wordSquares);}}
            internal bool Mixed {get{return InnerMixed&&OuterMixed;}}
            internal bool InnerMixed;
            // A wider sample can reach across two disjoint clusters.
            // Check the first six effective observations as well. Each
            // side must contribute at least half a typical weight there.
            internal bool CheckInner(){
                double squares=soundSquares+wordSquares;
                if(!Ready(Mass,squares))return false;
                InnerMixed=2*Mass*Math.Min(sound,word)>=squares;
                return true;
            }
            internal bool Enough {
                get{
                    double squares=soundSquares+wordSquares;
                    return Mass>=2&&squares>0&&Mass*Mass>=24*squares;
                }
            }
            internal void Add(bool fromWord,double w,double? residual){
                if(fromWord){word+=w;wordSquares+=w*w;}
                else{sound+=w;soundSquares+=w*w;}
                if(residual.HasValue){scored+=w;scoredSquares+=w*w;error+=w*residual.Value;}
            }
            internal void Include(StrengthSupport earlier,double age){
                sound+=earlier.sound*age;word+=earlier.word*age;
                soundSquares+=earlier.soundSquares*age*age;
                wordSquares+=earlier.wordSquares*age*age;
                scored+=earlier.scored*age;scoredSquares+=earlier.scoredSquares*age*age;
                error+=earlier.error*age;
            }
        }

        // One sorted aggregate per distinct internal peak in this
        // sensory channel. No audio, word identity or episode list.
        internal sealed class StrengthNeighbours {
            struct Bin : IComparable<Bin> {
                internal double Peak;
                internal long At;
                internal StrengthSupport Support;
                public int CompareTo(Bin other){return Peak.CompareTo(other.Peak);}
            }
            readonly List<Bin> bins=new List<Bin>();
            readonly double keep;
            long confirmed;
            internal StrengthNeighbours(double retention){
                if(!(retention>0&&retention<1))throw new ArgumentOutOfRangeException("retention");
                keep=retention;
            }
            double Age(Bin b){return Math.Pow(keep,confirmed-b.At);}
            internal void Record(double peak,bool word,double weight,double? residual){
                if(!(peak>.65&&peak<=1))throw new ArgumentOutOfRangeException("peak");
                if(!(weight>0&&weight<=1))throw new ArgumentOutOfRangeException("weight");
                if(residual.HasValue&&!SensoryTrace.Finite(residual.Value))throw new ArgumentOutOfRangeException("residual");
                confirmed++;
                var item=new Bin{Peak=peak,At=confirmed};
                int index=bins.BinarySearch(item);
                if(index>=0){
                    var earlier=bins[index];
                    item.Support.Include(earlier.Support,Age(earlier));
                }
                item.Support.Add(word,weight,residual);
                if(index>=0)bins[index]=item;
                else bins.Insert(~index,item);
                // Discard only numerically negligible exposure. Neither
                // the number of words nor a new peak evicts an old one.
                if(confirmed%256==0)bins.RemoveAll(b=>b.Support.Mass*Age(b)<1e-12);
            }

            internal StrengthSupport Read(double peak){
                if(!(peak>.65&&peak<=1))throw new ArgumentOutOfRangeException("peak");
                int right=bins.BinarySearch(new Bin{Peak=peak});
                if(right<0)right=~right;
                int left=right-1;
                var result=new StrengthSupport();
                bool fixedInner=false;
                while(left>=0||right<bins.Count){
                    double a=left>=0?peak-bins[left].Peak:double.PositiveInfinity;
                    double b=right<bins.Count?bins[right].Peak-peak:double.PositiveInfinity;
                    double nearest=Math.Min(a,b);
                    // The fine model's two triangular sites cannot share
                    // peaks a full 0.01 apart. Include all distance ties
                    // before checking support, including roundoff at 1.
                    const double tolerance=1e-14;
                    if(nearest>=.01-tolerance)break;
                    double limit=Math.Min(nearest+tolerance,.01-tolerance);
                    while(left>=0&&peak-bins[left].Peak<=limit){
                        var item=bins[left--];
                        result.Include(item.Support,Age(item));
                        result.Radius=Math.Max(result.Radius,peak-item.Peak);
                    }
                    while(right<bins.Count&&bins[right].Peak-peak<=limit){
                        var item=bins[right++];
                        result.Include(item.Support,Age(item));
                        result.Radius=Math.Max(result.Radius,item.Peak-peak);
                    }
                    if(!fixedInner)fixedInner=result.CheckInner();
                    if(result.Enough)break;
                }
                return result;
            }
        }
        readonly StrengthNeighbours[] neighbours=new StrengthNeighbours[SensoryCircuit.Channels];
    }
}
