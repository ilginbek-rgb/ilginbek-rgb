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
        public double Last;
    }

    public sealed class FormMemory
    {
        public List<LearnedForm> Patterns=new List<LearnedForm>();
        const double Radius=.255;
        const int Novel=-1,Ambiguous=-2;
        sealed class Candidate
        {
            internal double[] Appearance;
            internal DateTime Sample,Delivered;
            internal double Acquired;
            internal bool External;
            internal string Stream;
            internal int Copies=1;
        }
        struct Measurement {
            internal int Match;
            internal double[] Appearance;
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
        DateTime received,checkedAt,lastRoom,lastMesh;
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
        internal int Observed {get;private set;}
        internal void Break(){
            previous.Clear();Familiar=Observed=0;checkedAt=DateTime.MinValue;
            lastRoom=newestRoom;lastMesh=newestMesh;
        }
        int Match(double[] code){
            int winner=Novel;
            double first=double.PositiveInfinity,second=first;
            for(int i=0;i<Patterns.Count;i++){
                double d=Patterns[i].Pattern.Distance(code);
                if(d<first){second=first;first=d;winner=i;}
                else second=Math.Min(second,d);
            }
            if(first>Radius)return Novel;
            return second-first>=.035?winner:Ambiguous;
        }
        double[] AgreedMean(double[] earlier,double[] current,int match){
            if(match==Ambiguous||Match(earlier)!=match)return null;
            var mean=new double[current.Length];
            for(int i=0;i<mean.Length;i++)mean[i]=.5*(earlier[i]+current[i]);
            // Two unseen surfaces can lie on opposite sides of a known
            // appearance. Do not recruit its average as a new form.
            return Match(mean)==match?mean:null;
        }
        static double[] SceneMean(IEnumerable<double[]> measurements){
            var distinct=new List<double[]>();
            foreach(var code in measurements)
                if(!distinct.Any(other=>other.SequenceEqual(code)))distinct.Add(code);
            if(distinct.Count==1)return distinct[0];
            var mean=new double[distinct[0].Length];
            foreach(var code in distinct)
                for(int i=0;i<mean.Length;i++)mean[i]+=code[i];
            for(int i=0;i<mean.Length;i++)mean[i]/=distinct.Count;
            return mean;
        }
        void Recruit(List<Measurement> unseen){
            var centres=new List<LearnedForm>();
            while(unseen.Count>0){
                var group=new List<Measurement>{unseen[unseen.Count-1]};
                unseen.RemoveAt(unseen.Count-1);
                for(int i=0;i<group.Count;i++){
                    for(int j=unseen.Count-1;j>=0;j--){
                        if(VisualUnit.Distance(group[i].Appearance,unseen[j].Appearance)>Radius)continue;
                        group.Add(unseen[j]);unseen.RemoveAt(j);
                    }
                }
                // A resembles B and B resembles C does not establish that
                // all three belong to one previously unseen appearance.
                if(group.Any(a=>Match(a.Appearance)!=Novel||group.Any(b=>VisualUnit.Distance(a.Appearance,b.Appearance)>Radius)))continue;
                var centre=SceneMean(group.Select(m=>m.Appearance));
                if(Match(centre)==Novel)centres.Add(new LearnedForm{
                    Pattern=new VisualUnit{Centre=centre,Visits=1},Last=group.Max(m=>m.Acquired)});
            }
            foreach(var centre in centres){
                if(centres.Any(other=>other!=centre&&centre.Pattern.Distance(other.Pattern.Centre)<=Radius))continue;
                Patterns.Add(centre);
            }
        }
        internal void Observe(SpatialFrame frame,double now){
            if(frame==null){Break();return;}
            if(frame.At<=received||!(now>=0&&now<=1e12))return;
            received=frame.At;
            bool room=CurrentCapture(ref newestRoom,frame.CameraAt,frame.At,now);
            bool mesh=CurrentCapture(ref newestMesh,frame.MeshAt,frame.At,now);
            if(frame.Eyes.Closure>.55||frame.Evidence==null){Break();return;}
            bool evaluate=(frame.At-checkedAt).TotalSeconds>=.42;
            if(evaluate)checkedAt=frame.At;
            Familiar=Observed=0;
            bool roomVisible=false,meshVisible=false;
            previous.RemoveAll(p=>!CareReading.Recent(frame.At,p.Delivered,3));
            var surfaces=new List<Candidate>();
            foreach(var sample in frame.Evidence.Forms){
                bool external=sample.External;
                if(!(external?mesh:room))continue;
                if(external)meshVisible=true;else roomVisible=true;
                var stamp=external?frame.MeshAt:frame.CameraAt;
                // A publisher restart interrupts a pair of capture samples.
                // Its identifier never enters a learned appearance.
                string stream=external?frame.MeshSession:null;
                var code=sample.Values;
                double lag=(frame.At-stamp).TotalSeconds;
                var same=surfaces.Find(c=>c.External==external&&c.Appearance.SequenceEqual(code));
                if(same!=null)same.Copies++;
                else surfaces.Add(new Candidate{Appearance=code,Sample=stamp,Delivered=frame.At,
                    Acquired=Math.Max(0,now-lag),External=external,Stream=stream});
            }
            // Associate the whole capture before crediting any one surface.
            // Equal codes still describe one appearance when seen on two objects.
            var forward=Enumerable.Repeat(Neighbour.Empty,previous.Count).ToArray();
            var backward=Enumerable.Repeat(Neighbour.Empty,surfaces.Count).ToArray();
            for(int i=0;i<surfaces.Count;i++){
                var surface=surfaces[i];
                for(int j=0;j<previous.Count;j++){
                    var c=previous[j];
                    if(c.External!=surface.External||c.Stream!=surface.Stream||!CareReading.Recent(surface.Sample,c.Sample,3))continue;
                    double distance=VisualUnit.Distance(c.Appearance,surface.Appearance);
                    backward[i].Consider(j,distance);forward[j].Consider(i,distance);
                }
            }
            var current=new List<Candidate>();
            var measurements=new List<Measurement>();
            for(int i=0;i<surfaces.Count;i++){
                var surface=surfaces[i];var code=surface.Appearance;var stamp=surface.Sample;
                var watermark=surface.External?lastMesh:lastRoom;
                var link=backward[i];Candidate prior=null;
                if(link.Clear&&forward[link.Index].Clear&&forward[link.Index].Index==i)prior=previous[link.Index];
                // Report current visibility on every render. The slower
                // learning clock controls only the write to long-term memory.
                int match=Match(code);
                Observed+=surface.Copies;
                if(match>=0&&Patterns[match].Pattern.Visits>=2)Familiar+=surface.Copies;
                // Intervening renders can disprove continuity. They cannot
                // start a candidate, move its capture time or count a visit.
                if(!evaluate||stamp==watermark){
                    if(prior==null||evaluate&&prior.Sample!=stamp)continue;
                    if(link.First==0||Patterns.Count==0||AgreedMean(prior.Appearance,code,match)!=null)
                        current.Add(prior);
                    continue;
                }
                current.Add(surface);
                if(prior==null||prior.Sample>=stamp||match==Ambiguous||
                    match>=0&&!VisualClock.By(Patterns[match].Last+25,surface.Acquired))continue;
                var mean=link.First==0?(double[])code.Clone():AgreedMean(prior.Appearance,code,match);
                if(mean!=null)measurements.Add(new Measurement{Match=match,Appearance=mean,Acquired=surface.Acquired});
            }
            // Recognition describes what was familiar on arrival. Only after
            // every surface has been read can this encounter change memory.
            foreach(var group in measurements.Where(m=>m.Match>=0).GroupBy(m=>m.Match)){
                var winner=Patterns[group.Key];
                winner.Pattern.Adjust(SceneMean(group.Select(m=>m.Appearance)));
                winner.Last=group.Max(m=>m.Acquired);
            }
            if(measurements.Any(m=>m.Match==Novel))
                Recruit(measurements.Where(m=>m.Match==Novel).ToList());
            // A gap retires that source's pending sample, even if it fell
            // between evaluation ticks. A redraw cannot reopen the pair.
            if(evaluate||!roomVisible)lastRoom=newestRoom;
            if(evaluate||!meshVisible)lastMesh=newestMesh;
            previous.Clear();previous.AddRange(current);
        }
        internal bool Valid(double now){
            return Patterns!=null&&Patterns.All(p=>p!=null&&p.Last>=0&&p.Last<=now&&p.Pattern!=null&&
                p.Pattern.Visits>0&&p.Pattern.Visits<=10000&&p.Pattern.Centre!=null&&p.Pattern.Centre.Length==18&&
                p.Pattern.Centre.All(x=>x>=0&&x<=1.000001)&&Math.Abs(p.Pattern.Centre.Take(10).Sum()-1)<.000001);
        }
    }
}
