using System;
using System.Drawing;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static void ReturnSizeClocks(){
            int paths=0,eligible=0;
            var cover=CoverFrame(200,.26);
            var frames=new[]{201.0,201.1,201.2,201.3,201.45}.Select(t=>CoverFrame(t,0)).ToArray();
            foreach(int size in new[]{28,32,40})foreach(bool outlineBefore in new[]{false,true}){
                var before=AreaPatch(32);if(!outlineBefore)before=before.WithoutContour();
                var whole=AreaPatch(size);var contour=AreaPatch(size);contour.Attributes=null;
                var views=new[]{whole.WithoutFullExtent(),whole.WithoutContour(),contour,whole};
                var coverage=EyeRoom.Region(cover,before.Bounds,true);
                double target=(size*size-1024.0)/(size*size+1024.0);
                for(int sequence=0;sequence<1024;sequence++){
                    var trace=new CoveredObjects();var memory=new ObjectContinuity();trace.View(cover);
                    trace.Start(before,before,cover,coverage,memory);
                    var states=new int[frames.Length];bool area=false,hue=false,shape=false,joint=false;
                    for(int i=0;i<frames.Length;i++){
                        int state=states[i]=(sequence>>(2*i))&3;
                        var frame=frames[i];trace.View(frame);trace.Sample(new[]{views[state]},frame.At,memory);
                        // Compare every pair directly. State zero contributes
                        // colour only, the other states have a full boundary.
                        for(int j=0;j<i;j++){
                            if((frame.At-frames[j].At).TotalMilliseconds<200)continue;
                            int both=(state==0?1:state)&(states[j]==0?1:states[j])&(outlineBefore?3:1);
                            hue|=(both&1)!=0;shape|=(both&2)!=0;joint|=both==3;
                            area|=state!=0&&states[j]!=0&&both!=0;
                        }
                        if(memory.Areas.Count!=(area?1:0)||memory.Colours.Count!=(hue?1:0)||
                            memory.Outlines.Count!=(shape?1:0)||memory.Classes.Count!=(joint?1:0)||
                            memory.Areas.Any(e=>!Near(e.Change,target)||e.Evidence!=1||!Near(e.Loss,target*target)))
                            throw new Exception("Kısmi görünümde alan ve özellik zamanı karıştı · "+sequence+" / "+i);
                    }
                    if(!memory.Valid())throw new Exception("Geçersiz alan izi");
                    paths++;if(area)eligible++;
                }
            }
            Check(paths==6144&&eligible==4884,"6.144 dizide yalnız ortak bir özelliği ve iki tam sınırı olan 4.884 dönüş alan ölçüsü veriyor");
        }
        static void ProjectedReturnSize(){
            int paths=0;
            foreach(int yaw in new[]{-44,-43,43,44})foreach(int repeats in new[]{1,8})foreach(bool hueOnly in new[]{true,false}){
                var bird=Fresh();var scene=bird.Attention.Language;var memory=bird.Mind.Vision.Continuity;
                var small=AreaPatch(32);var large=AreaPatch(40);if(hueOnly)small=small.WithoutContour();
                Action<double,double,int,RoomItem> show=(t,r,angle,item)=>{
                    At(bird,t);var frame=CoverFrame(t,r,angle);scene.RestrictSight(frame,bird);
                    if(item==null)return;
                    var seen=EyeRoom.AtDelivery(frame,new[]{item});
                    if(seen.Length!=1||seen[0].Clipped!=(angle!=0))throw new Exception("Görüş kenarı ölçülemedi");
                    for(int i=0;i<repeats;i++)CameraView(bird,seen);
                };
                show(200,0,0,small);show(201.25,0,0,small);show(201.5,.14,0,null);show(202.2,.14,0,null);
                show(202.6,0,yaw,large);show(202.85,0,yaw,large);
                if(memory.Colours.Single().Matches!=1||memory.Areas.Count!=0)
                    throw new Exception("Kenarda görünen renkten alan öğrenildi");
                show(203,0,0,large);show(203.199,0,0,large);
                if(memory.Areas.Count!=0)throw new Exception("199 ms aralıklı iki ölçüm erken doğrulandı");
                show(203.2,0,0,large);var entry=memory.Areas.Single();show(203.5,0,0,large);
                if(!memory.Valid()||!Near(entry.Change,576.0/2624)||entry.Evidence!=1||memory.Colours.Single().Evidence!=1)
                    throw new Exception("Görüşe sığan nesnenin ölçüsü eksik veya yinelenmiş");
                paths++;
            }
            Check(paths==16,"16 göz izdüşümünde önce renk, sınırlar görünür olduktan 200 ms sonra alan birer kez öğreniliyor");
        }
        static void SharedReturnSize(){
            int cases=0;
            using(var image=new Bitmap(144,96)){
                using(var g=Graphics.FromImage(image))g.Clear(Color.ForestGreen);
                Func<int,int,RoomItem> box=(x,width)=>RoomItem.MeasureBox(image,new Rectangle(x-width/2,36,width,24),41,true);
                var left=box(56,24);var right=box(88,30);var narrow=box(88,24);
                var cover=CoverFrame(200,.26);
                foreach(string mode in new[]{"ambiguous","inconsistent","clipped","prior","first","none"})
                foreach(bool reverseStart in new[]{false,true})foreach(bool reverse in new[]{false,true}){
                    var memory=new ObjectContinuity();memory.ScoreArea(41,.3,null);
                    var trace=new CoveredObjects();trace.View(cover);
                    var seed=mode=="prior"?left.WithoutFullExtent():left;
                    foreach(var item in reverseStart?new[]{right,seed}:new[]{seed,right})
                        trace.Start(item,item,cover,EyeRoom.Region(cover,item.Bounds,true),memory);
                    for(int i=0;i<5;i++){
                        var frame=CoverFrame(201+.25*i,0);trace.View(frame);
                        var a=mode=="ambiguous"?box(56,25):mode=="inconsistent"&&i==0?left:
                            mode=="clipped"||mode=="none"?left.WithoutFullExtent():box(56,30);
                        var b=i<2||mode=="none"?narrow.WithoutFullExtent():narrow;
                        trace.Sample(reverse?new[]{b,a}:new[]{a,b},frame.At,memory);
                        if(i==1&&!Near(memory.Areas.Single().Evidence,mode=="first"?1.95:1))
                            throw new Exception("Eksik alan ikili karşılaştırmayı tüketti");
                    }
                    var entry=memory.Areas.Single();double change=mode=="first"?6.0/54:-6.0/54;
                    if(!memory.Valid()||!Near(entry.Evidence,mode=="none"?1:1.95)||!Near(entry.Change,mode=="none"?.3:.285+change)||
                        !Near(entry.Loss,mode=="none"?.09:.95*.09+Math.Pow(.15-change,2))||memory.Colours.Single().Evidence!=1)
                        throw new Exception("İki nesneli dönüşte alan fırsatı kayboldu veya çoğaldı · "+mode);
                    cases++;
                }
            }
            Check(cases==24,"24 ortak örtülmede ölçülemeyen alan diğer nesnenin geçerli ölçüsünü engellemiyor, olay en çok bir kez sayılıyor");
        }
    }
}
