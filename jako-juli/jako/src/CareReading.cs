using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;

namespace Tunek
{
    // Short-lived, display-only text. Acquisition time, not the decoder
    // callback, determines whether a sound can still be shown.
    internal sealed class CareSignals
    {
        internal double Opened=Double.PositiveInfinity;
        DateTime lastSound=DateTime.MinValue;
        DateTime lastLevel=DateTime.MinValue;
        double rms;
        double lastEnd=Double.NegativeInfinity;
        string words;
        internal void Clear(){
            lastSound=lastLevel=DateTime.MinValue;lastEnd=Double.NegativeInfinity;rms=0;
            words=null;Opened=Double.PositiveInfinity;
        }
        internal void Begin(double now){Clear();Opened=now;}
        internal void Sound(DateTime utc,bool listening,bool active,double level=-1){
            if(!listening){lastSound=lastLevel=DateTime.MinValue;rms=0;return;}
            if(active)lastSound=utc;
            if(level>=0){lastLevel=utc;rms=level;}
        }
        internal double Level(DateTime utc){
            if(!CareReading.Recent(utc,lastLevel,.45))return -1;
            // A 72 dB display range, relative to the 16-bit input's full scale.
            return Life.Unit(1+20*Math.Log10(Math.Max(1,rms)/32768.0)/72);
        }
        internal bool Active(DateTime utc){return CareReading.Recent(utc,lastSound,.45);}
        internal void Decode(double end,double now,IList<string> tokens,bool pattern){
            if(!(end>=Opened&&end>lastEnd&&now>=end&&now-end<8))return;
            lastEnd=end;
            words=tokens.Count>0?"“"+String.Join(" ",tokens)+"”":pattern?"Sözcük ayrışmadı":null;
        }
        internal string Last(double now){
            if(now<lastEnd||now-lastEnd>=8)words=null;
            return words==null?"":words+" · "+(int)(now-lastEnd)+" sn önce";
        }
    }

    // No reference to Bird, an image, an audio buffer or a mutable learning
    // structure crosses from the live model into the presentation layer.
    internal sealed class CareReading
    {
        internal string Forms,StressChange,FootContact,FootDetail,ObjectDetail,BillDetail,BodyForecast="";
        internal string FaceLearning="",VoiceLearning="",CallLearning="";
        internal string Name,Details,Clock,Action,Attention,Camera,Objects,Screen,Audio,Caption,Mood,Condition,Warning;
        internal bool Live,Low;
        internal double SoundLevel;
        internal double[] Levels;
        internal string[] Dishes,Portions;
        internal bool[] Can;
        static readonly CultureInfo Tr=CultureInfo.GetCultureInfo("tr-TR");
        static readonly string[] Actions={"Etrafa bakınıyor","Yürüyor","Uçuyor","Tırmanıyor","Yiyor","Su içiyor","Dinleniyor",
            "Uyuyor","Tüylerini düzeltiyor","Oynuyor","Sesleniyor","İzliyor","Yaşamı sona erdi"};
        static readonly string[] Foods={"Pelet","Sebze","Meyve","Ceviz"};
        // The room detector uses the 80 COCO class indices. Class zero
        // (people) is handled independently by the face observation stream.
        static readonly string[] Classes=("kişi|bisiklet|otomobil|motosiklet|uçak|otobüs|tren|kamyon|tekne|trafik ışığı|yangın musluğu|dur levhası|parkmetre|bank|kuş|kedi|köpek|at|koyun|inek|fil|ayı|zebra|zürafa|sırt çantası|şemsiye|el çantası|kravat|valiz|frizbi|kayak|snowboard|top|uçurtma|beyzbol sopası|beyzbol eldiveni|kaykay|sörf tahtası|tenis raketi|şişe|kadeh|bardak|çatal|bıçak|kaşık|kâse|muz|elma|sandviç|portakal|brokoli|havuç|sosisli sandviç|pizza|çörek|pasta|sandalye|kanepe|saksı bitkisi|yatak|yemek masası|tuvalet|televizyon|dizüstü bilgisayar|fare|kumanda|klavye|telefon|mikrodalga|fırın|ekmek kızartıcı|lavabo|buzdolabı|kitap|saat|vazo|makas|oyuncak ayı|saç kurutma makinesi|diş fırçası").Split('|');
        internal static string ClassName(int index){return index>=0&&index<Classes.Length?Classes[index]:"belirsiz nesne";}
        internal static bool Recent(DateTime now,DateTime at,double ttl){
            return at!=DateTime.MinValue&&now>=at&&(now-at).TotalSeconds<=ttl;
        }
        internal static string Amount(double value,string unit){
            if(value>0&&value<.05)return "<0,1 "+unit;
            return value.ToString("0.#",Tr)+" "+unit;
        }
        static string Age(double now,double when){
            if(when<0||when>now)return "Zaman bilinmiyor";
            double elapsed=now-when;
            if(elapsed<60)return "Az önce";
            if(elapsed<3600)return (int)(elapsed/60)+" dk önce";
            return (int)(elapsed/3600)+" sa "+(int)(elapsed%3600/60)+" dk önce";
        }
        static string ContactLine(BillSense bill){
            var c=bill.Contact.Value;
            string line=c.Bed==BillParts.None?"":"\nGaga pelet tabakasıyla kesişiyor. Tabaka tek parça sayılmıyor.";
            if(c.FixedPieces+c.FlexiblePieces==0)return line;
            line+=string.Format(Tr,"\nGagayla kesişen taneler · Sabit bölüm {0} · Esneyen bölüm {1} · İkisiyle de {2}",
                c.FixedPieces,c.FlexiblePieces,c.SharedPieces);
            if(bill.SampleSpan>0&&bill.CommonPieces.HasValue)
                line+=string.Format(Tr,"\nSon {0:0} ms boyunca her örnekte görülen ortak tane sayısı {1}.",
                    1000*bill.SampleSpan.Value,bill.CommonPieces.Value);
            return line+" Kesişme kavramayı kanıtlamaz.";
        }
        internal static CareReading Read(Bird b,DateTime utc,CareSignals signals,bool fresh,bool listen,
            DateTime faceStamp,int faces,bool watch,bool covered,DateTime screenStamp,int visible){
            var r=new CareReading();
            double t=b.ObservationTime;
            int years=(int)(b.AgeDays/365.25),days=(int)(b.AgeDays-365.25*years);
            bool asleep=b.Action==Act.Uyuyor;
            r.Name=b.Name;r.Live=fresh;r.Clock=utc.ToLocalTime().ToString("HH:mm:ss");
            r.Details=years+" yaş"+(days>0?" "+days+" gün":"")+"   ·   "+b.Stage+"   ·   "+Amount(b.Mass,"g");
            r.Action=b.Action==Act.Yiyor?Foods[(int)b.Meal]+" yiyor":Actions[(int)b.Action];
            var bill=b.Attention.Bill;
            if(fresh&&!b.Paused&&b.Vitals.Alive&&bill.Current(t)){
                r.BillDetail=bill.LastCrossing.HasValue?string.Format(Tr,
                    "Üst gaga ucu · Kendi yem yüzeyiyle son kesişme {0:0.00} sn önce\nİki ölçüm arası {1:0.0} ms. Kesişme, yutma kanıtı değildir.",
                    t-bill.LastCrossing.Value,1000*bill.LastInterval.Value):
                    "Üst gaga ucu · Bu ölçüm dizisinde kendi yem yüzeyiyle kesişme saptanmadı.";
                if(bill.PatchNow.HasValue){
                    r.BillDetail+=bill.PatchNow.Value?"\nSon örnekte gaga yüzeyi yemle kesişiyor.":
                        bill.LastPatch.HasValue?string.Format(Tr,"\nGaga yüzeyinde son kesişme {0:0.00} sn önce.",t-bill.LastPatch.Value):
                        "\nÖrneklenen gaga yüzeyinde henüz kesişme görülmedi.";
                    if(bill.PatchStartBy.HasValue)r.BillDetail+=string.Format(Tr,
                        " Son dizinin başlangıcı {0:0}–{1:0} ms önceki iki örnek arasında.",
                        1000*(t-bill.PatchStartBy.Value),1000*(t-bill.PatchStartAfter.Value));
                    if(bill.PeakClearance.HasValue)r.BillDetail+=string.Format(Tr,
                        "\nGaga yüzeyini yemden yukarı doğru ayırma mesafesi (son dizide en yüksek) · %{0:0.0} kap çapı.",
                        100*bill.PeakClearance.Value/(2*PerchFurniture.RimRadius));
                }
                r.BillDetail+=BillLines(bill);
                if(bill.TransferAt.HasValue){
                    r.BillDetail+=string.Format(Tr,"\nKursağa son aktarım {0:0.00} sn önce.",t-bill.TransferAt.Value);
                    r.BillDetail+=bill.TransferLag.HasValue?string.Format(Tr,
                        " Gaga ucunda aktarımdan {0:0} ms önce kesişme ölçüldü.",1000*bill.TransferLag.Value):
                        " O saniyede gaga ucunda kesişme doğrulanamadı.";
                    if(bill.PatchNow.HasValue)r.BillDetail+=bill.PatchLag.HasValue?string.Format(Tr,
                        " Gaga yüzeyinde {0:0} ms önce kesişme görüldü.",1000*bill.PatchLag.Value):
                        " O saniyede gaga yüzeyinde kesişme doğrulanamadı.";
                }
            }
            var soles=b.Attention.Soles;
            bool measured=fresh&&!b.Paused&&b.Vitals.Alive&&soles.Current(t);
            bool geometry=!measured&&fresh&&!b.Paused&&b.Vitals.Alive&&b.Attention.PadTouch.UnweighedAt(t).HasValue;
            r.FootContact=measured
                ?"Yük taşıyan parmaklar  ·  Soldaki ayakta "+soles.BearingDigits(0)+"/4  ·  Sağdaki ayakta "+soles.BearingDigits(1)+"/4"
                :geometry?"Ayak geometrisi ölçüldü · Yük bilinmiyor":"Ayak teması ölçülmedi";
            r.FootDetail=geometry?"Her parmakta üç bölgenin dal yüzeyine göre konumu ölçülüyor.":
                "Ekrandaki iki ayakta, dal üzerinde basınç algılanan parmak sayısı. Modelin anlık tahminidir.";
            if(fresh&&!b.Paused&&b.Vitals.Alive){
                r.FootDetail+=NeckLine(b.Attention.Neck,t);
                for(int i=0;i<2;i++)r.FootDetail+=HockLine(b.Attention.Hocks[i],t,i);
                r.FootDetail+=ReturnLine(b.Attention.ReturningLoad,t);
                r.FootDetail+=PadOnsetLine(b.Attention.PadTouch,t);
                var correction=b.Room.RecentRailShift(t);
                if(correction.HasValue){
                    r.FootDetail+=RailShiftLine(correction.Value,t);
                    var comparison=soles.Continuity.Across(correction.Value);
                    if(comparison.HasValue)r.FootDetail+=GripComparisonLine(comparison.Value);
                    else r.FootDetail+=" Düzeltmenin iki yanında ayak teması henüz doğrulanamadı.";
                }
                if(measured&&soles.Continuity.Latest.HasValue)
                    r.FootDetail+="\nSon tutuş · "+GripComparisonLine(soles.Continuity.Latest.Value,false);
                var forecast=soles.Continuity.Forecast.Latest;
                if(measured&&forecast.HasValue&&forecast.Value.Prior>0)
                    r.FootDetail+=GripForecastLine(forecast.Value);
            }
            if(fresh&&watch&&!covered&&!b.Paused&&b.Vitals.Alive&&b.Room.Peer!=null){
                long now=NeighbourHabitat.Milliseconds(utc);
                var exact=b.Room.Peer.PerchAt(now);
                if(exact.HasValue)r.FootDetail+=string.Format(Tr,
                    "\nDiğer tünek · Dal uçlarının iki ölçümü arasındaki en büyük eksen farkı {0:0.000} piksel · Ölçüm yaşı {1} ms",
                    exact.Value.MaxAxisDifference,now-exact.Value.SampledMs);
            }
            if(fresh&&!b.Paused&&b.Vitals.Alive&&b.Room.LastShiftedNear.HasValue){
                r.FootDetail+=string.Format(Tr,"\nSon uçuşta iniş noktası değişti · İlk hedefe uzaklığın %5’e inmesi {0:0.000} sn sürdü.",
                    b.Room.LastShiftedNear.Value);
                if(b.Room.LastRelativeApproach.HasValue){
                    var approach=b.Room.LastRelativeApproach.Value;
                    r.FootDetail+=string.Format(Tr,
                        "\nGüncel iniş noktasına göre son %5’e giriş · {0:0.000}–{1:0.000} sn"+
                        "\nAralıkta ortalama yaklaşma {2:0.0} piksel/sn · Ayak izdüşümünün payı {3:+0.0;-0.0;0} · İniş noktasının payı {4:+0.0;-0.0;0}",
                        approach.From,approach.To,approach.Closing,approach.Anchor,approach.Goal);
                    if(approach.Residual.HasValue){
                        var miss=approach.Residual.Value;
                        r.FootDetail+=string.Format(Tr,
                            "\nÖnceki {0:0.#} ms boyunca ölçülen hız ve yöne göre sapma (sağa, aşağı · piksel)"+
                            "\nAyak izdüşümü ({1:+0.00;-0.00;0} / {2:+0.00;-0.00;0}) · İniş noktası ({3:+0.00;-0.00;0} / {4:+0.00;-0.00;0})"+
                            "\nKonumlar tam piksele yuvarlanırsa her değer yaklaşık ±{5:0.00} piksel değişebilir.",
                            1000*miss.PriorSeconds,miss.Anchor.X,miss.Anchor.Y,miss.Goal.X,miss.Goal.Y,miss.UnitGridBound);
                    }
                }
                r.FootDetail+="\nBu ölçüm ayakların dala temas anını göstermez.";
            }
            if(fresh&&!b.Paused&&b.Vitals.Alive)
                r.FootDetail+=FlightBendLine(b.Room.ProjectedBend,b.Room.Travelling);
            if(fresh&&!b.Paused&&b.Vitals.Alive&&b.Action==Act.Ucuyor){
                if(b.Room.AdjustedCrossing)
                    r.FootDetail+="\nGeçiş sırasında açıklık değişti. Uçuş yüksekliği aynı iniş noktası için yeniden hesaplandı.";
                var remaining=b.Room.ApproachRemaining(t);
                if(remaining>=.1){
                    r.FootContact+="\nHedefe yaklaşma tahmini · "+remaining.Value.ToString("0.0",Tr)+" sn kaldı";
                    r.FootDetail+=b.Room.AdjustedCrossing?
                        "\nİlk düzeltmede kalan mesafenin %5’ine ne zaman ulaşılacağı tahmin ediliyor.":
                        "\nGövdenin ilerleyişinden, kalan uzaklığın ilk mesafenin %5’ine ineceği an tahmin ediliyor.";
                }
                var alignment=b.Room.TouchdownRemaining(t);
                if(alignment>=.1){
                    r.FootContact+="\nAyakların dal hizasına gelme tahmini · "+alignment.Value.ToString("0.0",Tr)+" sn kaldı";
                    r.FootDetail+="\nSon yaklaşmadaki hızdan ve geçmiş inişlerden hesaplanıyor. Parmakların kavrayışı ayrıca ölçülüyor.";
                }
            }
            if(measured){
                var gripTime=soles.ClosureTiming;
                double? left=gripTime.Remaining(t);
                if(left.HasValue)r.FootDetail+=string.Format(Tr,
                    "\nİki ayağın yük alıp parmakların en az %90 kapanmasına tahminen {0:0} ms kaldı.",left.Value*1000);
                if(gripTime.LastDelay.HasValue){
                    r.FootDetail+=string.Format(Tr,
                        "\nSon iniş · İlk ayağın %65 kapanmasından iki ayağın basınçla %90 kapanmasına {0:0} ms. Basınç en az 50 ms sürdü.",
                        gripTime.LastDelay.Value*1000);
                    if(gripTime.LastEstimate.HasValue)r.FootDetail+=string.Format(Tr,
                        " Önceden tahmin edilen süre {0:0} ms.",gripTime.LastEstimate.Value*1000);
                    if(gripTime.LastUsedBoth)r.FootDetail+=" Tahmin ilk ayağın kapanma hızıyla ikinci ayağın basıncını birlikte kullandı.";
                    else if(gripTime.LastUsedPressure)r.FootDetail+=" Tahminde ikinci ayağın erken basıncı kullanıldı.";
                }
                var pads=soles.Afferents;
                if(pads.Ready(t)){
                    r.FootDetail+=SupportLine(pads,t);
                    r.FootDetail+=BurstLine(pads,t);
                    r.FootDetail+="\nDuyu modeli · Son ölçümle biten 250 ms’de aktarım hücrelerinin atımları (sol / sağ)";
                    r.FootDetail+="\nSürekli bası  "+pads.Pulses(0,0)+" / "+pads.Pulses(1,0)+
                        "    Artış  "+pads.Pulses(0,1)+" / "+pads.Pulses(1,1)+
                        "    Azalış  "+pads.Pulses(0,2)+" / "+pads.Pulses(1,2);
                    r.FootDetail+="\nDüşük eşik  "+pads.Pulses(0,PlantarAfferents.Sensitive)+" / "+pads.Pulses(1,PlantarAfferents.Sensitive)+
                        "    Yüksek eşik  "+pads.Pulses(0,PlantarAfferents.Resistant)+" / "+pads.Pulses(1,PlantarAfferents.Resistant);
                    r.FootDetail+="\nEşik grupları aynı yükü ayrı ayrı ölçer. Atımlar toplanmaz.";
                    r.FootDetail+="\nSürekli bası · Kısa süreli sinaps zayıflaması modeli (ilk iletim 1,000)";
                    r.FootDetail+="\nAğırlık ve çıkış · Sabit toparlanma / etkinliğe bağlı toparlanma";
                    r.FootDetail+="\nSol  "+ReleaseLine(pads,t,0)+"    Sağ  "+ReleaseLine(pads,t,1);
                    var arrivals=pads.TonicArrivals(t);
                    if(arrivals.HasValue){
                        var a=arrivals.Value;
                        r.FootDetail+="\nİki ayakta ara nöronlar · Son 250 ms içinde ilk ve son atım"+
                            "\nSabit toparlanma  "+FootLine(a.FixedFeet)+
                            "\nEtkinliğe bağlı toparlanma  "+FootLine(a.ActivityFeet);
                        r.FootDetail+=a.Total==0?"\nİki ayakta sürekli bası · Sinapsa ulaşan atım yok.":string.Format(Tr,
                            "\nİki ayakta sürekli bası · Toplam {0} varış · En yoğun 1 ms’de {1} (ortalamanın {2:0.00} katı)",
                            a.Total,a.Peak,a.PeakToMean);
                        r.FootDetail+=string.Format(Tr,
                            "\nGöreli enerji modeli · Son 250 ms’de {0:0.#} birim · En yoğun 1 ms’de {1:0.#}"+
                            "\nÖnceden devreden {2:0.#} · Ulaşmış atımlardan kalan {3:0.#} birim"+
                            "\nİletimdeki atım {4} · Bekleyen toplam maliyet {5:0.#} birim",
                            a.Spent,a.PeakCost,a.Carried,a.Deferred,a.InTransit,a.FutureCost);
                        r.FootDetail+=string.Format(Tr,
                            "\nEnerji yenileme varsayımı {0:0.#} birim/ms · En uzun kesintisiz açık {1} ms",
                            PlantarAfferents.SupplyPerMs*PlantarAfferents.Efficiency,a.LongestRun);
                    }
                    r.FootDetail+="\nParmak 1–4 · Sürekli bası  "+DigitLine(pads,t,0,false)+" / "+DigitLine(pads,t,1,false);
                    r.FootDetail+="\nİlk artış atımı (pencerede ms, – yok)  "+DigitLine(pads,t,0,true)+" / "+DigitLine(pads,t,1,true);
                    if(pads.Sequence(0).Scored>0||pads.Sequence(1).Scored>0){
                        r.FootDetail+="\nİlk ölçümden sonraki 125 ms · Ortalama tahmin hatası (0 en iyi)";
                        r.FootDetail+="\nDiğer parmaklarda artış · Genel / ilk grup / yakın geçmiş · Bu oturum";
                        r.FootDetail+="\nSol  "+SequenceLine(pads.Sequence(0))+"    Sağ  "+SequenceLine(pads.Sequence(1));
                        r.FootDetail+="\nİlk artışın zamanlaması · Aynı olaylarda 1–125 ms boyunca ortalama hata";
                        r.FootDetail+="\nSol  "+SequenceLine(pads.Sequence(0),true)+"    Sağ  "+SequenceLine(pads.Sequence(1),true);
                        if(pads.Sequence(0).PairScored>0||pads.Sequence(1).PairScored>0){
                            r.FootDetail+="\nİki parmağın 125 ms içindeki yanıtı · Dört olasılık için hata · Bağımsız / birlikte";
                            r.FootDetail+="\nSol  "+PairLine(pads.Sequence(0))+"    Sağ  "+PairLine(pads.Sequence(1));
                        }
                    }
                    r.FootDetail+=UpcomingLine(pads)+AcrossLine(pads.Opposite);
                    r.FootDetail+=ChangeLine(pads.Changes)+DemandLine(pads);
                    var source=pads.SamplingAt(t).Value;
                    r.FootDetail+=string.Format(Tr,
                        "\nEn geniş ölçüm aralığı {0:0.###} ms · 250 adımın {1} tanesi iki ölçüm arasında, {2} tanesi aralık ortalamasından.",
                        source.WidestMs,source.BetweenPoints,source.FromMeans);
                    r.FootDetail+="\nKareler arasındaki yük tahmin edilir. Bunlar simülasyon değerleridir.";
                }else r.FootDetail+="\nDuyu modeli · 250 ms kesintisiz ölçüm bekleniyor.";
            }
            var error=measured?soles.RecentError(t):null;
            if(error.HasValue)r.FootDetail+="\nSon tutuşta 12 basınç sinyali için ortalama mutlak tahmin hatası "+
                error.Value.ToString("0.000",Tr)+" (0–1).";
            var landing=measured?soles.Landing.RecentError(t):null;
            if(landing.HasValue)r.FootDetail+="\nSon inişte iki ayağın 24 basınç sinyali için ortalama mutlak tahmin hatası "+
                landing.Value.ToString("0.000",Tr)+" (0–1).";
            var closure=measured?soles.Landing.ClosureError(t):null;
            if(closure.HasValue)r.FootDetail+="\nİlk basan ayağın ilk tam kavrayışında 12 basınç sinyalinde tahmin hatası "+
                closure.Value.ToString("0.000",Tr)+" (0–1).";
            var revised=measured?soles.Landing.RevisedError(t):null;
            if(revised.HasValue)r.FootDetail+="\nİkinci ayağın ilk temasından sonra aynı 24 sinyalde tahmin hatası "+
                revised.Value.ToString("0.000",Tr)+" (0–1).";
            r.Condition=!b.Vitals.Alive?"Yaşamı sona erdi":b.Vitals.Unwell?"Hastalık belirtisi var":
                b.Vitals.FluidDamage+b.Vitals.EnergyDamage>0?"Beslenme veya sıvı kaybı":"Hastalık belirtisi yok";
            r.Levels=new[]{b.Health,b.Hunger,b.Thirst,b.Stress,b.Fatigue,b.Curiosity,b.Trust,b.Social};
            r.StressChange=fresh?b.RecentStress.Describe(t):"";
            double mood=b.Mind.Senses.Affect.Mood(t);
            r.Mood=b.Mind.Senses.Affect.Episodes==0?"Henüz yeterli deneyim yok":
                (mood>.025?"Olumlu":mood<-.025?"Olumsuz":"Nötr")+" eğilim";
            if(fresh&&!asleep){
                double expectation=b.Attention.Sequence.ExpectedBodyChange(t);
                if(Math.Abs(expectation)>.10)
                    r.Mood+=expectation>0?" · duyum sonrası rahatlama beklentisi":" · duyum sonrası rahatsızlık beklentisi";
                var body=b.Attention.Sequence.BodyExpectation(t);
                r.BodyForecast=BodyExpectationLine(body);
                string together=BodyCouplingLine(body);
                if(together.Length>0)r.BodyForecast+=(r.BodyForecast.Length==0?"":"\n")+together;
                string relief=ReliefLine(b.Attention.Sequence.Relief.Latest,t);
                if(relief.Length>0)r.BodyForecast+=(r.BodyForecast.Length==0?"":"\n")+relief;
                string balance=OpposedLine(b.Attention.Sequence.Relief.Balance.Latest,t);
                if(balance.Length>0)r.BodyForecast+=(r.BodyForecast.Length==0?"":"\n")+balance;
                string course=CourseReport(b.Attention.Sequence.Relief.Course,t);
                if(course.Length>0)r.BodyForecast+=(r.BodyForecast.Length==0?"":"\n")+course;
            }
            bool face=fresh&&!asleep&&Recent(utc,faceStamp,CameraTimeline.SightTimeout);
            bool view=fresh&&!asleep&&Recent(utc,b.Attention.Language.LastObjectFrame,3);
            bool desktop=fresh&&!asleep&&watch&&!covered&&Recent(utc,screenStamp,3);
            r.Camera=!fresh?"Kamera verisi bekleniyor":asleep?"Uyuyor":!face?"Güncel yüz verisi yok":
                faces==0?"Yüz algılanmadı":faces>1?faces+" yüz algılandı":b.OwnerVisible?"Bakıcı yüzü eşleşti":
                b.VisiblePerson!=null?"Tanıdık bir yüz":"Bir yüz · kimlik belirsiz";
            int[] kinds=view?b.Attention.Language.VisibleKinds(t):new int[0];
            r.Objects=!view?(asleep?"Görsel izleme durakladı":"Güncel nesne verisi yok"):kinds.Length==0?"Doğrulanan nesne yok":
                String.Join(", ",kinds.Select(ClassName))+"  ·  "+(utc-b.Attention.Language.LastObjectFrame).TotalSeconds.ToString("0.0",Tr)+" sn önce";
            if(view){
                var after=b.Attention.Language.LaterObjects;
                r.ObjectDetail=r.Objects+"\nBu oturumda tek sözcük çözüldükten sonraki 6 saniye · "+after.Completed+" gözlem"+
                    "\nBaşlangıçta görünmeyen nesne sınıfları iki ardışık karede doğrulanır.";
                if(after.Scored>0)r.ObjectDetail+=string.Format(Tr,
                    "\n{0} karşılaştırma · Ortalama karesel hata (0 en iyi)\nGenel {1:0.000} · Sözcüğe göre {2:0.000}",
                    after.Scored,after.PooledError,after.WordError);
                if(after.Compared>0)r.ObjectDetail+=string.Format(Tr,
                    "\nSon 4 gözlem (her grup için) · {0} ortak karşılaştırma"+
                    "\nGenel {1:0.000} · Sözcüğe göre {2:0.000} · Önceki sonuca göre {3:0.000}",
                    after.Compared,after.ShortPoolError,after.ShortWordError,after.SequenceError);
                if(after.PairCompared>0)r.ObjectDetail+=string.Format(Tr,
                    "\nİki önceki sonucu da bilinen {0} karşılaştırmada hata"+
                    "\nSözcük {1:0.000} · Son sonuç {2:0.000} · Son iki sonuç {3:0.000}",
                    after.PairCompared,after.PairWordError,after.PairSingleError,after.PairSequenceError);
                if(after.EarlyCount+after.LateCount+after.UncertainCount>0)
                    r.ObjectDetail+=string.Format(Tr,
                        "\nSözcüğün bitiminden sonra ilk görünüm · İlk 3 sn {0} · Sonraki 3 sn {1} · Belirsiz {2}",
                        after.EarlyCount,after.LateCount,after.UncertainCount);
                if(after.TimedCount>0)r.ObjectDetail+=string.Format(Tr,
                    "\nSon iki zamanlama aynıyken {0} karşılaştırmada hata\nSözcükle {1:0.000} · Sözcüksüz {2:0.000}",
                    after.TimedCount,after.TimedWithKeyError,after.TimedWithoutKeyError);
                if(after.Changes>0)r.ObjectDetail+=string.Format(Tr,
                    "\nBaşlangıç sınıfı değiştikten sonraki ilk tahmin · {0} karşılaştırma"+
                    "\nSözcükle {1:0.000} · Sözcüksüz {2:0.000}",
                    after.Changes,after.ChangeWordError,after.ChangePoolError);
                if(after.Returns>0)r.ObjectDetail+=string.Format(Tr,
                    "\nÖnceki nesne sınıfı geri geldiğinde · {0} karşılaştırma"+
                    "\nAynı sınıftaki hata · Sözcükle {1:0.000} · Sözcüksüz {3:0.000}"+
                    "\nSon dizideki hata · Sözcükle {2:0.000} · Sözcüksüz {4:0.000}",
                    after.Returns,after.ReturningError,after.RecentError,after.ReturningPoolError,after.RecentPoolError);
                if(after.DistantReturns>0)r.ObjectDetail+=string.Format(Tr,
                    "\nAraya en az iki sahne girdikten sonra · {0} karşılaştırma"+
                    "\nHatırlanan sahne · Sözcükle {1:0.000} · Sözcüksüz {2:0.000}"+
                    "\nEn son sahne · Sözcükle {3:0.000} · Sözcüksüz {4:0.000}",
                    after.DistantReturns,after.RecallError,after.RecallPoolError,after.InterveningError,after.InterveningPoolError);
                var firstPair=after.Transfer;
                if(firstPair.IncompleteWindows>0)r.ObjectDetail+=string.Format(Tr,
                    "\nİlk birleşimler · {0} tam, {1} eksik gözlem · {2} belirsiz hedef"+
                    "\nTümünde olası ortalama hata farkı (aktarım − sahne) · {3:0.000} ile {4:0.000}",
                    firstPair.Windows,firstPair.IncompleteWindows,firstPair.UnresolvedTargets,
                    firstPair.MinDifference,firstPair.MaxDifference);
                if(firstPair.Windows>0)r.ObjectDetail+=string.Format(Tr,
                    "\nTanıdık ses ile sahnenin ilk birleşimi · {0} gözlem"+
                    "\nOrtalama hata · Aktarım {1:0.000} · Sahne {2:0.000} · Son sahnede ses {3:0.000} · Son sahne {4:0.000}",
                    firstPair.Windows,firstPair.TransferError,firstPair.SceneError,firstPair.SoundError,firstPair.RecentError);
                if(firstPair.Windows>0)r.ObjectDetail+=string.Format(Tr,
                    "\nSon tahminde aktarım ağırlığı {0:0.000} · Ortalama hata · Öğrenilen {1:0.000} · Eşit {2:0.000}",
                    firstPair.LastWeight,firstPair.AdaptiveError,firstPair.EqualError);
                if(firstPair.Windows>0)r.ObjectDetail+=string.Format(Tr,
                    "\nİlişki bir kez değişebiliyorsa · Son ağırlık {0:0.000} · Ortalama hata {1:0.000}",
                    firstPair.LastChangingWeight,firstPair.ChangingError);
                r.ObjectDetail+=BlendLine("Tek ara sahne",after.DirectBlend);
                r.ObjectDetail+=BlendLine("Birden fazla ara sahne",after.DistantBlend);
                r.ObjectDetail+=PairedSightLine(b.Mind.Language.ReceptivePool.Solo);
            }
            r.Screen=!watch?"Ekran izni kapalı":asleep?"Uyuyor":covered?"Masaüstü örtülü":!desktop?"Yeni tarama bekleniyor":
                visible==0?"Kuş algılanmadı":visible+" kuş"+(b.ScreenBird?(b.ScreenLeft?" · hedef solda":" · hedef sağda"):"");
            r.Audio=!fresh?"Mikrofon verisi bekleniyor":asleep?"Uykuda dinleme kapalı":!listen?"Kendi sesini ayırıyor":
                signals.Active(utc)?"Ses algılanıyor":"Ses eşiğin altında";
            r.SoundLevel=fresh&&!asleep&&listen?signals.Level(utc):-1;
            if(desktop&&listen&&!b.Paused){
                var sequence=b.Attention.Flock.Sequence.Current(t);
                if(sequence.HasValue){
                    var q=sequence.Value;
                    r.CallLearning=string.Format(Tr,"Önceki {0} ses çiftiyle son tahmin\nTayf hatası · sıra bilgisi olmadan %{1:0.0}, öğrenilen ağırlıkla %{2:0.0}",
                        q.Prior,100*q.FlatError,100*q.Error);
                    if(q.Shift.HasValue){
                        var shift=q.Shift.Value;
                        r.CallLearning+=string.Format(Tr,"\nÖnceki {0} ses üçlüsü · bant kayması da hesaba katılınca hata %{1:0.0}",
                            shift.Prior,100*shift.Error);
                        if(shift.Timing.HasValue){
                            var timing=shift.Timing.Value;
                            r.CallLearning+=string.Format(Tr,"\nSon iki başlangıç aralığı da hesaba katılınca hata %{0:0.0}",
                                100*timing.Error);
                            if(shift.Duration.HasValue)
                                r.CallLearning+=string.Format(Tr,"\nÖnceki iki kesitin süresi de hesaba katılınca hata %{0:0.0}",
                                    100*shift.Duration.Value.Error);
                            if(shift.Magnitude.HasValue)
                                r.CallLearning+=string.Format(Tr,"\nSüre değişiminin büyüklüğü de hesaba katılınca hata %{0:0.0}",
                                    100*shift.Magnitude.Value.Error);
                            if(shift.Fill.HasValue)
                                r.CallLearning+=string.Format(Tr,"\nÖnceki aralıkta kesit payı %{0:0} · bu bilgiyle hata %{1:0.0}",
                                    100*shift.Fill.Value.Contrast,100*shift.Fill.Value.Error);
                        }
                    }
                }
            }
            r.Caption=fresh&&!asleep?signals.Last(t):"";
            var obj=view?b.Attention.Language.AttendedObject(b,t):null;
            bool observes=b.Action==Act.Bakiniyor||b.Action==Act.Dinleniyor;
            var expected=observes?b.Attention.ExpectedPlace(t):null;
            r.Attention=!fresh?"Duyu verisi bekleniyor":asleep?"Dinlenme":
                b.Action==Act.Yiyor?"Yemlik":b.Action==Act.Iciyor?"Suluk":b.Action==Act.Taranıyor?"Kendi tüyleri":
                b.Action==Act.Oynuyor?"Halka":b.Moving?"Hareket hâlinde":
                expected.HasValue?PlaceName(expected.Value)+" yönü":
                b.Action==Act.Izliyor&&b.Attention.SocialFocus.Peer(b)?
                    (desktop&&visible>0?"Ekrandaki kuş":"Güncel hedef belirsiz"):
                obj!=null&&(observes||b.Action==Act.Izliyor&&!b.ScreenBird&&b.VisiblePerson==null)?ClassName(obj.Class):
                face&&faces>0&&b.PersonSeen&&(observes||b.Action==Act.Izliyor)?(b.OwnerVisible?"Bakıcı yüzü":"Kameradaki yüz"):
                observes&&watch&&!covered&&b.Attention.Search(b,t)>0?"Kuşun son görüldüğü yer":"Belirgin hedef yok";
            var f=b.Feeding;
            double[] times={f.PelletAt,f.VegetableAt,f.FruitAt,f.NutAt};
            r.Dishes=new string[7];r.Portions=new string[4];
            for(int i=0;i<4;i++){
                double q=b.Bowl.ElementAtOrDefault(i);
                r.Dishes[i]=q<=.001?"Boş":Amount(q,"g")+" · "+Age(t,times[i]);
                double portion=DishCare.Portion(b,(CareTask)i);
                r.Portions[i]=portion<=.001?"Yemlik dolu":Amount(portion,"g")+(i==0?" ekle":" ile yenile");
            }
            r.Dishes[4]=Amount(b.Bowl.Sum(),"g")+" / 40 g";
            r.Dishes[5]=b.WaterBowl<=.001?"Boş":Amount(b.WaterBowl,"ml")+" · "+Age(t,f.WaterAt);
            r.Dishes[6]=b.Dirt==0?"Temiz":b.Dirt+" iz";
            r.Can=Enum.GetValues(typeof(CareTask)).Cast<CareTask>().Select(a=>fresh&&DishCare.Available(b,a)).ToArray();
            var alerts=new List<string>();
            if(b.WaterBowl<5)alerts.Add(b.WaterBowl<=.001?"Suluk boş":"Su azalıyor");
            else if(f.WaterAt>=0&&t-f.WaterAt>=86400)alerts.Add("Suyu tazele");
            if(b.Bowl.Sum()<=.001)alerts.Add("Yemlik boş");else if(b.Bowl[0]<2)alerts.Add("Pelet azalıyor");
            if((b.Bowl[1]>.001&&f.VegetableAt>=0&&t-f.VegetableAt>=7200)||
               (b.Bowl[2]>.001&&f.FruitAt>=0&&t-f.FruitAt>=7200))alerts.Add("Taze gıdaları yenile");
            r.Low=alerts.Count!=0;
            r.Warning=r.Low?String.Join("  ·  ",alerts):"Otomatik dolum kapalı";
            return r;
        }
        internal static string PartialEffectLine(SightForecast.ReturnBlend m){
            if(m.Rechecked==0)return "";
            return string.Format(Tr,
                "\nKısmi görüşü iki unutma hızıyla katınca · Yalnız tam görüşe göre hata"+
                "\n{0} dönüşte azaldı · {1} dönüşte arttı · {2} dönüşte aynı kaldı · Ortalama {3:0.000000}",
                m.LowerCombined,m.HigherCombined,m.TiedCombined,m.CombinedError)+
                string.Format(Tr,"\nKısmi görüşün payını önceki tam dönüşlerden öğrenince · Hata {0:0.000000}",
                    m.CalibratedError);
        }
        static string BlendLine(string label,SightForecast.ReturnBlend m){
            string note=m.IncompleteWindows==0?"":string.Format(Tr,
                "\n{0} · {1} eksik dönüş · {2} belirsiz hedef"+
                "\nSon eksik dönüş · Olası ağırlık {3:0.000}–{4:0.000} · Eski sahnenin ağırlığı değişmedi.",
                label,m.IncompleteWindows,m.UnresolvedTargets,m.LastIncompleteMin,m.LastIncompleteMax);
            if(m.IncompleteWindows>0)note+=string.Format(Tr,
                "\nTam ve eksik dönüşlerde hata farkı (yakın eksi tüm geçmiş) {0:0.000000} ile {1:0.000000} arasında.",
                m.MinClockGap,m.MaxClockGap);
            if(m.CueCount>0)note+=string.Format(Tr,
                "\n{0} · Görsel tahmin hatası {1} sözcükte sesle daha düşük, {2} sözcükte yalnız görüntüyle daha düşük, {3} sözcükte ayrım yok.",
                label,m.LowerWithCue,m.LowerWithoutCue,m.CueCount-m.LowerWithCue-m.LowerWithoutCue);
            if(m.TargetWindows>0)note+=string.Format(Tr,
                "\n{0} · {1} tam dönüşte görsel tahmin hatası · Hedef başına öğrenilen ağırlıkla {2:0.0000} · Ortak ağırlıkla {3:0.0000}"+
                "\nSözcüğe göre ikisini birleştirince {4:0.0000} · Tahminler {5} dönüşte ayrıştı."+
                "\nTers yöndeki ilişkiler de hesaba katılınca hata {6:0.0000} · {7} dönüşte tahmin değişti."+
                "\nTers ilişkiyi ayrı dönüşlerdeki tutarlılığına göre ağırlıklandırınca hata {8:0.0000}.",
                label,m.TargetWindows,m.TargetError,m.SharedError,m.AdaptiveError,m.AdaptiveContrasts,
                m.SignedError,m.OpposingWindows,m.CoherentError);
            if(m.PartialUpdates>0)note+=string.Format(Tr,
                "\n{0} · Kısmi görüşte {1} sözcük–hedef bağı için {2} ek gözlem.",label,m.PartialLinks,m.PartialUpdates);
            if(m.Rechecked>0)note+=string.Format(Tr,
                "\nSonraki {0} tam dönüşte tahmin hatası · Yalnız tam görüşle {1:0.0000} · Ek gözlemlerle {2:0.0000}.",
                m.Rechecked,m.FullOnlyError,m.WithPartialError);
            if(m.Rechecked>0)note+=string.Format(Tr,
                "\nAynı dönüşlerde hata · Eşit ağırlıkla {0:0.0000} · Önceki sonuçlara göre ağırlıkla {1:0.0000} · {2} bağ güncellemesi.",
                m.HalfError,m.CheckedError,m.PartialContrasts);
            note+=PartialEffectLine(m);
            if(m.Windows==0)return note;
            return note+string.Format(Tr,"\n{0} · {1} gözlem · Son tam gözlemde eski sahnenin ağırlığı {2:0.000}"+
                "\nGözlem başına hata · Öğrenilen {3:0.000} · Eşit ağırlık {4:0.000} · Sözcüksüz {5:0.000}"+
                "\nSon tahminde sözcüklü hesabın ağırlığı · Tüm dönüşler {6:0.000} · Yakın geçmiş {7:0.000}"+
                "\nSözcük ve sahne tahmininin ortalama hatası · Tüm dönüşler {8:0.000} · Yakın geçmiş {9:0.000}"+
                "\nSözcüğün kendi geçmişi de katılınca · Son ağırlık {10:0.000} · Ortalama hata {11:0.000}"+
                "\nDiğer sözcüklerden aktarım · Son pay {12:0.000} · Ortalama hata {13:0.000} · Aktarımsız {14:0.000}"+
                "\nYakın geçmiş · Tahminlerin ayrıştığı {15} dönüş · Son pay {16:0.000} · Ortalama hata {17:0.000}",
                label,m.Windows,m.LastWeight,m.BlendError,m.EqualError,m.PoolError,
                m.LastSoundWeight,m.LastRecentWeight,m.SoundError,m.RecentSoundError,m.LastCueWeight,m.CueError,
                m.LastTransfer,m.TransferError,m.OwnError,
                m.Contrasts,m.LastRecentTransfer,m.RecentTransferError);
        }
        static readonly string[] NeedNames={"açlık","susuzluk","yorgunluk","uyku ihtiyacı","sosyal ihtiyaç","stres","tüy duyusu"};
        internal static string PairedSightLine(SoloVision memory){
            if(memory==null||memory.Comparison.Windows==0)return "";
            var c=memory.Comparison;
            string line=string.Format(Tr,"\nTanıdık sözcük ve ilk kez duyulan eşlikçi · Bu oturumda {0} gözlem, {1} sınıf karşılaştırması"+
                "\nKonuşma çevresindeki görüntü için ortalama karesel hata · Önceki hesap {2:0.000} · Çift belleğiyle {3:0.000}",
                c.Windows,c.Classes,c.Original,c.Adaptive);
            var seq=memory.SequenceComparison;
            if(seq.Windows>0)line+=string.Format(Tr,
                "\nAynı sıradaki {0} gözlemde hata · İlk tahmin {1:0.000} · Önceki sonuçla {2:0.000} · Son değişimlerle {3:0.000}",
                seq.Windows,seq.Original,seq.Adaptive,seq.Mixed);
            var context=memory.ContextComparison;
            if(context.Windows>0)line+=string.Format(Tr,
                "\nÖncesi bilinen {0} gözlemde hata · Önceki hesap {1:0.000} · Son sonuç tek başına {2:0.000}"+
                "\nSon iki gözlemin sırasına göre {3:0.000} · İki adım önceki sonuçla benzerlik eklenince {4:0.000}"+
                "\nSon tahminlerin güveni ayarlanınca {5:0.000} · Olası örüntüler birlikte değerlendirilince {6:0.000}"+
                "\nGörülme sıklığı da hesaba katılınca {7:0.000} · Bağın tersine dönme olasılığı eklenince {8:0.000}"+
                "\nSon gözlemlerde zayıflayan bağa daha az güvenince {9:0.000}"+
                "\nAynı nesne sınıfının farklı sözcüklerdeki görülme sıklığını da hesaba katınca {10:0.000}"+
                "\nBu bilginin ağırlığını her sözcük ve konumdaki geçmiş isabetlere göre ayarlayınca {11:0.000}",
                context.Windows,context.Original,context.Adaptive,context.Mixed,context.Revised,context.Calibrated,
                context.Pattern,context.RateMix,context.Polarity,context.Damped,context.Background,context.Scoped);
            var stream=memory.Continuity;
            if(stream.Windows>0)line+=string.Format(Tr,
                "\nÖnceki algı sonucu bilinen {0} sözcük çiftinde hata · Sözcük bağlamı {1:0.000} · Görülme sıklığı {2:0.000}"+
                "\nYalnızca son görsel sonuçla {3:0.000} · Sözcük bağlamına görsel sıranın katkısı eklenince {4:0.000}",
                stream.Windows,stream.Context,stream.Rate,stream.Conditional,stream.Adjusted);
            if(stream.Matched>0)line+=string.Format(Tr,
                "\nSözcük ile önceki algı birlikte değerlendirilince aynı çiftlerde hata {0:0.000}."+
                " Dört karşılaştırma grubu için de veri bulunan çift sayısı {1}.",stream.Related,stream.Matched);
            if(stream.Matched>0)line+=string.Format(Tr,
                "\nSözcük çiftleri arasındaki süreyle hata {0:0.000} · sözcük ve önceki algı birlikte eklenince {1:0.000}."+
                "\nZamanlamadan gelen doğrusal etki çıkarılınca karşılaştırılabilen çift sayısı {2} · birleşik hata {3:0.000}.",
                stream.Timed,stream.Separated,stream.Distinct,stream.Combined);
            if(stream.Matched>0)line+=string.Format(Tr,
                "\nBenzer sürelerde karşılaştırılabilen çift sayısı {0} · tüm çiftlerde hata, süreyle {1:0.000} · sözcük farkıyla {2:0.000} · önceki tahminle birlikte {3:0.000}.",
                stream.LocalMatches,stream.NearTime,stream.Near,stream.Blend);
            if(stream.DistantMatches>0)line+=string.Format(Tr,
                "\nBaşka sürelerden karşılaştırma yapılabilen çift sayısı {0} · bunların {1} tanesinde en az bir görüntü türü için yakın sürelerde karşılaştırma yok. Tüm çiftlerde hata, aktarım tahminiyle {2:0.000} · birleşik tahminle {3:0.000}.",
                stream.DistantMatches,stream.TransferWindows,stream.Transfer,stream.Revised);
            if(stream.ErrorMatches>0)line+=string.Format(Tr,
                "\nBenzer sürelerdeki hatalardan öğrenme · karşılaştırılabilen {0} sözcük çiftinde ortalama karesel hata · önce {1:0.0000} · düzeltmeyle {2:0.0000}.",
                stream.ErrorMatches,stream.BeforeCorrection,stream.AfterCorrection);
            return line;
        }
        internal static string FlightBendLine(FlightBend.Report report,bool flying){
            if(report.Triples==0)return "";
            var p=report.Largest;
            string detail=string.Format(Tr,
                "\n{0} · Gövdenin ekrandaki en büyük dikey sapması {1:+0.00;-0.00;0} piksel · Başlangıçtan {2:0.000} sn sonra"+
                "\nOrta karenin iki komşusunu birleştiren çizgiye göre farkı. Eksi yukarı, artı aşağı."+
                "\n{3:0.#} ve {4:0.#} ms aralıklarla hareket {5:+0.00;-0.00;0} ve {6:+0.00;-0.00;0} piksel"+
                "\nSapmanın payları · Rota {7:+0.00;-0.00;0} · Önceki temas {8:+0.00;-0.00;0} · Yerleşim {9:+0.00;-0.00;0}"+
                "\nGövde duruşu {10:+0.00;-0.00;0} · Yuvarlama {11:+0.00;-0.00;0} piksel"+
                "\nUçuş boyunca temas ve yerleşimin birlikte en büyük payı {12:0.00} piksel"+
                "\nTek karede geri alınan en büyük dikey mesafe {13:0.00} piksel · Yuvarlama öncesi {14:0.00}",
                flying?"Geçiş":"Son geçiş",p.Screen,p.SinceStart,
                1000*p.First,1000*p.Second,p.In,p.Out,p.Path,p.Carry,p.Solve,p.Pose,p.Pixel,
                report.LargestPlacement,report.LargestTurn,report.LargestUnroundedTurn);
            if(p.Goal.HasValue)detail+=string.Format(Tr,
                "\nAynı üç karede hedefin kendi dikey sapması {0:+0.00;-0.00;0} piksel",p.Goal.Value);
            if(p.Blocked)detail+="\nBu üç karede en az bir kez engel kaydı var.";
            if(p.Recovery)detail+="\nBu üç kare geri dönüşün bir bölümünü içeriyor.";
            return detail;
        }
        internal static string BodyCouplingLine(BodyPrediction prediction){
            var pair=prediction==null?null:prediction.Coupling;
            if(pair==null||pair.First<0)return "";
            string line="Bu duyumdan sonra "+NeedNames[pair.First]+" ve "+NeedNames[pair.Second]+
                " · Değişimin büyüklüğü, sonuç gecikmesi ve dikkat hesaba katıldığında "+(pair.Strongest>0?"aynı yönde":"zıt yönlerde")+
                " değişim ağır bastı.";
            int index=BodyDirections.Index(pair.Second,pair.First);
            var order=prediction.Order;
            if(order!=null&&order.Examples[index]>0){
                int last=order.Previous[index];
                string pattern=last>0?"ikisi aynı yönde değişti":last<0?"ikisi zıt yönlerde değişti":"en az biri değişmedi";
                line+=string.Format(Tr,"\nDuyumdan önceki son {0} gözlemde {1}. Daha önce bu uzunluğa ulaşan {2} diziden {3} tanesi uzadı.",
                    order.Length[index],pattern,order.Examples[index],order.Longer[index]);
            }
            int? sign=pair.Frequency==null?null:pair.Frequency.Majority(index);
            if(!sign.HasValue)return line+"\nSıklık açısından ayırt edici bir eğilim henüz yok.";
            if(pair.Frequency.Initial==null||(pair.Frequency.BeyondStart&(1<<index))==0)
                return line+"\nSıklık açısından duyumun, başlangıçtaki beden durumuna ek bilgi sağladığı henüz doğrulanmadı.";
            if(order!=null&&!order.BeyondPrevious(index,sign.Value))
                return line+"\nBu duyumun sıklık tahmini, önceki bedensel değişime göre henüz belirgin bir üstünlük göstermedi.";
            if(order!=null&&!order.BeyondRun(index,sign.Value))
                return line+"\nDuyumun, bedensel örüntünün kaç kez yinelendiğinden daha iyi bir ipucu olduğu henüz doğrulanmadı.";
            if(order!=null&&((order.TransitionComparable&(1<<index))==0||(order.UnseenTransition&(1<<index))!=0))
                return line+"\nÖnceki iki bedensel değişimle karşılaştırmak için yeterli gözlem yok.";
            if(order!=null&&!order.BeyondTransition(index,sign.Value))
                return line+"\nÖnceki iki bedensel değişimi hesaba katınca bu duyumun ek bilgi sağladığı henüz doğrulanmadı.";
            if(order!=null&&(order.IntervalComparable&(1<<index))==0)
                return line+"\nÖnceki ölçümden bu duyuma kadar geçen süreye benzer bir aralık henüz karşılaştırılamadı.";
            if(order!=null&&order.BroadInterval)
                line+="\nBu süre ilk kez görüldü. Karşılaştırmada yakın süreler kullanıldı.";
            if(order!=null&&!order.BeyondInterval(index,sign.Value))
                return line+"\nGeçen süreyi hesaba katınca bu eğilimi duyumla ilişkilendirmek için yeterli ek kanıt yok.";
            if(order!=null&&(order.JointComparable&(1<<index))==0)
                return line+"\nBu bekleme süresini ve önceki değişimin yönünü bir arada henüz gözlemlemedik.";
            if(order!=null&&!order.Confirms(index,sign.Value))
                return line+"\nÖnceki değişimle bekleme süresini birlikte hesaba katınca bu duyumun son tahminlere katkısı belirsiz.";
            string note=order==null?" (sıra etkisi bilinmiyor)":
                (order.BackedOff&(1<<index))!=0?" (bu uzunlukta karşılaştırma yok)":"";
            return line+"\nYakın geçmişte daha sık görülen durum"+note+" · "+
                (sign>0?"İkisi aynı yönde değişti.":sign<0?"İkisi zıt yönlerde değişti.":"En az biri değişmedi.");
        }
        internal static string BodyExpectationLine(BodyPrediction prediction){
            if(prediction==null||prediction.Trusted==0)return "";
            int easing=-1,rising=-1;
            for(int i=0;i<BodyOutcomes.Size;i++)if((prediction.Trusted&(1<<i))!=0){
                double value=prediction.Specific[i];
                if(value>0&&(easing<0||value>prediction.Specific[easing]))easing=i;
                if(value<0&&(rising<0||value<prediction.Specific[rising]))rising=i;
            }
            var changes=new List<string>();
            if(easing>=0)changes.Add(NeedNames[easing]+" azalabilir");
            if(rising>=0)changes.Add(NeedNames[rising]+" artabilir");
            if(changes.Count==0)return "";
            string line="Bedensel beklenti · "+string.Join(", ",changes)+".";
            int uncertain=prediction.CreditTested&~prediction.CreditSupported;
            if(uncertain==0)return line;
            var weak=new List<string>();
            if(easing>=0&&(uncertain&(1<<easing))!=0)weak.Add(NeedNames[easing]);
            if(rising>=0&&(uncertain&(1<<rising))!=0)weak.Add(NeedNames[rising]);
            if(weak.Count>0)line+="\nSüre ve dikkat hesaba katıldığında ipucunun katkısı belirsiz · "+string.Join(", ",weak)+".";
            return line;
        }
        static string LegView(LegProjection.View view){
            return view.Legs==3?"iki bacak":view.Legs==1?"sol bacak":view.Legs==2?"sağ bacak":
                view.Box?"yalnız dış sınır":"çakışma yok";
        }
        internal static string GripForecastLine(GripForecast.Trial trial){
            var weights=trial.Issued;
            string line=string.Format(Tr,"\n250 ms aralıklı tutuş tahmini{0} · {1} önceki örnek"+
                "\nAğırlıklar · son dağılım %{2:0.0} · doku %{3:0.0} · uyum %{4:0.0}"+
                "\nHata · öğrenilen %{5:0.0} · eşit ağırlık %{6:0.0} · son dağılımı koruma %{7:0.0}",
                trial.IssueDelay>0||trial.OutcomeDelay>0?" (ara değer kullanıldı)":"",
                trial.Prior,100*weights.Hold,100*weights.Fast,100*weights.Slow,
                100*trial.Error,100*trial.EqualError,100*trial.HoldError);
            if(trial.Relays.HasValue){
                var r=trial.Relays.Value;
                line+=string.Format(Tr,"\n8 parmağa düşen payın tahmin hatası · Son dağılım %{0:0.0} · doku karışımı %{1:0.0}",
                    100*r.HoldError,100*r.TissueError);
                if(trial.History.HasValue){
                    var h=trial.History.Value;
                    if(h.Prior>0)line+=string.Format(Tr,
                        "\nAynı tutuşta yük değişimi · {0} önceki örnek · birleşik hata %{1:0.0}, sinyal tahmini %{2:0.0}",
                        h.Prior,100*h.Error,100*r.OpposedTime.Error);
                    var p=h.Profile;
                    if(p.Distinct&&p.Prior>0)line+=string.Format(Tr,
                        "\nSürekli basınç sinyali · {0} önceki örnek · atım sayısıyla hata %{1:0.0}, zamanlamayla %{2:0.0}",
                        p.Prior,100*p.CountError,100*p.Error);
                }
                if(trial.Revision.HasValue){
                    var q=trial.Revision.Value;
                    line+=string.Format(Tr,
                        "\nHedef ölçümden {0:0.#} ms önce · ilk hata %{1:0.0} · yeni hata %{2:0.0} · basıncı koruyunca %{3:0.0}{4}",
                        1000*q.Elapsed,100*q.OriginalError,100*q.Error,100*q.PressureError,
                        q.Clipped?" · negatif pay sıfırlandı":"");
                }
                var pair=r.Opposition;
                if(pair.Distinct){
                    line+=string.Format(Tr,"\nAynı parmakta yük artışı ve azalışı · {0} önceki örüntü",pair.Prior);
                    if(pair.Prior>0)line+=string.Format(Tr," · iki yönü de sayınca hata %{0:0.0}, farkla %{1:0.0}",
                        100*pair.Error,100*r.QuadraticError);
                }
                var timing=r.OpposedTime;
                if(timing.Distinct){
                    line+=string.Format(Tr,"\nİki yönde atım veren parmakların ortalama zamanı · {0} önceki örüntü",timing.Prior);
                    if(timing.Prior>0)line+=string.Format(Tr," · bu zaman bilgisiyle hata %{0:0.0}, onsuz %{1:0.0}",
                        100*timing.Error,100*pair.Error);
                }
                if(!r.HasCount&&!r.HasPhase&&!r.HasMoment&&!r.HasQuadratic&&!pair.Distinct&&!timing.Distinct)
                    return line+"\nBu aralıkta atım sayısı ve zamanlaması parmakları ayırt etmiyor.";
                if(r.HasCount||r.HasPhase){
                    line+=string.Format(Tr,"\nİki yarıya göre · {0} önceki örüntü",r.Prior);
                    if(r.Prior>0)line+=string.Format(Tr," · hata %{0:0.0}",100*r.TimedError);
                    if(r.Prior>0&&r.HasCount)line+=string.Format(Tr," · yalnızca sayıyla %{0:0.0}",100*r.CountError);
                }
                if(r.HasCount||r.HasMoment){
                    line+=string.Format(Tr,"\nPencere içindeki atım zamanlarına göre · {0} önceki örüntü",r.MomentPrior);
                    if(r.MomentPrior>0)line+=string.Format(Tr," · hata %{0:0.0}",100*r.MomentError);
                }
                if(r.HasQuadratic){
                    line+=string.Format(Tr,"\nAtımların zaman aralığının ortasına uzaklığı · {0} önceki örüntü",r.QuadraticPrior);
                    if(r.QuadraticPrior>0)line+=string.Format(Tr," · uzaklıkla hata %{0:0.0}, uzaklık olmadan %{1:0.0}",
                        100*r.QuadraticError,100*r.MatchedError);
                }
            }
            return line;
        }
        internal static string GripComparisonLine(GripContinuity.Comparison pair,bool across=true){
            var line=across?" Düzeltmenin iki yanında da iki ayakta karşılıklı basınç ölçüldü. Aradaki temas bilinmiyor. ":"";
            line+=string.Format(Tr,"{0:0.##} ms arayla alınan iki örnekte dağılım farkı %{1:0.0}."+
                "\n24 basınç noktasında tahmin hatası · yakın geçmiş %{2:0.0}",pair.Span*1000,pair.Redistributed*100,pair.ProfileError*100);
            if(pair.TissueError.HasValue&&pair.ReferenceError.HasValue)line+=string.Format(Tr,
                " · doku izi %{0:0.0} · yavaş uyum izi %{1:0.0}",pair.TissueError.Value*100,pair.ReferenceError.Value*100);
            return line;
        }
        internal static string ReliefLine(ReliefHistory.Reading? reading,double now){
            if(!reading.HasValue)return "";
            var r=reading.Value;
            if(!r.Before.Comparable||!(now>=r.At&&now-r.At<=SensoryTrace.Expiry))return "";
            var past=r.Before.PriorErrors;
            string line=string.Format(Tr,"Son rahatlama tahmini {0:0.000} · ölçüm {1:0.000} · mutlak hata {2:0.000}\n"+
                "Aynı duyumda önceki tipik hata · başlangıç yüküyle {3:0.000} · önceki sonuç da eklenince {4:0.000} · öğrenilen ağırlıkla {5:0.000}",
                r.Before.Expected.Adaptive,r.Value,Math.Abs(r.Value-r.Before.Expected.Adaptive),
                Math.Sqrt(past.Start),Math.Sqrt(past.Both),Math.Sqrt(past.Adaptive));
            var mix=r.Before.Mix.GetValueOrDefault();
            if(mix.Comparable)line+=string.Format(Tr,
                "\nYük dağılımını da hesaba katan tahmin {0:0.000} · dağılımın ağırlığı %{1:0}"+
                "\nYakın deneyimlerle tahmin {4:0.000} · yakın deneyimlerin payı %{5:0}"+
                "\nAynı örneklerde geçmiş hata · dağılım hariç {2:0.000} · dahil {3:0.000} · yakın deneyimlerle {6:0.000}",
                mix.Combined,100*mix.Share,mix.BaseError,mix.CombinedError,
                mix.Revised,100*mix.RecentShare,mix.RevisedError);
            return line;
        }
        static string LeadingDrive(int? index){
            if(!index.HasValue)return "";
            return " (en çok "+(index.Value==5?"stres ve tüy duyusu":NeedNames[index.Value])+")";
        }
        internal static string OpposedLine(OpposedLoad.Reading? reading,double now){
            if(!reading.HasValue)return "";
            var r=reading.Value;
            if(!(now>=r.At&&now-r.At<=SensoryTrace.Expiry))return "";
            string line=string.Format(Tr,"Bedensel yük · azalış {0:0.000}{1} · artış {2:0.000}{3} · birbirini dengeleyen kısım {4:0.000}",
                r.Change.Down,LeadingDrive(r.Change.Falling),r.Change.Up,LeadingDrive(r.Change.Rising),r.Change.Offset);
            if(!r.Before.HasValue||!r.Before.Value.Comparable)return line;
            var p=r.Before.Value;
            line+=string.Format(Tr,"\nDengelenen kısım için önceki tahmin {0:0.000} · kısa geçmişin ağırlığı %{1:0.0}"+
                "\nGeçmiş hata · yalnız beden {2:0.000} · duyumla {3:0.000} · kısa geçmiş de eklenince {4:0.000}",
                p.Revised,100*p.RecentWeight,p.BodyError,p.AdaptiveError,p.RevisedError);
            var order=p.Order.GetValueOrDefault();
            if(order.Comparable)line+=string.Format(Tr,
                "\nGöreli düzeyler de hesaba katıldığında tahmin {0:0.000} · bu bilginin payı %{1:0.0}"+
                "\nAynı örneklerde geçmiş hata · önceki tahmin {2:0.000} · göreli düzeylerle {3:0.000}",
                order.Combined,100*order.Share,order.BaseError,order.CombinedError);
            var joint=p.Joint.GetValueOrDefault();
            if(joint.Comparable)line+=string.Format(Tr,
                "\nGöreli düzeyler birlikteyken tahmin {0:0.000} · etkileşimin payı %{1:0.0}"+
                "\nAynı örneklerde geçmiş hata · ayrı ayrı {2:0.000} · birlikte {3:0.000}",
                joint.Combined,100*joint.Share,joint.BaseError,joint.CombinedError);
            if(p.Feedback.HasValue){
                var f=p.Feedback.Value;
                line+=string.Format(Tr,"\nSon hatalara göre tahmin {0:0.000}",f.Estimate);
                if(f.Comparable)line+=string.Format(Tr,
                    " · Aynı örneklerde geçmiş hata {0:0.000} → {1:0.000}",f.PriorError,f.AdjustedError);
            }
            return line;
        }
        internal static string CourseReport(StressCourse course,double now){
            var early=course.Early;var full=course.Latest;
            string first=CourseLine(early,now,true);
            // A newer three-tick result cannot complete an older five-tick
            // curve. Show the two together only for one completed episode.
            if(!full.HasValue||!early.HasValue||full.Value.ConfirmedAt!=early.Value.ConfirmedAt)return first;
            string last=CourseLine(full,now);
            if(last.Length>0&&course.Trend.HasValue){
                var trend=course.Trend.Value;
                last+=string.Format(Tr,"\nStres değişimi · 1→2 {0:+0.000000;-0.000000;0.000000} · 4→5 {1:+0.000000;-0.000000;0.000000}",
                    trend.FirstChange,trend.LastChange);
                if(trend.Before.HasValue&&trend.Before.Value.Comparable){
                    var p=trend.Before.Value;
                    if(p.Retention.HasValue&&p.Retention.Value.Comparable){
                        var r=p.Retention.Value;
                        last+=string.Format(Tr," · 2. ölçümdeki 4→5 tahmini {0:+0.000000;-0.000000;0.000000}"+
                            "\nAynı örneklerde geçmiş hata (başlangıç / uzun geçmiş / kısa ve uzun geçmiş birlikte) {1:0.000000} / {2:0.000000} / {3:0.000000}",
                            r.Prediction,r.LevelError,r.LongError,r.PredictionError);
                    }else last+=string.Format(Tr," · 2. ölçümdeki 4→5 tahmini {0:+0.000000;-0.000000;0.000000} · geçmiş hata (başlangıç / birleşik) {1:0.000000} / {2:0.000000}",
                        p.Combined,p.LevelError,p.CombinedError);
                }
                if(trend.Peak.HasValue){
                    var matched=trend.Peak.Value;
                    var detail=matched.Detail.GetValueOrDefault();
                    if(detail.Blend.HasValue&&detail.Blend.Value.Comparable){
                        var q=detail.Blend.Value;
                        last+=string.Format(Tr,"\nİşitsel uyarılma · 4→5 stres tahmini {0:+0.000000;-0.000000;0.000000}"+
                            " · geçmiş hata (geniş aralıklar / benzer düzeylerle birlikte) {1:0.000000} / {2:0.000000}",
                            q.Adaptive,q.StartError,q.AdaptiveError);
                        if(detail.Candidate.HasValue&&!detail.Nearest.Mixed)
                            last+=" · en yakın düzeylerde iki kaynağı karşılaştırmak için yeterli geçmiş yok";
                        else if(!detail.Source.HasValue||!detail.Source.Value.Comparable)
                            last+=" · yakın şiddetlerde ses örüntüsü ile sözcük yeniliğini ayırmak için yeterli geçmiş yok";
                        else
                            last+=string.Format(Tr," · yakın düzeylerde etkin gözlem sayısı (ses örüntüsü / sözcük yeniliği) {0:0.0} / {1:0.0}",
                                detail.Nearest.Patterns,detail.Nearest.Words);
                        var sequence=detail.Order??detail.Borrowed;
                        if(sequence.HasValue&&sequence.Value.Comparable){
                            var order=sequence.Value;
                            var recent=detail.Revision.GetValueOrDefault();
                            var adjusted=detail.Calibrated;
                            double estimate=detail.WithoutSpacing;
                            last+=string.Format(Tr,"\nBaskın işitsel sinyal · {0} → {1} · {2:0} sn arayla"+
                                "\n4→5 stres tahmini {3:+0.000000;-0.000000;0.000000}",
                                detail.PreviousWord?"sözcük yeniliği":"ses örüntüsü",
                                detail.CurrentWord?"sözcük yeniliği":"ses örüntüsü",detail.OrderGap,estimate);
                            if(detail.Borrowed.HasValue)last+=" · benzer sürelerden tahmin";
                            if(recent.Comparable)last+=string.Format(Tr,"\nYakın geçmişin payı %{0:0}",100*recent.Share);
                            if(adjusted.HasValue){
                                var scale=adjusted.Value;
                                last+=string.Format(Tr," · sıra etkisi ×{0:0.00}",scale.Multiplier);
                                if(scale.Scored)last+=string.Format(Tr,"\nAynı örneklerde geçmiş hata (sıra hariç / ilk tahmin / düzeltilmiş) "+
                                    "{0:0.000000} / {1:0.000000} / {2:0.000000}",scale.LevelError,scale.BeforeError,scale.AfterError);
                            }else if(recent.Comparable){
                                last+=string.Format(Tr," · ortak örneklerde geçmiş hata (aktarım / güncel) {0:0.000000} / {1:0.000000}",
                                    recent.PriorError,recent.EstimateError);
                            }else last+=string.Format(Tr," · aynı örneklerde geçmiş hata (önceki sinyal hariç / dahil) "+
                                "{0:0.000000} / {1:0.000000}",order.LevelError,order.CombinedError);
                        }
                        if(detail.Spacing.GetValueOrDefault().Comparable){
                            var interval=detail.Spacing.Value;
                            last+=string.Format(Tr,"\n{0:0} sn aralık da hesaba katıldığında 4→5 tahmini {1:+0.000000;-0.000000;0.000000}"+
                                " · geçmiş hata (önce / aralıkla) {2:0.000000} / {3:0.000000}",
                                detail.OrderGap,interval.Adaptive,interval.StartError,interval.AdaptiveError);
                        }else if(detail.Interpolated.GetValueOrDefault().Comparable&&detail.Interpolated.Value.Share>0){
                            var between=detail.Interpolated.Value;
                            last+=string.Format(Tr,"\n{0:0} sn için {1:0} ve {2:0} sn aralıklarından 4→5 tahmini {3:+0.000000;-0.000000;0.000000}"+
                                " · geçmiş hata (önce / ara tahminle) {4:0.000000} / {5:0.000000}",
                                detail.OrderGap,detail.LowerGap,detail.UpperGap,between.Adaptive,
                                between.StartError,between.AdaptiveError);
                        }
                    }else if(matched.Blend.HasValue&&matched.Blend.Value.Comparable){
                        var q=matched.Blend.Value;
                        last+=string.Format(Tr,"\nİşitsel uyarılma · 4→5 stres tahmini {0:+0.000000;-0.000000;0.000000}"+
                            " · geçmiş hata (tüm düzeyler / benzer düzeylerle birlikte) {1:0.000000} / {2:0.000000}",
                            q.Adaptive,q.StartError,q.AdaptiveError);
                        last+=" · yakın şiddetleri karşılaştırmak için yeterli geçmiş yok";
                    }else if(matched.Source.HasValue&&matched.Source.Value.Comparable){
                        var q=matched.Source.Value;
                        last+=string.Format(Tr,"\nGeniş işitsel uyarılma aralığı · 4→5 stres tahmini {0:+0.000000;-0.000000;0.000000}"+
                            " · geçmiş hata (kaynak ayrımı olmadan / ayrımla) {1:0.000000} / {2:0.000000}"+
                            " · yakın şiddetleri karşılaştırmak için yeterli geçmiş yok",
                            q.Adaptive,q.StartError,q.AdaptiveError);
                    }else last+=string.Format(Tr,"\nBenzer işitsel uyarılma · 4→5 stres tahmini {0:+0.000000;-0.000000;0.000000}"+
                        " · ses örüntüsü ile sözcük yeniliğini ayırmak için yeterli geçmiş yok",matched.Body);
                }else if(trend.Signal.HasValue&&trend.Signal.Value.Comparable){
                    var q=trend.Signal.Value;
                    last+=string.Format(Tr,"\nTüm işitsel uyarılma düzeyleri · 4→5 stres tahmini {0:+0.000000;-0.000000;0.000000}"+
                        " · geçmiş hata (kaynak ayrımı olmadan / ayrımla) {1:0.000000} / {2:0.000000}",
                        q.Adaptive,q.StartError,q.AdaptiveError);
                }
            }
            if(first.Length==0)return last;
            return last.Length==0?first:first+"\n"+last;
        }
        internal static string CourseLine(StressCourse.Reading? reading,double now,bool early=false){
            if(!reading.HasValue)return "";
            var r=reading.Value;
            if(!(now>=r.ConfirmedAt&&now>=r.At&&now-r.At<=SensoryTrace.Expiry))return "";
            string line=(early?"İlk 3 stres ölçümü · orta değer":"İlk 5 stres ölçümü · orta üçünün ortalaması")+
                string.Format(Tr," eksi uçların ortalaması {0:+0.0000;-0.0000;0.0000}",r.Deviation);
            if(!r.Before.HasValue||!r.Before.Value.Comparable)return line;
            var p=r.Before.Value;
            return line+string.Format(Tr," · önceki tahmin {0:+0.0000;-0.0000;0.0000} · geçmiş hata (ilk değer / duyumla) {1:0.0000} / {2:0.0000}",
                p.Adaptive,p.StartError,p.AdaptiveError);
        }
        static string PadInterval(PadOnset.Onset part){
            if(part.LoadedAt==part.ObservedAt)return "aynı karede, arası bilinmiyor";
            if(part.Ticks==0)return "bir sinir adımı tamamlanmadı";
            return string.Format(Tr,"{0:0.#} ms içinde {1} sinapsa varış, {2} aktarma atımı",
                1000*(part.LoadedAt.Value-part.ObservedAt),part.Arrivals,part.Relays);
        }
        static string PadComparison(string side,PadOnset.Onset part){
            if(part.Ticks==0||part.ClearRelays==0&&part.ClearArrivals==0)return "";
            string line=string.Format(Tr,"\n{0} ayakta yeni temas olmasaydı · {1} sinapsa varış, {2} aktarma atımı."+
                "\nAynı bölgede ve anda eşleşen aktarma atımı sayısı {3}.",
                side,part.ClearArrivals,part.ClearRelays,part.Coincident);
            long lead=part.FirstClearRelay-part.FirstRelay;
            if(part.FirstRelay>0&&part.FirstClearRelay>0&&lead!=0)
                line+=string.Format(Tr," Temasla ilk atım {0} ms daha {1}.",Math.Abs(lead),lead>0?"erken":"geç");
            return line;
        }
        internal static string PadOnsetLine(PadOnset touch,double now){
            var skin=touch.UnweighedAt(now);
            if(skin.HasValue){
                string line=string.Format(Tr,"\nDal yüzeyiyle örtüşen yastık bölgeleri · sol {0}/12, sağ {1}/12. Basınç ölçülmedi.",
                    ShiftedSoles.Count(skin.Value&((1<<GripMemory.Pads)-1)),ShiftedSoles.Count(skin.Value>>GripMemory.Pads));
                var totals=touch.RecentSignals(now);
                if(totals.HasValue)line+=string.Format(Tr,
                    "\nSon 250 ms içinde iki ayağın deri sinyalleri · {0} duyusal atım, {1} sinapsa varış, {2} aktarma hücresi atımı.",
                    totals.Value.Emissions,totals.Value.Arrivals,totals.Value.Relays);
                return line;
            }
            var sample=touch.Latest;
            if(!sample.HasValue||!(now>=sample.Value.At&&now-sample.Value.At<=30))return "";
            var p=sample.Value;
            bool left=p.Earliest>=0;
            string order=left||p.Latest<=0?string.Format(Tr,"önce {0}, iki ayak arasında {1:0.#}–{2:0.#} ms",
                left?"sol":"sağ",1000*(left?p.Earliest:-p.Latest),1000*(left?p.Latest:-p.Earliest)):
                "aynı ölçüm aralığında, sıra belirsiz";
            return string.Format(Tr,"\nParmak yastıklarının kendi dalıyla ilk örtüşmesi · {0}."+
                "\nİlk örtüşmeden ilk yük ölçümüne kadar\nSol ayak · {1}\nSağ ayak · {2}",
                order,PadInterval(p.Left),PadInterval(p.Right))+
                PadComparison("Sol",p.Left)+PadComparison("Sağ",p.Right);
        }
        internal static string ReturnLine(HockReturn memory,double now){
            var trial=memory.Latest;
            if(!trial.HasValue||!(now>=trial.Value.At&&now-trial.Value.At<=30))return "";
            var t=trial.Value;
            string line=string.Format(Tr,"\nYükün geri döndüğü ilk ölçüm · {0:0.00} sn önce, sol ayağın payı %{1:0.0}."+
                " Son yüksüz ölçümle arasında {2:0.#} ms var.",now-t.At,100*t.Observed,1000*(t.At-t.LastUnloaded));
            if(t.Prior==0)return line+" Karşılaştırma için ilk örnek.";
            if(!t.Varied)return line+" Önceki örneklerde eklem sinyallerinin katkısını ayırt edecek çeşitlilik yok.";
            return line+string.Format(Tr," {0} önceki örnekle {1:0.#} ms önceki tahmin · "+
                "eklem sinyalleriyle %{2:0.0}, geçmiş ortalamayla %{3:0.0}.",
                t.Prior,1000*(t.At-t.Issued),100*t.Prediction,100*t.Average);
        }
        internal static string HockLine(HockAfferents joint,double now,int side){
            if(!joint.Current(now))return "";
            string line=string.Format(Tr,"\n{0} bacak eklemi · {1:0.0}° açıklık",side==0?"Sol":"Sağ",joint.Radians*180/Math.PI);
            var recent=joint.Recent(now);
            if(!recent.HasValue)return line;
            var w=recent.Value;
            return line+string.Format(Tr," · Son 250 ms içinde {0} duyusal atım, {1} sinapsa varış, "+
                "{2} aktarma hücresi atımı · Göreli sinyal maliyeti {3:0.#}",
                w.Emitted,w.Arrived,w.Relayed,w.Cost(1,2,.5));
        }
        internal static string NeckLine(NeckAfferents neck,double now){
            if(!neck.Current(now))return "";
            long sent=0,received=0,relayed=0,last=0;
            for(int i=0;i<4;i++){
                var c=neck.Read(i);
                sent+=c.Sent;received+=c.Received;relayed+=c.Relayed;last=Math.Max(last,c.Last);
            }
            if(neck.Offset.LengthSquared==0&&(last==0||neck.ElapsedMs-last>250))return "";
            var recent=neck.Recent(now);
            if(!recent.HasValue&&neck.ElapsedMs>=PlantarAfferents.WindowMs)return "";
            if(recent.HasValue){
                var w=recent.Value;
                return string.Format(Tr,"\nBoyun esnemesi · {0:0.0000} model birimi. Son 250 ms içinde "+
                    "{1} duyusal atım, {2} sinapsa varış, {3} aktarma hücresi atımı. Basınç ölçümü yok.",
                    neck.Offset.Length,w.Emitted,w.Arrivals,w.RelayPulses);
            }
            return string.Format(Tr,"\nBoyun esnemesi · {0:0.0000} model birimi. Kesintisiz {1:0.000} sn içinde "+
                "{2} duyusal atım, {3} sinapsa varış, {4} aktarma hücresi atımı. Basınç ölçümü yok.",
                neck.Offset.Length,neck.ElapsedMs*.001,sent,received,relayed);
        }
        static string HeadPass(RailTrace.Region mask){
            if(mask==RailTrace.Region.None)return "yok";
            if(mask==RailTrace.Region.Bill)return "gaga";
            return mask==RailTrace.Region.Crown?"baş":"baş ve gaga";
        }
        internal static string RailShiftLine(RoomTravel.RailShiftReading shift,double now){
            var surfaces=new System.Collections.Generic.List<string>();
            foreach(var kind in new[]{RoomTravel.RailSurfaceKind.WingBox,RoomTravel.RailSurfaceKind.PeerShape,
                RoomTravel.RailSurfaceKind.Fixture,RoomTravel.RailSurfaceKind.Nest,RoomTravel.RailSurfaceKind.Other}){
                if((shift.Surfaces&kind)==0)continue;
                if(kind==RoomTravel.RailSurfaceKind.Fixture&&shift.PeerBowls!=NeighbourHabitat.BowlKind.None){
                    if((shift.PeerBowls&NeighbourHabitat.BowlKind.Food)!=0)surfaces.Add("diğer tüneğin yemliği");
                    if((shift.PeerBowls&NeighbourHabitat.BowlKind.Water)!=0)surfaces.Add("diğer tüneğin suluğu");
                    if((shift.PeerBowls&NeighbourHabitat.BowlKind.Unspecified)!=0)surfaces.Add("diğer tünekteki kap");
                    continue;
                }
                surfaces.Add(kind==RoomTravel.RailSurfaceKind.WingBox?"kanat sınırı":
                    kind==RoomTravel.RailSurfaceKind.PeerShape?"diğer kuşun izdüşümü":
                    kind==RoomTravel.RailSurfaceKind.Fixture?"sabit donanım":
                    kind==RoomTravel.RailSurfaceKind.Nest?"yuva":"diğer yüzey");
            }
            string geometry="";
            if(shift.Level)geometry+="\nGövde yüksekliği korundu. İki bacağın dala erişimi yerleşimden önce kontrol edildi.";
            if(shift.Inset.HasValue){
                var areas=new System.Collections.Generic.List<string>();
                var inset=shift.Inset.Value;
                if((inset&RoomTravel.RailArea.Body)!=0)areas.Add("gövde");
                if((inset&RoomTravel.RailArea.Head)!=0)areas.Add("baş");
                if((inset&RoomTravel.RailArea.Wing)!=0)areas.Add("kanat");
                if((inset&RoomTravel.RailArea.Tail)!=0)areas.Add("kuyruk");
                if((inset&RoomTravel.RailArea.Legs)!=0)areas.Add("bacaklar");
                geometry+="\nDal boyunca yatayda 1 piksel daha az kayılsaydı diğer kuşun kanat sınırıyla örtüşme · "+
                    (areas.Count==0?"yok":string.Join(", ",areas))+".";
                if(shift.InsetSweep)geometry+=" Bu kısa konum geçiş kontrolünde elendi.";
            }
            if(shift.Trace.HasValue){
                var trace=shift.Trace.Value;
                if((trace.Curved|trace.Direct|trace.Shorter)!=RailTrace.Region.None)
                    geometry+="\nBaş duruşu sabit varsayılırsa iki uçta açık kalan kanat sınırlarıyla örtüşme · "+
                        "1 piksel kısa yolda "+HeadPass(trace.Shorter)+", düz yolda "+HeadPass(trace.Direct)+
                        ", dal eğrisinde "+HeadPass(trace.Curved)+". Bunlar olası yollar.";
                if(trace.Curved!=RailTrace.Region.None&&trace.Limit>0){
                    geometry+=string.Format(Tr,"\nBoyun esnemesi için hesaplanan alt sınır · Düz yolda {0:0.00} px, "+
                        "dal eğrisinde {1:0.00} px. Model sınırı {2:0.00} px.",trace.DirectBound,trace.CurvedBound,trace.Limit);
                    if(trace.CurvedBound>trace.Limit)geometry+=" Bu duruşta boynun tek başına esnemesi yetmez.";
                }
            }
            if(shift.Geometry.HasValue){
                var pair=shift.Geometry.Value;
                geometry+=string.Format(Tr,
                    "\nAyak duruşu sabitken iki konumun karşılaştırması · Dal yüzeyine denk gelen parmak bölgeleri {0} → {1} / 24, karşılıklı temas görünen ayaklar {2} → {3} / 2."+
                    " Duruş sabit kalsaydı {4} örnek ahşabın içinde, {5} örnek dal ucunun ötesinde olurdu. Bu hesap yalnızca geometriyi gösterir.",
                    ShiftedSoles.Count(pair.Retained.Surface),ShiftedSoles.Count(pair.Rendered.Surface),
                    pair.Retained.Opposed,pair.Rendered.Opposed,ShiftedSoles.Count(pair.Rendered.Deep),ShiftedSoles.Count(pair.Rendered.PastEnd));
                if(pair.Reach.HasValue){
                    var fit=pair.Reach.Value;
                    geometry+=string.Format(Tr,
                        "\nGövdenin konumu korunduğunda · Dala erişebilecek bacak {0}/2, iki yandan temas edebilecek ayak {1}/2. Gereken en büyük açıklık bacak uzunluğunun %{2:0.0} kadarı.",
                        fit.Reachable,fit.Opposed,100*fit.Longest/BarkReach.Span);
                }
                if(pair.Silhouette.HasValue){
                    var view=pair.Silhouette.Value;
                    geometry+="\nEkranda engellerle örtüşme · Önce "+LegView(view.Held)+", sabit duruşta "+LegView(view.Shown)+
                        ", dala uyarlanmış duruşta "+LegView(view.OnWood)+". Derinlik ve basınç bu karşılaştırmaya dahil değil.";
                    if(pair.Fitted)geometry+=" İki ayağın geometrisi bu karede dala uyarlandı.";
                    geometry+="\nDüz kayma varsayımında yalnız ara konumlarda bir engelle örtüşme · "+
                        LegView(new LegProjection.View{Legs=view.Between})+".";
                    if(view.ClearTail.HasValue)geometry+=string.Format(Tr,
                        " Son örtüşmeden sonra mesafenin %{0:0.0} kadarı kalırdı.",100*view.ClearTail.Value);
                    geometry+=" Ara konumlar gözlenmedi.";
                }
            }
            return string.Format(Tr,"\nDalda dururken son fizik düzeltmesi · {0:0.0} sn önce · Yatay {1:+0.0;-0.0;0} px, dikey {2:+0.0;-0.0;0} px (sağ ve aşağı pozitif).",
                now-shift.At,shift.Offset.X,shift.Offset.Y)+
                (surfaces.Count>0?" Çakışan sınırlar · "+string.Join(", ",surfaces)+".":"")+
                (shift.AfterWing?" Önceki ölçümde kanat teması belirsizdi.":"")+geometry;
        }
        internal static string BurstLine(PlantarAfferents pads,double now){
            if(!pads.Ready(now))return "";
            string line="";
            for(int foot=0;foot<2;foot++){
                var next=pads.Persistence(foot);
                if(next.Compared>0)line+=string.Format(Tr,
                    "\n{0} ayak · Sonraki ölçümde basıncı süren parmak payı · {1} tahmin"+
                    " · Ortalama kare hata · Geçmiş {2:0.0000} · Basınç düşüşüyle {3:0.0000}"+
                    " · Ölçüm süresini de katınca {4:0.0000}",
                    foot==0?"Sol":"Sağ",next.Compared,next.PriorMse,next.ForecastMse,next.TimedMse);
                var m=pads.Bursts(foot);
                var a=m.Timing;
                if(a.Compared>0)line+=string.Format(Tr,
                    "\n{0} ayak · İlk atımdan 32 ms sonrasına kadar kalan maliyet · {1} tahmin"+
                    " · Ortalama kare hata · Eşit dağılım {2:0.00} · Öğrenilen zamanlama {3:0.00}",
                    foot==0?"Sol":"Sağ",a.Compared,a.UniformMse,a.TimedMse);
                if(a.Compared>0)line+=string.Format(Tr,
                    "\nBasınç başlangıcıyla ilk atım arasındaki süre · {0} tahminde geçmiş eşleşti"+
                    " · Tüm tahminlerde ortalama kare hata {1:0.00}"+
                    " · Sürenin payını önceki hatalardan öğrenince {2:0.00}"+
                    " · İlk röle atımlarını sinapslardan hesaplayınca {3:0.00}"+
                    " · Sonraki basıncın olası etkisiyle {4:0.00}",
                    a.Matched,a.LagMse,a.CalibratedMse,a.WithRelaysMse,a.BoundedMse);
                if(a.Compared>0)line+=string.Format(Tr,
                    "\n{0} ayak · Aynı tahminlerde ortalama kare hata · Yalnız alt sınır {1:0.00}"+
                    " · Düzeltmenin payını geçmiş hatalardan öğrenince {2:0.00}",
                    foot==0?"Sol":"Sağ",a.MinimumOnlyMse,a.AdaptiveMse);
                if(a.Compared>0)line+=string.Format(Tr,
                    "\n{0} ayak · Sonraki basınç sıfır varsayılırsa ortalama kare hata {1:0.00}"+
                    " · Önceki tahminle eşit pay {2:0.00} · Payı öğrenince {3:0.00}",
                    foot==0?"Sol":"Sağ",a.ReleasedMse,a.HalfReleaseMse,a.WithReleaseMse);
                if(a.PressureCompared>0)line+=string.Format(Tr,
                    "\n{0} ayak · Kalan sinyal maliyeti · Aynı {1} tahminde ortalama kare hata"+
                    " · Zamanlama {2:0.00} · Ortalama sapma düzeltilince {3:0.00}"+
                    " · Beklenen parmak yükü de katılınca {4:0.00}",
                    foot==0?"Sol":"Sağ",a.PressureCompared,a.BeforeMse,a.BiasMse,a.PressureMse);
                if(m.Compared==0)continue;
                line+=string.Format(Tr,
                    "\n{0} ayak · Veri geldikten sonraki 32 ms için {1} tahmin · Ortalama kare hata (sinyal maliyeti²)"+
                    " · Genel {2:0.00} · Parmak basıncına göre {3:0.00}",
                    foot==0?"Sol":"Sağ",m.Compared,m.BaselineMse,m.ConditionalMse);
            }
            return line;
        }
        internal static string SupportLine(PlantarAfferents pads,double now){
            var value=pads.SupportAt(now,PlantarAfferents.WindowMs);
            if(!value.HasValue||value.Value.Rising==0)return "";
            var a=value.Value;
            return string.Format(Tr,
                "\nSon 250 ms · {0} artış atımının {1} tanesinde aynı parmakta basınç girdisi sıfırdı."+
                "\nArtış atımları · Ara değerle {2} · Aralık ortalamasıyla {3} · Ölçüm anında {4}"+
                "\nAtım tek başına dalın kavrandığını göstermez.",
                a.Rising,a.WithoutPressure,a.Interpolated,a.Means,a.Rising-a.Interpolated-a.Means);
        }
        internal static string DemandLine(PlantarAfferents pads){
            if(!pads.LastDemand.HasValue)return "";
            var last=pads.LastDemand.Value;
            var a=last.Left;var b=last.Right;
            var forecast=pads.Work.Last;
            string expected=forecast.HasValue&&forecast.Value.Known?string.Format(Tr,
                "\nAralık başında beklenen maliyet {0:0.#} / {1:0.#} birim",
                forecast.Value.Left.Expected,forecast.Value.Right.Expected):"";
            if(forecast.HasValue&&forecast.Value.Allowance.HasValue){
                var p=forecast.Value;
                expected+=string.Format(Tr,
                    "\n{0} eski tahmine göre hata payı {1:0.#} · Bu kez en büyük eksik tahmin {2:0.#} birim",
                    p.EarlierErrors,p.Allowance.Value,p.Shortfall(last));
            }
            return string.Format(Tr,
                "\nSon tamamlanan 125 ms · {0} ms önce bitti · Sol / sağ"+
                "\nYeni atım {1} / {2} · Önceden yola çıkan {3} / {4} · Sonda iletimde {5} / {6}"+
                "\nGöreli duyu maliyeti {7:0.#} / {8:0.#} birim",
                pads.ElapsedMs-last.EndMs,a.Emitted,b.Emitted,a.CarriedIn,b.CarriedIn,
                a.InTransit,b.InTransit,a.Cost(1,2,.5),b.Cost(1,2,.5))+expected;
        }
        internal static string ChangeLine(ToeSequence.ChangeForecast changes){
            if(changes.Scored==0)return "";
            return string.Format(Tr,
                "\nBasınç değişiminden sonraki 125 ms · {0} karşılaştırma · Ayak başına yeni duyu atımı tahmininde ortalama mutlak hata"+
                "\nHangi ayak değişti {1:0.00} · Basınç hangi ayakta arttı {2:0.00} · Artış ve azalış birlikte {3:0.00}\nÖnceki 125 ms’deki sürekli bası sinyaliyle {4:0.00} · İki ayağın geçmişiyle {5:0.00} · Son benzer olaylara daha çok ağırlık verince {6:0.00}\nİki tahmini geçmiş hatalarına göre birleştirince {7:0.00}",
                changes.Scored,changes.ActiveError,changes.RisingError,changes.SignedError,changes.AdjustedError,changes.PairedError,changes.RecentError,changes.CombinedError);
        }
        internal static string UpcomingLine(PlantarAfferents pads){
            var forecast=pads.Opposite.Upcoming();
            if(!forecast.HasValue)return "";
            var p=forecast.Value;
            var incoming=pads.DueFromQueue(p.Foot,p.NearMs);
            string line=string.Format(Tr,"\n{0} ayakta henüz artış yok · Geçen süre {1} ms",
                p.Foot==0?"Sol":"Sağ",p.Elapsed);
            if(incoming.HasValue)line+=string.Format(Tr," · Süre içinde ulaşacak {0} sinyal yolda",incoming.Value);
            if(p.Support==0)line+=" · Benzer geçmiş yok";
            else line+=string.Format(Tr,"\nYalnız geçmişle ({0} gözlem) · Sonraki {1} ms içinde {2:P1} · 125. ms sonuna kadar {3:P1}",
                p.Support,p.NearMs,p.Near,p.ByEnd);
            var projection=pads.ProjectWithBounds();
            if(!projection.HasValue)return line;
            var q=projection.Value;
            line+=string.Format(Tr,"\nMevcut sinyallerle sonraki {0} ms · {1}",p.NearMs,
                q.Prefix.FirstMs==0?"Artış atımı yok":q.Prefix.FirstMs+" ms sonra ilk artış atımı");
            if(q.Fourth.HasValue){
                var edge=q.Fourth.Value;
                line+=" · 4. adımda "+(edge.RequiredRising!=0?"artış atımı var":
                    edge.PossibleRising==0?"artış atımı yok":"atım yeni basınca bağlı");
            }
            if(q.LaterSupport.HasValue)line+=q.ByEnd.HasValue?
                string.Format(Tr," · Kalan {0} örnekle 125. ms sonuna kadar {1:P1}",q.LaterSupport,q.ByEnd):
                " · Kalan süre için örnek yok";
            return line;
        }
        internal static string AcrossLine(ToeSequence.AcrossFeet memory){
            var loss=memory.Mean;
            if(!loss.HasValue&&memory.Completed==0&&memory.Bilateral==0)return "";
            string counts=string.Format(Tr,
                "\n125 ms içinde diğer ayakta artış · {0} tek taraflı başlangıç · {1} ortak başlangıç dışarıda",
                memory.Completed,memory.Bilateral);
            var timing=memory.MeanTransitTiming;
            if(timing.HasValue)counts+=string.Format(Tr,
                "\nDiğer ayağın ilk artış zamanı · {0} karşılaştırma · 1–125 ms ortalama hata"+
                "\nAynı başlangıçta {1:0.0000} · Yoldaki duyu sinyalini de hesaba katınca {2:0.0000}",
                memory.TransitScored,timing.Value.Pooled,timing.Value.ByLead);
            if(memory.Buffered>0){
                counts+=string.Format(Tr,"\nPakette bekleyen {0} başlangıç · İkinci yanıt zaten ulaşmış {1}",
                    memory.Buffered,memory.AlreadySeen);
                if(memory.FutureScored>0)counts+=string.Format(Tr,
                    "\nPaket sonrasına ait {0} tahmin · İlk hata {1:0.0000} · Sessiz geçen süreyle {2:0.0000}",
                    memory.FutureScored,memory.FutureOriginal,memory.FutureConditional);
            }
            var joint=memory.MeanResponse;
            if(joint.HasValue)counts+=string.Format(Tr,
                "\nTam ölçümde ikinci ayak · {0} pencere, {1} artışsız"+
                "\nTahmin hatası · Önceki yük hesaba katılmadan / katılarak"+
                "\nArtış olasılığı {2:0.000} / {3:0.000} · İlk gruptaki parmaklar {4:0.000} / {5:0.000}"+
                "\nAynı yükte farklı başlangıçlar · Artış tahmin hatası (tüm geçmiş / yakın / birleşik) {6:0.000} / {7:0.000} / {8:0.000}"+
                "\nDeneyime göre ağırlıklandırılmış hata · Artış {9:0.000} · Parmaklar {10:0.000}",
                memory.KnownWindows,memory.QuietWindows,joint.Value.Any,joint.Value.LoadedAny,
                joint.Value.Joint,joint.Value.LoadedJoint,joint.Value.LongLoss,joint.Value.ShortLoss,joint.Value.MixedLoss,
                joint.Value.CueLoss,joint.Value.CueJoint);
            var transfer=memory.MeanTransfer;
            if(transfer.HasValue)counts+=string.Format(Tr,
                "\nYeni tarafta ilk yanıt hatası · Bu ayak / ayna / öğrenilen bağ / birleşik / yakın hatalarla · {0:0.000} / {1:0.000} / {2:0.000} / {3:0.000} / {4:0.000} ({5} olay)",
                transfer.Value.Side,transfer.Value.Mirror,transfer.Value.Learned,transfer.Value.Combined,transfer.Value.Discounted,memory.Transfers);
            if(!loss.HasValue)return counts;
            var first=memory.MeanFirstLoss;
            string order=first.HasValue?string.Format(Tr,
                "\nİlk yanıtı veren parmaklar · ortalama hata · {0:0.000} / {1:0.000} / {2:0.000} ({3} olay)",
                first.Value.Pooled,first.Value.ByLead,first.Value.Recent,memory.FirstScored):"";
            var prior=memory.MeanContextLoss;
            if(prior.HasValue)order+=string.Format(Tr,
                "\nİlk yanıt hatası · İlk grup / önceki basıyla / yakın geçmiş · {0:0.000} / {1:0.000} / {2:0.000} ({3} olay)",
                prior.Value.Pooled,prior.Value.ByLead,prior.Value.Recent,memory.ContextScored);
            return counts+string.Format(Tr,
                "\nTahmin hatası (0 en iyi) · Ayak / ilk parmak grubu / yakın geçmiş · {0:0.000} / {1:0.000} / {2:0.000} ({3} olay)",
                loss.Value.Pooled,loss.Value.ByLead,loss.Value.Recent,memory.Scored)+string.Format(Tr,
                "\nİlk yanıt zamanı · 1–125 ms ortalama hata · {0:0.000} / {1:0.000} / {2:0.000}",
                memory.MeanTiming.Value.Pooled,memory.MeanTiming.Value.ByLead,memory.MeanTiming.Value.Recent)+
                string.Format(Tr,"\nDiğer ayağın dört parmağı · ortalama hata · {0:0.000} / {1:0.000} / {2:0.000}",
                    memory.MeanDigitLoss.Value.Pooled,memory.MeanDigitLoss.Value.ByLead,memory.MeanDigitLoss.Value.Recent)+order;
        }
        static string PairLine(ToeSequence sequence){
            var loss=sequence.MeanPair;
            if(!loss.HasValue)return "–";
            return string.Format(Tr,"{0:0.000} / {1:0.000} ({2} olay)",
                loss.Value.Independent,loss.Value.Joint,sequence.PairScored);
        }
        static string SequenceLine(ToeSequence sequence,bool timing=false){
            var loss=timing?sequence.MeanTiming:sequence.Mean;
            if(!loss.HasValue)return "–";
            return string.Format(Tr,"{0:0.000} / {1:0.000} / {2:0.000} ({3} olay)",
                loss.Value.Pooled,loss.Value.ByLead,loss.Value.Recent,sequence.Scored);
        }
        static string BillRange(BillContrast c){
            if(!c.Changed)return "—";
            return string.Format(Tr,"[{0:0.000} … {1:0.000}]",c.Low,c.High);
        }
        static string BillLines(BillSense bill){
            string line=bill.Contact.HasValue?ContactLine(bill):"";
            var lift=bill.Lift;
            if(lift.Count>0){
                const double units=100/(2*PerchFurniture.RimRadius);
                line+=string.Format(Tr,"\nSon gaga yükselişi · kap çapının %{0:0.0} kadarı (gövde açısı değişimi {1:0.0}°)"+
                    "\nKap çapına göre yüzde · leğen kemiği {2:0.0} · gövde dönüşü {3:0.0} · boyun {4:0.0}",
                    lift.Rise*units,lift.Angle,lift.Base*units,lift.Rotation*units,lift.Neck*units);
                if(lift.Error.HasValue)line+=string.Format(Tr,
                    "\nÖnceki yükselişlerin ortalamasından farkı · {0:+0.0;-0.0;0.0} puan"+
                    "\nBirbirini dengeleyen hareket farkları · kap çapının %{1:0.0} kadarı",
                    lift.Error.Value*units,lift.Cancelled.Value*units);
            }
            var gaps=bill.Pauses;
            if(gaps.Count>0){
                line+=string.Format(Tr,"\nGaga ile yem yüzeyi arasında son temassız süre · yaklaşık {0:0}–{1:0} ms ({2} tam ara)",
                    gaps.Low*1000,gaps.High*1000,gaps.Count);
                if(gaps.Count>1)line+=gaps.MinimumSpread>=.001?
                    string.Format(Tr," · En uzun ve en kısa ara arasında en az {0:0} ms var",Math.Floor(gaps.MinimumSpread*1000)):
                    " · 1 ms veya daha büyük fark kesin değil";
            }
            if(!bill.Adaptation.HasValue)return line;
            var a=bill.Adaptation.Value;
            // Hide tails that round to zero only in the tooltip.
            if(!(a.Fixed.Changed&&(a.Fixed.High>=.0005||a.Fixed.Low<=-.0005))&&
               !(a.Flexible.Changed&&(a.Flexible.High>=.0005||a.Flexible.Low<=-.0005)))return line;
            return line+"\nGaga değişim sinyali · Sabit "+BillRange(a.Fixed)+" · Esneyen "+BillRange(a.Flexible)+
                "\nArtı kesişme, eksi ayrılma. Çizgi henüz değişim gözlenmediğini gösterir.";
        }
        internal static string FootLine(PlantarAfferents.FootTiming feet){
            string line=RelayLine(feet.Both);
            if(feet.Both.Pulses==0)return line;
            return line+string.Format(Tr,
                "\nSol {0} · Sağ {1} · İki ayakta eşzamanlı {2} ms",feet.Left,feet.Right,feet.JointMs)+
                (feet.Similarity.HasValue?string.Format(Tr," · Zaman benzerliği (12 ms) {0:0.000}",feet.Similarity):"");
        }
        internal static string RelayLine(PlantarAfferents.RelayTiming sample){
            if(!sample.FirstMs.HasValue)return "Atım yok";
            if(sample.ActiveMs==1)return string.Format(Tr,"{0}. ms’de {1} atım",sample.FirstMs,sample.Pulses);
            return string.Format(Tr,"{0}. ve {1}. ms · {2} ayrı ms içinde {3} atım",
                sample.FirstMs,sample.LastMs,sample.ActiveMs,sample.Pulses);
        }
        static string ReleaseLine(PlantarAfferents pads,double now,int foot){
            var window=pads.ReleaseAt(now,foot,0);
            if(!window.HasValue)return "–";
            var sample=window.Value;
            string mean=sample.Mean.HasValue?sample.Mean.Value.ToString("0.000",Tr):"–";
            string other=sample.ActivityMean.HasValue?sample.ActivityMean.Value.ToString("0.000",Tr):"–";
            return sample.Emitted+" gönderim, "+sample.Arrivals+" giriş, "+mean+" / "+other+" ağırlık, "+sample.RelayPulses+" / "+sample.ActivityPulses+" çıkış";
        }
        static string DigitLine(PlantarAfferents pads,double now,int foot,bool rising){
            string[] values=new string[4];
            for(int d=0;d<values.Length;d++){
                var sample=pads.DigitAt(now,foot,d,rising?1:0);
                if(!sample.HasValue)return "ölçüm bekleniyor";
                var train=sample.Value;
                values[d]=!rising?train.Pulses.ToString(Tr):
                    train.FirstMs.HasValue?train.FirstMs.Value.ToString(Tr):"–";
            }
            return string.Join(" · ",values);
        }
        static string PlaceName(Place p){
            switch(p){
                case Place.Yemlik:return "Yemlik";
                case Place.Suluk:return "Suluk";
                case Place.Oyuncak:return "Halka";
                case Place.Bulusma:return "Buluşma noktası";
                default:return "Tünek";
            }
        }
    }

    public sealed partial class Host
    {
        readonly PanelAccess panelAccess;
        CareSignals careSignals {get{return panelAccess.Signals;}}
        CareWindow careWindow {get{return panelAccess.Current;}}
        CareReading ReadCare(){
            var utc=DateTime.UtcNow;var view=Camera.Observation;
            var reading=CareReading.Read(Bird,utc,careSignals,shown&&Fresh(),Voice.CanListen,
                Camera.LastObservation,view.HasValue?view.Value.Count:0,watchRequested,cover.Covered,
                ScreenSense.HasFrame?eyeFlock.At:DateTime.MinValue,eyeFlock.Visible.Length);
            RecognitionFlow.Describe(reading,Camera,Bird);
            var forms=Bird.Mind.Vision.Forms;
            if(reading.Live&&!Bird.Paused&&Bird.Action!=Act.Uyuyor){
                var hidden=Bird.Attention.Language.Covered.Hidden(utc);
                if(hidden.Length>0)reading.Objects+="\nAz önce görüldü, şimdi örtülü · "+
                    String.Join(", ",hidden.Select(CareReading.ClassName));
                foreach(int kind in hidden){
                    var appearance=Bird.Attention.Language.Covered.HiddenAppearanceForecast(kind,utc);
                    if(appearance.HasValue)reading.Objects+="\nBellek tahmini · "+CareReading.ClassName(kind)+
                        " şimdi açığa çıkarsa renginin ve dış hattının önceki görünüme benzeme olasılığı %"+
                        Math.Round(100*appearance.Value)+".";
                    var forecast=Bird.Attention.Language.Covered.HiddenAreaForecast(kind,utc);
                    if(!forecast.HasValue||forecast.Value==0)continue;
                    reading.Objects+="\nBellek beklentisi · "+CareReading.ClassName(kind)+" yeniden göründüğünde görüntüde "+
                        (forecast>0?"daha fazla":"daha az")+" yer kaplayabilir.";
                }
            }
            var input=Bird.Mind.Vision.Spatial.Last;
            if(input!=null&&input.Current(utc)&&forms.Observed>0)
                reading.Forms=forms.Familiar+" / "+forms.Observed+" tanıdık 3B görünüm"+
                    (forms.Shifted>0?" · "+forms.Shifted+" olası eşleşme (kayma hesabı)":"")+
                    (forms.PossibleBehind>0?" · "+forms.PossibleBehind+" olası eşleşme (kısmen örtülü)":"")+
                    (forms.PossibleTurn>0?" · "+forms.PossibleTurn+" olası eşleşme (dönüş tahmini)":"")+
                    (forms.TurnSupported>0?" · "+forms.TurnSupported+" konum tahminiyle uyumlu":"")+
                    (forms.TurnConflicted>0?" · "+forms.TurnConflicted+" konum tahminiyle çelişiyor":"");
            if(reading.Live&&input!=null&&input.Current(utc)&&Bird.Mind.Vision.Support.Recalling){
                reading.Objects+="\nAz önce görülen desteğin yeri kısa süreli bellekte.";
                var expectation=Bird.Mind.Vision.Support.Expectation(Bird.Mind.Vision.Continuity);
                if(expectation.HasValue)reading.Objects+=" Aynı yerde yeniden görme beklentisi %"+Math.Round(100*expectation.Value)+".";
            }
            return reading;
        }
        void ShowCare(){
            if(Quitting)return;
            if(!shown||!permitted){
                openWhenReady=true;
                var consent=Application.Current.Windows.OfType<StartupConsent>().FirstOrDefault();
                if(consent!=null)PanelAccess.Reveal(consent);
                return;
            }
            panelAccess.Open();
        }
        string Maintain(CareTask task){
            if(Quitting||!shown||!Fresh()||!DishCare.Apply(Bird,task))return "İşlem yapılmadı. Kapları ve bağlantıyı kontrol et.";
            if(task==CareTask.Clean)Habitat.InvalidateTraces();
            try{store.Save(Bird);}
            catch(Exception){return "Uygulandı. Kayıt yazılamadı, otomatik kayıt tekrar deneyecek.";}
            return new[]{"Pelet eklendi.","Sebze yenilendi.","Meyve yenilendi.","Ceviz yenilendi.","Yemlik yenilendi.","Su tazelendi.","Tünek temizlendi."}[(int)task];
        }
    }
}
