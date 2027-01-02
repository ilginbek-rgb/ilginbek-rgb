using System;
using System.Collections.Generic;
using System.Linq;

namespace Tunek
{
    // Appearance only. A prototype has neither a scene label, an owner,
    // a position nor a reward. One visit cannot establish familiarity.
    public sealed class LearnedForm
    {
        public VisualUnit Pattern;
        public VisualUnit GradedPigment;
        public VisualUnit PigmentSpread;
        public VisualUnit LocalContrast;
        public VisualUnit VisibleShape;
        // A saved eight-channel outline has no evidence in the two
        // new directions. They have their own encounter count.
        public VisualUnit CrossBands;
        // Only confirmed views with all three finer shape responses
        // contribute here. An old outline supplies no implied visits.
        public VisualUnit ShapeDetail;
        // Only visits with measured second moments supply this axis.
        public VisualUnit ShapeAxis;
        public double Last;
        internal FormSignal Signal {
            get{return new FormSignal(Pattern.Centre,GradedPigment==null?null:GradedPigment.Centre,
                PigmentSpread==null?null:PigmentSpread.Centre,LocalContrast==null?null:LocalContrast.Centre,
                VisibleShape==null?null:VisibleShape.Centre,CrossBands==null?null:CrossBands.Centre,
                ShapeDetail==null?null:ShapeDetail.Centre,ShapeAxis==null?null:ShapeAxis.Centre);}
        }
        internal void Learn(FormSignal observation){
            if(Pattern==null)Pattern=new VisualUnit{Centre=observation.Raw,Visits=1};
            else Pattern.Adjust(observation.Raw);
            if(observation.Graded==null)return;
            if(GradedPigment==null)GradedPigment=new VisualUnit{Centre=observation.Graded,Visits=1};
            else GradedPigment.Adjust(observation.Graded);
            if(observation.Spread==null)return;
            if(PigmentSpread==null)PigmentSpread=new VisualUnit{Centre=observation.Spread,Visits=1};
            else PigmentSpread.Adjust(observation.Spread);
            if(observation.Outline!=null){
                if(VisibleShape==null)VisibleShape=new VisualUnit{Centre=observation.Outline,Visits=1};
                else VisibleShape.Adjust(observation.Outline);
                if(observation.CrossBands!=null){
                    if(CrossBands==null)CrossBands=new VisualUnit{Centre=observation.CrossBands,Visits=1};
                    else CrossBands.Adjust(observation.CrossBands);
                    if(observation.Detail!=null){
                        if(ShapeDetail==null)ShapeDetail=new VisualUnit{Centre=observation.Detail,Visits=1};
                        else ShapeDetail.Adjust(observation.Detail);
                        if(observation.Axis!=null){
                            if(ShapeAxis==null)ShapeAxis=new VisualUnit{Centre=observation.Axis,Visits=1};
                            else ShapeAxis.Adjust(observation.Axis);
                        }
                    }
                }
            }
            if(observation.Contrast==null)return;
            if(LocalContrast==null)LocalContrast=new VisualUnit{Centre=observation.Contrast,Visits=1};
            else LocalContrast.Adjust(observation.Contrast);
        }
        internal bool ValidPigment(){
            var g=GradedPigment;
            if(VisibleShape!=null&&(PigmentSpread==null||VisibleShape.Visits<1||
                VisibleShape.Visits>PigmentSpread.Visits||!FormOutline.Valid(VisibleShape.Centre)))return false;
            if(LocalContrast!=null&&(PigmentSpread==null||LocalContrast.Visits<1||
                LocalContrast.Visits>PigmentSpread.Visits||!FormContrast.Valid(LocalContrast.Centre)))return false;
            if(CrossBands!=null&&(VisibleShape==null||CrossBands.Visits<1||CrossBands.Visits>VisibleShape.Visits||
                !FormOutline.ValidCross(CrossBands.Centre)))return false;
            if(ShapeDetail!=null&&(CrossBands==null||ShapeDetail.Visits<1||ShapeDetail.Visits>CrossBands.Visits||
                !FormOutline.ValidDetail(ShapeDetail.Centre)))return false;
            if(ShapeAxis!=null&&(ShapeDetail==null||ShapeAxis.Visits<1||ShapeAxis.Visits>ShapeDetail.Visits||
                !FormAxis.Valid(ShapeAxis.Centre)))return false;
            if(g==null)return PigmentSpread==null;
            if(PigmentSpread!=null&&(PigmentSpread.Visits<1||PigmentSpread.Visits>g.Visits||
                !FormSpread.Valid(PigmentSpread.Centre)))return false;
            if(g.Visits<=0||g.Visits>Pattern.Visits||g.Centre==null||g.Centre.Length!=FormSignal.Width||
                !g.Centre.All(x=>x>=0&&x<=1.000001)||Math.Abs(g.Centre.Take(FormSignal.Bins).Sum()-1)>=1e-6)
                return false;
            // The pixel votes sum to one, so their centred spatial
            // moments must cancel along each axis, also after learning.
            for(int j=0;j<2;j++){
                int start=FormSignal.Bins+j*FormSignal.Channels;
                double sum=0;
                for(int i=0;i<FormSignal.Bins;i++)sum+=g.Centre[start+i]-.5;
                if(Math.Abs(sum)>1e-6)return false;
            }
            return true;
        }
    }

    public sealed partial class FormMemory
    {
        public List<LearnedForm> Patterns=new List<LearnedForm>();
        const double Radius=.255;
        const int Novel=-1,Ambiguous=-2;
        sealed class Candidate
        {
            internal FormSignal Appearance;
            internal DateTime Sample,Delivered;
            internal double Acquired;
            internal bool External;
            internal string Stream;
            internal int Match,Copies=1,TurnIndex;
            internal FormFootprint Area;
            internal bool Covered;
        }
        struct Measurement {
            internal int Match;
            internal FormSignal Appearance;
            internal double Acquired;
        }
        struct Neighbour
        {
            internal int Index;
            internal double First,Second;
            internal bool Clear {get{return First<Radius*.75&&Second-First>1e-12;}}
            internal void Consider(int index,double distance){
                if(distance<First){Second=First;First=distance;Index=index;}
                else Second=Math.Min(Second,distance);
            }
            internal static Neighbour Empty {get{return new Neighbour{First=double.PositiveInfinity,Second=double.PositiveInfinity};}}
        }
        readonly List<Candidate> previous=new List<Candidate>();
        // First views awaiting evaluation, kept only while their individual
        // appearance remains visible on redraws of that same capture.
        readonly List<Candidate> pending=new List<Candidate>();
        DateTime received,checkedAt;
        // A later render can carry an older capture. Follow both acquisition
        // clocks even between learning samples. A held but continuously visible
        // capture may still contribute once at the next evaluation.
        DateTime newestRoom,newestMesh;
        static bool CurrentCapture(ref DateTime newest,DateTime stamp,DateTime render,double now){
            if(stamp<newest||!CareReading.Recent(render,stamp,3)||
                !VisualClock.By((render-stamp).TotalSeconds,now))return false;
            newest=stamp;
            return true;
        }
        internal int Familiar {get;private set;}
        internal int Shifted {get;private set;}
        internal int PossibleBehind {get;private set;}
        internal int Observed {get;private set;}
        internal void Break(){
            previous.Clear();Familiar=Observed=Shifted=PossibleBehind=0;checkedAt=DateTime.MinValue;
            turns.Clear();PossibleTurn=TurnSupported=TurnConflicted=0;
            pending.Clear();
        }
        int Match(FormSignal code){
            int winner=Novel;
            double first=double.PositiveInfinity,second=first;
            for(int i=0;i<Patterns.Count;i++){
                double d=Patterns[i].Signal.Distance(code);
                if(d<first){second=first;first=d;winner=i;}
                else second=Math.Min(second,d);
            }
            if(first>Radius)return Novel;
            return second-first>=.035?winner:Ambiguous;
        }
        // A tentative recall can never resolve an ambiguous direct match
        // or supply a training label. One-visit forms still compete.
        bool PossibleShift(FormSignal code,FormOffsets offsets){
            if(offsets==null||code.Graded==null||offsets.Reach<Radius*.25)return false;
            var nearest=Neighbour.Empty;
            double limit=Radius*.75+.035+offsets.Reach+1e-12;
            for(int i=0;i<Patterns.Count;i++){
                var known=Patterns[i].Signal;
                if(known.Graded!=null&&known.Distance(code)<=limit)
                    nearest.Consider(i,offsets.Distance(known,code));
            }
            return nearest.Clear&&nearest.Second-nearest.First>=.035&&
                Patterns[nearest.Index].GradedPigment.Visits>=2;
        }
        // The hypothesised shape is never a Candidate. Compare it at
        // half the direct radius and let even immature traces compete.
        int CoverMatch(FormSignal? hypothesis){
            if(!hypothesis.HasValue)return Novel;
            var nearest=Neighbour.Empty;
            for(int i=0;i<Patterns.Count;i++)
                nearest.Consider(i,Patterns[i].Signal.Distance(hypothesis.Value));
            if(!(nearest.First<Radius*.5))return Novel;
            if(nearest.Second-nearest.First<.035)return Ambiguous;
            var shape=Patterns[nearest.Index].VisibleShape;
            return shape!=null&&shape.Visits>=2?nearest.Index:Ambiguous;
        }
        // All views come from one capture. A competing or uncertain
        // explanation vetoes a match, and agreement still counts once.
        bool ConsistentCover(FormSignal? view,ref int winner){
            int match=CoverMatch(view);
            if(match==Novel)return true;
            if(match==Ambiguous||winner>=0&&winner!=match)return false;
            winner=match;return true;
        }
        bool PossibleCover(EyeEvidence.Sample sample){
            int winner=Novel;
            return ConsistentCover(sample.AcrossGap,ref winner)&&ConsistentCover(sample.ExtendedGap,ref winner)&&
                ConsistentCover(sample.AcrossColumns,ref winner)&&ConsistentCover(sample.AcrossRows,ref winner)&&winner>=0;
        }
        FormSignal? AgreedMean(FormSignal earlier,FormSignal current,int match){
            if(match==Ambiguous||Match(earlier)!=match)return null;
            var mean=FormSignal.Average(new[]{earlier,current});
            // Two unseen surfaces can lie on opposite sides of a known
            // appearance. Do not recruit its average as a new form.
            return Match(mean)==match?(FormSignal?)mean:null;
        }
        static FormSignal SceneMean(IEnumerable<FormSignal> measurements){
            var distinct=new List<FormSignal>();
            foreach(var code in measurements)
                if(!distinct.Any(other=>other.Same(code)))distinct.Add(code);
            if(distinct.Count==1)return distinct[0];
            var mean=FormSignal.Average(distinct);
            // An older trace can match several shapes by colour alone.
            // Preserve the shared evidence but defer the shape update if
            // the silhouettes would reject each other as direct matches.
            if(mean.Outline==null)return mean;
            bool conflict=false,fineConflict=false,axisConflict=false;
            for(int i=1;i<distinct.Count;i++)for(int j=0;j<i;j++){
                var a=distinct[i];var b=distinct[j];
                if(FormOutline.Squared(a.Outline,b.Outline)>Radius*Radius)
                    return new FormSignal(mean.Raw,mean.Graded,mean.Spread,mean.Contrast);
                if(mean.CrossBands!=null&&FormOutline.Squared(a.Outline,b.Outline,
                    a.CrossBands,b.CrossBands)>Radius*Radius)conflict=true;
                if(mean.Detail!=null&&a.GridSquared(b)>Radius*Radius)fineConflict=true;
                if(mean.Axis!=null&&FormAxis.Squared(a.Axis,b.Axis)>Radius*Radius)axisConflict=true;
            }
            // Simultaneous views may agree in the old directions only.
            if(conflict)return new FormSignal(mean.Raw,mean.Graded,mean.Spread,mean.Contrast,mean.Outline);
            if(fineConflict)return new FormSignal(mean.Raw,mean.Graded,mean.Spread,mean.Contrast,
                mean.Outline,mean.CrossBands);
            return axisConflict?new FormSignal(mean.Raw,mean.Graded,mean.Spread,mean.Contrast,
                mean.Outline,mean.CrossBands,mean.Detail):mean;
        }
        void Recruit(List<Measurement> unseen){
            var centres=new List<LearnedForm>();
            while(unseen.Count>0){
                var group=new List<Measurement>{unseen[unseen.Count-1]};
                unseen.RemoveAt(unseen.Count-1);
                for(int i=0;i<group.Count;i++){
                    for(int j=unseen.Count-1;j>=0;j--){
                        if(group[i].Appearance.Distance(unseen[j].Appearance)>Radius)continue;
                        group.Add(unseen[j]);unseen.RemoveAt(j);
                    }
                }
                // A resembles B and B resembles C does not establish that
                // all three belong to one previously unseen appearance.
                if(group.Any(a=>Match(a.Appearance)!=Novel||group.Any(b=>a.Appearance.Distance(b.Appearance)>Radius)))continue;
                var centre=SceneMean(group.Select(m=>m.Appearance));
                if(Match(centre)==Novel){
                    var learned=new LearnedForm{Last=group.Max(m=>m.Acquired)};
                    learned.Learn(centre);centres.Add(learned);
                }
            }
            foreach(var centre in centres){
                if(centres.Any(other=>other!=centre&&centre.Signal.Distance(other.Signal)<=Radius))continue;
                Patterns.Add(centre);
            }
        }
        // A two-way match prevents one remaining surface from carrying
        // evidence for two forms after a partial occlusion.
        static Candidate[] Associate(List<Candidate> earlier,List<Candidate> surfaces,bool sameCapture){
            var links=new Candidate[surfaces.Count];
            if(earlier.Count==0||surfaces.Count==0)return links;
            var forward=Enumerable.Repeat(Neighbour.Empty,earlier.Count).ToArray();
            var backward=Enumerable.Repeat(Neighbour.Empty,surfaces.Count).ToArray();
            for(int i=0;i<surfaces.Count;i++){
                var surface=surfaces[i];
                for(int j=0;j<earlier.Count;j++){
                    var c=earlier[j];
                    if(c.External!=surface.External||c.Stream!=surface.Stream)continue;
                    if(sameCapture?surface.Sample!=c.Sample:!CareReading.Recent(surface.Sample,c.Sample,3))continue;
                    double distance=c.Appearance.Distance(surface.Appearance);
                    backward[i].Consider(j,distance);forward[j].Consider(i,distance);
                }
            }
            for(int i=0;i<surfaces.Count;i++){
                var link=backward[i];
                if(link.Clear&&forward[link.Index].Clear&&forward[link.Index].Index==i)links[i]=earlier[link.Index];
            }
            return links;
        }
        bool Consistent(Candidate first,FormSignal code,int match){
            return first!=null&&(first.Appearance.Same(code)||Patterns.Count==0||
                AgreedMean(first.Appearance,code,match)!=null);
        }
        internal void Observe(SpatialFrame frame,double now){
            if(frame==null){Break();return;}
            if(frame.At<=received||!(now>=0&&now<=1e12))return;
            received=frame.At;
            DateTime lastRoom=newestRoom,lastMesh=newestMesh;
            bool room=CurrentCapture(ref newestRoom,frame.CameraAt,frame.At,now);
            bool mesh=CurrentCapture(ref newestMesh,frame.MeshAt,frame.At,now);
            if(frame.Eyes.Closure>.55||frame.Evidence==null){Break();return;}
            bool evaluate=(frame.At-checkedAt).TotalSeconds>=.42;
            if(evaluate)checkedAt=frame.At;
            Familiar=Observed=Shifted=PossibleBehind=0;
            previous.RemoveAll(p=>!CareReading.Recent(frame.At,p.Delivered,3));
            var surfaces=new List<Candidate>();
            foreach(var sample in frame.Evidence.Forms){
                bool external=sample.External;
                if(!(external?mesh:room))continue;
                var stamp=external?frame.MeshAt:frame.CameraAt;
                // A publisher restart interrupts a pair of capture samples.
                // Its identifier never enters a learned appearance.
                string stream=external?frame.MeshSession:null;
                var code=new FormSignal(sample.Values,sample.Graded,sample.Spread,sample.Contrast,
                    sample.Outline,sample.CrossBands,sample.Detail,sample.Axis);
                double lag=(frame.At-stamp).TotalSeconds;
                var same=surfaces.Find(c=>c.External==external&&c.Appearance.Same(code));
                int match=same==null?Match(code):same.Match;
                bool covered=sample.AcrossGap.HasValue||sample.ExtendedGap.HasValue||
                    sample.AcrossColumns.HasValue||sample.AcrossRows.HasValue;
                if(match==Novel){
                    if(PossibleShift(code,sample.Offsets)){Shifted++;covered=true;}
                    else if(PossibleCover(sample))PossibleBehind++;
                }
                if(same!=null)same.Copies++;
                else surfaces.Add(new Candidate{Appearance=code,Match=match,Sample=stamp,Delivered=frame.At,
                    Acquired=Math.Max(0,now-lag),External=external,Stream=stream,Area=sample.Area,Covered=covered});
            }
            if(mesh&&driftStream!=frame.MeshSession){
                meshDrift.Clear();driftStream=frame.MeshSession;
            }
            ReadTurns(surfaces,lastRoom,lastMesh);
            var pairs=Associate(previous,surfaces,false);
            var held=Associate(pending,surfaces,true);
            pending.Clear();
            var current=new List<Candidate>();
            var measurements=new List<Measurement>();
            for(int i=0;i<surfaces.Count;i++){
                var surface=surfaces[i];var code=surface.Appearance;var stamp=surface.Sample;
                var watermark=surface.External?lastMesh:lastRoom;
                var prior=pairs[i];
                // Report current visibility on every render. The slower
                // learning clock controls only the write to long-term memory.
                int match=surface.Match;
                Observed+=surface.Copies;
                if(match>=0&&Patterns[match].Pattern.Visits>=2)Familiar+=surface.Copies;
                // Intervening renders can disprove continuity. They cannot
                // start a candidate, move its capture time or count a visit.
                bool fresh=stamp>watermark;
                bool eligible=fresh||Consistent(held[i],code,match);
                if(!evaluate||!eligible){
                    if(!evaluate&&eligible)pending.Add(fresh?surface:held[i]);
                    if(prior!=null&&(!evaluate||prior.Sample==stamp)&&Consistent(prior,code,match))
                        current.Add(prior);
                    continue;
                }
                current.Add(surface);
                if(prior==null||prior.Sample>=stamp||match==Ambiguous||
                    match>=0&&!VisualClock.By(Patterns[match].Last+25,surface.Acquired))continue;
                var mean=AgreedMean(prior.Appearance,code,match);
                if(mean.HasValue)measurements.Add(new Measurement{Match=match,Appearance=mean.Value,Acquired=surface.Acquired});
            }
            // Recognition describes what was familiar on arrival. Only after
            // every surface has been read can this encounter change memory.
            foreach(var group in measurements.Where(m=>m.Match>=0).GroupBy(m=>m.Match)){
                var winner=Patterns[group.Key];
                winner.Learn(SceneMean(group.Select(m=>m.Appearance)));
                winner.Last=group.Max(m=>m.Acquired);
            }
            if(measurements.Any(m=>m.Match==Novel))
                Recruit(measurements.Where(m=>m.Match==Novel).ToList());
            previous.Clear();previous.AddRange(current);
        }
        internal bool Valid(double now){
            return Patterns!=null&&Patterns.All(p=>p!=null&&p.Last>=0&&p.Last<=now&&p.Pattern!=null&&
                p.Pattern.Visits>0&&p.Pattern.Visits<=10000&&p.Pattern.Centre!=null&&p.Pattern.Centre.Length==18&&
                p.Pattern.Centre.All(x=>x>=0&&x<=1.000001)&&Math.Abs(p.Pattern.Centre.Take(10).Sum()-1)<.000001&&
                p.ValidPigment());
        }
    }
}
