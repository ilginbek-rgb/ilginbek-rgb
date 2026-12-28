using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;

namespace Tunek
{
    // The visual comparison is unordered. Only the two fine prototype banks
    // qualify. An absent contour or colour is not a measured difference.
    internal struct PairObservation
    {
        internal ulong Low,High;
        internal uint Hues,Shapes;
        internal int Cell,ClassPair;
        static int Unique(double[] code,int start,int end){
            int index=-1;
            for(int i=start;i<end;i++)if(code[i]!=0){
                if(code[i]!=1||index!=-1)return -1;
                index=i-start;
            }
            return index;
        }
        bool Add(int kind,double[] code){
            if(kind<=0||kind>=VisualMap.Aspect||code==null)return false;
            int hue=Unique(code,VisualMap.Hue,VisualMap.Shape);
            int shape=Unique(code,VisualMap.Shape,VisualMap.Width);
            if(hue<0||shape<0)return false;
            if(kind<64)Low|=1UL<<kind;else High|=1UL<<(kind-64);
            Hues|=1u<<hue;Shapes|=1u<<shape;
            return true;
        }
        internal static int ClassKey(int a,int b){
            return Math.Max(a,b)*VisualMap.Aspect+Math.Min(a,b);
        }
        internal static bool Read(PairSource a,PairSource b,out PairObservation pair){
            pair=new PairObservation();
            if(!pair.Add(a.Kind,a.First)||!pair.Add(b.Kind,a==b?a.Second:b.First))return false;
            // Unordered observed detector classes. No identity, position, or scene label.
            pair.ClassPair=ClassKey(a.Kind,b.Kind);
            // Bit 0: colour matched. Bit 1: contour matched.
            if((pair.Hues&(pair.Hues-1))==0)pair.Cell|=1;
            if((pair.Shapes&(pair.Shapes-1))==0)pair.Cell|=2;
            return true;
        }
    }

    // A ticket is shared by all utterances that witnessed this encounter.
    // The original single-object learner has its own consumption clock.
    internal sealed class PairSource
    {
        internal int Kind;
        internal double[] First,Second;
        internal bool Used;
    }
    internal sealed class PairFrame
    {
        internal PairObservation Observation;
        internal double Since;
        internal ViewInterval[] Views;
        PairSource first,second;
        internal static PairFrame Make(PairSource a,PairSource b,double since=0){
            if(a==null||b==null||a.Used||b.Used)return null;
            PairObservation pair;
            if(!PairObservation.Read(a,b,out pair))return null;
            return new PairFrame{first=a,second=b,Observation=pair,Since=since};
        }
        internal bool Consume(){
            if(first.Used||second.Used)return false;
            first.Used=second.Used=true;return true;
        }
        internal bool SameEncounter(PairFrame other){
            if(other==null)return false;
            return (first==other.first&&second==other.second)||
                   (first==other.second&&second==other.first);
        }
    }

    // Intersect the anonymous features of successive examples. Credit one
    // diverse group only after no single class, hue or outline was common to
    // every member. A fixed example replayed indefinitely earns no such credit.
    public sealed class PairCell
    {
        [XmlAttribute] public double Heard,Excluded,Variety;
        // Of the incomplete captions, how much is already accounted for
        // by a confirmed occurrence or an excluded repeat of THIS word?
        [XmlAttribute] public double Accounted;
        public bool ShouldSerializeAccounted(){return Accounted>0;}
        [XmlAttribute] public ulong Low,High;
        [XmlAttribute] public uint Hues,Shapes;
        internal void Fade(double keep){
            Heard*=keep;Excluded*=keep;Variety*=keep;Accounted*=keep;
            if(Heard<.25){Low=High=0;Hues=Shapes=0;}
        }
        internal void Add(PairObservation pair){
            Heard++;
            if((Low|High|Hues|Shapes)==0){
                Low=pair.Low;High=pair.High;Hues=pair.Hues;Shapes=pair.Shapes;
            }else{
                Low&=pair.Low;High&=pair.High;Hues&=pair.Hues;Shapes&=pair.Shapes;
                if((Low|High|Hues|Shapes)==0)Variety++;
            }
        }
        internal bool Valid(double keep,double available,double gaps){
            return Heard>=0&&Excluded>=0&&Variety>=0&&Variety<=Heard&&
                Heard+Excluded<=PairEnvironment.Limit&&(Heard+Excluded)*keep<=available+.000001&&
                Accounted>=0&&Accounted<=Heard+Excluded+.000001&&Accounted*keep<=gaps+.000001&&
                (Heard+Excluded-Accounted)*keep<=available-gaps+.000001&&
                (Low&1)==0&&High<65536&&Hues<(1u<<24);
        }
    }

    public sealed class PairEnvironment
    {
        // Model parameters, not biological constants. Time advances only for
        // a new, complete comparison with accepted speech. Lazy decay keeps
        // the work proportional to the current utterance, not the vocabulary.
        internal const double Keep=.985,Limit=1/(1-Keep)+.000001;
        [XmlAttribute] public long Clock;
        [XmlAttribute] public double[] Seen=new double[4];
        // Shared exposure clock for possibly missing words. No guess at
        // identity and no scan of the vocabulary when a gap arrives.
        [XmlAttribute] public double[] Gaps;
        public PairTransferHistory Transfer;
        internal bool Valid(){
            if(Gaps!=null){
                if(Gaps.Length!=4||Seen==null||Seen.Length!=4)return false;
                for(int i=0;i<4;i++)if(!(Gaps[i]>=0&&Gaps[i]<=Seen[i]))return false;
            }
            return (Transfer==null||Transfer.Valid(Clock))&&Clock>0&&Clock<long.MaxValue&&Seen!=null&&Seen.Length==4&&Seen.All(x=>x>=0)&&
                Math.Abs(Seen.Sum()-(1-Math.Pow(Keep,Clock))/(1-Keep))<.000001;
        }
        internal void Observe(PairObservation pair,ReceptiveWindow words,PairPrediction expected,bool gap=false,
            PairPrediction.Sources witnesses=null){
            Clock++;
            if(Transfer==null)Transfer=new PairTransferHistory{Since=Clock};
            bool first=Transfer.First(pair.ClassPair);
            for(int i=0;i<4;i++)Seen[i]=Seen[i]*Keep+(pair.Cell==i?1:0);
            if(gap&&Gaps==null)Gaps=new double[4];
            if(Gaps!=null)for(int i=0;i<4;i++)Gaps[i]=Gaps[i]*Keep+(gap&&pair.Cell==i?1:0);
            foreach(var word in words.Active){
                if(word.PairLink==null)word.PairLink=new PairAssociation();
                var link=word.PairLink;
                link.Advance(Clock);
                if(expected!=null)expected.Check(word,link,pair.Cell,first,gap,words,witnesses);
                link.Cells[pair.Cell].Add(pair);
                if(gap)link.Cells[pair.Cell].Accounted++;
            }
            // Ineligible repetitions are not counterexamples for that word.
            foreach(var word in words.Repeated){
                if(word.PairLink==null)word.PairLink=new PairAssociation();
                word.PairLink.Advance(Clock);
                var cell=word.PairLink.Cells[pair.Cell];
                cell.Excluded++;
                if(gap)cell.Accounted++;
            }
        }
    }

    public sealed class PairAssociation
    {
        [XmlAttribute] public long At;
        public PairCell[] Cells={new PairCell(),new PairCell(),new PairCell(),new PairCell()};
        // Four independent forecasts: unequal/equal colour and unequal/equal contour.
        [XmlAttribute] public double[] Tests=new double[4],Hits=new double[4];
        public PairTransferEvidence Transfer;
        internal bool Valid(PairEnvironment env,int heard){
            if(Transfer!=null&&!Transfer.Valid(env,heard))return false;
            if(env==null||At<=0||At>env.Clock||Cells==null||Cells.Length!=4||
                Tests==null||Tests.Length!=4||Hits==null||Hits.Length!=4)return false;
            double keep=Math.Pow(PairEnvironment.Keep,env.Clock-At);
            for(int i=0;i<4;i++)if(Cells[i]==null||env.Gaps==null&&Cells[i].Accounted!=0||
                !Cells[i].Valid(keep,env.Seen[i],env.Gaps==null?0:env.Gaps[i])||
                !(Hits[i]>=0&&Hits[i]<=Tests[i]&&Tests[i]<=PairEnvironment.Limit))return false;
            double count=Cells.Sum(c=>c.Heard);
            return count<=heard+.000001&&Tests[0]+Tests[1]<=count+.000001&&Tests[2]+Tests[3]<=count+.000001;
        }
        internal void Advance(long clock){
            double keep=Math.Pow(PairEnvironment.Keep,clock-At);
            for(int i=0;i<4;i++){Cells[i].Fade(keep);Tests[i]*=keep;Hits[i]*=keep;}
            At=clock;
        }
        // Hold the other relation fixed, then repeat with its value reversed.
        // A feature that only follows one combination cannot pass both tests.
        double Contrast(PairEnvironment env,double keep,int no,int yes,bool guardGaps){
            double a=Cells[no].Heard*keep,b=Cells[yes].Heard*keep;
            double na=env.Seen[no]-Cells[no].Excluded*keep,nb=env.Seen[yes]-Cells[yes].Excluded*keep;
            if(Math.Min(na,nb)<2.5||Math.Max(a,b)<2.5)return 0;
            // Both frequency contrast and selectivity must retain their
            // direction if every unresolved opportunity on the weaker side
            // contained the word. This is a bound, never a learned hit.
            int winner=b>a?yes:no,rival=b>a?no:yes;
            if(Cells[winner].Variety*keep<1.15)return 0;
            double strong=Math.Max(a,b),weak=Math.Min(a,b);
            double strongTotal=b>a?nb:na,weakTotal=b>a?na:nb;
            if(guardGaps&&env.Gaps!=null){
                double unknown=Math.Max(0,env.Gaps[rival]-Cells[rival].Accounted*keep);
                weak+=Math.Min(unknown,Math.Max(0,weakTotal-weak));
            }
            double effect=strong/strongTotal-weak/weakTotal;
            double selectivity=(strong-weak)/(strong+weak+1);
            if(effect<=0||selectivity<=0)return 0;
            return (b>a?1:-1)*Math.Min(effect,selectivity);
        }
        internal double Candidate(PairEnvironment env,int axis){
            return Candidate(env,axis,true);
        }
        double Candidate(PairEnvironment env,int axis,bool guardGaps){
            double keep=Math.Pow(PairEnvironment.Keep,env.Clock-At);
            int bit=1<<axis,other=3^bit;
            double a=Contrast(env,keep,0,bit,guardGaps),b=Contrast(env,keep,other,3,guardGaps);
            if(a*b<=0||Math.Min(Math.Abs(a),Math.Abs(b))<.2)return 0;
            return Math.Sign(a)*Math.Min(Math.Abs(a),Math.Abs(b));
        }
        internal static int Channel(int axis,double value){return axis*2+(value>0?1:0);}
        internal double Confidence(PairEnvironment env,int axis,double candidate){
            int i=Channel(axis,candidate);
            double keep=Math.Pow(PairEnvironment.Keep,env.Clock-At);
            double strength=candidate*Math.Max(0,(2*Hits[i]-Tests[i])*keep)/(2+Tests[i]*keep);
            if(Transfer==null||strength==0)return strength;
            // The general forecast already includes the first presentations.
            // Bound it by transfer evidence without charging misses twice.
            return Math.Sign(strength)*Math.Min(Math.Abs(strength),Transfer.Reliability(i));
        }
        // The conservative test alone can propose a direction. The second
        // forecast changes only its magnitude, under the same transfer cap.
        internal double Project(PairEnvironment env,int axis,double candidate,out double guarded,out double upper){
            double value=Confidence(env,axis,candidate);
            guarded=upper=Math.Abs(value);
            if(value==0||env.Gaps==null)return value;
            double other=Candidate(env,axis,false);
            if(other*candidate<=0)return value;
            upper=Math.Max(guarded,Math.Abs(Confidence(env,axis,other)));
            if(Transfer==null||Transfer.Calibration==null)return value;
            double share=Transfer.Calibration.Share(Channel(axis,candidate));
            return Math.Sign(value)*(guarded+share*(upper-guarded));
        }
    }

    // Only the current episode holds this prediction. Score each sound on
    // the next eligible evidence, before learning from that evidence. Neither
    // the camera nor a desired answer enters the forecast. No motor output.
    internal sealed class PairPrediction
    {
        struct Forecast {
            internal double Direction,Guarded,Upper;
            internal int Sign;
        }
        readonly Dictionary<int,Forecast[]> forecasts=new Dictionary<int,Forecast[]>();
        readonly double[] positive=new double[2],negative=new double[2];
        // Word IDs are negative. Zero means absent, positive means
        // competing or incomplete evidence. A repeated token is one source.
        internal sealed class Sources {
            readonly int[] source=new int[2],cue=new int[2];
            internal void Add(int number,int axis,int sign,bool independent=true){
                if(sign==0)return;
                source[axis]=independent&&source[axis]==0?number:1;
                cue[1-axis]=sign;
            }
            internal bool SamePair(Sources other){return source[0]==other.source[0]&&source[1]==other.source[1];}
            internal bool Independent {get{return source[0]<0&&source[1]<0&&source[0]!=source[1];}}
            internal int Companion(int axis){return Independent?cue[axis]:0;}
            internal int Witnessed(int axis,int number,ReceptiveWindow words){
                int sign=Companion(axis);
                return sign!=0&&source[axis]==number&&words.Active.Any(w=>w.Voice.Number==source[1-axis])?sign:0;
            }
        }
        readonly Sources utterance=new Sources();
        // Retain each projected direction at decoding. The timing filter
        // may narrow attribution later, but never changes the forecast.
        internal void Include(Sources witnesses,int number,bool independent){
            Forecast[] guesses;
            if(!forecasts.TryGetValue(number,out guesses))return;
            for(int axis=0;axis<2;axis++)witnesses.Add(number,axis,guesses[axis].Sign,independent);
        }
        internal double Read(int axis){return positive[axis]-negative[axis];}
        internal static PairPrediction From(LanguageMemory memory,IList<HeardWord> tokens){
            if(memory.Pairs==null)return null;
            PairPrediction result=null;
            PairTransferEvidence[] history=null;
            foreach(var token in tokens){
                var word=memory.Lookup(token.Key);
                if(word==null||word.PairLink==null)continue;
                int number=word.Voice.Number;
                if(result!=null&&result.forecasts.ContainsKey(number))continue;
                var link=word.PairLink;
                double hue=link.Candidate(memory.Pairs,0),shape=link.Candidate(memory.Pairs,1);
                if(hue==0&&shape==0)continue;
                if(result==null){result=new PairPrediction();history=new PairTransferEvidence[2];}
                var guesses=new Forecast[2];result.forecasts.Add(number,guesses);
                for(int axis=0;axis<2;axis++){
                    double direction=axis==0?hue:shape;
                    if(direction==0)continue;
                    guesses[axis].Direction=direction;
                    double value=link.Project(memory.Pairs,axis,direction,
                        out guesses[axis].Guarded,out guesses[axis].Upper);
                    result.positive[axis]=Math.Max(result.positive[axis],value);
                    result.negative[axis]=Math.Max(result.negative[axis],-value);
                    // Only a single independent source per axis can
                    // attribute a later error to a particular context.
                    if(value!=0){
                        guesses[axis].Sign=Math.Sign(value);
                        result.utterance.Add(number,axis,guesses[axis].Sign);
                        history[axis]=link.Transfer;
                    }
                }
            }
            if(result!=null&&result.utterance.Independent){
                for(int axis=0;axis<2;axis++){
                    if(history[axis]==null)continue;
                    double value=result.Read(axis);
                    int channel=PairAssociation.Channel(axis,value);
                    double strength=history[axis].WithCue(channel,result.utterance.Companion(axis),Math.Abs(value));
                    if(value>0)result.positive[axis]=strength;else result.negative[axis]=strength;
                }
            }
            return result;
        }
        internal void Check(WordExperience word,PairAssociation link,int cell,bool first,bool gap,ReceptiveWindow words,Sources witnesses){
            Forecast[] guesses;
            if(!forecasts.TryGetValue(word.Voice.Number,out guesses))return;
            for(int axis=0;axis<2;axis++){
                double guess=guesses[axis].Direction;
                if(guess==0)continue;
                int i=PairAssociation.Channel(axis,guess);
                link.Tests[i]++;
                bool hit=(guess>0)==((cell&(1<<axis))!=0);
                if(hit)link.Hits[i]++;
                if(first){
                    if(link.Transfer==null)link.Transfer=new PairTransferEvidence();
                    // The companion must have been independently heard
                    // while the same comparison was visible.
                    // Timed witnesses have already excluded local gaps.
                    // A gap anywhere still excludes the whole-clip fallback
                    // and the comparison of confidence estimates below.
                    var joint=witnesses??(gap?null:utterance);
                    int context=joint==null?0:joint.Witnessed(axis,word.Voice.Number,words);
                    link.Transfer.Score(i,hit,context);
                    // Never recompute either prediction from the updated
                    // memory. Only a clear first presentation can compare them.
                    bool otherMatched=(cell&(1<<(1-axis)))!=0;
                    if(!gap)link.Transfer.Compare(i,otherMatched,hit,guesses[axis].Guarded,guesses[axis].Upper);
                }
            }
        }
    }
}
