using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NzFaceLessManMod
{
    /// <summary>
    /// 变身类能力的基因迁移入口。
    ///
    /// 携带“显性表型”(GeneDefExt.dominantPhenotype) 的 Pawn：
    /// 变身注入的基因包里，外观类基因不会落地；同时清理阶段也不会剥离其身上已有的外观类基因，
    /// 于是 Pawn 保持变身前的发型 / 发色 / 肤色 / 体型 / 头型 / 毛皮等表型。
    ///
    /// 原理：1.7 的外观完全由 Pawn_GeneTracker.Notify_GenesChanged 在基因增删时改写 story.* 来完成
    /// （见 Pawn_GeneTracker.cs:913），所以“不删不加外观基因”= 外观零变化，
    /// 不需要快照/回写 story 字段，也不需要补 SetAllGraphicsDirty。
    /// </summary>
    public static class MorphUtil
    {
        /// <summary>该 Pawn 是否携带激活的显性表型基因</summary>
        public static bool HasDominantPhenotype(Pawn pawn)
        {
            if (pawn?.genes == null)
            {
                return false;
            }

            List<Gene> genes = pawn.genes.GenesListForReading;
            for (int i = 0; i < genes.Count; i++)
            {
                if (!genes[i].Active)
                {
                    continue;
                }
                if (IsDominantPhenotypeDef(genes[i].def))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>该 GeneDef 是否为显性表型基因本身（本体在清理阶段必须留下，否则变完一次就永久失效）</summary>
        public static bool IsDominantPhenotypeDef(GeneDef def)
        {
            GeneDefExt ext = def?.GetModExtension<GeneDefExt>();
            return ext != null && ext.dominantPhenotype;
        }

        /// <summary>
        /// 外观类基因：会经由 Notify_GenesChanged 改写 story.hairDef / HairColor / SkinColorBase /
        /// skinColorOverride / bodyType / headType / beardDef / furDef，或带渲染节点(GeneDef.HasDefinedGraphicProperties)
        /// </summary>
        public static bool IsPhenotypeGene(GeneDef def)
        {
            if (def == null)
            {
                return false;
            }

            return def.hairColorOverride.HasValue
                || def.skinColorBase.HasValue
                || def.skinColorOverride.HasValue
                || def.minMelanin >= 0f
                || def.skinIsHairColor
                || def.neverGrayHair
                || def.bodyType.HasValue
                || def.forcedHair != null
                || def.fur != null
                || !def.tattoosVisible
                || def.hairTagFilter != null
                || def.beardTagFilter != null
                || !def.forcedHeadTypes.NullOrEmpty()
                || def.HasDefinedGraphicProperties;
        }

        /// <summary>
        /// 清理某一类基因(Endogene/Xenogene)。
        /// keepPhenotype 为 true 时保留外观类基因与显性表型基因本体。
        /// </summary>
        public static void CleanGenes(Pawn pawn, bool endogene, bool keepPhenotype)
        {
            if (pawn?.genes == null)
            {
                return;
            }

            List<Gene> list = endogene ? pawn.genes.Endogenes : pawn.genes.Xenogenes;
            for (int num = list.Count - 1; num >= 0; num--)
            {
                GeneDef def = list[num].def;
                if (IsDominantPhenotypeDef(def))
                {
                    continue;
                }
                if (keepPhenotype && IsPhenotypeGene(def))
                {
                    continue;
                }
                pawn.genes.RemoveGene(list[num]);
            }
        }

        public static void AddGenes(Pawn pawn, IEnumerable<GeneDef> genes, bool xenogene, bool keepPhenotype)
        {
            if (genes == null)
            {
                return;
            }

            foreach (GeneDef def in genes)
            {
                AddGene(pawn, def, xenogene, keepPhenotype);
            }
        }

        /// <summary>
        /// 添加单个基因。返回 false 表示被显性表型拦下了（未注入），供调用方做额外处理。
        /// </summary>
        public static bool AddGene(Pawn pawn, GeneDef def, bool xenogene, bool keepPhenotype)
        {
            if (pawn?.genes == null || def == null)
            {
                return false;
            }

            // 外观交给显性表型：新形态的外观基因不落地
            if (keepPhenotype && IsPhenotypeGene(def))
            {
                return false;
            }

            // 显性表型基因本体不重复挂载
            if (IsDominantPhenotypeDef(def) && HasGeneDef(pawn, def))
            {
                return false;
            }

            pawn.genes.AddGene(def, xenogene);
            return true;
        }

        private static bool HasGeneDef(Pawn pawn, GeneDef def)
        {
            List<Gene> genes = pawn.genes.GenesListForReading;
            for (int i = 0; i < genes.Count; i++)
            {
                if (genes[i].def == def)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
