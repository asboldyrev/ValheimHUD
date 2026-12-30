using System;
using BepInEx.Configuration;
using UnityEngine;
using ValheimModCore;

namespace ValheimHUD
{
    internal sealed class PlayerHudModule : IDisposable
    {
        private readonly NativePlayerHud native=new NativePlayerHud();
        private readonly PlayerHudData data=new PlayerHudData();
        private readonly PlayerHudView view=new PlayerHudView();
        private readonly ConfigEntry<bool> enabled,unused,barrier,avoidQuick;
        private readonly ConfigEntry<MeterLabelMode> labelMode;
        private readonly ConfigEntry<int> width,height,x,y,foodSize,foodX,foodY;
        private readonly Action<string> warn,info;
        private Player lastPlayer;
        private Hud lastHud;
        private bool temporarilyHidden;
        private float nextUpdate,resumeGrace;
        private bool active,conflictingHud,conflictingShield;
        private string lastWarning;
        private static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        internal PlayerHudModule(ConfigFile config,ModRegistration registration,Action<string> info,Action<string> warn)
        {
            this.info=info;this.warn=warn;
            enabled=config.Bind("Player HUD","Enabled",true);
            unused=config.Bind("Player HUD","Show unused resources",false);
            barrier=config.Bind("Player HUD","Show magic barrier",true);
            avoidQuick=config.Bind("Player HUD","Avoid inventory quick slots",true);
            width=Range(config,"Player HUD","Bar width",300,160,440);
            height=Range(config,"Player HUD","Bar height",(int)PlayerHudLayout.DefaultPrimaryHeight,(int)PlayerHudLayout.MinPrimaryHeight,(int)PlayerHudLayout.MaxPrimaryHeight);
            x=Range(config,"Player HUD","Horizontal offset",0,-400,400);
            y=Range(config,"Player HUD","Bottom offset",16,4,300);
            foodSize=Range(config,"Food HUD","Icon size",(int)PlayerHudLayout.DefaultFoodSize,32,96);
            labelMode=config.Bind("Player HUD","Resource labels",MeterLabelMode.Icons);
            foodX=Range(config,"Food HUD","Left offset",20,4,500);
            foodY=Range(config,"Food HUD","Bottom offset",16,4,300);
            var section=registration.AddSection(()=>L("Player HUD","Интерфейс персонажа","Spieler-HUD"));
            section.AddToggle(enabled,()=>L("Custom player HUD","Новый интерфейс персонажа","Eigenes Spieler-HUD"));
            section.AddToggle(unused,()=>L("Show unused eitr and adrenaline","Показывать недоступный эйтр и адреналин","Nicht verfügbare Ressourcen anzeigen"));
            section.AddToggle(barrier,()=>L("Show magic barrier","Показывать магический барьер","Magische Barriere anzeigen"));
            section.AddToggle(avoidQuick,()=>L("Avoid inventory quick slots","Учитывать быстрые слоты инвентаря","Inventar-Schnellplätze berücksichtigen"));
            section.AddChoice(labelMode,()=>L("Resource labels","Обозначения ресурсов","Ressourcenbeschriftung"),
                new[]{MeterLabelMode.Text,MeterLabelMode.Icons},v=>v==MeterLabelMode.Icons?L("Icons","Иконки","Symbole"):L("Text","Текст","Text"));
            section.AddSlider(width,()=>L("Width per 200 points","Ширина на 200 ед.","Breite pro 200 Punkte"),160,440);
            section.AddSlider(height,()=>L("Primary bar height","Высота основных полосок","Höhe der Hauptbalken"),(int)PlayerHudLayout.MinPrimaryHeight,(int)PlayerHudLayout.MaxPrimaryHeight);
            section.AddSlider(x,()=>L("Horizontal offset","Смещение по горизонтали","Horizontaler Versatz"),-400,400);
            section.AddSlider(y,()=>L("Bottom offset","Отступ снизу","Abstand unten"),4,300);
            var food=registration.AddSection(()=>L("Food column","Панель еды","Nahrungsleiste"));
            food.AddSlider(foodSize,()=>L("Icon size","Размер иконок","Symbolgröße"),32,96);
            food.AddSlider(foodX,()=>L("Left offset","Отступ слева","Abstand links"),4,500);
            food.AddSlider(foodY,()=>L("Bottom offset","Отступ снизу","Abstand unten"),4,300);
            foreach(var mod in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
            {
                if(string.Equals(mod.Metadata.Name,"ValHUD",StringComparison.OrdinalIgnoreCase)||
                    mod.Metadata.GUID.IndexOf("darthvladi.valhud",StringComparison.OrdinalIgnoreCase)>=0)conflictingHud=true;
                if(string.Equals(mod.Metadata.Name,"BubbleBar",StringComparison.OrdinalIgnoreCase)||
                    mod.Metadata.GUID.IndexOf("bubblebar",StringComparison.OrdinalIgnoreCase)>=0)conflictingShield=true;
            }
            if(conflictingHud)warn("ValHUD detected; custom player HUD stays disabled. Summon HUD is unaffected.");
            if(conflictingShield)warn("BubbleBar detected; custom player barrier is suppressed to avoid duplicate bars.");
        }
        private static ConfigEntry<int> Range(ConfigFile config,string section,string name,int def,int min,int max)
            =>config.Bind(section,name,def,new ConfigDescription(name,new AcceptableValueRange<int>(min,max)));

        internal void Tick(Player player)
        {
            try
            {
                var hud=Hud.instance;
                if(!enabled.Value||conflictingHud||!ModCore.Ready)
                {Reset();return;}
                if(hud!=null&&hud!=lastHud)
                {
                    Reset();lastHud=hud;
                }
                // During portals, map, death or loading, hide the replacement but
                // keep the native presentation masked. Only a genuine disable,
                // new HUD instance or fallback restores vanilla widgets.
                if(player==null||player.IsDead()||!NativePlayerHud.Visible(hud))
                {
                    view.Hide();temporarilyHidden=true;nextUpdate=0;
                    if(active&&lastHud!=null&&!native.HideNative())Fallback("native widget replacement failed");
                    return;
                }
                if(player!=lastPlayer||temporarilyHidden)
                {
                    if(temporarilyHidden&&active)resumeGrace=Time.unscaledTime+1f;
                    lastPlayer=player;temporarilyHidden=false;nextUpdate=0;
                }
                float now=Time.unscaledTime;
                if(now>=nextUpdate)
                {
                    nextUpdate=now+.10f;
                    if(!native.Resolve(hud))
                    {Fallback(native.Failure);nextUpdate=now+1;return;}
                    if(!data.Read(player,hud))
                    {
                        if(active&&now<resumeGrace)
                        {view.Hide();native.HideNative();nextUpdate=now+.05f;return;}
                        Fallback("player resource, food or power data unavailable");nextUpdate=now+1;return;
                    }
                    Rect? obstacle=null;
                    if(avoidQuick.Value&&native.TryQuickSlotBounds(hud,out var bounds))obstacle=bounds;
                    if(!view.Render(data,width.Value,height.Value,x.Value,y.Value,foodSize.Value,foodX.Value,foodY.Value,
                        unused.Value,barrier.Value&&!conflictingShield,labelMode.Value,obstacle))
                    {Fallback("not enough screen space");return;}
                    if(!active)info("Player HUD replacement active.");
                    active=true;lastWarning=null;resumeGrace=0;
                }
                // Run after native HUD updates so vanilla animators cannot
                // accidentally show duplicates; keep all native data live.
                if(active)
                {
                    view.SyncNativeArt(data,hud);
                    if(!native.HideNative())Fallback("native widget replacement failed");
                }
            }
            catch(Exception e){Fallback(e.ToString());}
        }
        private void Fallback(string reason)
        {
            Suspend();
            if(lastWarning!=reason){lastWarning=reason;warn("Player HUD using vanilla fallback: "+reason);}
        }
        private void Suspend()
        {
            view.Hide();native.Restore();active=false;temporarilyHidden=false;
        }
        internal void Reset()
        {
            view.Hide();native.Reset();active=false;temporarilyHidden=false;nextUpdate=0;resumeGrace=0;lastWarning=null;lastPlayer=null;lastHud=null;
        }
        public void Dispose(){Reset();view.Dispose();native.Dispose();}
    }
}
