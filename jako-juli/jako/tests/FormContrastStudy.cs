using System;
using System.Collections.Generic;

namespace Tunek
{
    public static partial class Checks
    {
        // Enumerate every four by four pattern with equal colour areas.
        // The key describes the first and second moments of the red cells.
        // Blue is their complement. No model response enters the key.
        static long ContrastKey(int bits){
            int n=0,x=0,y=0,xx=0,xy=0,yy=0;
            for(int j=0;j<16;j++)if((bits&(1<<j))!=0){
                int a=j%4,b=j/4;
                x+=a;y+=b;xx+=a*a;xy+=a*b;yy+=b*b;n++;
            }
            return n==8?x+32L*(y+32L*(xx+128L*(xy+128L*yy))):-1;
        }
        static int[] ContrastPattern(int bits){
            var pixels=new int[192];
            for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                int cell=4*(y/2)+x/2;
                pixels[(y*8+x)*3+2*((bits>>cell)&1)]=255;
            }
            return pixels;
        }
        static void ContrastCatalogue(ColourTrials trials){
            var groups=new Dictionary<long,List<int>>();
            int total=0,pairs=0,matched=0,possible=0,old=0,later=0,oldMaybe=0,laterMaybe=0;
            for(int bits=0;bits<65536;bits++){
                long key=ContrastKey(bits);
                if(key<0)continue;
                int[] pixels=ContrastPattern(bits);
                var a=trials.ReadPixels(pixels);var previous=WithoutContrast(a);
                List<int> group;
                if(!groups.TryGetValue(key,out group))groups[key]=group=new List<int>();
                foreach(int other in group){
                    var b=trials.ReadPixels(ContrastPattern(other));
                    if(trials.Test(previous,WithoutContrast(b),true)!=1)
                        throw new Exception("Moments changed inside a group");
                    matched+=trials.Test(a,b,true);possible+=trials.Tentative;pairs++;
                }
                group.Add(bits);total++;
                for(int d=0;d<4;d++){
                    var b=trials.ReadPixels(MoveTiles(pixels,d,false));
                    old+=trials.Test(previous,WithoutContrast(b),true);oldMaybe+=trials.Tentative;
                    later+=trials.Test(a,b,true);laterMaybe+=trials.Tentative;
                }
            }
            Console.WriteLine("    Contrast catalogue {0} groups {1} pairs {2} matched {3} possible {4} translated direct {5}/{6} possible {7}/{8}",
                total,groups.Count,pairs,matched,possible,old,later,oldMaybe,laterMaybe);
            Check(total==12870&&groups.Count==8663&&pairs==7263&&matched==2276&&
                possible==0&&later==old&&laterMaybe==oldMaybe,"Eşit renk ve konum ölçüleri veren desenlerden bazıları yerel karşıtlıklarıyla ayrılabiliyor");
        }

        static void ContrastMonochrome(ColourTrials trials){
            var rng=new Random(369415);
            int before=0,after=0,lost=0;
            const int count=4096;
            for(int i=0;i<count;i++){
                var pixels=new int[192];
                for(int j=0;j<pixels.Length;j+=3)
                    pixels[j]=pixels[j+1]=pixels[j+2]=255*rng.Next(2);
                var a=trials.ReadPixels(pixels);
                var b=trials.ReadPixels(MoveTiles(pixels,i%4,false));
                int old=trials.Test(WithoutContrast(a),WithoutContrast(b),true);
                int direct=trials.Test(a,b,true);
                before+=old;after+=direct;
                if(old>direct)lost++;
            }
            Console.WriteLine("    Contrast grey {0} before {1} after {2} lost {3}",count,before,after,lost);
            Check(before==after&&lost==0,"Üç renk kanalının ortak değişimi siyah beyaz kaymalarda üç kez sayılmıyor");
        }

        static void ContrastPalettes(ColourTrials trials){
            var rng=new Random(731983);
            const int count=4096;
            int[] prior=new int[5],now=new int[5],tentative=new int[5];
            for(int i=0;i<count;i++){
                var colours=SurfacePalette(rng);
                var pixels=BalancedTiles(colours,3,false);
                var other=BalancedTiles(colours,3,true);
                var a=trials.ReadPixels(pixels);
                int d=i%4,cast=rng.Next(2)==0?4:-4;
                var moved=MoveTiles(pixels,d,false);
                var queries=new[]{trials.ReadPixels(other),trials.ReadPixels(pixels,cast),
                    trials.ReadPixels(moved),trials.ReadPixels(moved,cast),trials.ReadPixels(MoveTiles(other,d,false))};
                for(int j=0;j<queries.Length;j++){
                    var b=queries[j];
                    prior[j]+=trials.Test(WithoutContrast(a),WithoutContrast(b),true);
                    now[j]+=trials.Test(a,b,true);tentative[j]+=trials.Tentative;
                }
            }
            Console.WriteLine("    Contrast pairs {0} prior {1} now {2} tentative {3}",
                count,string.Join(",",prior),string.Join(",",now),string.Join(",",tentative));
            Check(prior[0]==count&&now[0]>0&&now[0]<now[4]&&now[4]<prior[4]&&
                now[1]==prior[1]&&now[2]==count&&now[3]==prior[3],
                "Köşelerle merkez birlikte renk değiştirdiğinde daha az eşleşme oluyor. Aynı desendeki küçük ışık ve konum değişimleri korunuyor");
        }
    }
}
