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
        Console.WriteLine("Passed "+checks+" summon HUD policy checks.");
    }
}
