using System;
using System.Collections;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using ValheimModCore;

namespace ValheimHUD
{
    internal sealed class EnemyHudModule : IDisposable
    {
        private static EnemyHudModule current;
        private readonly EnemyHudView view=new EnemyHudView();
        private readonly ConfigEntry<bool> enabled,level,numbers,barrier,modifiers,multipliers,neutral,effects,onlyTarget;
        private readonly ConfigEntry<int> width,offset;
        private readonly Action<string> warn,info;
        private readonly Func<Rect?> playerEffects;
        private readonly Dictionary<Character,Entry> cards=new Dictionary<Character,Entry>();
        private readonly List<Candidate> candidates=new List<Candidate>();
        private readonly HashSet<Character> active=new HashSet<Character>();
        private readonly List<Character> removed=new List<Character>();
        private readonly HashSet<string> reported=new HashSet<string>();
        private readonly Vector3[] corners=new Vector3[4];
        private Harmony harmony;
        private bool running,installed;
        private struct Candidate
        {
            internal Character Character;
            internal RectTransform Root;
            internal Rect Anchor;
            internal bool Boss,Alerted,Aware;
        }
        private sealed class Entry
        {
            internal NativeEnemyHud.Mask Mask;
            internal EnemyHudView.Card Card;
            internal readonly EnemyHudData Data=new EnemyHudData();
            internal float NextRead;
            internal int Flags=-1;
        }
        private static string L(string en,string ru,string de)=>ModCore.Translate(en,ru,de);
        internal EnemyHudModule(ConfigFile config,ModRegistration registration,Func<Rect?> playerEffects,
            Action<string> info,Action<string> warn)
        {
            this.info=info;this.warn=warn;this.playerEffects=playerEffects;
            enabled=config.Bind("Enemy HUD","Enabled",true);
            level=config.Bind("Enemy HUD","Show level",true);
            numbers=config.Bind("Enemy HUD","Show health numbers",true);
            barrier=config.Bind("Enemy HUD","Show magical barrier",true);
            modifiers=config.Bind("Enemy HUD","Show damage modifiers",true);
            multipliers=config.Bind("Enemy HUD","Show damage multipliers",true);
            neutral=config.Bind("Enemy HUD","Show normal damage types",false);
            effects=config.Bind("Enemy HUD","Show active effects",true);
            onlyTarget=config.Bind("Enemy HUD","Details only on target",false);
            width=Range(config,"Card width",EnemyHudPolicy.DefaultWidth,EnemyHudPolicy.MinWidth,EnemyHudPolicy.MaxWidth);
            offset=Range(config,"Vertical offset",0,-100,100);
            var section=registration.AddSection(()=>L("Enemy HUD","Интерфейс противников","Gegner-HUD"));
            section.AddToggle(enabled,()=>L("Custom enemy HUD","Новый интерфейс противников","Eigenes Gegner-HUD"));
            section.AddToggle(level,()=>L("Show level stars","Показывать звёзды уровня","Stufensterne anzeigen"));
            section.AddToggle(numbers,()=>L("Show health numbers","Показывать значения здоровья","Gesundheitswerte anzeigen"));
            section.AddToggle(barrier,()=>L("Show magical barrier","Показывать магический барьер","Magische Barriere anzeigen"));
            section.AddToggle(modifiers,()=>L("Damage weaknesses and resistances","Уязвимости и сопротивления","Schwächen und Resistenzen"));
            section.AddToggle(multipliers,()=>L("Show damage multipliers","Показывать коэффициенты урона","Schadensmultiplikatoren anzeigen"));
            section.AddToggle(neutral,()=>L("Include normal damage types","Показывать нейтральные типы урона","Normale Schadensarten anzeigen"));
            section.AddToggle(effects,()=>L("Show active effects","Показывать активные эффекты","Aktive Effekte anzeigen"));
            section.AddToggle(onlyTarget,()=>L("Details only on target","Подробности только у цели","Details nur am Ziel"));
            section.AddSlider(width,()=>L("Card width","Ширина панели","Kartenbreite"),EnemyHudPolicy.MinWidth,EnemyHudPolicy.MaxWidth);
            section.AddSlider(offset,()=>L("Vertical offset","Смещение по вертикали","Vertikaler Versatz"),-100,100);
            foreach(var plugin in BepInEx.Bootstrap.Chainloader.PluginInfos.Values)
            {
                string key=(plugin.Metadata.GUID+" "+plugin.Metadata.Name).ToLowerInvariant();
                if(key.Contains("wiresenemyhud")||key.Contains("valhud")&&!key.Contains(HudPlugin.Guid)||
                    key.Contains("seneal"))
                {warn("Conflicting enemy UI detected; enemy HUD replacement stays disabled.");return;}
            }
            try
            {
                var update=AccessTools.Method(typeof(EnemyHud),"UpdateHuds");
                if(update==null||!NativeEnemyHud.Available){warn("Native EnemyHud API unavailable; leaving vanilla enemy bars.");return;}
                harmony=new Harmony(HudPlugin.Guid+".enemyhud");
                current=this;
                harmony.Patch(update,postfix:new HarmonyMethod(AccessTools.Method(typeof(EnemyHudModule),nameof(AfterNativeUpdate))));
                installed=true;
                info("Enemy HUD presentation hook installed.");
            }
            catch(Exception e)
            {
                current=null;installed=false;warn("Enemy HUD hook unavailable: "+e.Message);
            }
        }
        private static ConfigEntry<int> Range(ConfigFile config,string key,int value,int min,int max)
            =>config.Bind("Enemy HUD",key,value,new ConfigDescription(key,new AcceptableValueRange<int>(min,max)));
        private static void AfterNativeUpdate(EnemyHud __instance)=>current?.Render(__instance);
        private bool ShouldRun(Player player)=>installed&&enabled.Value&&ModCore.Ready&&player!=null&&
            !player.IsDead()&&NativePlayerHud.Visible(Hud.instance);
        internal void Tick(Player player)
        {
            running=ShouldRun(player);
            if(!running)Reset();
        }
        private void Report(string message)
        {
            if(reported.Count>=64)reported.Clear();
            if(reported.Add(message))warn(message);
        }
        private void Render(EnemyHud hud)
        {
            try
            {
                var player=Player.m_localPlayer;
                if(!running||!ShouldRun(player)){Reset();return;}
                var dictionary=NativeEnemyHud.Entries(hud);
                if(dictionary==null){Report("Enemy HUD data unavailable; leaving vanilla.");Reset();return;}
                candidates.Clear();active.Clear();
                foreach(DictionaryEntry pair in dictionary)
                {
                    if(!(pair.Key is Character c)||c==null||c.IsDead()||c.IsPlayer()||c.IsTamed())continue;
                    bool boss=c.IsBoss();
                    if(!boss&&!BaseAI.IsEnemy(player,c))continue;
                    if(!NativeEnemyHud.TryEntry(pair.Value,corners,out var root,out var anchor,out var alerted,out var aware))continue;
                    candidates.Add(new Candidate{Character=c,Root=root,Anchor=anchor,Boss=boss,Alerted=alerted,Aware=aware});
                }
                var hovered=player.GetHoverCreature();
                float now=Time.unscaledTime;
                var obstruction=playerEffects?.Invoke();
                foreach(var candidate in candidates)
                {
                    var c=candidate.Character;
                    try
                    {
                        if(cards.TryGetValue(c,out var entry)&&entry.Mask.Root!=candidate.Root)
                        {Remove(c);entry=null;}
                        if(entry==null)
                        {
                            entry=new Entry{Mask=new NativeEnemyHud.Mask(candidate.Root),Card=view.Create()};
                            cards.Add(c,entry);
                        }
                        bool details=EnemyHudPolicy.Details(onlyTarget.Value,c==hovered,candidate.Boss,candidates.Count);
                        int flags=(details?1:0)|(barrier.Value?2:0)|(modifiers.Value?4:0)|(effects.Value?8:0);
                        if(now>=entry.NextRead||flags!=entry.Flags)
                        {
                            if(!entry.Data.Read(c,details,barrier.Value,modifiers.Value,effects.Value,Report))continue;
                            entry.Flags=flags;entry.NextRead=now+.10f;
                        }
                        entry.Data.Alerted=candidate.Alerted;entry.Data.Aware=candidate.Aware;
                        if(!view.Draw(entry.Card,entry.Data,candidate.Anchor,candidate.Boss,width.Value,offset.Value,level.Value,numbers.Value,
                            barrier.Value,details&&modifiers.Value,multipliers.Value,neutral.Value,details&&effects.Value,obstruction))continue;
                        // Never suppress a native bar unless its replacement
                        // has actually been prepared.
                        if(!entry.Mask.Hide())continue;
                        active.Add(c);
                    }
                    catch(Exception e){Report("Enemy HUD entry using vanilla fallback: "+e.Message);}
                }
                removed.Clear();
                foreach(var item in cards)if(!active.Contains(item.Key))removed.Add(item.Key);
                foreach(var key in removed)Remove(key);
                view.Visible(active.Count>0);
            }
            catch(Exception e){Report("Enemy HUD using vanilla fallback: "+e.Message);Reset();}
        }
        private void Remove(Character key)
        {
            if(!cards.TryGetValue(key,out var entry))return;
            entry.Mask.Dispose();view.Remove(entry.Card);cards.Remove(key);
        }
        private void Reset()
        {
            foreach(var item in cards){item.Value.Mask.Dispose();view.Remove(item.Value.Card);}
            cards.Clear();active.Clear();candidates.Clear();removed.Clear();view.Visible(false);
        }
        internal void CollectHintBounds(List<Rect> bounds)
        {
            foreach(var entry in cards.Values)
                if(HintScreenBounds.Try(entry.Card.Root,out var rect))bounds.Add(rect);
        }
        internal void Suspend(){running=false;Reset();}
        public void Dispose()
        {
            Suspend();if(current==this)current=null;
            harmony?.UnpatchSelf();harmony=null;installed=false;view.Dispose();
        }
    }
}
