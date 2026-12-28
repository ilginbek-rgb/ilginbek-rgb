using System;
using System.Windows;

namespace Tunek
{
    public static partial class Checks
    {
        static void IndependentBodyInputs(){
            int runs=0,compared=0,faceLeads=0,touchLeads=0;
            foreach(int hz in new[]{20,40,60,120})foreach(int fps in new[]{2,4,5,10})
            foreach(double motion in new[]{0,.08,.25,.5,.8,1.0})
            foreach(double speed in new[]{.25,.75,1.5,2.5})
            foreach(var site in new[]{ContactSite.Head,ContactSite.Beak}){
                // Identical clocks, trajectories and face presence. Remove
                // motion from one control and surface contact from the other.
                var birds=new[]{Fresh(),Fresh(),Fresh()};
                for(int i=0;i<=hz*7;i++){
                    double t=i/(double)hz,at=100+t;
                    int frame=(int)Math.Floor(t*fps+1e-9);
                    for(int k=0;k<3;k++){
                        var b=birds[k];SetAuditoryTime(b,at);
                        b.PersonSeen=true;b.FaceArea=.05;
                        b.FaceX=k==1?0:motion*(frame%2)/(.75*fps);
                        bool brushing=k!=2&&t>=6&&t<=6.3;
                        b.Attention.Touch.Sample(new Point(t*100*speed,0),100,brushing?0:1,
                            brushing?site:ContactSite.None,at);
                        b.Attention.BodySense.Sample(b,at,true,true,new FaceObservation(100+frame/(double)fps,1,1));
                    }
                    if(t<6)continue;
                    double combined=birds[0].Attention.BodySense.Activation(at);
                    double touch=birds[1].Attention.BodySense.Activation(at);
                    double face=birds[2].Attention.BodySense.Activation(at);
                    if(Math.Abs(combined-Math.Max(touch,face))>1e-10||!(combined>=0&&combined<=1))
                        throw new Exception("Ortak beden uyarımı "+hz+" / "+fps+" / "+motion+" / "+speed+" / "+site);
                    if(touch>face+1e-6)touchLeads++;
                    if(face>touch+1e-6)faceLeads++;
                    compared++;
                }
                var bird=birds[0];var body=bird.Attention.BodySense;
                body.Sample(bird,107.01,false,false);
                bird.PersonSeen=false;bird.FaceArea=0;
                body.Sample(bird,107.02,true,false);
                body.Sample(bird,107.05,true,false);
                if(body.Activation(107.05)!=0||bird.Seed!=77||bird.Action!=Act.Bakiniyor||bird.VocalMotif!=0)
                    throw new Exception("Kesintiden sonra duyum kaldı veya seçim değişti");
                runs++;
            }
            Check(runs==768&&compared==46848&&touchLeads>0&&faceLeads>0,
                "768 birleşimde yüz hareketine alışma ve dokunma birbirini zayıflatmıyor, ortak uyarım fazladan artmıyor");
        }
    }
}
