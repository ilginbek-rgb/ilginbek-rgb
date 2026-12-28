using System;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void PairedWingChecks(Rect home,Point anchor,Rect[] regions,Point[] wood,
            DateTime now,NeighbourHabitat folded,Func<string,int,int,int,int,object> part,
            Func<int,object,object,bool,NeighbourHabitat> pair,int sign,int scale){
            // One wing just grazes the top, the other the side of the trunk.
            // Only a corner of one projected part moves. Neither foot moves.
            object top=part("wing",1590,790,196,65),side=part("wing",1661,881,141,42);
            int traces=0,pressure=0,rigid=0;
            foreach(bool reversed in new[]{false,true}){
                Func<int,NeighbourHabitat> open=ms=>reversed?pair(ms,side,top,false):pair(ms,top,side,false);
                var first=open(500);var duplicate=open(500);var sustained=open(1000);
                var clear=pair(1000,null,null,false);
                foreach(int hz in new[]{12,37,100})foreach(int[] series in new[]{
                    new[]{1,0},new[]{2,0},new[]{1,2,1,0},new[]{3,1,2,3,0},new[]{1,3,2,0}}){
                    var b=Fresh();b.Action=Act.Dinleniyor;
                    var m=new BirdMotion();m.Sample(b,0,false);
                    foreach(var f in m.Feet){f.Grip=1;f.Lift=0;}
                    m.Feet[0].Load=.75;m.Feet[1].Load=.25;
                    var seed=b.Seed;var purpose=b.Mind.Intention;var target=b.Target;
                    var r=b.Room;var sole=b.Attention.Soles;var p=sole.Posture;
                    r.SetRail(wood,null);r.Layout(home,anchor,regions);r.UpdatePeer(folded);
                    for(int i=0;i<=hz;i++){
                        At(b,80+(double)i/hz);r.Position(b,home);sole.Observe(b,m,now);
                    }
                    double initial=p.Fatigue;
                    if(!p.Bilateral||Math.Abs(initial)<1e-6)throw new Exception("İlk yük yok");
                    int frame=0;
                    Action<int> read=mask=>{
                        At(b,81+(double)++frame/hz);
                        var current=(Rect[])regions.Clone();
                        current[0].Offset((mask&2)!=0?-sign*scale:0,(mask&1)!=0?scale:0);
                        r.Layout(home,anchor,current);
                        for(int j=0;j<3;j++){
                            if(r.Position(b,home)!=new Vector()||r.Blocked)
                                throw new Exception("İki kanat, tek yayın, tutuş kaydı "+mask);
                            sole.Observe(b,m,now);
                            bool measured=mask==3||r.Peer==clear;
                            if(sole.Current(b.ObservationTime)!=measured||p.Bilateral!=measured||
                                !measured&&(sole.BearingDigits(0)+sole.BearingDigits(1)>0||p.Fatigue!=0))
                                throw new Exception("Diğer kanat altında taban sinyali "+mask);
                        }
                    };
                    r.UpdatePeer(first);read(0);
                    foreach(int mask in series){r.UpdatePeer(duplicate);read(mask);}
                    r.UpdatePeer(clear);read(0);
                    // Clear samples here are isolated, so the former effort
                    // decays for exactly the elapsed time. No work is added.
                    double expected=initial*Math.Exp(-frame/(45.0*hz));
                    if(Math.Abs(p.Fatigue-expected)>1e-11||seed!=b.Seed||purpose!=b.Mind.Intention||
                        target!=b.Target||b.Action!=Act.Dinleniyor)throw new Exception("Kanat gölgesi ve kas yükü");
                    traces++;pressure+=frame;
                }
                // While one wing stays, the other can lose its own trace.
                // A step into a new area is never protected by the first one.
                for(int mode=0;mode<7;mode++){
                    var b=Fresh();b.Action=Act.Dinleniyor;
                    var r=b.Room;r.SetRail(wood,null);r.Layout(home,anchor,regions);
                    r.UpdatePeer(folded);r.Position(b,home);
                    r.UpdatePeer(first);b.Time+=.025;r.Position(b,home);
                    var gap=(Rect[])regions.Clone();gap[0].Offset(0,mode==1?4*scale:scale);
                    r.Layout(home,anchor,gap);b.Time+=.025;
                    if(r.Position(b,home)!=new Vector())throw new Exception("Kısmi açıklık kaydı");
                    var next=(Rect[])regions.Clone();
                    if(mode==0)r.UpdatePeer(sustained);
                    if(mode==2)next[0].Offset(0,-scale);
                    if(mode==3)next[0].Offset(sign*scale,0);
                    if(mode==4)b.Time+=.3;
                    if(mode==5)r.UpdatePeer(pair(1000,top,side,true));
                    r.Layout(home,mode==6?anchor+new Vector(sign*3,0):anchor,next);
                    b.Time+=.025;
                    if(r.Position(b,home).X*sign>=0&&!r.Blocked)
                        throw new Exception("Yeni veya doğrulanmış kanat teması kayboldu "+mode);
                    rigid++;
                }
            }
            Check(traces==30&&pressure==162,"İki kanadın ayrı açıklıklarında yinelenen kare ve kas yükü · "+sign+" × "+scale);
            Check(rigid==14,"İkinci kanat kesintisi, yeni temas ve doğrulanmış yük katı kalıyor · "+sign+" × "+scale);
        }
    }
}
