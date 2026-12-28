using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    public sealed class VisualConjunction
    {
        [XmlAttribute] public int Hue,Form;
        [XmlAttribute] public byte Owner;
        [XmlAttribute] public double Joined,Contrast,Balance,Uncertain;
        public bool ShouldSerializeUncertain(){return Uncertain>0;}
        // Part of Uncertain is already present in Joined when only the
        // comparison was ambiguous. Older saves lack this intersection
        // and keep their conservative upper bound until new evidence.
        [XmlAttribute] public double JoinedUncertain;
        public bool ShouldSerializeJoinedUncertain(){return JoinedUncertain>0;}
        // The current view might contain this pair, but there is no
        // eligible split to compare it with. Bound the join alone.
        [XmlAttribute] public double HiddenJoin;
        public bool ShouldSerializeHiddenJoin(){return HiddenJoin>0;}
        internal int Key {get{return FeatureLayout.Key(Hue,Form);}}
        internal bool Valid(VisualLinks links,VisualMap map){
            return Hue>=VisualMap.Hue&&Hue<VisualMap.Hue+map.Colours.Count&&
                (Form>=VisualMap.Aspect&&Form<VisualMap.Hue||
                 Form>=VisualMap.Shape&&Form<VisualMap.Shape+map.Contours.Count)&&
                (Owner>0||Contrast==0&&Balance==0&&Uncertain>0)&&Owner<80&&
                Uncertain>=0&&HiddenJoin>=0&&Contrast+Uncertain+HiddenJoin<=links.Mass+1e-6&&
                JoinedUncertain>=0&&JoinedUncertain<=Uncertain&&
                Contrast+JoinedUncertain<=Joined+1e-6&&
                Balance>=0&&Balance<=Contrast+1e-6&&Contrast>=0&&
                Contrast<=Joined+1e-6&&Joined>=0&&Joined+HiddenJoin<=links.Mass+1e-6&&
                Joined<=links.Support[Hue]+1e-6&&Joined<=links.Support[Form]+1e-6;
        }
    }

    public sealed partial class VisualLinks
    {
        public List<VisualConjunction> Conjunctions;
        public bool ShouldSerializeConjunctions(){return Conjunctions!=null&&Conjunctions.Count>0;}
        bool ValidConjunctions(VisualMap map){
            if(Conjunctions==null||Conjunctions.Count==0)return true;
            if(Conjunctions.Count>map.Colours.Count*(3+map.Contours.Count))return false;
            var seen=new HashSet<int>();
            foreach(var p in Conjunctions)
                if(p==null||!p.Valid(this,map)||!seen.Add(p.Key))return false;
            return true;
        }
        void TrackConjunction(int key){
            if(Conjunctions==null)Conjunctions=new List<VisualConjunction>();
            if(!Conjunctions.Exists(x=>x.Key==key))
                Conjunctions.Add(new VisualConjunction{Hue=key/VisualMap.Width,Form=key%VisualMap.Width});
        }
        // A rival whose features are readable only across views can
        // limit confidence. It cannot earn contrast or name a carrier.
        void ObserveConjunctions(VisualField field,FeatureLayout separate,double decay){
            if(separate==null&&Conjunctions==null)return;
            var scene=field.Layout;
            if(scene!=null&&separate!=null){
                foreach(int key in separate.Splits)if(scene.Candidate(key)!=0)TrackConjunction(key);
                foreach(var pair in scene.Together)
                    if(pair.Value>0&&separate.HiddenSplit(pair.Key))TrackConjunction(pair.Key);
                foreach(int key in scene.TiedRivals(separate))TrackConjunction(key);
            }
            if(Conjunctions==null)return;
            FeatureLayout partial=null;
            foreach(var p in Conjunctions){
                double credit=0,uncertain=0;
                int owner=scene==null?0:scene.Candidate(p.Key);
                bool split=separate!=null&&separate.Splits.Contains(p.Key);
                bool possible=owner!=0&&separate!=null&&separate.HiddenSplit(p.Key);
                if(owner>0){
                    var code=field.Evidence[owner];
                    credit=Math.Min(code[p.Hue],code[p.Form]);
                    bool obscured=scene.Unresolved(p.Key);
                    if(possible||split&&(obscured||separate.Unresolved(p.Key)))uncertain=credit;
                    if(obscured)credit=0;
                }else if(owner<0&&(split||possible)){
                    // This is an upper bound only, with no observed pair.
                    uncertain=1;
                }
                // Without a possible contrast, a visible pair still earns
                // Joined. Losing sight of its rival must not break a tie.
                // Two visible carriers already rule out a unique join.
                p.HiddenJoin*=decay;
                if(credit==0&&uncertain==0){
                    var bounds=scene;
                    if(scene==null||!field.Measured[VisualMap.Band(p.Form)]){
                        if(partial==null)partial=FeatureLayout.From(field,true);
                        bounds=partial;
                    }
                    if(bounds!=null&&bounds.Candidate(p.Key)!=0&&bounds.Unresolved(p.Key))p.HiddenJoin++;
                }
                p.Joined=decay*p.Joined+credit;
                p.Uncertain=decay*p.Uncertain+uncertain;
                p.JoinedUncertain=decay*p.JoinedUncertain+Math.Min(credit,uncertain);
                if(!split||uncertain>0)credit=0;
                p.Contrast=decay*p.Contrast+credit;
                UpdateCarrier(ref p.Owner,ref p.Balance,Math.Max(0,owner),credit,decay);
            }
        }
        // A single cue may predict a conjunction even when neither
        // individual feature is more common in its presence than outside it.
        internal double JointTuning(out int hue,out int form){
            hue=form=-1;
            if(Conjunctions==null||Mass<6)return 0;
            double best=0,next=0;VisualConjunction winner=null;
            foreach(var p in Conjunctions){
                // A visible pair can have an unreadable comparison. It
                // remains in the upper bound below, but must not give
                // this candidate a head start over a rival whose colour
                // was entirely missing until the first clear exchange.
                double usable=Math.Max(0,p.Joined-p.JoinedUncertain);
                double score=(usable/Mass)*(p.Contrast/Mass);
                if(score>best){best=score;winner=p;}
            }
            if(winner==null||winner.Contrast-winner.Balance<.36*winner.Contrast)return 0;
            // A few accidental contrasts amidst otherwise common sightings
            // should not qualify. Only verified contrasts count in favour.
            // Even the unreadable remainder is charged against the claim.
            double uncertain=Math.Max(0,Mass-winner.Joined);
            if(winner.Contrast-uncertain<=2*Math.Sqrt(winner.Contrast+uncertain))return 0;
            // Partial views must not turn a tie into a unique reading by
            // hiding only the runner-up. Compare against its upper bound.
            foreach(var p in Conjunctions)if(p!=winner){
                double joined=Math.Min(1,(p.Joined+(p.Uncertain-p.JoinedUncertain)+p.HiddenJoin)/Mass);
                next=Math.Max(next,joined*((p.Contrast+p.Uncertain)/Mass));
            }
            hue=winner.Hue;form=winner.Form;
            return best*Life.Unit((best-next-.04)/.17)*Mass/(Mass+3);
        }
    }
}
