using System;
using BepInEx.Configuration;
using UnityEngine;
using ValheimModCore;

namespace ValheimHUD
{
    internal sealed class StatusEffectModule : IDisposable
    {
        private readonly NativeStatusEffects native=new NativeStatusEffects();
        private readonly StatusEffectData data=new StatusEffectData();
        private readonly StatusEffectView view=new StatusEffectView();
        private readonly HudAnchor anchor=new HudAnchor();
        private readonly ConfigEntry<bool> enabled,separateDebuffs;
        private readonly ConfigEntry<int> size,gap,columns,x,y;
        private readonly Action<string> warn,info;
        private readonly bool conflictingHud;
        private Hud lastHud;
        private Player lastPlayer;
        private float nextRead;
        private string lastWarning;
        internal bool Active {get;private set;}
        internal Rect? Bounds=>view.Bounds;
        private static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        internal StatusEffectModule(ConfigFile config,ModRegistration registration,Action<string> info,Action<string> warn)
        {
            this.info=info;this.warn=warn;
            enabled=config.Bind("Status effects","Enabled",true);
            separateDebuffs=config.Bind("Status effects","Separate debuff rows",true);
            size=Range(config,"Icon size",StatusEffectPolicy.DefaultSize,StatusEffectPolicy.MinSize,StatusEffectPolicy.MaxSize);
            gap=Range(config,"Spacing",StatusEffectPolicy.DefaultGap,1,12);
            columns=Range(config,"Icons per row",StatusEffectPolicy.DefaultColumns,1,16);
            x=Range(config,"Horizontal offset",StatusEffectPolicy.DefaultX,-800,800);
            y=Range(config,"Top offset",StatusEffectPolicy.DefaultY,4,500);
            var section=registration.AddSection(()=>L("Status effects","Эффекты персонажа","Statuseffekte"));
            section.AddToggle(enabled,()=>L("Custom status effects","Новая панель эффектов","Eigene Statuseffekte"));
            section.AddToggle(separateDebuffs,()=>L("Separate debuff rows","Дебафы в отдельных рядах","Debuffs in eigenen Reihen"));
            section.AddSlider(size,()=>L("Icon size","Размер иконок","Symbolgröße"),StatusEffectPolicy.MinSize,StatusEffectPolicy.MaxSize);
            section.AddSlider(gap,()=>L("Spacing","Расстояние между иконками","Symbolabstand"),1,12);
            section.AddSlider(columns,()=>L("Icons per row","Иконок в ряду","Symbole pro Reihe"),1,16);
            section.AddSlider(x,()=>L("Horizontal offset","Смещение по горизонтали","Horizontaler Versatz"),-800,800);
            section.AddSlider(y,()=>L("Top offset","Отступ сверху","Abstand oben"),4,500);
            foreach(var plugin in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
                if(string.Equals(plugin.Metadata.Name,"ValHUD",StringComparison.OrdinalIgnoreCase)||
                    plugin.Metadata.GUID.IndexOf("darthvladi.valhud",StringComparison.OrdinalIgnoreCase)>=0)
                    conflictingHud=true;
            if(conflictingHud)warn("ValHUD detected; custom status effects stay disabled.");
        }
        private static ConfigEntry<int> Range(ConfigFile config,string key,int value,int min,int max)
            =>config.Bind("Status effects",key,value,new ConfigDescription(key,new AcceptableValueRange<int>(min,max)));
        internal void Tick(Player player)
        {
            try
            {
                var hud=Hud.instance;
                if(!enabled.Value||conflictingHud||!ModCore.Ready){Reset();return;}
                if(hud!=lastHud||player!=lastPlayer)
                {
                    Reset();lastHud=hud;lastPlayer=player;
                }
                if(player==null||player.IsDead()||!NativePlayerHud.Visible(hud))
                {
                    view.Hide();nextRead=0;
                    // During a temporarily hidden HUD keep the original mask.
                    if(Active&&!native.Hide())Fallback("native status mask unavailable");
                    return;
                }
                float now=Time.unscaledTime;
                if(now>=nextRead)
                {
                    nextRead=now+.10f;
                    if(!native.Resolve(hud)||!data.Read(player))
                    {Fallback("native status effect data or container unavailable");nextRead=now+1;return;}
                    Rect? map=anchor.TryGet(false,out var bounds,out _)?(Rect?)bounds:null;
                    if(!view.Render(data.Entries,size.Value,gap.Value,columns.Value,x.Value,y.Value,map,separateDebuffs.Value))
                    {Fallback("not enough screen space");nextRead=now+.25f;return;}
                    if(!native.Hide()){Fallback("native status effect mask unavailable");return;}
                    if(!Active)info("Status effect HUD replacement active.");
                    Active=true;lastWarning=null;
                }
                if(Active&&!native.Hide())Fallback("native status effect mask unavailable");
            }
            catch(Exception e){Fallback(e.ToString());}
        }
        private void Fallback(string reason)
        {
            view.Hide();native.Restore();Active=false;
            if(lastWarning!=reason){lastWarning=reason;warn("Status effects using vanilla fallback: "+reason);}
        }
        internal void Reset()
        {
            view.Hide();native.Restore();data.Clear();Active=false;
            lastHud=null;lastPlayer=null;nextRead=0;lastWarning=null;
        }
        public void Dispose(){Reset();view.Dispose();native.Dispose();}
    }
}
