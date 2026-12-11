using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace NzFaceLessManMod
{
    /// <summary>
    /// 把进化基因从原版基因页里摘出来，单独画一段。
    ///
    /// 1.7 的 GeneUIUtility.DrawSection 是 private static，没有实例字段可注入，
    /// 原来的 ___xenogenes / ___xenogenesHeight 写法打不上补丁；而且它直接对
    /// pawn 自己的基因列表做 RemoveAll，真生效了会把基因删掉。改成：
    ///   RecacheGenes 之后过滤 GeneUIUtility 的静态显示缓存（每次重绘都重建，不碰 pawn 数据）
    ///   DrawSection 之后补画进化基因那一段（curY / sectionHeight 是 ref 参数，能正常推进布局）
    /// </summary>
    [HarmonyPatch(typeof(GeneUIUtility))]
    public static class XenotypeUIPatch
    {
        private static readonly System.Reflection.FieldInfo XenogenesField =
            AccessTools.Field(typeof(GeneUIUtility), "xenogenes");

        private static readonly System.Reflection.FieldInfo EndogenesField =
            AccessTools.Field(typeof(GeneUIUtility), "endogenes");

        // 本帧被摘出来的进化基因，RecacheGenes 每帧都会重建
        private static readonly List<Gene> evGenes = new List<Gene>();

        [HarmonyPatch("RecacheGenes")]
        [HarmonyPostfix]
        public static void SplitEvolutionGenes(Thing target)
        {
            evGenes.Clear();

            // 非 pawn 走的是 geneDefs（基因编辑器 / 异种编辑器），不用处理
            if (!(target is Pawn) || XenogenesField == null || EndogenesField == null)
            {
                return;
            }

            Extract(XenogenesField.GetValue(null) as List<Gene>);
            Extract(EndogenesField.GetValue(null) as List<Gene>);
        }

        private static void Extract(List<Gene> genes)
        {
            if (genes == null)
            {
                return;
            }
            // 倒序删除 + 头插，保持原有显示顺序
            for (int i = genes.Count - 1; i >= 0; i--)
            {
                if (genes[i].def is EvolutionGeneDef)
                {
                    evGenes.Insert(0, genes[i]);
                    genes.RemoveAt(i);
                }
            }
        }

        [HarmonyPatch("DrawSection")]
        [HarmonyPostfix]
        public static void DrawEvolutionSection(Rect rect, bool xeno, ref float curY, ref float sectionHeight,
            Rect containingRect)
        {
            if (!xeno || evGenes.Count == 0)
            {
                return;
            }

            DrawSection(rect, ref curY, ref sectionHeight, containingRect);
        }

        // 布局照抄原版 GeneUIUtility.DrawSection，只是标题和内容换掉
        private static void DrawSection(Rect rect, ref float curY, ref float sectionHeight, Rect containingRect)
        {
            int count = evGenes.Count;
            Widgets.Label(10f, ref curY, rect.width, "nzflm.evolutionGene".Translate(),
                "nzflm.evolutionGeneDesc".Translate());

            float num = curY;
            float num2 = (rect.width - 12f - 630f - 36f) / 2f;
            int rows = (count - 1) / 6;
            float blockHeight = num2 * 2f + (float)(rows + 1) * 90f + (float)rows * 6f;
            Widgets.DrawMenuSection(new Rect(rect.x, num, rect.width, blockHeight));
            curY += num2;

            for (int i = 0; i < count; i++)
            {
                int row = i / 6;
                int col = i % 6;
                Rect box = new Rect(num2 + (float)col * 96f, curY + (float)row * 96f, 90f, 90f);
                if (containingRect.Overlaps(box))
                {
                    GeneUIUtility.DrawGene(evGenes[i], box, GeneType.Xenogene);
                }
            }

            curY = num + blockHeight;

            if (Event.current.type == EventType.Layout)
            {
                // vanilla 刚把这个字段设成外源基因段的高度，这里要累加而不是覆盖
                sectionHeight += blockHeight;
            }
        }
    }

    /// <summary>
    /// 这个方法用于处理基因编辑页面，将特定的基因隐藏起来
    /// </summary>
    [HarmonyPatch(typeof(GeneUtility), "GenesInOrder", MethodType.Getter)]
    public static class GeneUtility_GenesInOrder_Patch
    {
#if DEBUG        
        private static bool logPrinted = false; // 添加静态布尔字段
#endif        

        [HarmonyPriority(int.MinValue + 1)]
        public static void Postfix(ref List<GeneDef> __result)
        {
#if DEBUG
            if (!logPrinted) // 检查是否已经打印过日志
            {
                Log.Warning("flm: 无面人突变基因将不会被隐藏起来");
                logPrinted = true; // 设置为已打印
            }
#else      
            var window = Find.WindowStack.WindowOfType<GeneCreationDialogBase>();
            if (window != null)
            {
                __result = __result.Where(x => x is not EvolutionGeneDef).ToList();
            }
#endif
        }
    }
}
