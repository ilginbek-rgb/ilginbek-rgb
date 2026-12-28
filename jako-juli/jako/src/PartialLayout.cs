using System.Collections.Generic;

namespace Tunek
{
    // A snapshot of measured channels and possible rivals, with no pixels,
    // words or actions. Keep the two kinds of form evidence independent.
    internal sealed class FeatureLayout
    {
        internal readonly Dictionary<int,int> Together=new Dictionary<int,int>();
        readonly bool[] seen=new bool[VisualMap.Width];
        readonly uint[] missingHue=new uint[VisualMap.Width];
        uint[] tiedHues;
        uint measuredHues;
        // Only a hue read or explicitly bounded on a hidden form can
        // supply a colour identity. Other possibilities can veto a match.
        struct MissingForms {
            internal uint Possible,Bounded;
            internal int Count;
        }
        MissingForms missingAspect,missingOutline;
        HashSet<int> splits;
        internal static int Key(int hue,int form){return hue*VisualMap.Width+form;}
        internal HashSet<int> Splits {
            get{
                if(splits==null){
                    splits=new HashSet<int>();
                    for(int h=VisualMap.Hue;h<VisualMap.Shape;h++)if(seen[h]){
                        IncludeSplits(h,VisualMap.Aspect,VisualMap.Hue);
                        IncludeSplits(h,VisualMap.Shape,VisualMap.Width);
                    }
                }
                return splits;
            }
        }
        void IncludeSplits(int hue,int start,int end){
            for(int form=start;form<end;form++)
                if(seen[form]&&!Together.ContainsKey(Key(hue,form)))splits.Add(Key(hue,form));
        }
        // Could the control have shown these features on DIFFERENT
        // objects, with at least one of the features unreadable? This
        // upper bound never enters Splits or identifies a carrier.
        internal bool HiddenSplit(int key){
            int hue=key/VisualMap.Width,form=key%VisualMap.Width;
            if(seen[hue]&&seen[form])return false;
            bool aspect=form<VisualMap.Hue;
            uint bit=1u<<(hue-VisualMap.Hue);
            var missing=aspect?missingAspect:missingOutline;
            // A missing form can complete a split only on an object that
            // could have a different hue.
            if(!seen[form]&&(missing.Possible&~bit)==0)return false;
            if(seen[hue])return true;
            // An unknown hue on this exact form cannot split the pair.
            int start=aspect?VisualMap.Aspect:VisualMap.Shape;
            int end=aspect?VisualMap.Hue:VisualMap.Width;
            for(int i=start;i<end;i++)
                if(i!=form&&(missingHue[i]&bit)!=0)return true;
            // If both cues need objects of unknown form, a single hidden
            // object cannot supply the two sides of the comparison.
            return (missing.Possible&bit)!=0&&(seen[form]||missing.Count>1);
        }
        // Positive for one visible carrier, zero for impossible or multiple,
        // negative if a possible carrier is itself obscured.
        internal int Candidate(int key){
            int kind;
            if(Together.TryGetValue(key,out kind))return kind;
            return Unresolved(key)?-1:0;
        }
        internal bool Unresolved(int key){
            int hue=key/VisualMap.Width,form=key%VisualMap.Width;
            uint missing=(form<VisualMap.Hue?missingAspect:missingOutline).Possible;
            return ((missing|missingHue[form])&(1u<<(hue-VisualMap.Hue)))!=0;
        }
        bool HasGaps {get{return tiedHues!=null||missingAspect.Count>0||missingOutline.Count>0;}}
        // Each candidate needs a measured form in this band and a
        // specific hue (or a bounded tie) on a possible colour carrier.
        // They need not be readable in the same view. A blank patch can
        // keep a rival possible, but cannot supply either feature.
        internal IEnumerable<int> TiedRivals(FeatureLayout before){
            if(!HasGaps&&!before.HasGaps)yield break;
            for(int form=VisualMap.Aspect;form<VisualMap.Width;form++){
                if(form>=VisualMap.Hue&&form<VisualMap.Shape)continue;
                if(!seen[form]&&!before.seen[form])continue;
                bool aspect=form<VisualMap.Hue;
                var missing=aspect?missingAspect:missingOutline;
                uint possible=missingHue[form]|missing.Possible;
                if(possible==0)continue;
                uint bounded=missing.Bounded;
                if(tiedHues!=null)bounded|=tiedHues[form];
                bounded|=before.SplitHues(form,aspect);
                uint mask=possible&bounded;
                for(int h=VisualMap.Hue;mask!=0&&h<VisualMap.Shape;h++,mask>>=1){
                    if((mask&1)==0)continue;
                    int key=Key(h,form);
                    if(!Together.ContainsKey(key)&&before.HiddenSplit(key))yield return key;
                }
            }
        }
        // A colour on the very form being tested cannot establish a
        // split. If the sole unreadable form is required on the other
        // side, its tied colour cannot serve as a second object.
        uint SplitHues(int form,bool aspect){
            uint hues=measuredHues;
            var missing=aspect?missingAspect:missingOutline;
            if(seen[form]||missing.Count>1)hues|=missing.Bounded;
            if(tiedHues!=null){
                int end=aspect?VisualMap.Hue:VisualMap.Width;
                for(int i=aspect?VisualMap.Aspect:VisualMap.Shape;i<end;i++)
                    if(i!=form)hues|=tiedHues[i];
            }
            return hues;
        }
        static int Strong(double[] code,int begin,int end,double minimum){
            for(int i=begin;i<end;i++)if(code[i]>=minimum)return i;
            return 0;
        }
        void Add(int kind,int hue,int form,uint possible,uint tied,ref MissingForms missing){
            // Union the possible rivals. Unreadable colour admits every
            // hue. A tie never adds a measured colour or a joint sighting.
            if(form==0){
                missing.Possible|=possible;
                missing.Bounded|=hue==0?tied:possible;
                missing.Count++;return;
            }
            seen[form]=true;
            if(hue==0){
                missingHue[form]|=possible;
                if(tied!=0){
                    if(tiedHues==null)tiedHues=new uint[VisualMap.Width];
                    tiedHues[form]|=tied;
                }
                return;
            }
            int key=Key(hue,form);
            Together[key]=Together.ContainsKey(key)?0:kind;
        }
        // A wholly missing band cannot establish a comparison. It can
        // still leave a previously learned pair possible on one object.
        internal static FeatureLayout From(VisualField field,bool includeMissing=false){
            if(!includeMissing&&(!field.Measured[2]||!field.Measured[1]&&!field.Measured[3]))return null;
            var result=new FeatureLayout();
            foreach(var item in field.Evidence){
                if(item.Key<=0||item.Key>=VisualMap.Aspect)return null;
                var code=item.Value;
                int hue=Strong(code,VisualMap.Hue,VisualMap.Shape,1);
                uint possible=hue>0?1u<<(hue-VisualMap.Hue):field.PossibleHues(item.Key);
                if(hue>0){result.seen[hue]=true;result.measuredHues|=possible;}
                uint tied=hue>0?0:field.Options(item.Key)&field.EstablishedHues;
                // In incomplete bands only a measured maximum is credited
                // to the corresponding single-feature trace.
                if(includeMissing||field.Measured[1])result.Add(item.Key,hue,
                    Strong(code,VisualMap.Aspect,VisualMap.Hue,field.Incomplete[1]?1:.90),possible,tied,ref result.missingAspect);
                if(includeMissing||field.Measured[3])result.Add(item.Key,hue,
                    Strong(code,VisualMap.Shape,VisualMap.Width,1),possible,tied,ref result.missingOutline);
            }
            return result;
        }
    }
}
