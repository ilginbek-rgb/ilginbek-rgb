using System;

namespace Tunek
{
    public static partial class Checks
    {
        static bool ContrastFit(double early,double late,double step=.22,bool freeze=false,bool duplicate=false){
            var motion=new FaceContrast();
            double[] pose={.08,.17,.22,.11,.26,.12,.19,.09};
            for(int i=0;i<pose.Length;i++){
                double x=freeze&&i>=6?pose[5]:pose[i];
                double r=(i<4?.17:.32)+x*(i<4?early:late);
                double at=2209032000.0+i*step;
                for(int copy=0;copy<(duplicate?5:1);copy++)
                    motion.Add(at,2209032000.0+3*step,x,r);
            }
            return motion.Shared;
        }

        static SpeakerBinding.Window ContrastClip(Bird b,Person p,double end,int id,double gain,int copies){
            var s=b.Attention.Speaker;
            var levels=GainLevels(12,id);var independent=GainLevels(12,id+577);
            At(b,end);b.PersonSeen=true;b.VisiblePerson=p;
            for(int k=0;k<levels.Length;k++){
                double mouth=.14+.25*levels[k];
                double control=.23+(gain==0?.063*(independent[k]-.5):gain*(mouth-.265));
                for(int i=0;i<copies;i++)s.ViewAt(end-3+k*.25,true,p,mouth,control);
            }
            return s.Capture(b,end,3,id%2==0,EdgeEnvelope(levels));
        }

        static bool ContrastTrend(double origin,double early,double late,bool alternate,bool linear){
            var motion=new FaceContrast();
            double[] x={.14,.20,.17,.26,.12,.19,.16,.22,.11,.14,.23,.17,.21,.10,.24,.15};
            for(int i=0;i<x.Length;i++){
                double t=i*.125;
                double lower=linear?.10+.10*t:x[i];
                double upper=.21+.20*(alternate&&i>=8?x[23-i]:x[i])+(i<8?early:late)*t;
                motion.Add(origin+t,origin+.94,lower,upper);
            }
            return motion.Shared;
        }
        // The narrow portion may come first. Use different reference offsets
        // in each half to separate a common slope from a common baseline.
        static void QuietContrastChecks(){
            int shared=0,local=0;
            foreach(double origin in new[]{.7,86400.4,2209032000.09})
            foreach(int weak in new[]{0,1})foreach(int sign in new[]{-1,1})
            foreach(string kind in new[]{"mouth","reference","offset","reverse","ratio","binary","spike",
                "frozen","short","tiny","local","drift","neither","few"}){
                var fit=new FaceContrast();
                var shape=new[]{-1.0,.64,-.25,1,-.70,.35,0};
                for(int h=0;h<2;h++)for(int j=0;j<shape.Length;j++){
                    bool low=h==weak;
                    double a=shape[j];
                    if(low&&kind=="binary")a=j%2==0?1:-1;
                    if(low&&kind=="spike")a=j==3?1:-.7+.05*a;
                    if(low&&kind=="frozen"&&j>2)a=shape[2];
                    if(low&&kind=="few"&&j>=5)continue;
                    double width=!low&&kind!="neither"?.060:kind=="reference"?.024:kind=="tiny"?.002:.0165;
                    double x=width*a,control=x*sign*(kind=="reference"?.18:.40);
                    if(low&&kind=="reverse")control*= -1;
                    if(low&&kind=="ratio")control*=.45;
                    if(low&&kind=="local")control=width*shape[(j+1)%shape.Length]*.4;
                    if(low&&kind=="drift")control+=.002*j;
                    if(kind=="offset")control+=(j%2==0?.0002:-.0002);
                    double t=origin+2*h+j*(low&&kind=="short"?.05:.25);
                    for(int copy=0;copy<3;copy++)fit.Add(t,origin+1.75,.2+x,.15+.04*h+control);
                }
                bool expect=kind=="mouth"||kind=="reference"||kind=="offset";
                if(fit.Shared!=expect)throw new Exception("Düşük yüz kontrastı "+kind+" / "+weak);
                if(expect)shared++;else local++;
            }
            Check(shared==36&&local==132,
                "36 değişken genlikli ortak yüz hareketi ayrılıyor, 132 yetersiz veya çelişkili dizi ortak sayılmıyor");
            QuietVoiceChecks();
        }

        static SpeakerBinding.Window QuietClip(Bird b,Person p,int end,int key,bool common){
            var random=new Random(key);var levels=new double[14];var s=b.Attention.Speaker;
            At(b,end);b.PersonSeen=true;b.VisiblePerson=p;
            for(int h=0;h<2;h++){
                bool low=h==key%2;
                var shape=new[]{-1.0,.64,-.25,1,-.70,.35,0};
                for(int i=6;i>0;i--){
                    int k=random.Next(i+1);
                    double swap=shape[i];shape[i]=shape[k];shape[k]=swap;
                }
                for(int j=0;j<7;j++){
                    int i=7*h+j;
                    double x=shape[j]*(low?.0165:.060);
                    levels[i]=.5+6*x;
                    double r=(key%4<2?1:-1)*.4*x;
                    if(!common&&low)r*= -1;
                    for(int copy=0;copy<=i%3;copy++)s.ViewAt(end-3.25+i*.25,true,p,.20+x,.19+r);
                }
            }
            return s.Capture(b,end,3.25,true,EdgeEnvelope(levels));
        }

        static void QuietVoiceChecks(){
            int skipped=0,kept=0,independent=0;
            for(int j=0;j<16;j++)foreach(bool common in new[]{true,false}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                var action=b.Action;var seed=b.Seed;var intent=b.Mind.Intention;
                for(int i=0;i<6;i++){
                    var clip=QuietClip(b,p,95+35*i,84321+701*j+73*i,common);
                    s.Receive(b,clip,SpeechAxis(0),true);
                    s.Receive(b,clip,SpeechAxis(1),true);
                }
                var original=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,320),SpeechAxis(0),true);
                if(common&&s.Flow[VoiceResult.CommonMotion]==6&&s.Flow[VoiceResult.Provisional]==0&&
                    p.Speaker.Encounters==0&&p.Speaker.Recalls==0)skipped++;
                if(!common&&p.Speaker.Encounters>=3&&p.Speaker.Recalls==1)kept++;
                if(s.Flow.Started==7&&Ended(s.Flow)==7&&s.Flow.Waiting==0&&original==p.Speaker.ProtectedMean&&
                    b.Action==action&&b.Seed==seed&&b.Mind.Intention==intent&&b.VocalMotif==0&&!b.PersonSeen&&b.VisiblePerson==null)
                    independent++;
            }
            Console.WriteLine("    Düşük kontrast · ortak {0} · bağımsız {1} · tek işlem {2}",skipped,kept,independent);
            Check(skipped==16&&kept==16,
                "Ortak hareket tek başına ses izi oluşturmuyor, bağımsız kesitlerden sonraki ses yüzü yeniden çağırabiliyor");
            Check(independent==32,"32 yapay geçmişte her ses tek kez işleniyor, kişi varlığı ve karar durumu korunuyor");
        }

        // A brief shift in the reference region can hide motion common
        // to the entire face. Audio synchrony keeps all original samples.
        static SpeakerBinding.Window ReferenceClip(Bird b,Person p,double end,int key,double gain,bool reverse=false,int width=1,bool pair=false){
            var s=b.Attention.Speaker;
            var levels=GainLevels(16,key);var separate=GainLevels(16,key+119);
            At(b,end);b.PersonSeen=true;b.VisiblePerson=p;
            int point=key%2==0?4:12;
            for(int i=0;i<levels.Length;i++){
                double x=.14+.25*levels[i];
                double y=gain==0?.055*(separate[i]-.5):gain*(x-.265)*(reverse&&i>8?-1:1);
                double r=.35+y;
                if(pair){
                    if(i==3+key%3)r+=.26;
                    if(i==11+key%4)r+=key%2==0?-.24:.27;
                }else if(i>=point&&i<point+width)r+=.22;
                for(int copy=0;copy<=key%3;copy++)s.ViewAt(end-4+i*.25,true,p,x,r);
            }
            return s.Capture(b,end,4,true,EdgeEnvelope(levels));
        }
        static void ReferencePeakChecks(){
            int runs=0;
            foreach(double origin in new[]{.1,86400.4,2209032000.09})
            foreach(string kind in new[]{"early","late","pair","same","touch","overlap","threshold","weak","strongest"}){
                double a=origin+1,b=origin+2,mid=origin+1.5;
                var peaks=new FaceContrast.Transients();
                if(kind=="strongest")peaks.Add(1,origin+.1,mid,1);
                peaks.Add(4,a,mid,kind=="early"?9:kind=="late"?.1:kind=="weak"?1:4);
                int gap=kind=="overlap"?1:kind=="touch"||kind=="strongest"?2:3;
                peaks.Add(4+gap,kind=="same"?mid:b,mid,kind=="late"?9:kind=="early"?.1:
                    kind=="threshold"||kind=="strongest"?4:kind=="weak"?7.5:5);
                peaks.Select(kind=="strongest"?9:10);
                int count=kind=="pair"?2:kind=="early"||kind=="late"?1:0;
                if(peaks.Count!=count||count>0&&peaks.First!=(kind=="late"?b:a)||
                   count==1&&!double.IsNaN(peaks.Second)||count==2&&peaks.Second!=b)
                    throw new Exception("Üst yüz geçişi "+kind);
                runs++;
            }
            Check(runs==27,"İki sıçrama için ayrı zaman dilimleri, örtüşmeyen komşu kareler ve her ikisinde de yeterli değişim gerekiyor");
        }
        static void ReferenceStepChecks(){
            int trials=0;
            foreach(double origin in new[]{.1,2209032000.09})
            foreach(int sign in new[]{-1,1})
            foreach(string kind in new[]{"common","flat","few","short","one","different","local"}){
                var pieces=new FaceContrast[3];
                var shape=new[]{-.8,.6,-.2,1.0,-.7,.35,0};
                for(int h=0;h<2;h++)for(int i=0;i<shape.Length;i++){
                    if(h==1&&kind=="few"&&i==6)continue;
                    int piece=h==0?(i<4?0:1):(i<3?1:2);
                    bool shifted=piece==1;
                    double x=kind=="flat"?0:shape[i]*.05;
                    if(h==1&&kind=="one")x=i==2?.09:.001*shape[i];
                    double y=sign*x*(kind=="different"&&h==1?-.32:.32);
                    if(kind=="local"&&shifted)y*= -1;
                    double at=origin+.8*h+i*(kind=="short"?.05:.10);
                    for(int copy=0;copy<3;copy++)pieces[piece].Add(at,origin+.7,.20+x+(shifted?.12:0),.30+y+(shifted?.21:0));
                }
                if(FaceContrast.SharedAcrossStep(pieces[0],pieces[1],pieces[2])!=(kind=="common"))
                    throw new Exception("Yüz bölgesinde kısa kayma "+kind);
                trials++;
            }
            Check(trials==28,"Kısa üst yüz kaymasının sınırlarındaki sıçramalar kanıt oluşturmuyor, ara kareler de uyumlu olmalı");
        }
        static void ReferenceBindingChecks(int width,bool pair=false){
            int common=0,local=0,intact=0,excluded=0;
            foreach(double gain in new[]{.22,-.22,.0})foreach(bool reverse in new[]{false,true}){
                if(gain==0&&reverse)continue;
                for(int q=0;q<16;q++){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                    var intent=b.Mind.Intention;
                    for(int j=0;j<6;j++){
                        var w=ReferenceClip(b,p,100+40*j,210432+q*911+j,gain,reverse,width,pair);
                        s.Receive(b,w,SpeechAxis(0),true);s.Receive(b,w,SpeechAxis(1),true);
                    }
                    var mean=p.Speaker.ProtectedMean;
                    s.Receive(b,SpeechWindow(b,null,350),SpeechAxis(0),true);
                    if(gain!=0&&!reverse){
                        int veto=(int)s.Flow[VoiceResult.CommonMotion];
                        excluded+=veto;
                        // Three eligible intervals are needed to bind a new voice.
                        bool withheld=width==1?veto==6&&s.Flow[VoiceResult.Provisional]==0:veto>=4;
                        if(withheld&&p.Speaker.Encounters==0&&p.Speaker.Recalls==0)common++;
                    }else if(p.Speaker.Encounters>=3&&p.Speaker.Recalls==1&&
                             b.Attention.Recall.Anticipation(350)>.12)local++;
                    if(s.Flow.Started==7&&Ended(s.Flow)==7&&s.Flow.Waiting==0&&p.Speaker.ProtectedMean==mean&&
                        b.Seed==77&&b.Action==Act.Bakiniyor&&b.Mind.Intention==intent&&b.VocalMotif==0&&
                        !b.PersonSeen&&b.VisiblePerson==null)intact++;
                }
            }
            Console.WriteLine("    Üst yüz geçişi · kare {0}, ortak {1}, bağımsız {2}, tek işlem {3}, elenen {4}",pair?"1+1":width.ToString(),common,local,intact,excluded);
            if(pair){
                Check(excluded==192&&common==32&&local==48,"Ayrı iki üst yüz sıçraması ortak hareketi gizlemiyor, bağımsız ve yön değiştiren kesitlerden ses tanınıyor");
                Check(intact==80,"Çift sıçramalı 80 geçmişte her ses tek kez işleniyor, görünürlük ve kararlar değişmiyor");
            }else if(width==1){
                Check(excluded==192&&common==32&&local==48,"Tek karelik üst yüz değişimi ortak hareketi gizlemiyor, bağımsız ve ters işaretli kesitlerde ses belleği korunuyor");
                Check(intact==80,"80 yapay geçmişte ses başına tek sonuç var, hatırlama kişiyi görünür kılmıyor veya karar yazmıyor");
            }else{
                Check(common==32&&local==48,"İki karelik üst yüz kayması altında ortak hareket sesle yüzü bağlamıyor, bağımsız hareket korunuyor");
                Check(intact==80,"Kısa kaymada tekrarlar ek oy vermiyor, kişi görünürlüğüne ve kararlara dokunulmuyor");
            }
        }
        static void SustainedReferenceChecks(){
            int trials=0,ambiguous=0;
            foreach(double origin in new[]{.16,2209032000.09})
            foreach(double gain in new[]{-.23,.23})
            foreach(string kind in new[]{"common","few","short","flat","opposite","ratio","spike","repeat"}){
                var before=new FaceContrast();var after=new FaceContrast();
                var shift=new FaceContrast.ShiftInterval();
                double centre=origin+3;
                for(int i=0;i<25;i++){
                    double x=.26+.14*Math.Cos(i*1.35);
                    double t=origin+i*.25;
                    if(i<11)before.Add(t,centre,x,.35+gain*(x-.26));
                    else if(i>13)after.Add(t,centre,x,.35+gain*(x-.26));
                    else{
                        if(i==13&&kind=="few")continue;
                        double level=(i-12)*.032;
                        if(kind=="spike")level=i==12?.046:.0002*(i-12);
                        if(kind=="short")t=centre+(i-12)*.15;
                        if(kind=="repeat"&&i==13)level=0;
                        double r=gain*level;
                        if(kind=="flat")r=0;
                        if(kind=="opposite")r*=-1;
                        if(kind=="ratio")r*=.70;
                        for(int copy=0;copy<3;copy++)shift.Add(t,centre,.26+level,.55+r);
                    }
                }
                bool flag=shift.Shared(before,after,false);
                if(flag!=(kind=="common"))throw new Exception("Sürekli yüz kayması "+kind);
                if(kind!="common"&&shift.Shared(before,after,true))ambiguous++;
                trials++;
            }
            Console.WriteLine("    Yüz kayması · {0} karşılaştırma, yalnız kısa aralık ölçütünü geçen {1} belirsiz örnek",trials,ambiguous);
            Check(trials==32,"Uzun kaymada aradaki hareket iki yandaki değişimle uyuşmalı, tek sıçrama ve yinelenen kareler yetmiyor");
            int excluded=0,local=0,intact=0,protectedCount=0;
            foreach(double gain in new[]{.22,-.22})foreach(bool independent in new[]{false,true}){
                for(int q=0;q<16;q++){
                    var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;var intent=b.Mind.Intention;
                    for(int j=0;j<6;j++){
                        int point=4+(j%3)*5,width=3+(j%2);
                        int key=35123+q*71+j;
                        var levels=GainLevels(20,key);var outside=GainLevels(20,key+109);
                        double end=100+40*j;
                        At(b,end);b.PersonSeen=true;b.VisiblePerson=p;
                        for(int i=0;i<levels.Length;i++){
                            bool inside=i>=point&&i<point+width;
                            if(inside)levels[i]=.25+.5*(i-point)/(width-1);
                            double x=.14+.25*levels[i];
                            double y=independent?.062*(outside[i]-.5):gain*(x-.265);
                            double r=.41+y+(inside?(q%2==0?.23:-.23):0);
                            for(int copy=0;copy<=key%3;copy++)s.ViewAt(end-5+i*.25,true,p,x,r);
                        }
                        var w=s.Capture(b,end,5,true,EdgeEnvelope(levels));
                        s.Receive(b,w,SpeechAxis(0),true);s.Receive(b,w,SpeechAxis(1),true);
                    }
                    var mean=p.Speaker.ProtectedMean;
                    s.Receive(b,SpeechWindow(b,null,350),SpeechAxis(0),true);
                    if(independent){
                        if(p.Speaker.Encounters>=3&&p.Speaker.Recalls==1&&b.Attention.Recall.Anticipation(350)>.12)local++;
                    }else{
                        excluded+=(int)s.Flow[VoiceResult.CommonMotion];
                        if(p.Speaker.Encounters==0&&p.Speaker.Recalls==0)protectedCount++;
                    }
                    if(s.Flow.Started==7&&Ended(s.Flow)==7&&s.Flow.Waiting==0&&p.Speaker.ProtectedMean==mean&&
                            b.Seed==77&&b.Action==Act.Bakiniyor&&b.Mind.Intention==intent&&b.VocalMotif==0&&
                            !b.PersonSeen&&b.VisiblePerson==null)intact++;
                }
            }
            Console.WriteLine("    Uzun üst yüz kayması · elenen {0}, bağımsız {1}, tek işlem {2}",excluded,local,intact);
            Check(protectedCount==32&&local==32,"Kaymanın yeri ve yönü değişince ortak hareket yanlış bir ses bağı kurmuyor, bağımsız hareket geri çağırmaya izin veriyor");
            Check(intact==64,"64 geçmişte her ses tek kez işleniyor, hatırlama görünürlüğü ve kararı değiştirmiyor");
        }
        static void ReferenceFlashChecks(){
            SustainedReferenceChecks();
            int trials=0;
            foreach(double origin in new[]{.1,86400.4,2209032000.09})
            foreach(int sign in new[]{-1,1})
            foreach(string kind in new[]{"common","few","short","one","weak","different"}){
                var motion=new FaceContrast();
                var shape=new[]{-.8,.6,-.2,1.0,-.7,.35,0};
                for(int h=0;h<2;h++)for(int i=0;i<shape.Length;i++){
                    if(h==1&&kind=="few"&&i>=5)continue;
                    double x=shape[i]*.05;
                    if(h==1&&kind=="one")x=i==2?.09:.001*shape[i];
                    double y=sign*x*(kind=="weak"?.025:.32);
                    if(kind=="different"&&h==1)y*= -1;
                    double at=origin+2*h+i*(kind=="short"?.05:.2);
                    for(int copy=0;copy<3;copy++)motion.Add(at,origin+1.5,.20+x,.30+y);
                }
                if(motion.SharedAfterTransient!=(kind=="common"))throw new Exception("Tek kare sonrası yüz denetimi "+kind);
                trials++;
            }
            Check(trials==36,"Üst yüz ölçümünden tek kare ayrılınca iki bölümde de süre, değişim ve bağımsız örnekler gerekiyor");
            ReferenceStepChecks();
            ReferenceBindingChecks(1);
            ReferenceBindingChecks(2);
            ReferencePeakChecks();
            ReferenceBindingChecks(1,true);
            foreach(bool pair in new[]{false,true})ReferenceReviewChecks(pair);
        }
        static void ReferenceReviewChecks(bool pair){
            int protectedTrials=0;
            for(int k=0;k<16;k++){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var mean=p.Speaker.ProtectedMean;
                double last=p.Speaker.Last;
                ConfirmedShape(b,p,200.5);
                var w=ReferenceClip(b,p,204.75,210432+k,k%2==0?.22:-.22,pair:pair);
                s.Receive(b,w,SpeechAxis(1),true);
                bool safe=w==null&&s.Flow[VoiceResult.CommonMotion]==1&&p.Speaker.Checks==0&&s.Flow.Conflicting==0;
                var review=ContrastClip(b,p,208,46179+k,0,2);
                s.Receive(b,review,SpeechAxis(0),true);
                if(safe&&p.Speaker.Checks==1&&s.Flow.Compatible==1&&s.Flow.Waiting==0&&
                   p.Speaker.ProtectedMean==mean&&p.Speaker.Last==last&&s.Flow.Started==Ended(s.Flow))protectedTrials++;
            }
            Check(protectedTrials==16,pair?
                "İki sıçrama arasında kalan ortak hareket önceki bağı yanlışlamıyor, sonraki bağımsız konuşma bağı sınayabiliyor":
                "Tek karelik bozulmanın gizlediği ortak hareket önceki ses ve yüz bağını yanlışlamıyor, sonraki bağımsız görüş sınayabiliyor");
        }
        static void FaceContrastChecks(){
            ReferenceFlashChecks();
            QuietContrastChecks();
            foreach(double origin in new[]{0,28.125,2209032000.0})foreach(double slope in new[]{-.044,.044}){
                if(!ContrastTrend(origin,slope,slope,false,false)||ContrastTrend(origin,slope,-slope,false,false)||
                    ContrastTrend(origin,slope,slope,true,false)||ContrastTrend(origin,slope,slope,false,true))
                    throw new Exception("Parlaklık eğilimi, süre veya ayrı hareket karıştı");
            }
            Check(true,"İki bölümde genel değişim ve ortak hareket ayrı sınanıyor, tek yönlü sürüklenme yeni kanıt vermiyor");
            Check(ContrastFit(.24,.24)&&ContrastFit(-.24,-.24)&&ContrastFit(.18,.18,duplicate:true),
                "İki bölgedeki değişim farklı büyüklüklerde ve ters yönde de birbirini öngörebiliyor");
            Check(!ContrastFit(.32,-.32)&&!ContrastFit(.42,.14)&&!ContrastFit(.30,0),
                "Yön veya oran değişince tek bölüm diğerinin yerine geçmiyor");
            Check(!ContrastFit(.25,.25,.08)&&!ContrastFit(.03,.03)&&
                !ContrastFit(.25,.25,freeze:true,duplicate:true),
                "Kısa, ölçülemeyecek kadar küçük veya donmuş değişimler ortak hareket kanıtı eklemiyor");
            int ambiguous=0,clear=0,stable=0;
            for(int j=0;j<24;j++)foreach(double gain in new[]{.25,-.25,0}){
                var b=Fresh();var p=SpeakerOwner(b);var s=b.Attention.Speaker;
                for(int k=0;k<6;k++){
                    var w=ContrastClip(b,p,95+35*k,47153+173*j+k,gain,1+k%3);
                    s.Receive(b,w,SpeechAxis(0),true);s.Receive(b,w,SpeechAxis(1),true);
                }
                var original=p.Speaker.ProtectedMean;
                s.Receive(b,SpeechWindow(b,null,320),SpeechAxis(0),true);
                if(gain!=0&&s.Flow[VoiceResult.CommonMotion]==6&&s.Flow[VoiceResult.Provisional]==0&&
                    p.Speaker.Encounters==0&&p.Speaker.Recalls==0)ambiguous++;
                if(gain==0&&p.Speaker.Encounters>=3&&p.Speaker.Recalls==1&&
                    b.Attention.Recall.Anticipation(320)>.12)clear++;
                if(s.Flow.Started==7&&Ended(s.Flow)==7&&s.Flow.Waiting==0&&original==p.Speaker.ProtectedMean&&
                    b.Seed==77&&b.Action==Act.Bakiniyor&&b.VocalMotif==0&&!b.PersonSeen&&b.VisiblePerson==null)stable++;
            }
            Check(ambiguous>=46,"Aynı yüz hareketinin altı ayrı sesle çakışması konuşmacı şablonu üretmiyor · "+ambiguous+"/48");
            Check(clear==24,"Bağımsız üst yüz hareketinde sesten yüzü yeniden çağırma korunuyor");
            Check(stable==72,"72 oturumda her kesit tek kez sonuçlanıyor, eylem ve kişi varlığı değişmiyor");

            int saved=0,recovered=0,protectedMean=0;
            for(int k=0;k<24;k++){
                Person p;var b=PreparedRecall(0,out p);var s=b.Attention.Speaker;
                var original=p.Speaker.ProtectedMean;
                double last=p.Speaker.Last;
                ConfirmedShape(b,p,200.5);
                var unclear=ContrastClip(b,p,204,70081+k,.31,3);
                s.Receive(b,unclear,SpeechAxis(1),true);
                if(unclear==null&&s.Flow[VoiceResult.CommonMotion]==1&&p.Speaker.Checks==0&&s.Flow.Conflicting==0)saved++;
                var fresh=ContrastClip(b,p,207.25,46179+k,0,2);
                s.Receive(b,fresh,SpeechAxis(0),true);
                if(p.Speaker.Checks==1&&s.Flow.Compatible==1&&s.Flow.Waiting==0&&s.Flow.Started==Ended(s.Flow))recovered++;
                var later=ContrastClip(b,p,250,64891+k,-.24,2);
                s.Receive(b,later,SpeechAxis(0,.08),true);
                if(later==null&&original==p.Speaker.ProtectedMean&&last==p.Speaker.Last&&p.Speaker.Encounters==3)
                    protectedMean++;
            }
            Check(saved==24,"Yüzün iki bölgesi aynı hareketi taşıyınca yabancı ses hatırlama hatası sayılmıyor");
            Check(recovered>=22,"Bekleyen ses ve yüz bağlantısı sonraki bağımsız konuşmayla sınanabiliyor · "+recovered+"/24");
            Check(protectedMean==24,"Ortak hareket olgun ses izinin ağırlığını ve öğrenme zamanını değiştirmiyor");
        }
    }
}
