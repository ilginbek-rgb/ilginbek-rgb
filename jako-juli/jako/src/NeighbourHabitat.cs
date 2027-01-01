using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Media.Media3D;

namespace Tunek
{
    internal sealed partial class NeighbourHabitat
    {
        internal Rect Body;
        internal Point Left,Right;
        // An optional measurement in the same physical desktop coordinates.
        // Compare only two representations in ONE report. Scale alone cannot
        // certify a shared transform across displays or between two frames.
        internal struct PerchReading {
            internal readonly Point Start,End;
            internal readonly long SampledMs;
            internal readonly double MaxAxisDifference;
            internal PerchReading(Point a,Point b,long sampled,Point left,Point right){
                Start=a;End=b;SampledMs=sampled;
                MaxAxisDifference=Math.Max(Offset(a-left),Offset(b-right));
            }
            static double Offset(Vector v){return Math.Max(Math.Abs(v.X),Math.Abs(v.Y));}
        }
        PerchReading? precision;
        internal PerchReading? PerchAt(long now){
            if(!precision.HasValue||now<PublishedMs||now-precision.Value.SampledMs>3000)return null;
            return precision;
        }
        void ReadPrecision(IDictionary<string,object> data,long received){
            var field=Fields(data,"perchExactPx");
            if(field==null)return;
            try{
                double sampled=Number(field,"sampledUtcMs");
                if(!(sampled>0&&sampled==Math.Floor(sampled)&&sampled<=PublishedMs&&received-sampled<=3000))return;
                var a=new Point(Number(field,"x0"),Number(field,"y0"));
                var b=new Point(Number(field,"x1"),Number(field,"y1"));
                double length=(b-a).Length;
                if(!(length>=4&&length<=8192&&Math.Abs(a.X)<=131072&&Math.Abs(a.Y)<=131072&&
                    Math.Abs(b.X)<=131072&&Math.Abs(b.Y)<=131072))return;
                precision=new PerchReading(a,b,(long)sampled,Left,Right);
            }catch(FormatException){}catch(OverflowException){}
        }
        internal string Session;
        internal long PublishedMs;
        internal Point3D? Vent;
        internal VentInterval Contact;
        internal double Scale,Radius=5,Opacity=1;
        internal bool Hollow;
        // The support plane is independent of the current visitor's body.
        internal double DepthPx;
        internal Rect Projection=Rect.Empty;
        internal bool BehindRails {get{return Hollow&&!Projection.IsEmpty&&DepthPx<=-300*Scale;}}
        internal Rect[] Fixtures=new Rect[0];
        Rect[] bodyParts;
        // v1 names whole wing envelopes separately from rigid body parts.
        // A rectangle can alias another part. In that case the rigid part wins.
        uint wingMask,plantedMask,cranialMask;
        int trunkIndex;
        internal bool CoversGrip(Point point){
            if(plantedMask==0||bodyParts==null||!Feet.Contains(point))return false;
            for(int i=0;i<bodyParts.Length;i++){
                if((plantedMask&(1u<<i))==0)continue;
                var p=bodyParts[i];
                if(point.X<=p.Left||point.X>=p.Right||point.Y<=p.Top||point.Y>=p.Bottom)continue;
                // Preserve gaps in the measured silhouette when available.
                return Outline==null||Outline.Strips.Any(strip=>strip.Contains(point));
            }
            return false;
        }
        internal bool WingEnvelope(Rect bounds){
            if(wingMask==0||Outline!=null||Hollow||Array.IndexOf(Fixtures,bounds)>=0)return false;
            bool wing=false;
            for(int i=0;i<bodyParts.Length;i++)if(bodyParts[i]==bounds){
                if((wingMask&(1u<<i))==0)return false;
                wing=true;
            }
            return wing;
        }
        internal Rect Feet=Rect.Empty;
        internal PeerSilhouette Outline;
        internal bool Measured {get{return bodyParts!=null;}}
        internal IEnumerable<Rect> OccupiedBody {
            get{
                if(Outline!=null){foreach(var strip in Outline.Strips)yield return strip;}
                else if(bodyParts!=null){foreach(var part in bodyParts)yield return part;}
                else if(!Body.IsEmpty)yield return Body;
            }
        }
        internal bool IsBodyPart(Rect obstacle){
            if(Outline!=null)return Outline.Surfaces.Contains(obstacle);
            return bodyParts!=null&&Array.IndexOf(bodyParts,obstacle)>=0||
                railParts!=null&&Array.IndexOf(railParts,obstacle)>=0;
        }
        internal bool SameMeasuredPose(NeighbourHabitat other){
            if(other==null||Session!=other.Session||bodyParts==null||other.bodyParts==null||
                bodyParts.Length!=other.bodyParts.Length||wingMask!=other.wingMask)return false;
            for(int i=0;i<bodyParts.Length;i++)if(bodyParts[i]!=other.bodyParts[i])return false;
            return true;
        }
        internal bool ContainsOutline(Rect outline){
            if(!Measured||outline.IsEmpty)return false;
            var union=Rect.Empty;foreach(var part in bodyParts)union.Union(part);
            var common=Rect.Intersect(union,outline);
            return !common.IsEmpty&&common.Width*common.Height>=.70*Math.Max(union.Width*union.Height,outline.Width*outline.Height);
        }
        internal static string FileName {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Papagan","habitat","v1","papagan.json");}}
        internal static long Milliseconds(DateTime utc){return (utc.Ticks-621355968000000000L)/10000;}
        static double Number(IDictionary<string,object> map,string key){
            object v;
            if(map==null||!map.TryGetValue(key,out v)||!(v is int||v is long||v is decimal||v is double))throw new FormatException();
            return Convert.ToDouble(v);
        }
        static string Label(IDictionary<string,object> map,string key){
            object v;return map.TryGetValue(key,out v)?v as string:null;
        }
        static IDictionary<string,object> Fields(IDictionary<string,object> map,string key){
            object v;return map.TryGetValue(key,out v)?v as IDictionary<string,object>:null;
        }
        static Point3D? ReadVent(IDictionary<string,object> data,Rect body){
            var fields=Fields(data,"vent");
            if(fields==null)return null;
            try{
                var p=new Point3D(Number(fields,"x"),Number(fields,"y"),Number(fields,"z"));
                // Allow rounding at a silhouette edge in physical pixels.
                body.Inflate(2,2);
                if(SceneWire.Valid(p)&&body.Contains(new Point(p.X,p.Y)))return p;
            }catch(FormatException){}
            return null;
        }
        static VentInterval ReadContact(IDictionary<string,object> data,string session,double stamp){
            var fields=Fields(data,"ventContact");
            if(fields==null||!VentInterval.SessionValid(session))return null;
            string peer=Label(fields,"peerSession");
            if(!VentInterval.SessionValid(peer)||peer==session)return null;
            try{
                double from=Number(fields,"fromUtcMs"),to=Number(fields,"toUtcMs");
                if(from>=0&&from<to&&from==Math.Floor(from)&&to==Math.Floor(to)&&
                    to<=stamp&&stamp-to<=VentContact.MaxSkewMs)
                    return new VentInterval(peer,(long)from,(long)to);
            }catch(FormatException){}
            return null;
        }
        [Flags]
        internal enum BowlKind { None=0,Food=1,Water=2,Unspecified=4 }
        BowlKind[] fixtureKinds;
        internal BowlKind BowlAt(Rect bounds){
            var result=BowlKind.None;
            if(fixtureKinds!=null&&fixtureKinds.Length==Fixtures.Length)
                for(int i=0;i<Fixtures.Length;i++)if(bounds==Fixtures[i])result|=fixtureKinds[i];
            return result;
        }
        internal void ReadFixtures(IDictionary<string,object> data){
            object value;data.TryGetValue("bowls",out value);
            var items=value as object[];var found=new List<Rect>();
            var kinds=new List<BowlKind>();
            if(items!=null)foreach(var entry in items){
                var item=entry as IDictionary<string,object>;if(item==null)continue;
                var bounds=Fields(item,"bounds");
                try{
                    double x=Number(bounds??item,"x"),y=Number(bounds??item,"y");
                    double w=bounds==null?2*Number(item,"radius"):Number(bounds,"width");
                    double h=bounds==null?Number(item,"depth"):Number(bounds,"height");
                    if(bounds==null)x-=w*.5;
                    if(Math.Abs(x)<=131072&&Math.Abs(y)<=131072&&w>0&&w<=8192&&h>0&&h<=8192){
                        found.Add(new Rect(x,y,w,h));
                        string kind=Label(item,"kind");
                        kinds.Add(kind=="water"?BowlKind.Water:kind=="food"?BowlKind.Food:BowlKind.Unspecified);
                    }
                }catch(FormatException){} // An incomplete fixture does not withdraw the branch.
            }
            Fixtures=found.ToArray();fixtureKinds=kinds.ToArray();
        }
        static Rect[] BodyPartsIn(IDictionary<string,object> data,Rect body,out Rect feetBounds,out uint wingParts,out uint planted,
            out int torso,out uint cranial){
            feetBounds=Rect.Empty;wingParts=planted=cranial=0;torso=-1;
            uint mask=0,feetMask=0;
            object value;if(!data.TryGetValue("bodyParts",out value))return null;
            var items=value as object[];if(items==null||items.Length==0||items.Length>32)return null;
            var parts=new List<Rect>();var union=Rect.Empty;var trunk=Rect.Empty;var footPair=Rect.Empty;
            int heads=0,necks=0,tails=0,feet=0,wings=0,unnamed=0;
            foreach(var entry in items){
                var part=entry as IDictionary<string,object>;if(part==null)return null;
                double x,y,w,h;
                try{x=Number(part,"x");y=Number(part,"y");w=Number(part,"width");h=Number(part,"height");}
                catch(FormatException){return null;}
                if(!(w>0&&h>0&&w<=8192&&h<=8192&&Math.Abs(x)<=131072&&Math.Abs(y)<=131072))return null;
                var box=new Rect(x,y,w,h);
                if(!part.ContainsKey("part"))unnamed++;
                else switch(Label(part,"part")){
                    case "body":if(!trunk.IsEmpty)return null;trunk=box;torso=parts.Count;break;
                    case "head":heads++;cranial|=1u<<parts.Count;break;
                    case "neck":necks++;cranial|=1u<<parts.Count;break;
                    case "tail":tails++;break;
                    case "foot":feet++;footPair.Union(box);feetMask|=1u<<parts.Count;break;
                    case "wing":mask|=1u<<parts.Count;wings++;break;
                    default:return null;
                }
                union.Union(box);parts.Add(box);
            }
            // The original unnamed v1 layout has only its bounding box as a
            // completeness check. Never let a partial report erase the torso.
            bool tight=body.Contains(union)&&(union.TopLeft-body.TopLeft).Length<=2
                &&(union.BottomRight-body.BottomRight).Length<=2;
            if(unnamed>0)return unnamed==items.Length&&tight?parts.ToArray():null;
            if(trunk.IsEmpty||heads!=1||tails!=1||!Penetrates(trunk,body))return null;
            // The rendered model reports two feet and, when extended, two
            // wings. Its broad box includes turning room but can also exclude
            // a tail or an open wing. Do not clip to it or make it solid.
            bool articulated=necks==1&&feet==2&&(wings==0||wings==2);
            // Jako's projection includes the neck in the torso, both feet in
            // one region and three bands per wing, within a tight outer box.
            bool banded=tight&&necks==0&&feet==1&&wings==6;
            if(!articulated&&!banded)return null;
            // Reject parts mapped to a different desktop/pose. Use this
            // neighbourhood only for validation, never as a contact surface.
            var neighbourhood=body;neighbourhood.Inflate(body.Width,body.Height);
            if(!neighbourhood.Contains(union))return null;
            feetBounds=footPair;wingParts=mask;
            if(articulated&&Label(data,"pose")=="perched")planted=feetMask;
            return parts.ToArray();
        }
        internal static NeighbourHabitat Read(string file,string self,DateTime now){
            return Read(file,self,()=>now,null);
        }
        // A failed refresh is not a withdrawal. The previous observation keeps its
        // original timestamp, even if several reads encounter the same sharing error.
        internal static NeighbourHabitat Read(string file,string self,Func<DateTime> clock,NeighbourHabitat previous){
            try{
                string text;
                using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    if(stream.Length==0||stream.Length>16384)return null;
                    using(var reader=new StreamReader(stream,Encoding.UTF8))text=reader.ReadToEnd();
                }
                var json=new JavaScriptSerializer{MaxJsonLength=16384,RecursionLimit=12};
                var data=json.DeserializeObject(text) as IDictionary<string,object>;
                if(data==null||Number(data,"version")!=1)return null;
                string id=Label(data,"id"),session=Label(data,"session");
                long received=Milliseconds(clock());
                double stamp=Number(data,"utcMs"),age=received-stamp;
                if(!(age>=0&&age<=3000)||String.IsNullOrWhiteSpace(id)||id==self||String.IsNullOrWhiteSpace(session))return null;
                var box=Fields(data,"body");var perch=Fields(data,"perch");
                double w=Number(box,"width"),h=Number(box,"height"),x=Number(box,"x"),y=Number(box,"y");
                if(!(w>0&&h>0&&w<=8192&&h<=8192&&Math.Abs(x)<=131072&&Math.Abs(y)<=131072))return null;
                var left=new Point(Number(perch,"x0"),Number(perch,"y0"));var right=new Point(Number(perch,"x1"),Number(perch,"y1"));
                double length=(right-left).Length;
                if(!(length>=4&&length<=8192&&Math.Abs(left.X)<=131072&&Math.Abs(left.Y)<=131072))return null;
                double scale=data.ContainsKey("scaleFactor")?Number(data,"scaleFactor"):1;
                if(!(scale>=.25&&scale<=8))return null;
                double radius=perch.ContainsKey("radius")?Number(perch,"radius"):5*scale;
                if(!(radius>0&&radius<=256))return null;
                double opacity=data.ContainsKey("opacity")?Number(data,"opacity"):1;
                if(!(opacity>=0&&opacity<=1))return null;
                var body=new Rect(x,y,w,h);
                Rect feet;uint wings,planted,cranial;int torso;
                var parts=BodyPartsIn(data,body,out feet,out wings,out planted,out torso,out cranial);
                var vent=ReadVent(data,body);
                double depth=data.ContainsKey("depthPx")?Number(data,"depthPx"):0;
                if(!(Math.Abs(depth)<=4096))return null;
                Rect projection=Rect.Empty;
                var view=Fields(data,"projection");
                if(view!=null&&id=="shared-hollow-v1"&&Fields(data,"entranceShape")!=null){
                    double px=Number(view,"x"),py=Number(view,"y"),pw=Number(view,"width"),ph=Number(view,"height");
                    if(!(pw>=1&&ph>=1&&pw<=480*scale&&ph<=330*scale&&Math.Abs(pw*308-ph*458)<=1800*scale&&
                        Math.Abs(px)<=131072&&Math.Abs(py)<=131072&&depth<0))return null;
                    projection=new Rect(px,py,pw,ph);
                    var padded=projection;padded.Inflate(3*scale,3*scale);
                    if(!padded.Contains(left)||!padded.Contains(right)||!padded.Contains(body))return null;
                }
                WaterBowl water=null;
                try{water=ReadWater(data,id,self);}catch(FormatException){}catch(OverflowException){}
                var sample=new NeighbourHabitat{Body=body,bodyParts=parts,wingMask=wings,plantedMask=planted,Feet=feet,PublishedMs=(long)stamp,Left=left,Right=right,Session=session,Scale=scale,Radius=radius,Water=water,
                    DepthPx=depth,Projection=projection,trunkIndex=torso,cranialMask=cranial,
                    Vent=vent,Contact=vent.HasValue?ReadContact(data,session,stamp):null,
                    Opacity=opacity,Hollow=Fields(data,"entranceShape")!=null};
                sample.ReadFixtures(data);
                sample.ReadSupport(data);
                sample.ReadPrecision(data,received);
                return sample;
            }catch(FileNotFoundException){return null;}catch(DirectoryNotFoundException){return null;}
            catch(IOException){
                if(previous!=null){
                    long age=Milliseconds(clock())-previous.PublishedMs;
                    if(age>=0&&age<=3000)return previous;
                }
            }catch(UnauthorizedAccessException){}catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}catch(OverflowException){}
            return null;
        }
        // Touching an outer edge is permitted. Only a common interior over
        // a nonempty interval blocks motion, including a fast pass through.
        internal static bool Penetrates(Rect a,Rect b){
            return !a.IsEmpty&&!b.IsEmpty&&a.Left<b.Right&&a.Right>b.Left&&a.Top<b.Bottom&&a.Bottom>b.Top;
        }
        internal static bool Blocks(Rect start,Rect end,Rect obstacle){
            double enter;return ContactTime(start,end,obstacle,out enter);
        }
        internal static bool ContactTime(Rect start,Rect end,Rect obstacle,out double enter){
            enter=0;double exit=1;
            return ClipContact(start,end,obstacle,ref enter,ref exit);
        }
        // Keep one time window when bounding a patch on additional axes.
        internal static bool ClipContact(Rect start,Rect end,Rect obstacle,ref double enter,ref double exit){
            if(start.IsEmpty||end.IsEmpty||obstacle.IsEmpty)return false;
            return OverTime(start.Right-obstacle.Left,end.Right-obstacle.Left,ref enter,ref exit)
                &&OverTime(obstacle.Right-start.Left,obstacle.Right-end.Left,ref enter,ref exit)
                &&OverTime(start.Bottom-obstacle.Top,end.Bottom-obstacle.Top,ref enter,ref exit)
                &&OverTime(obstacle.Bottom-start.Top,obstacle.Bottom-end.Top,ref enter,ref exit);
        }
        internal static bool OverTime(double a,double b,ref double enter,ref double exit){
            if(a<=0&&b<=0)return false;
            if(a<0)enter=Math.Max(enter,-a/(b-a));
            if(b<0)exit=Math.Min(exit,a/(a-b));
            return enter<exit;
        }
        internal const double LandingNudge=.25;
        internal Point? Landing(Rect[] footprint,Point from,IEnumerable<Rect> obstacles,double start,double end,double footSpan,NeighbourHabitat neighbour=null){
            Point? selected=null;double nearest=Double.PositiveInfinity;
            var line=Right-Left;double length=line.Length;
            if(length<1||footprint.Length==0)return null;
            double margin=.5*footSpan/length;
            start+=margin;end-=margin;
            if(end<start)return null;
            var candidates=new List<double>{Math.Max(start,Math.Min(end,Vector.Multiply(from-Left,line)/line.LengthSquared))};
            var forbidden=new List<Vector>();
            var interiors=new List<Vector>();
            foreach(var body in footprint){
                if(body.IsEmpty)continue;
                var anchor=body;anchor.Offset((Vector)(Left+line*start));
                foreach(var solid in obstacles){
                    bool measured=IsBodyPart(solid)||neighbour!=null&&neighbour.IsBodyPart(solid);
                    var first=anchor;if(!measured)first.Inflate(5,5);
                    var last=first;last.Offset(line*(end-start));
                    double enter,reverse;
                    if(!ContactTime(first,last,solid,out enter)||!ContactTime(last,first,solid,out reverse))continue;
                    double low=start+(end-start)*enter,high=end-(end-start)*reverse;
                    // A measured boundary is a legal tangent. An interval
                    // clipped by the end of the rail may start inside a part.
                    if(measured){
                        candidates.Add(low);candidates.Add(high);
                        interiors.Add(new Vector(Penetrates(first,solid)?Double.NegativeInfinity:low,
                            Penetrates(last,solid)?Double.PositiveInfinity:high));
                    }else forbidden.Add(new Vector(low,high));
                    candidates.Add(low-LandingNudge/length);candidates.Add(high+LandingNudge/length);
                }
            }
            foreach(double fraction in candidates){
                if(fraction<start||fraction>end)continue;
                var at=Left+line*fraction;
                double distance=(at-from).Length;
                if(distance>=nearest||forbidden.Any(interval=>fraction>=interval.X&&fraction<=interval.Y)
                    ||interiors.Any(interval=>fraction>interval.X&&fraction<interval.Y))continue;
                // An interpolated tangent may be just inside after round-off.
                if(interiors.Any(interval=>fraction==interval.X||fraction==interval.Y)&&
                    footprint.Any(shape=>{
                        if(shape.IsEmpty)return false;
                        shape.Offset((Vector)at);
                        return obstacles.Any(part=>(IsBodyPart(part)||neighbour!=null&&neighbour.IsBodyPart(part))&&Penetrates(shape,part));
                    }))continue;
                nearest=distance;selected=at;
            }
            return selected;
        }
    }
}
