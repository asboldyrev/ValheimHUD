using System;

namespace ValheimHUD
{
    internal enum SummonKind { Skeleton, Wolf, Boar, Moose, Bear, Unknown }
    internal enum ShieldDisplay { Bar, Frame, Off }
    internal enum SummonPlacement { Auto, Top }
    // All coordinates are logical UI units relative to the card's top edge.
    // The plate includes the former external bar area without shrinking the
    // main portrait region. Geometry is constant across shield modes/states.
    internal readonly struct SummonCardLayout
    {
        internal readonly float Width, Height, Inset, HealthHeight, ShieldHeight,
            ShieldTop, ArtTop;
        internal SummonCardLayout(float size)
        {
            float scale = Math.Max(.5f, Math.Min(1.5f, size/64f));
            Width = size;
            Inset = 2*scale;
            HealthHeight = 4*scale;
            ShieldHeight = 2*scale;
            ShieldTop = Inset + HealthHeight + scale;
            ArtTop = ShieldTop + ShieldHeight + scale;
            Height = size + 8*scale;
        }
        internal float ArtBottom => Inset;
        // The native skull trophy has noticeably more transparent area below
        // its visible shape. Move its optical centre down without shifting the
        // other species or drawing outside the portrait region.
        internal float PictureTop(SummonKind kind)
            => ArtTop + (kind == SummonKind.Skeleton ? Math.Min(6, Width*.08f) : 0);
    }
    internal static class SummonPolicy
    {
        internal const int DefaultSize = 64, MinSize = 20, MaxSize = 96;
        internal const int DefaultGap = 4, DefaultX = 0, DefaultY = -64;
        internal static SummonKind Identify(string prefab)
        {
            switch (prefab)
            {
                case "Skeleton_Friendly": return SummonKind.Skeleton;
                case "Wolf_spiritcaller": return SummonKind.Wolf;
                case "Boar_spiritcaller": return SummonKind.Boar;
                case "Moose_spiritcaller": return SummonKind.Moose;
                case "Bjorn_spiritcaller": return SummonKind.Bear;
                default: return SummonKind.Unknown;
            }
        }
        internal static string Trophy(SummonKind kind)
        {
            switch (kind)
            {
                case SummonKind.Skeleton: return "TrophySkeleton";
                case SummonKind.Wolf: return "TrophyWolf";
                case SummonKind.Boar: return "TrophyBoar";
                case SummonKind.Moose: return "TrophyMoose";
                case SummonKind.Bear: return "TrophyBjorn";
                default: return "";
            }
        }
        internal static bool Belongs(string follow, string player, bool observed, bool ambiguous)
        {
            if (ambiguous || string.IsNullOrEmpty(player)) return false;
            if (string.IsNullOrEmpty(follow)) return observed;
            return string.Equals(follow, player, StringComparison.Ordinal);
        }
        internal static float Fraction(float value, float total)
        {
            if (float.IsNaN(value) || float.IsNaN(total) || float.IsInfinity(value) ||
                float.IsInfinity(total) || total <= 0) return 0;
            return Math.Max(0, Math.Min(1, value / total));
        }
        internal static int Row(SummonKind kind) => kind == SummonKind.Skeleton ? 0 : 1;
        internal static float RowWidth(int count, float size, float gap)
            => count <= 0 ? 0 : count * size + (count - 1) * gap;
        // Icons keep their size unless the available width cannot even fit the row.
        internal static float FitSize(int count, float available, float size, float gap)
            => count <= 0 ? size : Math.Max(0, Math.Min(size, (available - (count - 1) * gap) / count));
        // The relocated effects usually do not touch the summon area. Move
        // down only when their actual boxes would overlap.
        internal static float AvoidTop(float left,float right,float top,float height,
            float effectLeft,float effectRight,float effectBottom,float effectTop,float gap)
            =>left<effectRight+gap&&right>effectLeft-gap&&top>effectBottom-gap&&top-height<effectTop+gap
                ?Math.Min(top,effectBottom-gap):top;
        internal static float Top(float mapTop, float? buffBottom, bool useVanilla, float gap)
            => useVanilla && buffBottom.HasValue ? Math.Min(mapTop, buffBottom.Value - gap) : mapTop;
    }
}
