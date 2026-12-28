using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    // Two plausible meanings can agree about a particular object without
    // justifying a new compound meaning. Store only verified co-locations.
    public sealed class VisualAgreement
    {
        [XmlAttribute] public int Hue,Form;
        [XmlAttribute] public byte Owner;
        [XmlAttribute] public double Evidence,Balance;
        [XmlAttribute] public double Retained;
        public bool ShouldSerializeRetained(){return Retained>0;}
        // Exclusions since both readings last identified the same object.
        // Track these even before the first gap, so moving a gap in time
        // cannot turn contradiction of both readings into a single miss.
        const byte RejectHue=1,RejectForm=2,RejectBoth=RejectHue|RejectForm;
        [XmlAttribute] public byte Excluded;
        [XmlAttribute] public double SurvivingCredit;
        public bool ShouldSerializeExcluded(){return Excluded!=0;}
        public bool ShouldSerializeSurvivingCredit(){return SurvivingCredit>0;}
        internal int SurvivingChannel {get{return Excluded==RejectHue?Form:Excluded==RejectForm?Hue:0;}}
        internal double Limit {get{return Math.Max(Retained,SurvivingCredit);}}
        internal int Key {get{return FeatureLayout.Key(Hue,Form);}}

        internal bool Valid(VisualLinks links,VisualMap map){
            return Hue>=VisualMap.Hue&&Hue<VisualMap.Hue+map.Colours.Count&&
                (Form>=VisualMap.Aspect&&Form<VisualMap.Hue||
                 Form>=VisualMap.Shape&&Form<VisualMap.Shape+map.Contours.Count)&&
                Owner>0&&Owner<VisualMap.Aspect&&Balance>=0&&Balance<=Evidence+1e-6&&
                Excluded<=RejectBoth&&(Excluded==0||Retained==0)&&
                SurvivingCredit>=0&&SurvivingCredit<=Evidence+1e-6&&(SurvivingCredit==0||SurvivingChannel!=0)&&
                Retained>=0&&Retained<=Evidence+1e-6&&Evidence>=0&&Evidence<=links.Mass+1e-6&&
                Evidence<=links.Located[Hue-VisualMap.Aspect]+1e-6&&
                Evidence<=links.Located[Form-VisualMap.Aspect]+1e-6;
        }

        // Each interpretation must lead to this object on its own. A rival
        // sharing either property keeps the word ambiguous. A tie between
        // unrelated shades can rule out a hue, never supply a missing one.
        internal static double Margin(VisualField field,int hue,int form,int kind){
            return Margin(field,hue,form,kind,field.UnresolvedHues());
        }
        internal static double Margin(VisualField field,int hue,int form,int kind,uint unresolved){
            if(kind<=0||field.MayBeHidden(hue,unresolved)||field.Incomplete[VisualMap.Band(form)])return 0;
            return Margin(field,hue,form,kind,field.Evidence[kind][hue],field.Evidence[kind][form]);
        }
        static double Margin(VisualField field,int hue,int form,int kind,double colour,double shape){
            double gap=Math.Min(colour,shape);
            foreach(var item in field.Evidence)if(item.Key!=kind){
                gap=Math.Min(gap,Math.Min(colour-item.Value[hue],shape-item.Value[form]));
            }
            return gap>=.8?gap:0;
        }
        // A missing band could favour a candidate only if the visible
        // features don't already rule it out. This upper bound may keep
        // an old reading alive. It never gives evidence or binds an item.
        internal bool Possible(VisualField field){
            int band=VisualMap.Band(Form);
            if(!field.Incomplete[2]&&!field.Incomplete[band])
                return field.Layout!=null&&Margin(field,Hue,Form,field.Layout.Candidate(Key))>0;
            foreach(var item in field.Evidence){
                var code=item.Value;
                // The tie predates any colour first recruited in this view.
                if(!VisualMap.HasBand(code,2)&&(field.PossibleHues(item.Key)&(1u<<(Hue-VisualMap.Hue)))==0)continue;
                double colour=VisualMap.HasBand(code,2)?code[Hue]:1;
                double shape=VisualMap.HasBand(code,band)?code[Form]:1;
                if(colour>=.8&&shape>=.8&&Margin(field,Hue,Form,item.Key,colour,shape)>0)return true;
            }
            return false;
        }

        // A measured absence can refute one reading without refuting the
        // other. Require one unambiguous carrier and no trace of the other
        // cue. Neither an unmeasured surface nor two objects qualify.
        int SoleChannel(VisualField field,uint unresolved){
            if(field.MayBeHidden(Hue,unresolved)||field.Incomplete[VisualMap.Band(Form)])return 0;
            int channel=0;
            foreach(var code in field.Evidence.Values){
                if(code[Hue]==0&&code[Form]==0)continue;
                if(channel!=0)return 0;
                if(code[Hue]>=.8&&code[Form]==0)channel=Hue;
                else if(code[Form]>=.8&&code[Hue]==0)channel=Form;
                else return 0;
            }
            return channel;
        }
        internal void Retain(double credit){
            if(Excluded==0)Retained=Math.Max(Retained,credit);
            else if(SurvivingChannel!=0&&SurvivingCredit==0)SurvivingCredit=credit;
        }
        internal void Confirm(){
            // Only a newly measured agreement can reset both exclusions.
            Retained=Limit;SurvivingCredit=0;Excluded=0;
        }
        internal void Age(VisualField field,double decay,uint unresolved){
            Evidence*=decay;Balance*=decay;
            if(Excluded==RejectBoth)return;
            double bound=Limit*decay;
            if(bound<1e-12)bound=0;
            if(Possible(field)){
                if(Excluded==0)Retained=bound;
                else SurvivingCredit=bound;
                return;
            }
            int remaining=SoleChannel(field,unresolved);
            Excluded|=remaining==Hue?RejectForm:remaining==Form?RejectHue:RejectBoth;
            Retained=0;
            // Only one of the two historical readings was contradicted.
            // Discount its half by one sample, with no new location credit.
            SurvivingCredit=Excluded==RejectBoth?0:bound*(1-.5/(Evidence+1));
        }
    }

    public sealed partial class VisualLinks
    {
        public List<VisualAgreement> Agreements;
        public bool ShouldSerializeAgreements(){return Agreements!=null&&Agreements.Count>0;}
        bool ValidAgreements(VisualMap map){
            if(Agreements==null||Agreements.Count==0)return true;
            if(Agreements.Count>map.Colours.Count*(3+map.Contours.Count))return false;
            var seen=new HashSet<int>();
            foreach(var p in Agreements)
                if(p==null||!p.Valid(this,map)||!seen.Add(p.Key))return false;
            return true;
        }

        // Freeze credit before a partially visible example changes the word
        // statistics. Never use a retained score to refresh itself.
        void BeforeOcclusion(VisualField field,VisualLinks background,VisualMap map,uint unresolved){
            if(Agreements==null||!field.Incomplete[1]&&!field.Incomplete[2]&&!field.Incomplete[3])return;
            VisualAgreement p;
            double gain=ReadAgreement(background,map,false,out p);
            if(gain>0&&(field.MayBeHidden(p.Hue,unresolved)||field.Incomplete[VisualMap.Band(p.Form)]))
                p.Retain(Math.Min(p.Evidence,gain*(Mass+3)));
        }
        void ObserveAgreements(VisualField field,double decay,uint unresolved){
            if(Agreements!=null)foreach(var p in Agreements)p.Age(field,decay,unresolved);
            if(Mass<3||unresolved==uint.MaxValue||field.Layout==null)return;
            foreach(var pair in field.Layout.Together){
                int h=pair.Key/VisualMap.Width,f=pair.Key%VisualMap.Width;
                var match=Agreements==null?null:Agreements.Find(x=>x.Key==pair.Key);
                // Start a record only once both features have uniquely
                // located objects across classes. Never backfill evidence.
                // In long histories eight effective location samples suffice
                // to start measuring a replacement. A returning association
                // already has a record and can recover from the next sample.
                if(match==null&&(!Diverse(h)||!Diverse(f)||
                    Math.Min(Located[h-VisualMap.Aspect],Located[f-VisualMap.Aspect])<Math.Min(8,.6*Mass)))continue;
                double credit=VisualAgreement.Margin(field,h,f,pair.Value,unresolved);
                if(credit<=0)continue;
                if(match==null){
                    if(Agreements==null)Agreements=new List<VisualAgreement>();
                    match=new VisualAgreement{Hue=h,Form=f};Agreements.Add(match);
                }
                match.Confirm();
                match.Evidence+=credit;
                UpdateCarrier(ref match.Owner,ref match.Balance,pair.Value,credit,1);
            }
        }

        // Occluding one reading of an ambiguous word can lower its score
        // faster than contradicting it. Compare the winner with the rival
        // on measured samples as well. This is a veto only. The rival does
        // not earn a location, a new observation, or a stronger positive
        // prediction by being hidden.
        double MeasuredScore(VisualLinks background,int i){
            if(i<VisualMap.Aspect||Coverage==null||Coverage.Missing[i-VisualMap.Aspect]<=0)
                return SingleScore(background,i);
            double samples=Samples(i);
            if(samples<3.5||background.Samples(i)<5)return 0;
            double hit=Math.Min(Support[i]/samples,Rate(i,true));
            return hit*Math.Max(0,hit-Background(background,i));
        }
        double CompetingReading(VisualLinks background,int channel,double next){
            if(Coverage==null||Agreements==null||channel<VisualMap.Aspect)return next;
            foreach(var p in Agreements){
                int rival=channel==p.Hue?p.Form:channel==p.Form?p.Hue:-1;
                if(rival<0||Coverage.Missing[rival-VisualMap.Aspect]<=0||
                    p.Evidence<=0||p.Evidence-p.Balance<.36*p.Evidence||!Diverse(rival))continue;
                next=Math.Max(next,MeasuredScore(background,rival));
            }
            return next;
        }

        // Choose hypotheses from earlier experience alone. Never search for
        // a pair that fits today's scene and then treat it as a prediction.
        internal double AgreementFit(VisualLinks background,VisualMap map,out VisualAgreement match){
            double score=ReadAgreement(background,map,false,out match);
            if(Agreements==null||!Agreements.Exists(x=>x.Limit>0))return score;
            VisualAgreement prior;
            double retained=ReadAgreement(background,map,true,out prior);
            if(retained<=score||score>0&&match!=prior)return score;
            match=prior;return retained;
        }
        double ReadAgreement(VisualLinks background,VisualMap map,bool retained,out VisualAgreement match){
            match=null;
            if(Agreements==null||Mass<6||background.Mass<5)return 0;
            int first=-1,second=-1;
            double a=0,b=0,rival=0;
            for(int i=1;i<Support.Length;i++){
                double score=retained?MeasuredScore(background,i):SingleScore(background,i);
                if(score>a){rival=b;b=a;second=first;a=score;first=i;}
                else if(score>b){rival=b;b=score;second=i;}
                else rival=Math.Max(rival,score);
            }
            if(first<VisualMap.Aspect||second<VisualMap.Aspect||!Diverse(first)||!Diverse(second))return 0;
            if(Alternations!=null)foreach(var pair in Alternations)
                rival=Math.Max(rival,CombinedScore(background,map,pair));
            if(b<=rival+.04)return 0;
            foreach(var p in Agreements){
                if(!(p.Hue==first&&p.Form==second||p.Form==first&&p.Hue==second))continue;
                // A new reading still needs the full conservative test.
                // Measured rates can only limit a previously verified one.
                if(p.Evidence-p.Balance<.36*p.Evidence)return 0;
                if(retained?p.Limit<=0:2*p.Evidence-Mass<=2*Math.Sqrt(Mass))return 0;
                match=p;
                double credit=b*Life.Unit((b-rival-.04)/.17)*p.Evidence;
                return (retained?Math.Min(credit,p.Limit):credit)/(Mass+3);
            }
            return 0;
        }
    }
}
