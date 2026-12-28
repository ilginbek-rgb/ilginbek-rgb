using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Media.Media3D;
using System.Web.Script.Serialization;

namespace Tunek
{
    // A local, read-only view for another desktop animal. Receipt of a snapshot performs no action.
    internal sealed class HabitatPresence
    {
        readonly string file,session;
        readonly JavaScriptSerializer json=new JavaScriptSerializer();
        internal readonly VentContact Contact=new VentContact();
        bool published;
        internal string Session {get{return session;}}
        public HabitatPresence(string folder):this(folder,Guid.NewGuid()){}
        internal HabitatPresence(string folder,Guid sessionId){file=Path.Combine(folder,"jako.json");session=sessionId.ToString("N");}
        static object Box(Rectangle r){return new{x=r.X,y=r.Y,width=r.Width,height=r.Height};}
        static object[] PartBoxes(Rectangle[] parts){
            if(parts==null)return null;
            if(parts.Length!=BodyProjection.PartCount)return parts.Select(Box).ToArray();
            if(parts.Any(r=>r.Width<=0||r.Height<=0))return null;
            return parts.Select((r,i)=>(object)new{part=BodyProjection.PartName(i),
                x=r.X,y=r.Y,width=r.Width,height=r.Height}).ToArray();
        }
        static object Bowl(string kind,Rectangle rim,double amount,string unit,double depth){
            var bounds=rim;
            if(depth>0)bounds.Height=Math.Max(rim.Height,(int)Math.Ceiling(rim.Height*.5+depth));
            return new{kind=kind,x=rim.Left+rim.Width*.5,y=rim.Top+rim.Height*.5,radius=rim.Width*.5,
                depth=depth,amount=Math.Round(amount,1),unit=unit,bounds=Box(bounds)};
        }
        internal void Publish(Bird bird,Rectangle body,System.Windows.Point left,System.Windows.Point right,double scale,string pose,DateTime utc,
            Rectangle foodRim=default(Rectangle),Rectangle waterRim=default(Rectangle),Rectangle[] parts=null,double foodDepth=0,double waterDepth=0,
            Point3D? vent=null,EyePose eyes=null)
        {
            if(!bird.Vitals.Alive||bird.Paused||body.Width<=0||body.Height<=0){Withdraw();return;}
            var data=new Dictionary<string,object>{
                {"version",1},{"session",session},{"id",bird.Id},{"species","Psittacus erithacus"},{"sex",bird.Sex.ToString()},
                {"ageDays",bird.AgeDays},{"utcMs",NeighbourHabitat.Milliseconds(utc)},{"depthPx",bird.Room.Depth(bird)},
                {"body",Box(body)},{"bodyParts",PartBoxes(parts)},{"inNest",bird.Room.InHollow},{"pose",pose},
                {"scaleFactor",scale},{"perch",new{x0=left.X,y0=left.Y,x1=right.X,y1=right.Y}},
                {"bowls",foodRim.IsEmpty||waterRim.IsEmpty?new object[0]:new[]{
                    Bowl("food",foodRim,bird.Bowl.Sum(),"g",foodDepth),Bowl("water",waterRim,bird.WaterBowl,"mL",waterDepth)}}
            };
            // Make the intake and its stable sequence durable before the
            // other owner can ever see the debit, including after a crash.
            if(!bird.WaterBook.Dirty&&bird.WaterBook.Pending.Count>0)data["took"]=bird.WaterBook.Wire();
            if(vent.HasValue&&SceneWire.Valid(vent.Value))
                data["vent"]=new{x=vent.Value.X,y=vent.Value.Y,z=vent.Value.Z};
            Contact.Observe(session,bird.Room.ContactSample,NeighbourHabitat.Milliseconds(utc),vent,eyes,bird.Room.Nest);
            if(Contact.Local!=null)data["ventContact"]=Contact.Local.Wire();
            string temp=file+"."+session+".tmp";
            try{
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(temp,json.Serialize(data),new UTF8Encoding(false));
                if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
                published=true;
            }catch(IOException){}catch(UnauthorizedAccessException){}
            finally{try{File.Delete(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        public void Withdraw()
        {
            Contact.Clear();
            if(!published)return;
            try{File.Delete(file);published=false;}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
