using System;
using ValheimHUD;

static class Program
{
    static int checks;
    static void Check(bool value,string label)
    {
        checks++;
        if (!value) throw new Exception(label);
    }
    static void Main()
    {
        Check(SummonPolicy.Identify("Skeleton_Friendly")==SummonKind.Skeleton,"skeleton");
        Check(SummonPolicy.Identify("Wolf_spiritcaller")==SummonKind.Wolf,"wolf");
        Check(SummonPolicy.Identify("Boar_spiritcaller")==SummonKind.Boar,"boar");
        Check(SummonPolicy.Identify("Moose_spiritcaller")==SummonKind.Moose,"moose");
        Check(SummonPolicy.Identify("Bjorn_spiritcaller")==SummonKind.Bear,"bear");
        foreach(var name in new[]{"Skeleton","Wolf","Boar","Moose","Bjorn","Troll_Summoned",""})
            Check(SummonPolicy.Identify(name)==SummonKind.Unknown,"not a supported summon: "+name);
        Check(SummonPolicy.Belongs("Andy","Andy",false,false),"local follower");
        Check(!SummonPolicy.Belongs("Other","Andy",true,false),"changed follow target");
        Check(!SummonPolicy.Belongs("Andy","Andy",true,true),"ambiguous local name");
        Check(!SummonPolicy.Belongs("","Andy",false,false),"unknown stayer");
        Check(SummonPolicy.Belongs("","Andy",true,false),"previously observed stayer");
        Check(!SummonPolicy.Belongs("","",true,false),"no local name");
        Check(SummonPolicy.Fraction(30,60)==.5f,"half");
        Check(SummonPolicy.Fraction(90,60)==1,"max");
        Check(SummonPolicy.Fraction(-5,60)==0,"min");
        Check(SummonPolicy.Fraction(5,0)==0,"zero denominator");
        Check(SummonPolicy.Fraction(float.NaN,60)==0,"NaN");
        Check(SummonPolicy.Fraction(float.PositiveInfinity,60)==0,"infinite");
        Check(SummonPolicy.Row(SummonKind.Skeleton)==0,"first row");
        foreach(var kind in new[]{SummonKind.Wolf,SummonKind.Boar,SummonKind.Moose,SummonKind.Bear})
            Check(SummonPolicy.Row(kind)==1,"second row "+kind);
        Check(SummonPolicy.RowWidth(0,36,4)==0,"empty");
        Check(SummonPolicy.RowWidth(4,36,4)==156,"four icons");
        Check(SummonPolicy.RowWidth(8,36,4)==316,"no hard cap");
        Check(SummonPolicy.FitSize(4,200,36,4)==36,"normal size");
        Check(SummonPolicy.FitSize(4,100,36,4)==22,"overflow fit");
        Check(SummonPolicy.FitSize(8,1,36,4)==0,"impossible fit");
        Check(SummonPolicy.Top(100,80,true,6)==74,"below buffs");
        Check(SummonPolicy.Top(100,null,true,6)==100,"no buffs");
        Check(SummonPolicy.Top(100,80,false,6)==100,"replacement");
        Check(SummonPolicy.DefaultSize==64 && SummonPolicy.MaxSize>SummonPolicy.DefaultSize,"icon default and range");
        Check(SummonPolicy.DefaultGap==4 && SummonPolicy.DefaultX==0 && SummonPolicy.DefaultY==-64,"screenshot defaults");
        var normal = new SummonCardLayout(64);
        Check(normal.Height==72 && normal.Inset==2,"preserve overall previous size");
        Check(normal.HealthHeight==4 && normal.ShieldHeight==2,"two distinct bar heights");
        Check(normal.PictureTop(SummonKind.Skeleton)>normal.ArtTop,"skull optical correction");
        Check(normal.PictureTop(SummonKind.Wolf)==normal.ArtTop,"unshifted spirit");
        foreach(float size in new[]{14f,20f,36f,64f,96f})
        {
            var card = new SummonCardLayout(size);
            Check(card.Width>2*card.Inset,"bars fit width "+size);
            Check(card.Inset+card.HealthHeight<card.ShieldTop,"separated bars "+size);
            Check(card.ShieldTop+card.ShieldHeight<card.ArtTop,"bars stay above art "+size);
            Check(card.PictureTop(SummonKind.Skeleton)+card.ArtBottom<card.Height,"skull fits plate "+size);
            Check(card.ArtTop+card.ArtBottom<card.Height,"portrait fits plate "+size);
        }
        var hp = new MeterValue(75,100);
        Check(hp.Available && hp.Fraction==.75f && hp.Text=="75","health readout");
        Check(new MeterValue(120,100).Current==100,"resource clamp high");
        Check(new MeterValue(-5,100).Current==0,"resource clamp low");
        Check(!new MeterValue(float.NaN,100).Known,"nonfinite resource");
        Check(!new MeterValue(0,-1).Known,"negative max");
        var unused = new MeterValue(0,0);
        Check(unused.Known && !unused.Available && !unused.Visible(false) && unused.Visible(true),"unused resource visibility");
        Check(!default(MeterValue).Visible(true),"unknown resource not fabricated");
        Check(!default(BarrierValue).Present,"no shield");
        var barrier = new BarrierValue(true,120,30);
        Check(barrier.Known && barrier.Capacity.Text=="90" && barrier.Capacity.Fraction==.75f,"barrier remaining");
        Check(new BarrierValue(true,100,150).Capacity.Current==0,"exhausted barrier");
        Check(new BarrierValue(true,0,0).Present && !new BarrierValue(true,0,0).Known,"unknown barrier");
        var layout = new PlayerHudLayout(300,960,960,200,200);
        Check(layout.Fits && layout.BarWidth(200)==300 && layout.BarWidth(100)==150,"shared capacity scale");
        Check(layout.BarWidth(25)==37.5f && layout.BarWidth(50)==75,"base player capacity width");
        Check(layout.BarWidth(0)==PlayerHudLayout.MinTrack && layout.BarWidth(1)==PlayerHudLayout.MinTrack,"minimum legible track");
        Check(new MeterValue(21,25).Text=="21" && new MeterValue(0,65).Text=="0","current only, no slash");
        Check(layout.BarX(50,true)+50==layout.LeftSide && layout.BarX(100,true)+100==layout.LeftSide,"left tracks share inner edge");
        Check(layout.BarX(50,false)==layout.RightX && layout.BarX(100,false)==layout.RightX,"right tracks share inner edge");
        Check(PlayerHudLayout.FillStart(.25f,true)==.75f && PlayerHudLayout.FillEnd(.25f,true)==1,"mirrored fill");
        Check(PlayerHudLayout.FillStart(.25f,false)==0 && PlayerHudLayout.FillEnd(.25f,false)==.25f,"right fill");
        Check(PlayerHudLayout.FillStart(0,true)==1 && PlayerHudLayout.FillEnd(0,true)==1,"empty mirrored fill");
        var largeShield = new PlayerHudLayout(300,960,960,380,220);
        Check(largeShield.BarWidth(380)==570 && largeShield.BarWidth(200)==300,"shield uses common scale");
        var narrow = new PlayerHudLayout(300,350,350,380,220);
        Check(narrow.Fits && narrow.BarWidth(380)+narrow.OuterReserve+PlayerHudLayout.Gap+narrow.Power/2<=350.01f,"narrow screen fit left");
        Check(Math.Abs(narrow.BarWidth(200)/narrow.BarWidth(100)-2)<.0001f,"narrow screen proportional");
        Check(!new PlayerHudLayout(300,100,100,200,200).Fits,"too narrow");
        Check(PlayerHudLayout.NumberInset==8,"consistent numeric inset");
        Check(PlayerHudLayout.MinTrack>=2*PlayerHudLayout.NumberInset+20,"minimum numeral space");

        Check(layout.PrimaryHeight==36 && layout.SecondaryHeight==29 && layout.ShieldHeight==26,"larger default heights");
        foreach(float height in new[]{24f,36f,48f})
        {
            var resized=new PlayerHudLayout(300,960,960,380,220,height);
            Check(resized.PrimaryHeight==height,"configurable primary height "+height);
            Check(resized.PrimaryY==resized.SecondaryHeight+PlayerHudLayout.RowGap,"primary row gap "+height);
            Check(resized.ShieldY==resized.PrimaryY+height+PlayerHudLayout.RowGap,"shield row gap "+height);
            Check(resized.Height==resized.ShieldY+resized.ShieldHeight && resized.Power>resized.Height,"guardian spans three rows "+height);
            Check(resized.IconSize<=resized.ShieldHeight && resized.IconSize<=resized.SecondaryHeight,"icons fit rows "+height);
            Check(resized.CenterX+resized.RightSide+resized.Power/2+PlayerHudLayout.Gap==resized.Width,"center geometry "+height);
        }
        Check(new MeterValue(21,25).MaximumDigits==2 && new MeterValue(9,220).MaximumDigits==3 &&
            default(MeterValue).MaximumDigits==0,"stable capacity digit reserve");
        var digits=new MeterTextExtent(33,25);
        var title=new MeterTextExtent(115,25);
        // Reproduce every possible primary slider height, including 24/26/32/36
        // from the report, and all three proportionally scaled row heights.
        for(int primary=24;primary<=48;primary++)
        {
            var bars=new PlayerHudLayout(300,960,960,380,220,primary);
            foreach(float row in new[]{bars.PrimaryHeight,bars.SecondaryHeight,bars.ShieldHeight})
            {
                var fit=new MeterTextLayout(240,row,digits,title,true);
                Check(fit.ShowLabel,"wide title survives height "+primary+"/"+row);
                Check(fit.NumberFont>0 && fit.NumberWidth>0,"number survives height "+primary+"/"+row);
                Check(fit.NumberFont*digits.Height/MeterTextLayout.ReferenceFont<=row-2*MeterTextLayout.VerticalInset+.001f,
                    "number height fit "+primary+"/"+row);
                Check(fit.LabelFont*title.Height/MeterTextLayout.ReferenceFont<=row-2*MeterTextLayout.VerticalInset+.001f,
                    "title height fit "+primary+"/"+row);
                Check(fit.NumberFont*digits.Width/MeterTextLayout.ReferenceFont+MeterTextLayout.WidthGuard<=fit.NumberWidth+.001f,
                    "number width fit "+primary+"/"+row);
                Check(fit.LabelFont*title.Width/MeterTextLayout.ReferenceFont+MeterTextLayout.WidthGuard<=fit.LabelWidth+.001f,
                    "title width fit "+primary+"/"+row);
                Check(fit.NumberWidth+fit.LabelWidth+MeterTextLayout.Gap<=240-2*PlayerHudLayout.NumberInset+.001f,
                    "no overlap "+primary+"/"+row);
                var tiny=new MeterTextLayout(36,row,new MeterTextExtent(22,25),title,true);
                Check(!tiny.ShowLabel && tiny.NumberWidth==20 && tiny.NumberFont>0,"tiny track prioritizes number "+primary+"/"+row);
                Check(tiny.NumberFont*22/MeterTextLayout.ReferenceFont+MeterTextLayout.WidthGuard<=tiny.NumberWidth+.001f,
                    "tiny track number stays inside "+primary+"/"+row);
                var icon=new MeterTextLayout(240,row,digits,title,false);
                Check(!icon.ShowLabel&&icon.NumberWidth==224&&icon.NumberFont==fit.NumberFont,"icons preserve readout "+primary+"/"+row);
            }
        }
        foreach(float width in new[]{36f,37.5f,65f,97.5f,150f,240f,570f})
        foreach(float row in new[]{17f,19f,24f,29f,36f,48f})
        {
            var fit=new MeterTextLayout(width,row,digits,title,true);
            Check(fit.NumberWidth>0&&fit.NumberFont>0&&fit.NumberWidth<=width-2*PlayerHudLayout.NumberInset+.001f,
                "width/height sweep "+width+"/"+row);
        }
        var adrenalineName=new MeterTextExtent(82,25);
        var adrenalineNumber=new MeterTextExtent(22,25);
        var tallAdrenaline=new MeterTextLayout(97.5f,29,adrenalineNumber,adrenalineName,true);
        var shortAdrenaline=new MeterTextLayout(97.5f,17,adrenalineNumber,adrenalineName,true);
        Check(!tallAdrenaline.ShowLabel&&tallAdrenaline.NumberWidth==81.5f,"tall narrow adrenaline hides name rather than overlaps number");
        Check(shortAdrenaline.ShowLabel,"short adrenaline can show both when space permits");
        Check(MeterTextLayout.GlyphsFit(-10,-5,10,5,-12,-6,12,6),"glyph bounds fit");
        Check(!MeterTextLayout.GlyphsFit(-13,-5,10,5,-12,-6,12,6),"glyph overhang left");
        Check(!MeterTextLayout.GlyphsFit(-10,-5,13,5,-12,-6,12,6),"glyph overhang right");
        Check(!MeterTextLayout.GlyphsFit(-10,-7,10,5,-12,-6,12,6),"glyph descent overflow");
        Check(!MeterTextLayout.GlyphsFit(-10,-5,10,7,-12,-6,12,6),"glyph ascent overflow");
        Check(!MeterTextLayout.GlyphsFit(float.NaN,-5,10,5,-12,-6,12,6),"invalid glyph bounds");
        Check(!MeterTextLayout.GlyphsFit(0,0,0,0,-12,-6,12,6),"empty glyph bounds");
        Check(PlayerHudLayout.DefaultFoodSize==64 && PlayerHudLayout.FoodHeight(3,64)==200,"vertical food default and height");
        Check(PlayerHudLayout.FoodSize(3,140,64)==44,"vertical food fit");
        Check(PlayerHudLayout.Avoid(10,110,10,50,5,120,0,30,6)==36,"lift overlapping bottom slots");
        Check(PlayerHudLayout.Avoid(10,110,10,50,120,150,0,30,6)==10,"no lift on separate slot");
        Check(PlayerHudLayout.Timer(65.2f)=="1:06" && PlayerHudLayout.Timer(-5)=="0:00","food duration");
        Console.WriteLine("Passed "+checks+" HUD policy checks.");
    }
}
