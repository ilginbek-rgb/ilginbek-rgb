using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Four equal areas on one square. Reuse a synthetic input buffer
        // and a fixed set of acquisition times across independent memories.
        // The last observation has only one new sample, so it cannot train.
        sealed class ColourTrials {
            readonly SpatialFrame[] frames;
            readonly SpatialFrame input;
            readonly EyeSurface square,wide;
            internal ColourTrials(DateTime at){
                frames=new[]{0,600,26000,26600,28000}.Select(ms=>{
                    DateTime stamp=at.AddMilliseconds(ms);
                    return new SpatialFrame(EyeSample(0),stamp){CameraAt=stamp,Evidence=new EyeEvidence()};
                }).ToArray();
                input=new SpatialFrame(EyeSample(0),at);
                for(int y=0;y<8;y++)for(int x=0;x<8;x++)
                    input.Source[(y+15)*SpatialFrame.W+15+x]=3;
                for(int y=0;y<4;y++)for(int x=0;x<24;x++)
                    input.Source[(y+15)*SpatialFrame.W+35+x]=4;
                var regions=EyeSurface.Split(input);square=regions[3];wide=regions[4];
            }
            internal EyeEvidence.Sample Read(int[] colours,int cast=0,bool shape=false,bool shifted=false){
                int width=shape?24:8;
                for(int y=0;y<(shape?4:8);y++)for(int x=0;x<width;x++){
                    int p=4*((y+15)*SpatialFrame.W+(shape?35:15)+x);
                    int k=3*(4*Math.Max(0,x-(shifted?1:0))/width);
                    for(int i=0;i<3;i++)input.Bgr[p+i]=(byte)Math.Max(0,Math.Min(255,colours[k+i]+cast*(i-1)));
                }
                return ReadSurface(shape?wide:square);
            }
            internal EyeEvidence.Sample ReadPixels(int[] pixels,int cast=0){
                for(int y=0;y<8;y++)for(int x=0;x<8;x++){
                    int p=4*((y+15)*SpatialFrame.W+15+x);
                    for(int i=0;i<3;i++)input.Bgr[p+i]=(byte)Math.Max(0,Math.Min(255,pixels[3*(8*y+x)+i]+cast*(i-1)));
                }
                return ReadSurface(square);
            }
            EyeEvidence.Sample ReadSurface(EyeSurface surface){
                double[] graded;FormOffsets offsets;
                var raw=surface.Features(input,out graded,out offsets);
                return new EyeEvidence.Sample{Values=raw,Graded=graded,Spread=offsets.Spread,
                    Contrast=offsets.Contrast,Offsets=offsets};
            }
            internal int Tentative {get;private set;}
            internal int PossibleBehind {get;private set;}
            internal int Test(EyeEvidence.Sample known,EyeEvidence.Sample query,bool graded){
                var memory=new FormMemory();
                for(int i=0;i<5;i++){
                    var frame=frames[i];var sample=i==4?query:known;
                    frame.Evidence.Forms.Clear();
                    frame.Evidence.Forms.Add(graded?sample:new EyeEvidence.Sample{Values=sample.Values});
                    memory.Observe(frame,100+(frame.At-frames[0].At).TotalSeconds);
                }
                var form=memory.Patterns.Single();
                if(form.Pattern.Visits!=2||graded!=(form.GradedPigment!=null))
                    throw new Exception("Test presentation increased familiarity");
                Tentative=memory.Shifted;
                PossibleBehind=memory.PossibleBehind;
                if(memory.Familiar+Tentative+PossibleBehind>1||!graded&&Tentative+PossibleBehind!=0)
                    throw new Exception("Repeated or unsupported identity");
                return memory.Familiar;
            }
        }

        static int[] SurfacePalette(Random rng){
            var palette=new int[12];
            for(int i=0;i<12;i+=3){
                int middle=rng.Next(36,220);
                int range=rng.Next(2)==0?20:95;
                for(int j=0;j<3;j++)
                    palette[i+j]=Math.Max(16,Math.Min(239,middle+rng.Next(-range,range+1)));
            }
            return palette;
        }
        static void GradedFormStudy(DateTime at,int seed,int count){
            var rng=new Random(seed);
            var trials=new ColourTrials(at);
            int[] prior=new int[10],now=new int[10],both=new int[10],tentative=new int[10];
            for(int run=0;run<count;run++){
                var a=SurfacePalette(rng);var b=SurfacePalette(rng);
                var train=trials.Read(a);
                var reverse=new int[12];var part=(int[])a.Clone();
                for(int i=0;i<4;i++)Array.Copy(a,3*i,reverse,9-3*i,3);
                Array.Copy(b,0,part,0,3);
                for(int i=0;i<10;i++){
                    var query=i<5?trials.Read(a,(run%2==0?1:-1)*(1<<i)):
                        i==5?trials.Read(b):i==6?trials.Read(part):i==7?trials.Read(reverse):i==8?trials.Read(a,0,true):trials.Read(a,shifted:true);
                    int x=trials.Test(train,query,false),y=trials.Test(train,query,true);
                    prior[i]+=x;now[i]+=y;both[i]+=x*y;tentative[i]+=trials.Tentative;
                }
            }
            string[] names={"1","2","4","8","16","replacement","quarter","reordered","shape","shift"};
            for(int i=0;i<10;i++)
                Console.WriteLine("    Palette {0} n {1} old {2} new {3} both {4} tentative {5}",names[i],count,prior[i],now[i],both[i],tentative[i]);
            Check(tentative[9]>0&&tentative[9]+now[9]==count&&tentative[5]+tentative[7]+tentative[8]==0,
                "Hareket olasılığı doğrudan tanımadan ayrı. Ters dizilim ve farklı dış hat ek eşleşme üretmiyor");
            Check(now[0]>=prior[0]&&now[2]>prior[2]&&now[7]<count/10&&prior[7]==count&&
                now[5]<=prior[5]&&now[6]<prior[6]&&now[8]==0&&prior[8]==0&&now[9]>count/2,
                "Hafif renk kaymasında görünüm daha sık tanınıyor. Renklerin dizilimi ters çevrildiğinde benzerlik düşüyor");
        }
    }
}
