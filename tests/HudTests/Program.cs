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
        // Every supported primary height, all row heights, short and wide
        // tracks, and one to six numeric digits. Icons never compete for the
        // padded number viewport.
        for(int primary=24;primary<=48;primary++)
        {
            var bars=new PlayerHudLayout(300,960,960,380,220,primary);
            foreach(float width in new[]{36f,37.5f,65f,97.5f,150f,240f,570f})
            {
                Check(Math.Abs(bars.IconX(width,true)+bars.IconSize+PlayerHudLayout.IconGap-bars.BarX(width,true))<.001f,
                    "left icon stays outside track "+primary+"/"+width);
                Check(Math.Abs(bars.IconX(width,false)-bars.BarX(width,false)-width-PlayerHudLayout.IconGap)<.001f,
                    "right icon stays outside track "+primary+"/"+width);
                Check(bars.OccupiedWidth(width)==width+bars.IconSize+PlayerHudLayout.IconGap,"icon included in occupied width");
                foreach(float row in new[]{bars.PrimaryHeight,bars.SecondaryHeight,bars.ShieldHeight})
                foreach(int digits in new[]{1,2,3,6})
                {
                    var number=new MeterTextExtent(11*digits,25);
                    var fit=new MeterNumberLayout(width,row,number);
                    Check(fit.NumberWidth==width-2*PlayerHudLayout.NumberInset,
                        "whole inset viewport "+primary+"/"+width+"/"+row+"/"+digits);
                    Check(fit.NumberFont>0&&fit.NumberFont<=PlayerHudLayout.NumberFont(row),"positive bounded numeric font");
                    Check(fit.NumberFont*number.Height/MeterNumberLayout.ReferenceFont<=row-2*MeterNumberLayout.VerticalInset+.001f,
                        "number height fit");
                    Check(fit.NumberFont*number.Width/MeterNumberLayout.ReferenceFont+MeterNumberLayout.WidthGuard<=fit.NumberWidth+.001f,
                        "number width fit");
                }
            }
        }
        foreach(int current in new[]{0,1,9,10,64,65})
        {
            var adrenaline=new MeterValue(current,65);
            Check(adrenaline.Text==current.ToString()&&adrenaline.MaximumDigits==2,"adrenaline current only with stable digit reserve");
            var fit=new MeterNumberLayout(97.5f,29,new MeterTextExtent(22,25));
            Check(fit.NumberWidth==81.5f&&fit.NumberFont>0,"adrenaline readout fills track");
        }
        Check(MeterNumberLayout.GlyphsFit(-10,-5,10,5,-12,-6,12,6),"glyph bounds fit");
        Check(!MeterNumberLayout.GlyphsFit(-13,-5,10,5,-12,-6,12,6),"glyph overhang left");
        Check(!MeterNumberLayout.GlyphsFit(-10,-5,13,5,-12,-6,12,6),"glyph overhang right");
        Check(!MeterNumberLayout.GlyphsFit(-10,-7,10,5,-12,-6,12,6),"glyph descent overflow");
        Check(!MeterNumberLayout.GlyphsFit(-10,-5,10,7,-12,-6,12,6),"glyph ascent overflow");
        Check(!MeterNumberLayout.GlyphsFit(float.NaN,-5,10,5,-12,-6,12,6),"invalid glyph bounds");
        Check(!MeterNumberLayout.GlyphsFit(0,0,0,0,-12,-6,12,6),"empty glyph bounds");
        Check(PlayerHudLayout.DefaultFoodSize==64 && PlayerHudLayout.FoodHeight(3,64)==200,"vertical food default and height");
        Check(PlayerHudLayout.FoodSize(3,140,64)==44,"vertical food fit");
        Check(PlayerHudLayout.Avoid(10,110,10,50,5,120,0,30,6)==36,"lift overlapping bottom slots");
        Check(PlayerHudLayout.Avoid(10,110,10,50,120,150,0,30,6)==10,"no lift on separate slot");
        Check(PlayerHudLayout.Timer(65.2f)=="1:06" && PlayerHudLayout.Timer(-5)=="0:00","food duration");
        Check(StatusEffectPolicy.Classify("SE_Burning","","","")==EffectTone.Harmful,"burning negative");
        Check(StatusEffectPolicy.Classify("custom","$se_poison_name","","")==EffectTone.Harmful,"poison token negative");
        Check(StatusEffectPolicy.Classify("Wet(Clone)","","","")==EffectTone.Harmful,"wet clone negative");
        Check(StatusEffectPolicy.Classify("GP_Queen","","","")==EffectTone.Beneficial,"power positive");
        Check(StatusEffectPolicy.Classify("SE_Rested","","","")==EffectTone.Beneficial,"rested positive");
        Check(StatusEffectPolicy.Classify("new-mod","","SE_Custom","Debuff")==EffectTone.Harmful,"explicit debuff");
        Check(StatusEffectPolicy.Classify("new-mod","","SE_Custom","Buff")==EffectTone.Beneficial,"explicit buff");
        Check(StatusEffectPolicy.Classify("new-mod","","SE_Custom","")==EffectTone.Neutral,"unknown neutral");
        Check(StatusEffectPolicy.IsHarmful(EffectTone.Harmful)&&!StatusEffectPolicy.IsHarmful(EffectTone.Neutral),"separate harmful row");
        var duration=new EffectTiming(60,15);
        Check(duration.Known&&duration.Remaining==45&&duration.Fraction==.75f&&duration.Text=="0:45","known effect timing");
        Check(new EffectTiming(60,70).Remaining==0,"expired effect");
        Check(new EffectTiming(60,-5).Fraction==1,"elapsed clamped");
        Check(!new EffectTiming(0,0).Known&&new EffectTiming(0,0).Text=="","permanent no timer");
        Check(!new EffectTiming(float.NaN,0).Known&&!new EffectTiming(10,float.PositiveInfinity).Known,"invalid timers");
        Check(new EffectGridLayout(0,0,8,56,4,0,0).Fits,"empty list no reserved space");
        var grid=new EffectGridLayout(9,3,8,56,4,800,400);
        Check(grid.Fits&&grid.FirstRows==2&&grid.SecondRows==1&&grid.Height==180,"separate wrapped groups");
        Check(grid.X(false,8)==-28&&grid.Y(false,8)==-60,"last row centered");
        Check(grid.Y(true,0)==-124&&grid.X(true,0)==-88,"negative group centered and spaced");
        var negativeOnly=new EffectGridLayout(0,3,8,56,4,800,400);
        Check(negativeOnly.Fits&&negativeOnly.Y(true,0)==0&&negativeOnly.Height==56,"no empty first group");
        Check(!new EffectGridLayout(500,500,8,56,4,200,120).Fits,"overflow falls back rather than drops effects");
        foreach(int first in new[]{0,1,7,9,16,30})
        foreach(int second in new[]{0,1,3,10})
        foreach(int cols in new[]{1,4,8,16})
        foreach(int width in new[]{96,320,720})
        {
            var g=new EffectGridLayout(first,second,cols,64,4,width,460);
            if(!g.Fits)continue;
            Check(g.Width<=width+.001f&&g.Height<=460.001f&&g.Columns<=cols,"layout fits available area");
            for(int group=0;group<2;group++)
            {
                int count=group==0?first:second;
                for(int index=0;index<count;index++)
                {
                    bool bad=group==1;
                    float gx=g.X(bad,index),gy=g.Y(bad,index);
                    Check(gx>=-g.Width/2-.001f&&gx+g.Size<=g.Width/2+.001f&&gy<=.001f&&gy-g.Size>=-g.Height-.001f,
                        "every centered tile inside its bounds");
                    if(index>0&&index%g.Columns!=0)
                        Check(gx>=g.X(bad,index-1)+g.Size+g.Gap-.001f,"no horizontal overlap");
                }
            }
            if(first>0&&second>0)
                Check(g.Y(true,0)<=g.Y(false,first-1)-g.Size-g.Gap,"no group overlap");
        }
        Check(SummonPolicy.AvoidTop(100,300,200,50,400,500,150,220,6)==200,"no horizontal collision");
        Check(SummonPolicy.AvoidTop(100,300,200,50,180,240,100,140,6)==200,"no vertical collision");
        Check(SummonPolicy.AvoidTop(100,300,200,50,180,240,170,220,6)==164,"summons below relocated effects only when needed");
        Check(StatusEffectPolicy.DefaultSize==64,"updated effect size");
        Check(StatusEffectPolicy.SeparateRow(EffectTone.Harmful,true)&&!StatusEffectPolicy.SeparateRow(EffectTone.Harmful,false),"separate or combined debuffs");
        Check(!StatusEffectPolicy.SeparateRow(EffectTone.Beneficial,true),"beneficial stays in first group");
        var combined=new EffectGridLayout(10,0,8,64,4,800,400);
        var separate=new EffectGridLayout(9,1,8,64,4,800,400);
        Check(combined.Fits&&combined.FirstRows==2&&combined.SecondRows==0,"combined effects wrap normally");
        Check(separate.Fits&&separate.FirstRows==2&&separate.SecondRows==1,"separate debuffs start their own rows");
        foreach(var pair in new[]{("Normal",1f),("SlightlyResistant",.75f),("Resistant",.5f),
            ("VeryResistant",.25f),("SlightlyWeak",1.25f),("Weak",1.5f),("VeryWeak",2f),("Immune",0f),("Ignore",0f)})
            Check(EnemyHudPolicy.TryMultiplier(pair.Item1,out var value)&&value==pair.Item2,"damage factor "+pair.Item1);
        Check(!EnemyHudPolicy.TryMultiplier("UnknownModded",out _),"unknown not invented");
        Check(EnemyHudPolicy.Multiplier(.25f)=="×0.25"&&EnemyHudPolicy.Multiplier(2)=="×2","unambiguous multipliers");
        Check(EnemyHudPolicy.Tone(0)==EnemyResistanceTone.Immune&&EnemyHudPolicy.Tone(.25f)==EnemyResistanceTone.VeryResistant&&
            EnemyHudPolicy.Tone(.75f)==EnemyResistanceTone.Resistant&&EnemyHudPolicy.Tone(1)==EnemyResistanceTone.Neutral&&
            EnemyHudPolicy.Tone(1.25f)==EnemyResistanceTone.Weak,"damage colors");
        Check(!EnemyHudPolicy.Include(1,false)&&EnemyHudPolicy.Include(1,true)&&EnemyHudPolicy.Include(0,false),"neutral toggle");
        Check(EnemyHudPolicy.Stars(1)==""&&EnemyHudPolicy.Stars(2)=="★"&&EnemyHudPolicy.Stars(3)=="★★"&&EnemyHudPolicy.Stars(8)=="★×7","levels");
        Check(EnemyHudPolicy.Health(new MeterValue(75,100))=="75 / 100","enemy exact health display");
        Check(!EnemyHudPolicy.Details(true,false,false,2)&&EnemyHudPolicy.Details(true,true,false,2)&&
            EnemyHudPolicy.Details(true,false,true,2)&&EnemyHudPolicy.Details(true,false,false,1)&&EnemyHudPolicy.Details(false,false,false,3),"details scope");
        foreach(int width in new[]{160,240,400})
        foreach(bool boss in new[]{false,true})
        foreach(bool shield in new[]{false,true})
        foreach(bool showMultipliers in new[]{false,true})
        foreach(int mods in new[]{0,1,4,8})
        foreach(int activeEffects in new[]{0,1,5,12,40})
        {
            var e=new EnemyCardLayout(width,800,boss,shield,mods,activeEffects,showMultipliers);
            Check(e.Width<=800&&e.Height>0,"enemy card bounds");
            Check(e.ModifierWidth==(showMultipliers?EnemyCardLayout.ModifierTextWidth:EnemyCardLayout.ModifierHeight),"modifier tiles match display mode");
            for(int i=0;i<mods;i++)
                Check(e.ModX(i,mods)>=EnemyCardLayout.Pad-.001f&&e.ModX(i,mods)+e.ModifierWidth<=e.Width-EnemyCardLayout.Pad+.001f&&
                    e.ModY(i)+EnemyCardLayout.ModifierHeight<=e.Height-EnemyCardLayout.Pad+.001f,"damage tile inside");
            for(int i=0;i<activeEffects;i++)
                Check(e.EffectX(i,activeEffects)>=EnemyCardLayout.Pad-.001f&&e.EffectX(i,activeEffects)+EnemyCardLayout.EffectSize<=e.Width-EnemyCardLayout.Pad+.001f&&
                    e.EffectTop(i)+EnemyCardLayout.EffectSize<=e.Height-EnemyCardLayout.Pad+.001f,"effect tile inside");
            if(mods>0&&activeEffects>0)
                Check(e.EffectTop(0)>=e.ModY(mods-1)+EnemyCardLayout.ModifierHeight+EnemyCardLayout.Gap,"separate blocks");
        }
        var iconOnly=new EnemyCardLayout(240,800,false,false,8,1,false);
        var withNumbers=new EnemyCardLayout(240,800,false,false,8,1,true);
        Check(iconOnly.ModRows==1&&withNumbers.ModRows>1&&iconOnly.Height<withNumbers.Height,"compact icon-only layout reduces card height");
        Check(iconOnly.EffectY<withNumbers.EffectY,"effects move up after hiding coefficients");
        var hintObstacles=new[]{new HintRect(450,10,1020,110),new HintRect(12,10,68,205),new HintRect(170,10,360,144)};
        Check(HintDockPolicy.TryDock(new HintRect(1500,20,390,36),1920,1080,6,6,hintObstacles,out var h1)&&
            h1.X==1500&&h1.Y==20,"free native combat hints keep position");
        Check(HintDockPolicy.TryDock(new HintRect(100,20,1720,38),1920,1080,6,6,hintObstacles,out var h2)&&
            h2.Y>=126&&h2.W==1720,"wide inventory hints relocate");
        Check(HintDockPolicy.TryDock(new HintRect(1300,20,500,40),1920,1080,6,6,hintObstacles,out var h3)&&
            h3.Y>=126,"combat hints seek free lane");
        Check(HintDockPolicy.FitScale(2400,40,1920,1080,6)<1&&HintDockPolicy.FitScale(500,40,1920,1080,6)==1,"fit hint width");
        Check(!HintDockPolicy.TryDock(new HintRect(0,0,500,40),400,300,6,6,Array.Empty<HintRect>(),out _),"oversize strip rejected");
        foreach(float sw in new[]{800f,1280f,1920f,2560f})
        foreach(float w in new[]{160f,300f,500f,760f})
        foreach(float x in new[]{0f,18f,450f,1900f})
        {
            var gaps=new[]{new HintRect(sw*.25f,12,sw*.5f,100),new HintRect(8,12,80,150)};
            if(HintDockPolicy.TryDock(new HintRect(x,12,w,36),sw,1080,6,6,gaps,out var placed))
            {
                Check(placed.X>=6&&placed.Right<=sw-6&&placed.Y>=6&&placed.Top<=1074,"hint inside screen");
                foreach(var o in gaps)Check(!placed.Overlaps(o,6),"hints avoid obstacles");
            }
        }
        Check(HintDockPolicy.DefaultPercent==65&&HintDockPolicy.Scale(65,1800,50,1920,1080,6)==.65f,"compact hint default");
        Check(HintDockPolicy.Scale(100,500,40,1920,1080,6)==1f&&HintDockPolicy.Scale(20,500,40,1920,1080,6)==.5f,"hint scale range and native size");
        Check(HintDockPolicy.Scale(80,2400,40,1600,900,6)<.8f&&HintDockPolicy.Scale(50,4000,40,1600,900,6)==.5f,"hint scale fit and minimum");
        var nativeHints=new HintRect(180,20,1720,48);
        var smallHints=new HintRect(550,35,1118,31.2f);
        var anchored=HintDockPolicy.PreserveAnchor(nativeHints,smallHints,1920);
        Check(anchored.Right==nativeHints.Right&&anchored.Y==nativeHints.Y,"compact hints keep right bottom edge");
        var centerHints=HintDockPolicy.PreserveAnchor(new HintRect(460,15,1000,48),new HintRect(0,0,650,31.2f),1920);
        Check(centerHints.X==635&&centerHints.Y==15,"compact centered row remains centered");
        Check(HintDockPolicy.PreserveAnchor(new HintRect(20,15,500,48),new HintRect(100,30,325,31.2f),1920).X==20,"compact left-aligned row stays left");
        Check(HintDockPolicy.TryDock(anchored,1920,1080,6,6,hintObstacles,out var compactDock)&&
            compactDock.W==smallHints.W&&compactDock.Y>=126,"compact inventory row avoids player bars");
        Check(HintDockPolicy.TryDock(HintDockPolicy.PreserveAnchor(new HintRect(1300,20,600,48),
            new HintRect(1500,20,390,31.2f),1920),1920,1080,6,6,hintObstacles,out var combatDock)&&
            combatDock.Y==20&&combatDock.Right==1900,"compact combat row stays next to HUD");
        Console.WriteLine("Passed "+checks+" HUD policy checks.");
    }
}
