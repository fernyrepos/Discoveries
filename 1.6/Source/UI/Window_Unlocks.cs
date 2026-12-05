using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
namespace Discoveries
{
    [HotSwappable]
    public class Window_Unlocks : Window
    {
        private class Row
        {
            public string label;
            public string kind;
            public string tooltip;
            public ThingDef icon;
        }

        private const float TitleHeight = 40f;
        private const float RowHeight = 32f;
        private const float ButtonHeight = 30f;
        private const float ButtonWidth = 375f;
        private const float KindWidth = 110f;
        private const float IconSize = 24f;

        private List<Row> rows = new List<Row>();
        private Vector2 scrollPosition = Vector2.zero;

        public override Vector2 InitialSize => new Vector2(560f, 640f);

        public Window_Unlocks(List<DiscoveryUnlock> unlocks)
        {
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = false;
            onlyOneOfTypeAllowed = false;
            forceCatchAcceptAndCancelEventEvenIfUnfocused = true;
            closeOnAccept = true;
            closeOnCancel = true;
            BuildRows(unlocks);
        }

        private void BuildRows(List<DiscoveryUnlock> unlocks)
        {
            string researchKind = "Disc_UnlockKind_Research".Translate();
            string recipeKind = "Disc_UnlockKind_Recipe".Translate();
            string surgeryKind = "Disc_UnlockKind_Surgery".Translate();
            foreach (var unlock in unlocks.Where(u => !u.obscured && u.def is ResearchProjectDef))
            {
                rows.Add(new Row { label = unlock.def.LabelCap, kind = researchKind, tooltip = unlock.def.description });
            }
            int obscuredResearch = unlocks.Count(u => u.obscured && u.def is ResearchProjectDef);
            if (obscuredResearch > 0)
            {
                rows.Add(new Row { label = "Disc_ObscuredResearch".Translate(obscuredResearch), kind = researchKind });
            }
            foreach (var unlock in unlocks.Where(u => !u.obscured && u.def is RecipeDef))
            {
                var recipe = (RecipeDef)unlock.def;
                rows.Add(new Row { label = recipe.LabelCap, kind = recipe.IsSurgery ? surgeryKind : recipeKind, tooltip = recipe.description, icon = recipe.UIIconThing });
            }
            int obscuredRecipes = unlocks.Count(u => u.obscured && u.def is RecipeDef);
            if (obscuredRecipes > 0)
            {
                rows.Add(new Row { label = "Disc_ObscuredRecipes".Translate(obscuredRecipes), kind = recipeKind });
            }
        }

        public override void DoWindowContents(Rect inRect)
        {
            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.UpperCenter;
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, TitleHeight), "Disc_UnlocksTitle".Translate());
            Text.Anchor = TextAnchor.UpperLeft;
            Text.Font = GameFont.Small;

            Rect listRect = new Rect(inRect.x, inRect.y + TitleHeight + 10f, inRect.width, inRect.height - TitleHeight - ButtonHeight - 20f);
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, rows.Count * RowHeight);
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            for (int i = 0; i < rows.Count; i++)
            {
                Rect rowRect = new Rect(0f, i * RowHeight, viewRect.width, RowHeight);
                if (rowRect.yMax < scrollPosition.y || rowRect.y > scrollPosition.y + listRect.height)
                {
                    continue;
                }
                DrawRow(rowRect, rows[i], i);
            }
            Widgets.EndScrollView();

            Rect buttonRect = new Rect(inRect.width / 2f - ButtonWidth / 2f, inRect.height - ButtonHeight, ButtonWidth, ButtonHeight);
            if (Widgets.ButtonText(buttonRect, "Disc_GotIt".Translate()))
            {
                Close();
            }
        }

        private void DrawRow(Rect rowRect, Row row, int index)
        {
            if (index % 2 == 0)
            {
                Widgets.DrawLightHighlight(rowRect);
            }
            Widgets.DrawHighlightIfMouseover(rowRect);
            if (row.icon != null)
            {
                Widgets.DefIcon(new Rect(rowRect.x + 4f, rowRect.y + (RowHeight - IconSize) / 2f, IconSize, IconSize), row.icon);
            }
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(new Rect(rowRect.x + IconSize + 12f, rowRect.y, rowRect.width - IconSize - KindWidth - 20f, RowHeight), row.label);
            GUI.color = Color.gray;
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(new Rect(rowRect.xMax - KindWidth - 4f, rowRect.y, KindWidth, RowHeight), row.kind);
            GUI.color = Color.white;
            Text.Anchor = TextAnchor.UpperLeft;
            if (!row.tooltip.NullOrEmpty())
            {
                TooltipHandler.TipRegion(rowRect, row.tooltip);
            }
        }

        public override void Close(bool doCloseSound = true)
        {
            base.Close(doCloseSound);
            DiscoveryQueue.TryShowNext();
        }
    }
}
