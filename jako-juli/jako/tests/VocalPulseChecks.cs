using System;
using System.Linq;

namespace Tunek
{
    public static partial class Checks
    {
        static Motif PulseContour(int frames,double skill,Func<int,int> period){
            var m=new Motif{Number=76,Skill=skill,Attempts=3,
                Template=Enumerable.Repeat((byte)128,frames*Acoustics.Stride).ToArray()};
            for(int i=0;i<frames;i++){
                m.Template[i*Acoustics.Stride]=(byte)period(i);
                m.Template[i*Acoustics.Stride+1]=95;
            }
            return m;
        }

        static void VocalPulseChecks(){
            int cases=0;
            double worst=0;
            foreach(int count in new[]{11,19,32})
            foreach(double skill in new[]{0.0,.37,.82,1.0})
            foreach(bool descending in new[]{false,true}){
                var m=PulseContour(count,skill,i=>(i<count/2)==descending?47:97);
                m.PeriodResidual=Enumerable.Repeat((byte)85,count).ToArray();
                int n=(int)(count*(.40+.60*skill))*Acoustics.Hop;
                var pulse=new VocalPulse();
                double wanted=0,actual=0,previous=0;
                for(int f=0;f<count;f++){
                    int start=(f*n+count-1)/count,end=((f+1)*n+count-1)/count;
                    double step=(1.2+.65*(1-skill))/m.PeriodAt(f);
                    wanted+=step*(end-start);
                    pulse.Interval(m,f,start,end,n/count);
                    for(int i=start;i<end;i++){
                        double rate=pulse.Increment(i);
                        actual+=rate;
                        if(i==(start+end)/2&&Math.Abs(rate-step)>1e-12)
                            throw new Exception("Aralığın ölçülmüş orta perdesi değişti");
                        if(i>0){
                            double delta=rate-previous;
                            if(Math.Abs(delta)>.0005||(descending?delta:-delta)>1e-12)
                                throw new Exception("Perde köprüsünde sıçrama veya yön değişimi");
                        }
                        previous=rate;
                    }
                }
                worst=Math.Max(worst,Math.Abs(wanted-actual));cases++;
            }
            Check(cases==24&&worst<1e-8,"24 geçişte kesirli perde ve toplam titreşim korunuyor, iki yönde de geçiş sürekli");

            cases=0;
            foreach(int period in new[]{31,59,105,179})
            foreach(double skill in new[]{.04,.61,.98})
            foreach(byte fraction in new byte[]{43,176}){
                var m=PulseContour(12,skill,i=>period);
                m.PeriodResidual=Enumerable.Repeat(fraction,12).ToArray();
                var pulse=new VocalPulse();pulse.Interval(m,0,320,640,320);
                int first=(int)Math.Ceiling(m.PeriodAt(0)/(1.2+.65*(1-skill)))-1;
                double area=0,max=0;
                for(int i=0;i<=first+4;i++){
                    double v=pulse.Sample(320+i,0);
                    if(v<0||((i<first||i>first+3)&&v!=0))
                        throw new Exception("Darbe örnek aralığının dışına taşındı");
                    area+=v;max=Math.Max(max,v);
                }
                if(Math.Abs(area-.6*Math.Sqrt(m.PeriodAt(0)))>1e-10||max>area*.500001)
                    throw new Exception("Kesirli darbe kuvveti örnek sınırına bağlı");
                cases++;
            }
            Check(cases==24,"24 farklı darbe konumunda alan sabit, tek örneğe yüklenen pay en fazla yarı");

            var mixed=PulseContour(11,1,i=>i==1?0:48);
            var run=new VocalPulse();run.Interval(mixed,0,0,320,320);
            for(int i=0;i<320;i++)run.Sample(i,0);
            run.Interval(mixed,1,320,640,320);
            for(int i=320;i<640;i++)
                if(run.Increment(i)!=0||run.Sample(i,-.375)!=-.375)
                    throw new Exception("Perdesiz sesin içine darbe taşındı");
            mixed.Template[Acoustics.Stride]=96;
            mixed.Template[Acoustics.Stride+1]=0;
            run.Interval(mixed,0,0,320,320);
            Check(Math.Abs(run.Increment(319)-1.2/48)<1e-12,
                "Perdesiz kesit kendi gürültüsünü koruyor, sessiz kesitin yer tutucusu komşu perdeyi çekmiyor");

            var voice=PulseContour(30,.8,i=>i>=10&&i<20?120:60);
            var memory=(byte[])voice.Template.Clone();
            var wav=Acoustics.Render(voice);
            double energy=0,change=0,prior=0,slope=0;
            for(int j=44;j<wav.Length;j+=2){
                double value=BitConverter.ToInt16(wav,j);
                double d=value-prior;
                energy+=value*value;change+=(d-slope)*(d-slope);
                prior=value;slope=d;
            }
            double rms=Math.Sqrt(energy/((wav.Length-44)/2));
            Check(rms>3000&&rms<4000&&Math.Sqrt(change/energy)<.5&&
                voice.Attempts==3&&voice.Skill==.8&&memory.SequenceEqual(voice.Template)&&
                wav.SequenceEqual(Acoustics.Render(voice)),
                "Oktav geçişinde örnekler arası sertlik sınırlı, ses düzeyi ve bellek korunuyor");
        }
    }
}
