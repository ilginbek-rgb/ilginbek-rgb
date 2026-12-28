using System;

namespace Tunek
{
    // Union of support intervals [end, end + Span). The receiver admits
    // at most eight seconds of reordering, shorter than a single interval.
    public sealed class AmbientCoverage
    {
        internal const long Span=45L*Acoustics.Rate;
        public long From,Through,PriorEnd,Samples;
        public double[] Mean;

        internal AmbientCoverage Snapshot(){
            var copy=(AmbientCoverage)MemberwiseClone();
            copy.Mean=(double[])Mean.Clone();
            return copy;
        }

        internal long Extend(long t){
            long added;
            if(t>=Through){
                long gap=t-Through;
                if(gap>=Span){PriorEnd=Through+Span;From=t;}
                added=Math.Min(Span,gap);
                Through=t;
            }else{
                if(t>=From||Through-t>8L*Acoustics.Rate)return 0;
                long start=Math.Max(t,PriorEnd);
                added=From-start;
                From=start;
            }
            Samples=Math.Min(100*Span,Samples+added);
            return added;
        }
        internal static byte Rounded(double value){return (byte)Math.Floor(value+.5+1e-10);}
        internal static bool ValidMean(double[] mean,byte[] shape){
            if(mean==null||mean.Length!=shape.Length)return false;
            for(int i=0;i<mean.Length;i++)
                if(!(mean[i]>=0&&mean[i]<=255)||Rounded(mean[i])!=shape[i])return false;
            return true;
        }
        internal bool Valid(PeerCall call){
            if(PriorEnd<0||PriorEnd>From||From>Through||Through>1000000000000L*Acoustics.Rate||
                Samples<Math.Min(100*Span,Span+(Through-From))||Samples>100*Span||
                Samples/Span!=call.Votes||Through/Span!=call.LastVote)return false;
            return ValidMean(Mean,call.Shape);
        }
    }
}
