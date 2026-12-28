# Windows PowerShell 5.1. Use the directory printed by build.ps1 -Test.
# Compare the compiled edge tests with polygon clipping in a fresh process.
param([Parameter(Mandatory=$true)][string]$ChecksFolder)
$ErrorActionPreference = 'Stop'
$file=(Resolve-Path -LiteralPath (Join-Path $ChecksFolder 'Dogrulama.exe')).ProviderPath
$tests=[Reflection.Assembly]::LoadFrom($file)
$edge=$tests.GetType('Tunek.PeerPose',$true).GetMethod('Interior',[Reflection.BindingFlags]'Static,NonPublic')
$rect=$tests.GetType('Tunek.NeighbourHabitat',$true).GetMethod('Penetrates',[Reflection.BindingFlags]'Static,NonPublic')
if(!$edge -or !$rect){throw 'Build the version with PeerPose.cs first.'}
Add-Type -AssemblyName WindowsBase
$definition=@'
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
public static class JakoPoseArea {
    delegate bool Edge(Point a,Point b,Rect r);
    delegate bool Bounds(Rect a,Rect b);
    // Clip the polygon against each of the four sides, keeping boundary
    // points. The resulting area decides whether a corner counts.
    static List<Point> Half(List<Point> source,Func<Point,double> distance){
        var result=new List<Point>();
        if(source.Count>0){
            var prev=source[source.Count-1];double before=distance(prev);
            foreach(var next in source){
                double after=distance(next);
                if((before<0)!=(after<0))result.Add(prev+(next-prev)*(before/(before-after)));
                if(after>=0)result.Add(next);
                prev=next;before=after;
            }
        }
        return result;
    }
    static bool Area(Point a,Point b,Point c,Rect r){
        var p=new List<Point>{a,b,c};
        p=Half(p,v=>v.X-r.Left);p=Half(p,v=>r.Right-v.X);
        p=Half(p,v=>v.Y-r.Top);p=Half(p,v=>r.Bottom-v.Y);
        double total=0;
        for(int i=1;i+1<p.Count;i++)total+=Vector.CrossProduct(p[i]-p[0],p[i+1]-p[0]);
        return Math.Abs(total)>1e-10;
    }
    public static string Verify(MethodInfo edge,MethodInfo rect){
        var side=(Edge)Delegate.CreateDelegate(typeof(Edge),edge);
        var overlap=(Bounds)Delegate.CreateDelegate(typeof(Bounds),rect);
        var rand=new Random(478);
        int hit=0,miss=0,fail=0;
        Func<Point> point=()=>new Point(rand.Next(-300,301)*.25,rand.Next(-300,301)*.25);
        for(int n=0;n<200000;n++){
            var rect0=new Rect(point(),point());
            if(rect0.Width==0||rect0.Height==0){n--;continue;}
            var a=point();var b=point();var c=point();
            // Include exact corner and edge contacts in addition to
            // unconstrained quarter-pixel coordinates.
            if(n%7==0)a=rect0.TopRight;
            if(n%11==0)b=rect0.BottomRight;
            var expected=Area(a,b,c,rect0);
            var extent=new Rect(a,b);extent.Union(c);
            var sign=Vector.CrossProduct(b-a,c-a);
            if(sign<0){var swap=b;b=c;c=swap;}
            var observed=sign!=0&&overlap(extent,rect0)&&side(a,b,rect0)&&side(b,c,rect0)&&side(c,a,rect0);
            if(expected)hit++;else miss++;
            if(observed!=expected)fail++;
        }
        if(fail!=0)throw new InvalidOperationException(fail+" area disagreements");
        return "Clipped area | "+hit+" positive, "+miss+" zero, no disagreements.";
    }
}
'@
if(!('JakoPoseArea' -as [type])){
    Add-Type -ReferencedAssemblies ([System.Windows.Rect].Assembly.Location) -TypeDefinition $definition
}
[JakoPoseArea]::Verify($edge,$rect)
