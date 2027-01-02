using System;

namespace Tunek
{
    public static partial class Checks
    {
        // Two independent palettes meet at a seam. The far stripe is one
        // or two pixels wide. In the first case a shift erases it entirely.
        static int[] OffsetTiles(Random rng,int direction,bool narrow){
            var first=SurfacePalette(rng);var second=SurfacePalette(rng);
            int split=2+rng.Next(5);
            var pixels=new int[3*64];
            for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                int along=direction<2?x:y,across=direction<2?y:x;
                if(direction%2==0)along=7-along;
                int index=along<2?0:along<4?1:along<(narrow?7:6)?2:3;
                Array.Copy(across<split?first:second,3*index,pixels,3*(y*8+x),3);
            }
            return pixels;
        }
        static int[] MoveTiles(int[] source,int direction,bool reverse){
            var pixels=new int[3*64];
            for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                int v=direction<2?x:y;
                int q=reverse?7-v:Math.Max(0,Math.Min(7,v+(direction%2==0?1:-1)));
                Array.Copy(source,3*(direction<2?y*8+q:q*8+x),pixels,3*(y*8+x),3);
            }
            return pixels;
        }
        static void OffsetTileStudy(DateTime at,bool narrow){
            const int n=2048;
            var rng=new Random(263819);var trials=new ColourTrials(at);
            int[] seen=new int[5],hints=new int[5],eligible=new int[4],resolved=new int[4];
            for(int i=0;i<n;i++){
                int d=i%4;
                var pixels=OffsetTiles(rng,d,narrow);
                var other=OffsetTiles(rng,d,narrow);
                var original=trials.ReadPixels(pixels);
                var moved=MoveTiles(pixels,d,false);
                var mirror=MoveTiles(pixels,d,true);
                var unrelated=MoveTiles(other,d,false);
                int cast=rng.Next(2)==0?4:-4;
                for(int mode=0;mode<5;mode++){
                    var query=mode==0?trials.ReadPixels(moved):
                        mode==1?trials.ReadPixels(moved,cast):
                        mode==2?trials.ReadPixels(mirror):
                        mode==3?trials.ReadPixels(unrelated):trials.ReadPixels(pixels,cast);
                    int known=trials.Test(original,query,true);
                    seen[mode]+=known;hints[mode]+=trials.Tentative;
                    if(mode==0&&known==0){eligible[d]++;resolved[d]+=trials.Tentative;}
                }
            }
            Console.WriteLine("    Tiles lost edge {0} n {1} direct {2} possible {3} by direction {4} of {5}",
                narrow,n,string.Join(",",seen),string.Join(",",hints),string.Join(",",resolved),string.Join(",",eligible));
            // A missing colour cannot be recovered by translating the
            // remaining ones. Demand coverage only for the reversible case.
            for(int j=0;j<4;j++)if(eligible[j]==0||!narrow&&resolved[j]!=eligible[j])
                throw new Exception("Wrong coverage "+j);
            if(narrow)Check(seen[0]+hints[0]<n&&2*hints[0]<n-seen[0],
                "Bir şerit tamamen kaybolduğunda doğrudan eşleşmeyen örneklerin çoğu belirsiz kalıyor");
            else Check(hints[0]>hints[2]+hints[3]&&hints[1]>hints[4],
                "Dört yöndeki kayma karşılaştırması düzeni ters çevrilen ve değiştirilen örneklerden ayrılıyor");
        }
        static void FormOffsetChecks(DateTime at){
            OffsetProjection(at);
            OffsetEvidence(at);
            OffsetTileStudy(at,false);
            OffsetTileStudy(at,true);
        }
    }
}
