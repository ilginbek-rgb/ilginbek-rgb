using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace Tunek
{
    public sealed class Store
    {
        static readonly XmlSerializer Xml = new XmlSerializer(typeof(Bird));
        public readonly string FileName, Backup;
        public string Message="";
        internal bool StartedManual {get;private set;}
        bool protectBackup;
        public Store(string folder)
        {
            Directory.CreateDirectory(folder);
            FileName=Path.Combine(folder,"jako.xml"); Backup=FileName+".bak";
        }
        static bool Range(double v,double min,double max) {return v>=min&&v<=max;}
        public static Bird Read(string path)
        {
            Bird s;
            // Both passes see the same generation, even across an atomic autosave.
            using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
                var settings=new XmlReaderSettings {DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,
                    MaxCharactersInDocument=Math.Max(1L,stream.Length),CloseInput=false};
                var fields=new HashSet<string>();
                using(var reader=XmlReader.Create(stream,settings)){
                    reader.MoveToContent();reader.ReadStartElement("Bird");
                    while(reader.MoveToContent()==XmlNodeType.Element){
                        if(!fields.Add(reader.Name))throw new InvalidDataException("Yinelenen kayıt alanı.");
                        if(reader.Name!="Version")reader.Skip();
                        else if(reader.ReadElementContentAsInt()>1)throw new NotSupportedException("Bu kayıt daha yeni bir Tünek sürümü gerektiriyor.");
                    }
                    reader.ReadEndElement();reader.MoveToContent();
                }
                if(typeof(Bird).GetFields().Any(f=>!fields.Contains(f.Name)))throw new InvalidDataException("Eksik kayıt alanı.");
                stream.Position=0;
                using(var reader=XmlReader.Create(stream,settings))s=(Bird)Xml.Deserialize(reader);
            }
            Guid id;
            if(s.Version!=1 || !Guid.TryParse(s.Id,out id)||String.IsNullOrWhiteSpace(s.Name)||s.Name.Length>36||
                !Range(s.Time,0,1e12)||!Range(s.Fraction,0,.9999999999999999)||s.SavedUtc<0||s.SavedUtc>DateTime.MaxValue.Ticks||
                (!(s.Duration==0&&(s.Action==Act.Uyuyor&&s.Elapsed==0||WakingCircuit.Sustained(s.Action)&&s.Elapsed>=0))&&
                    (!Range(s.Duration,1,1000)||s.Elapsed<0||s.Elapsed>=s.Duration))||!(s.Speed==1||s.Speed==30||s.Speed==120)||
                s.DayOffset<0||s.DayOffset>=86400||s.DropCount<0||s.Dirt<0||s.Dirt>s.DropCount||
                s.CareHours.Length!=24||s.CareHours.Any(n=>n<0)||s.Introductions<0||!Range(s.ToyAffinity,0,1)||
                s.Bowl==null||(s.Bowl.Length!=3&&s.Bowl.Length!=4)||(int)s.Meal<0||(int)s.Meal>=s.Bowl.Length||
                new[]{s.Bowl,s.Crop,s.Stomach,s.Intestine,s.Taste}.Any(a=>a==null||a.Length!=s.Bowl.Length||a.Any(x=>!Range(x,0,100)))||
                s.Feeding==null||s.Feeding.RecentShare==null||s.Feeding.RecentShare.Length!=s.Bowl.Length||
                !Range(s.WaterBowl,0,40)||!Range(s.Bowl.Sum(),0,40.00001)||!Range(s.Reserve,0,901)||s.Feeding==null||!s.Feeding.Valid(s.Time)||s.Vitals==null||!s.Vitals.Valid(s)||
                s.WaterBook==null||!s.WaterBook.Valid()||s.Reproduction==null||!s.Reproduction.Valid()||
                new[]{s.Stress,s.Trust,s.Fatigue,s.Boldness,s.Social}.Any(x=>!Range(x,0,1))||
                new[]{s.Water,s.Energy,s.GutWater,s.Feces,s.Urate,s.Liquid,s.Eaten,s.Drunk}.Any(x=>!Range(x,0,1e12))||
                new[]{s.LastDrop,s.LastBond,s.LastPractice,s.PlayUntil}.Any(x=>!Range(x,-4000,1e12))||
                s.Mind==null||s.Mind.Travel==null||!s.Mind.Travel.Valid()||s.Mind.Perching==null||!s.Mind.Perching.Valid()||s.Mind.Vision==null||!s.Mind.Vision.Valid(s.Time+s.Fraction)||s.Mind.Peers==null||!s.Mind.Peers.Valid()||s.Mind.Language==null||!s.Mind.Language.Valid(s.Time)||s.People.Count>16||s.People.Any(p=>p.ProtectedFace==null||p.ProtectedFace.Length>4096||!Range(p.Trust,0,1)||
                    p.Engram==null||!p.Engram.Valid(s.ObservationTime)||p.Contact==null||!p.Contact.Valid()||
                    p.Speaker==null||!p.Speaker.Valid(s.ObservationTime)||(!p.Owner&&p.Speaker.Encounters>0)||
                    !Range(p.Opportunities,0,9)||!Range(p.Answers,0,p.Opportunities)||p.SoundLinks==null||p.SoundLinks.Count>s.Sounds.Count+s.Mind.Language.Entries.Count||
                    p.SoundLinks.Where(a=>a!=null).Select(a=>a.Number).Distinct().Count()!=p.SoundLinks.Count||
                    p.SoundLinks.Any(a=>a==null||a.Pairings<0||a.Pairings>1000000000||!Range(a.Strength,0,1)||!Range(a.Updated,0,s.ObservationTime)
                        ||a.Probes<0||a.Probes>1000000000||!Range(a.SharedProbes,0,1000000000)||!Range(a.PredictionError,0,1)
                        ||a.LastExposure!=-1&&!Range(a.LastExposure,a.Updated,s.ObservationTime)
                        ||(a.Number<0?s.Mind.Language.Find(a.Number)==null:!s.Sounds.Any(w=>w.Number==a.Number))))||
                s.Sounds.Count>64||!s.Mind.Valid()||s.Mind.Waking.Motors.LastTime>s.Time||s.Mind.Senses.Affect.Updated>s.ObservationTime||s.Notes.Count>100||s.Traces.Count>24||
                !Range(s.Friendship,0,1)||!Range(s.ExploreNeed,0,1)||s.Visits<0||s.ScreenEncounters<0||
                s.Traces.Any(t=>t==null||!Range(t.X,0,1)||!Range(t.At,0,s.Time)||!Range(t.Feces,0,1e12)||!Range(t.Liquid,0,1e12)||!Range(t.Urate,0,1e12))||
                s.Sounds.Any(w=>w==null||w.Number<1||!Acoustics.ValidTemplate(w.Template)||!w.ValidResidual()||
                    w.Association!=null&&(w.Association.Class!=0||!NeuralCue.Valid(w.Association.V1))||
                    !Range(w.FoodExpectation,0,1)||!Range(w.WaterExpectation,0,1)||!Range(w.Habituation,0,1)||
                    !Range(w.Skill,0,1)||w.Heard<1||w.Sessions<1||w.Attempts<0||w.Rewards<0||
                    w.Locations.Length!=5||w.Trials.Count>32||w.Reinforcements.Count>32))
                throw new InvalidDataException("Kayıttaki değerler tutarsız.");
            return s;
        }
        public Bird Load(DateTime now,bool manualCare=false)
        {
            bool damaged=false;
            foreach(string path in new[]{FileName,Backup}) {
                if(!File.Exists(path))continue;
                Bird s;
                try {s=Read(path);}
                catch(NotSupportedException){throw;}
                catch(Exception e) {
                    if(!(e is InvalidDataException||e is InvalidOperationException||e is XmlException||e is FormatException||e is OverflowException))throw;
                    damaged=true;continue;
                }
                if(path==Backup){protectBackup=true;Message="Önceki sağlam kayıt geri yüklendi.";}
                bool alive=s.Vitals.Alive;
                if(s.Sex==BirdSex.Unknown&&String.Equals(s.Name,"Jako",StringComparison.OrdinalIgnoreCase))s.Sex=BirdSex.Male;
                StartedManual=manualCare&&!s.Feeding.Manual;
                if(manualCare)s.Feeding.HandOver();
                Life.Offline(s,now);
                if(alive&&!s.Vitals.Alive)Save(s);
                return s;
            }
            if(damaged) throw new InvalidDataException("Her iki kayıt da okunamadı. Kayıtlar korundu. Sağlam bir dışa aktarımı jako.xml olarak geri yükleyebilirsiniz.\n"+FileName);
            var created=Bird.Create();
            StartedManual=manualCare;
            if(manualCare)created.Feeding.HandOver();
            return created;
        }
        static void Write(string path,Bird s)
        {
            using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                using(var writer=XmlWriter.Create(stream,new XmlWriterSettings {Indent=false,CloseOutput=false}))Xml.Serialize(writer,s);
                stream.Flush(true);
            }
        }
        public void Save(Bird s)
        {
            string temp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{
                s.SavedUtc=DateTime.UtcNow.Ticks;Write(temp,s);
                if(File.Exists(FileName)) File.Replace(temp,FileName,protectBackup?null:Backup);
                else File.Move(temp,FileName);
                s.WaterBook.Dirty=false;
                protectBackup=false;
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public void Export(string dest,Bird s)
        {
            if(String.Equals(Path.GetFullPath(dest),FileName,StringComparison.OrdinalIgnoreCase)||
                String.Equals(Path.GetFullPath(dest),Backup,StringComparison.OrdinalIgnoreCase))throw new IOException("Dışa aktarma için başka bir dosya seçin.");
            string temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
            try{Write(temp,s);if(File.Exists(dest))File.Replace(temp,dest,null);else File.Move(temp,dest);}
            finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public void Forget(Bird fresh)
        {
            protectBackup=true; Save(fresh);
            if(File.Exists(Backup))File.Delete(Backup);
        }
    }
}
