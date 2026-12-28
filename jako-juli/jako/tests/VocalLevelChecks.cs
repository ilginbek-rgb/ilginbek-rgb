using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        // Compare an independent realization of the noise by its level
        // and lag-one correlation. Sample equality is not a timbre test.
        static double NoiseRms(short[] signal,out double correlation){
            int margin=Acoustics.Hop;
            double power=0,cross=0;
            for(int i=margin;i<signal.Length-margin;i++){
                double v=signal[i];
                power+=v*v;cross+=v*signal[i-1];
            }
            if(!(power>0))throw new Exception("Perdesiz kesit sessizleşti");
            correlation=cross/power;
            return Math.Sqrt(power/(signal.Length-2*margin));
        }

        static void VocalLevelChecks(){
            int cases=0;
            double maxDb=0,maxColour=0;
            foreach(double colour in new[]{-.76,0,.62,.84})
            foreach(double skill in new[]{.08,.54,.97})
            foreach(int amplitude in new[]{550,1800,4100}){
                var rng=new Random(30127+cases);
                var input=new short[41*Acoustics.Hop];
                double value=0;
                for(int i=0;i<input.Length;i++){
                    value=colour*value+Math.Sqrt(3*(1-colour*colour))*(2*rng.NextDouble()-1);
                    input[i]=(short)Math.Round(amplitude*value);
                }
                var code=Acoustics.Encode(input);
                if(code==null||Enumerable.Range(0,41).Count(i=>code[i*Acoustics.Stride]==0)<36)
                    throw new Exception("Perdesiz denetim kesitinde ölçüm eksik");
                var m=new Motif{Number=34,Attempts=cases,Skill=skill,Template=(byte[])code.Clone()};
                var wav=Acoustics.Render(m);
                var output=new short[(wav.Length-44)/2];
                Buffer.BlockCopy(wav,44,output,0,wav.Length-44);
                double a,b;
                double before=NoiseRms(input,out a),after=NoiseRms(output,out b);
                maxDb=Math.Max(maxDb,Math.Abs(20*Math.Log10(after/before)));
                maxColour=Math.Max(maxColour,Math.Abs(a-b));
                if(m.Attempts!=cases||m.Skill!=skill||!m.Template.SequenceEqual(code)||
                    output.Length!=(int)(41*(.4+.6*skill))*Acoustics.Hop)
                    throw new Exception("Gürültü üretimi belleği veya süreyi değiştirdi");
                cases++;
            }
            Check(cases==36&&maxDb<1.6,"36 gürültü örneğinde etkin seviye korunuyor · en büyük fark "+maxDb.ToString("F3")+" dB");
            Check(maxColour<.15,"Perdesiz kesitte komşu örnek ilişkisi korunuyor · en büyük fark "+maxColour.ToString("F3"));

            var phrase=PulseContour(15,.57,i=>i==5||i==6?0:74);
            int stride=Acoustics.Stride;
            phrase.Template[8*stride+1]=0;
            var dry=new short[9*Acoustics.Hop];
            var response=new VocalLevel(phrase,dry);
            for(int i=0;i<15;i++){
                if(i==8)continue;
                for(int p=i==0?0:response.End(i-1);p<response.End(i);p++)
                    response.Add(i,p,.42);
            }
            response.Finish();
            int original=(int)(14500*Math.Tanh(.42));
            int first=response.End(4),last=response.End(6);
            if(dry[(first+last)/2]>=original/2||dry[(first+last)/2]<=0)
                throw new Exception("Ölçülen perdesiz enerji yükü düzenlenmedi");
            for(int i=2;i<=6;i++){
                int p=response.End(i);
                if(Math.Abs(dry[p]-dry[p-1])>25)throw new Exception("Seviye değişimi örnek sınırında sıçradı");
            }
            Check(dry[180]==original&&dry[response.End(8)]==original&&
                dry.Skip(response.End(7)).Take(response.End(8)-response.End(7)).All(x=>x==0),
                "Perdesiz seviye düzeltmesi aralıklar arasında sürekli, sessizliğin öteki tarafına geçmiyor");

            // A weak source must not be amplified to the reference.
            var weak=new short[dry.Length];
            var quiet=new VocalLevel(phrase,weak);
            for(int i=0;i<15;i++)
                for(int p=i==0?0:quiet.End(i-1);p<quiet.End(i);p++)
                    quiet.Add(i,p,.01);
            quiet.Finish();
            Check(weak[first]==(short)(14500*Math.Tanh(.01))&&weak[response.End(7)]==0,
                "Ölçümden zayıf gürültü yükseltilmiyor ve sıfır enerjiye ses eklenmiyor");
        }
    }
}
