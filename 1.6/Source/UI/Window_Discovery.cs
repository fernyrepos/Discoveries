using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
namespace Discoveries
{
    [HotSwappable]
    [StaticConstructorOnStartup]
    public class Window_Discovery : Window
    {
        private const float AtlasCellPadding = 1f / 32f;
        private const float AtlasCellSize = 0.1875f;

        private static readonly Color Gold = new Color(1f, 0.82f, 0.32f);
        private static Texture2D snoozeTex;
        private static Texture2D SnoozeTex => snoozeTex ??= ContentFinder<Texture2D>.Get("Discoveries/Snooze");
        private static Texture2D glowTex;
        private static Texture2D GlowTex => glowTex ??= MakeTexture(128, (x, y) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y)), 2f));
        private static Texture2D ringTex;
        private static Texture2D RingTex => ringTex ??= MakeTexture(256, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float d = (r - 0.86f) / 0.06f;
            return Mathf.Exp(-d * d) * Mathf.Clamp01((1f - r) * 12f);
        });
        private static Texture2D burstTex;
        private static Texture2D BurstTex => burstTex ??= MakeTexture(256, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float angle = Mathf.Atan2(y, x);
            float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 7f)), 28f);
            float falloff = Mathf.Pow(Mathf.Clamp01(1f - r), 1.4f);
            return ray * falloff * Mathf.Clamp01(r * 6f) + Mathf.Pow(Mathf.Clamp01(1f - r * 2.2f), 2f) * 0.5f;
        });

        private Def def;
        private Thing thingContext;
        private Pawn pawn;
        private bool isHumanlike;
        private DefType defType;
        private float startTime = -1f;
        private static readonly HashSet<ThingDef> refreshedIcons = new HashSet<ThingDef>();
        public Window_Discovery(Def def, Thing thingContext = null)
        {
            this.def = def;
            this.thingContext = thingContext;
            this.pawn = thingContext as Pawn;
            isHumanlike = ModsConfig.BiotechActive && pawn != null && pawn.RaceProps.Humanlike && pawn.genes != null;
            if (def is FactionDef) defType = DefType.Faction;
            else if (def is XenotypeDef) defType = DefType.Xenotype;
            else defType = DefType.Thing;
            RefreshPlantIcon(def as ThingDef);
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = false;
        }
        public override Vector2 InitialSize => new Vector2(600f, 700f);

        public override void DoWindowContents(Rect inRect)
        {
            if (startTime < 0f)
            {
                startTime = Time.realtimeSinceStartup;
            }
            float t = Time.realtimeSinceStartup - startTime;

            float titleHeight = 40f;
            float iconSize = 250f;
            float iconOffset = 50f;
            float labelOffset = 10f;
            float labelHeight = 30f;
            float labelWidth = 400f;
            float descOffset = 10f;
            float descHeight = 200f;
            float descWidth = 375f;
            float buttonHeight = 30f;
            float buttonWidth = descWidth;

            float titleFade = Fade(t, 0f, 0.25f);
            float labelFade = Fade(t, 0.2f, 0.25f);
            float descFade = Fade(t, 0.3f, 0.3f);

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperCenter;
            Rect titleRect = new Rect(inRect.x, inRect.y, inRect.width, titleHeight);
            GUI.color = new Color(1f, 1f, 1f, titleFade);
            Widgets.Label(new Rect(titleRect.x, titleRect.y, titleRect.width, titleRect.height), "Disc_YouDiscovered".Translate());
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;
            Rect iconRect = new Rect(inRect.width / 2f - iconSize / 2f, titleRect.yMax + iconOffset, iconSize, iconSize);

            DrawIconEffects(iconRect, t);
            DrawAnimatedIcon(iconRect, t);

            if (thingContext != null)
            {
                Widgets.InfoCardButton(iconRect.xMax, iconRect.y, thingContext);
            }
            Text.Anchor = TextAnchor.UpperCenter;
            Text.Font = GameFont.Medium;
            string label = GetLabel();
            Rect labelRect = new Rect(inRect.width / 2f - labelWidth / 2f, iconRect.yMax + labelOffset, labelWidth, labelHeight);
            GUI.color = new Color(1f, 1f, 1f, labelFade);
            Widgets.Label(new Rect(labelRect.x, labelRect.y, labelRect.width, labelRect.height), label);
            GUI.color = Color.white;
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Rect descRect = new Rect(inRect.width / 2f - descWidth / 2f, labelRect.yMax + descOffset, descWidth, descHeight);
            string description = GetDescription();
            GUI.color = new Color(1f, 1f, 1f, descFade);
            Widgets.LabelScrollable(descRect, description, ref scrollPosition);
            GUI.color = Color.white;
            if (isHumanlike)
            {
                if (Widgets.ButtonText(new Rect(inRect.width / 2f - buttonWidth / 2f, inRect.height - buttonHeight * 2f - 10, buttonWidth, buttonHeight), "Disc_ViewGenes".Translate()))
                {
                    Find.WindowStack.Add(new Dialog_ViewGenes(pawn));
                }
            }
            if (Widgets.ButtonText(new Rect(inRect.width / 2f - buttonWidth / 2f, inRect.height - buttonHeight, buttonWidth, buttonHeight), "Disc_GotIt".Translate()))
            {
                Close();
            }

            float snoozeButtonSize = 20f;
            float snoozeMargin = 6f;
            Rect snoozeRect = new Rect(inRect.width - snoozeButtonSize - snoozeMargin, snoozeMargin, snoozeButtonSize, snoozeButtonSize);
            if (Widgets.ButtonImage(snoozeRect, SnoozeTex))
            {
                DoSnoozeFloatMenu();
            }
            TooltipHandler.TipRegion(snoozeRect, "Disc_SnoozeTooltip".Translate());
        }

        private void DrawIconEffects(Rect iconRect, float t)
        {
            Vector2 center = iconRect.center;
            float size = iconRect.width;

            float glow = Fade(t, 0.1f, 0.3f) * (1f - Fade(t, 0.5f, 0.7f));
            DrawFx(GlowTex, center, size * 1.4f, Gold, glow * 0.13f);

            float flash = Mathf.Clamp01(t / 0.3f);
            DrawFx(GlowTex, center, size * (1.0f + 0.5f * EaseOutCubic(flash)), Color.white, Mathf.Pow(1f - flash, 2f) * 0.35f);

            float burstProgress = Mathf.Clamp01(t / 0.7f);
            DrawFx(BurstTex, center, size * (0.9f + 0.5f * EaseOutCubic(burstProgress)), Gold, (1f - burstProgress) * 0.3f);

            float ring = Mathf.Clamp01((t - 0.05f) / 0.6f);
            if (ring > 0f && ring < 1f)
            {
                DrawFx(RingTex, center, size * (0.7f + 0.9f * EaseOutCubic(ring)), Gold, Mathf.Pow(1f - ring, 1.5f) * 0.4f);
            }
        }

        private void DrawAnimatedIcon(Rect iconRect, float t)
        {
            float pop = Mathf.Clamp01(t / 0.35f);
            float scale = EaseOutBack(pop);
                        
            float rise = 0f;
            float bob = 0f;
            float size = iconRect.width * scale;
            if (size < 1f) return;
            Vector2 center = iconRect.center + new Vector2(0f, rise + bob);
            Rect rect = new Rect(center.x - size / 2f, center.y - size / 2f, size, size);
            if (defType == DefType.Xenotype)
            {
                GUI.color = XenotypeDef.IconColor;
                GUI.DrawTexture(rect, (def as XenotypeDef).Icon);
                GUI.color = Color.white;
            }
            else if (defType == DefType.Faction)
            {
                GUI.DrawTexture(rect, (def as FactionDef).FactionIcon);
            }
            else if (VehicleFrameworkCompat.TryDraw(rect, def, thingContext))
            {
            }
            else if (HasLinkedAtlasIcon(def as ThingDef))
            {
                DrawLinkedAtlasIcon(rect, (ThingDef)def);
            }
            else
            {
                Widgets.DefIcon(rect, def as ThingDef);
            }
        }

        private static void RefreshPlantIcon(ThingDef thingDef)
        {
            if (thingDef?.plant == null || !refreshedIcons.Add(thingDef)) return;
            if (thingDef.graphicData == null) return;
            var previous = thingDef.graphic;
            var current = thingDef.graphicData.Graphic;
            if (current == null || current == BaseContent.BadGraphic) return;
            thingDef.graphic = current;
            try
            {
                thingDef.ResolveIcon();
            }
            finally
            {
                thingDef.graphic = previous;
            }
        }

        private static bool HasLinkedAtlasIcon(ThingDef thingDef)
        {
            return thingDef != null
                && thingDef.uiIconPath.NullOrEmpty()
                && thingDef.graphicData != null
                && thingDef.graphicData.linkFlags != LinkFlags.None
                && thingDef.uiIcon != null
                && thingDef.uiIcon != BaseContent.BadTex;
        }

        private static void DrawLinkedAtlasIcon(Rect rect, ThingDef thingDef)
        {
            Texture2D atlas = Widgets.GetIconFor(thingDef);
            if (atlas == null) return;
            GUI.color = thingDef.MadeFromStuff ? thingDef.GetColorForStuff(GenStuff.DefaultStuffFor(thingDef)) : thingDef.uiIconColor;
            GUI.DrawTextureWithTexCoords(rect, atlas, new Rect(AtlasCellPadding, AtlasCellPadding, AtlasCellSize, AtlasCellSize));
            GUI.color = Color.white;
        }

        private static void DrawFx(Texture2D texture, Vector2 center, float size, Color color, float alpha)
        {
            if (alpha <= 0.003f || size <= 0.5f) return;
            GUI.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
            GUI.DrawTexture(new Rect(center.x - size / 2f, center.y - size / 2f, size, size), texture);
            GUI.color = Color.white;
        }

        private static float Fade(float t, float start, float duration)
        {
            return EaseOutCubic(Mathf.Clamp01((t - start) / duration));
        }

        private static float EaseOutCubic(float x)
        {
            float inverse = 1f - x;
            return 1f - inverse * inverse * inverse;
        }

        private static float EaseOutBack(float x)
        {
            const float overshoot = 1f;
            float shifted = x - 1f;
            return 1f + (overshoot + 1f) * shifted * shifted * shifted + overshoot * shifted * shifted;
        }

        private static Texture2D MakeTexture(int size, Func<float, float, float> alphaAt)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alphaAt(nx, ny)) * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private void DoSnoozeFloatMenu()
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("Disc_SnoozeHalfDay".Translate(), () => DoSnooze(GenDate.TicksPerDay / 2)),
                new FloatMenuOption("Disc_SnoozeOneDay".Translate(), () => DoSnooze(GenDate.TicksPerDay)),
                new FloatMenuOption("Disc_SnoozeTwoDays".Translate(), () => DoSnooze(GenDate.TicksPerDay * 2)),
                new FloatMenuOption("Disc_SnoozeThreeDays".Translate(), () => DoSnooze(GenDate.TicksPerDay * 3)),
                new FloatMenuOption("Disc_SnoozeFiveDays".Translate(), () => DoSnooze(GenDate.TicksPerDay * 5)),
                new FloatMenuOption("Disc_SnoozeTenDays".Translate(), () => DoSnooze(GenDate.TicksPerDay * 10)),
                new FloatMenuOption("Disc_SnoozeQuadrum".Translate(), () => DoSnooze(GenDate.TicksPerQuadrum)),
                new FloatMenuOption("Disc_SnoozeYear".Translate(), () => DoSnooze(GenDate.TicksPerYear)),
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void DoSnooze(int ticks)
        {
            DiscoveryTracker.Snooze(ticks);
            DiscoveryQueue.ClearQueue();
            Close();
        }

        private static Vector2 scrollPosition = Vector2.zero;
        private string GetLabel()
        {
            if (defType == DefType.Xenotype)
            {
                return (def as XenotypeDef).LabelCap;
            }
            else if (defType == DefType.Faction)
            {
                return (def as FactionDef).LabelCap;
            }
            else
            {
                return def.LabelCap;
            }
        }
        private string GetDescription()
        {
            if (defType == DefType.Xenotype)
            {
                return (def as XenotypeDef).description;
            }
            else if (defType == DefType.Faction)
            {
                return (def as FactionDef).Description;
            }
            else
            {
                return def.description;
            }
        }
        public override void Close(bool doCloseSound = true)
        {
            base.Close(doCloseSound);
            if (DiscoveriesMod.settings.pauseAfterDiscoveryClose && Current.ProgramState == ProgramState.Playing)
            {
                Find.TickManager.Pause();
            }
            DiscoveryTracker.CheckAndQueueUnlocksFor(def);
            DiscoveryQueue.TryShowNext();
        }
    }
    internal enum DefType
    {
        Thing,
        Xenotype,
        Faction
    }
}
