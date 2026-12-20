// Caldas launcher, GPL-3.0-or-later
using System;
using System.Windows;
using System.Windows.Media;

namespace Caldas;
internal sealed partial class Launcher {
    const string Pink="#FF6CBC", Aqua="#50EEE6", Violet="#AD83FF";

    static LinearGradientBrush Fade(string from,string to,bool vertical=false) {
        var brush=new LinearGradientBrush(Paint(from).Color,Paint(to).Color,vertical?90:0);
        brush.Freeze();
        return brush;
    }

    static LinearGradientBrush Spectrum() {
        var brush=new LinearGradientBrush {StartPoint=new Point(0,0),EndPoint=new Point(1,0)};
        brush.GradientStops.Add(new GradientStop(Paint(Pink).Color,0));
        brush.GradientStops.Add(new GradientStop(Paint(Violet).Color,.51));
        brush.GradientStops.Add(new GradientStop(Paint(Aqua).Color,1));
        brush.Freeze();
        return brush;
    }

    // Only used when there is no local cover. A single static drawing, no frame timer.
    static readonly Lazy<DrawingBrush> Coast=new(DrawCoast);
    static DrawingBrush DrawCoast() {
        var scene=new DrawingGroup {ClipGeometry=new RectangleGeometry(new Rect(0,0,1150,550))};
        using(var dc=scene.Open()) {
            var rng=new Random(81);
            void Fill(Brush brush,double x,double y,double w,double h) =>
                dc.DrawRectangle(brush,null,new Rect(x,y,w,h));
            Fill(Fade("#100F37","#763385",true),0,0,1150,550);
            var glow=new RadialGradientBrush(Paint("#F9FC458E").Color,Paint("#00F522A9").Color);
            dc.DrawEllipse(glow,null,new Point(827,333),542,324);
            var star=Paint("#98F6F1FF");
            for(int i=0;i<145;i++) {
                double x=rng.Next(1150), y=rng.Next(290), r=rng.NextDouble()+.25;
                dc.DrawEllipse(star,null,new Point(x,y),r,r);
                if(i%19==0) {
                    Fill(star,x-.55,y-4,1.1,8);
                    Fill(star,x-3,y-.55,6,1.1);
                }
            }

            // The gaps widen towards the horizon.
            var bands=new GeometryGroup();
            bands.Children.Add(new RectangleGeometry(new Rect(654,82,342,132)));
            for(int i=0,y=217;i<9;i++,y+=19)
                bands.Children.Add(new RectangleGeometry(new Rect(654,y,342,16-i)));
            dc.PushClip(bands);
            dc.DrawEllipse(Fade("#FFE2ED","#FF279D",true),null,new Point(825,252),162,162);
            dc.Pop();

            var cyan=Paint(Aqua);
            var pink=Paint(Pink);
            var lit=Paint("#ACDAC4FF");
            var ink=Paint("#0A0A22");
            void Skyline(int far,Brush wall,Brush side) {
                for(int x=0;x<1150;) {
                    int w=rng.Next(20,54), h=rng.Next(22,140);
                    if(x>735&&x<930)h/=3;
                    int y=385-h+far;
                    Fill(wall,x,y,w,390-y);
                    Fill(side,x+w-8,y,8,390-y);
                    var light=rng.Next(2)==0?cyan:pink;
                    if(h>99) {
                        Fill(wall,x+w/3,y-10,w/2,10);
                        Fill(wall,x+w/2,y-36,2,34);
                        Fill(light,x+w/2,y-36,2,3);
                    }
                    if(far==0) {
                        if(h>80)Fill(light,x,y+1,w-8,1.4);
                        for(int i=x+4;i<x+w-10;i+=6)
                            for(int j=y+7;j<382;j+=7)
                                if(rng.Next(5)==0)Fill(rng.Next(4)==0?light:lit,i,j,3,1.6);
                    }
                    x+=w+rng.Next(4);
                }
            }
            Skyline(-16,Paint("#693779"),Paint("#552F78"));
            Skyline(0,Paint("#191439"),Paint("#2D2055"));
            Fill(Fade("#462461","#0E1032",true),0,385,1150,165);
            Fill(ink,0,382,1150,6);
            var shimmer=new[]{Paint("#99FF64BA"),Paint("#9D72E5EF"),Paint("#B5806CF0")};
            for(int i=0;i<270;i++) {
                int y=rng.Next(155), column=rng.Next(5);
                double x=545+column*136+rng.Next(-30-y/3,31+y/3);
                Fill(shimmer[column%3],x,390+y,rng.Next(4,23)+y*.2,1.2);
            }
            Fill(Fade("#000C0C26","#DB0C0D25",true),0,390,1150,160);
            Palm(dc,1086,158,1.16,ink);
            Palm(dc,965,339,.59,ink);
            Fill(Fade("#FF10102E","#0010102E"),0,0,765,550);
        }
        var brush=new DrawingBrush(scene) {
            ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(0,0,1150,550),Stretch=Stretch.Fill
        };
        brush.Freeze();
        return brush;
    }

    static void Palm(DrawingContext dc,double x,double y,double scale,Brush ink) {
        dc.PushTransform(new TranslateTransform(x,y));
        dc.PushTransform(new ScaleTransform(scale,scale));
        dc.DrawGeometry(ink,null,Geometry.Parse("M-4,0 Q49,156 -11,370 L20,370 Q70,151 4,0 Z"));
        // Each frond follows a quadratic arc, with split leaflets along its edges.
        foreach(var (length,rise,angle,mirror) in new (int,int,int,int)[]{
            (180,73,4,-1),(119,50,45,-1),(158,64,-25,-1),(122,38,-57,-1),
            (150,65,-21,1),(135,47,19,1),(138,49,61,1),(105,28,-52,1)}) {
            dc.PushTransform(new ScaleTransform(mirror,1));
            dc.PushTransform(new RotateTransform(angle));
            Point At(double t)=>new(length*t, t*(rise*2.7*t-rise*2.2));
            var leaf=new StreamGeometry();
            using(var path=leaf.Open()) {
                path.BeginFigure(new Point(0,0),true,true);
                path.QuadraticBezierTo(new Point(length*.5,-rise*1.1),At(1),true,false);
                for(int i=22;i>=1;i--) {
                    double t=i/23.0, depth=Math.Sin(Math.PI*t)*24;
                    path.LineTo(At(t)+new Vector(depth*.41,depth),true,false);
                    path.LineTo(At(t-.03)+new Vector(0,depth*(i%4==0?.12:.56)+3),true,false);
                }
            }
            dc.DrawGeometry(ink,null,leaf);
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }
}
