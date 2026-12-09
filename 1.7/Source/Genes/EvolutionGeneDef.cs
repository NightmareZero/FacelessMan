using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace NzFaceLessManMod
{

    public class EvolutionGeneDef : GeneDef, IComparable<EvolutionGeneDef>
    {
        // 取得该进化要求的点数
        public int evolution = 0;

        // 不可自选
        public bool cannotBeChosen = false;

        // 当移除时警告
        public bool warnOnRemove = false;
        public string warnOnRemoveText = null;

        // 是否可以在基因组中生成
        public new bool canGenerateInGeneSet = false;

        /// <summary>
        /// canGenerateInGeneSet 用的是 new 字段隐藏，XML 与字段初始化只能改到派生字段，
        /// 而 GeneSet.CanAddGeneDuringGeneration / GeneUtility.GenerateGeneSet 读的是 GeneDef 上的那个，
        /// 不同步的话进化基因会被随机生成进基因包。这里统一对齐。
        /// </summary>
        public override void ResolveReferences()
        {
            base.ResolveReferences();
            base.canGenerateInGeneSet = canGenerateInGeneSet;
        }

        // 前置要求
        public List<EvolutionGeneDef> requireGene = new();

        // 排除要求
        public List<EvolutionGeneDef> excludeGene = new();

        // 前置要求
        public GeneDef Prerequisite => prerequisite;

        // 冲突标签
        public List<string> ExclusionTags => exclusionTags;

        public EvolutionGeneDef()
        {
            geneClass = typeof(GeneExt);
        }

        public int CompareTo(EvolutionGeneDef other)
        {
            return this.displayOrderInCategory.CompareTo(other.displayOrderInCategory);
        }
        
        
    }
}