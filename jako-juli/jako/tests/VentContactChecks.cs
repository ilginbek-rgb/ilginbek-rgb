using System;
using System.IO;
using System.Windows.Media.Media3D;

namespace Tunek
{
    public static partial class Checks
    {
        static void VentContactChecks()
        {
            PeerSupportChecks();
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"vent-contact");
            var start=new DateTime(2026,12,11,17,0,0,DateTimeKind.Utc);
            var eyes=EyeSample(0);
            double tilt=21*Math.PI/180;
            eyes.SetProjection(new Vector3D(1,0,0),new Vector3D(0,Math.Sin(tilt),Math.Cos(tilt)),new Point3D());
            var contact=new VentContact();
            NeighbourHabitat male=null,female=null;
            for(int i=0;i<3;i++){
                var utc=start.AddMilliseconds(500*i);
                male=NeighbourHabitat.Read(Path.Combine(folder,"jako-vent-t"+i+".json"),"reader",utc);
                female=NeighbourHabitat.Read(Path.Combine(folder,"juli-vent-t"+i+".json"),"reader",utc);
                contact.Observe(male.Session,female,male.PublishedMs,male.Vent,eyes);
                Check(contact.MutualOverlapMs==500*i&&(i==0?contact.Local==null&&male.Contact==null:
                    contact.Local.From==male.Contact.From&&contact.Local.To==male.Contact.To&&
                    contact.Local.PeerSession==male.Contact.PeerSession),"İki bağımsız yayından yeniden ölçülen örtüşme (ms) "+500*i);
            }
            long last=male.PublishedMs;
            string own=male.Session;
            var position=male.Vent.Value;
            contact.Observe(own,female,last+350,position,eyes);
            Check(contact.Local.To==last&&contact.MutualOverlapMs==1000,"Tekrar okunan komşu örneği temas süresini uzatmıyor");
            female.Contact=new VentInterval("other-session",last-1000,last);
            contact.Observe(own,female,last+350,position,eyes);
            Check(contact.Local!=null&&contact.MutualOverlapMs==0,"Komşu başka bir oturumu bildirirse yerel süre karşılıklı sayılmıyor");
            female.Contact=null;
            contact.Observe(own,female,last+400,position,eyes);
            Check(contact.Local!=null&&contact.MutualOverlapMs==0,"Tek yönlü aralık karşılıklı temas sağlamıyor");
            position.Z+=10;
            contact.Observe(own,female,last+400,position,eyes);
            Check(contact.Local==null,"Ekranda çakışan noktaların derinlik ayrılığı teması kesiyor");
            position=male.Vent.Value;
            for(int i=0;i<2;i++){
                female.PublishedMs=last+500*i;
                contact.Observe(own,female,female.PublishedMs,position,eyes);
            }
            Check(contact.Local!=null&&contact.Local.From==last,"Kesintiden sonraki temas iki yeni örnekten başlıyor");
            contact.Observe(own,female,last+1800,position,eyes);
            Check(contact.Local==null,"Bayat örnekte önceki temas yayından kalkıyor");
            contact.Observe(own,female,last+400,position,eyes);
            Check(contact.Local==null,"Gelecek zamanlı komşu örneği kullanılmıyor");
            Action<long> sample=offset=>{
                female.PublishedMs=last+offset;
                contact.Observe(own,female,female.PublishedMs,position,eyes);
            };
            sample(1000);sample(1500);sample(1400);sample(1600);
            Check(contact.Local==null,"Geriye giden örnek yeni bir aralığın başlangıcı sayılmıyor");
            sample(2100);sample(4000);
            Check(contact.Local==null,"Ölçümler arasındaki boşlukta temas sürmüş sayılmıyor");
            sample(4400);female.Session="new-session";sample(4500);
            Check(contact.Local==null,"Yeni oturum önceki gözlemin süresini devralmıyor");
            sample(5000);contact.Clear();
            Check(contact.Local==null&&contact.MutualOverlapMs==0,"Yayın çekilince yerel ve karşılıklı süre siliniyor");
            var room=new RoomTravel();
            room.UpdatePeer(female);
            room.UpdatePeer(new NeighbourHabitat{Session=female.Session,PublishedMs=female.PublishedMs-1});
            Check(room.Peer==female&&room.ContactSample==null,
                "Geciken pakette navigasyon son engeli korurken temas gözlemi kesiliyor");
        }
    }
}
