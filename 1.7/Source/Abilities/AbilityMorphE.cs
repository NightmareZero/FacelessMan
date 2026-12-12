using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace NzFaceLessManMod
{
    public class CompAbilityMorphE : CompAbilityEffect
    {

        private bool isEndoSelected = false;

        public override IEnumerable<PreCastAction> GetPreCastActions()
        {
            return base.GetPreCastActions();
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn casterPawn = parent.pawn;
            Pawn targetPawn = casterPawn;
            if (targetPawn == null)
            {
                Log.Message("targetPawn is null");
                return;
            }

            List<FloatMenuOption> selectEndoMenu = new List<FloatMenuOption>();

            // 从施放者的基因中寻找可用的基因组
            Dictionary<string, XenotypeDef> endoGenes = Utils.GetGeneXenotypes(casterPawn);

            Log.Message("endoGenes.Count: " + endoGenes.Count);
            if (endoGenes.Count == 0)
            {
                // 在左上角弹出消息
                Messages.Message("nzflm.no_endotype".Translate(), MessageTypeDefOf.RejectInput);
                return;
            }

            if (endoGenes.Count == 1)
            {
                // 如果只有一个基因, 则直接使用第一个
                MorphEndotype(targetPawn, endoGenes.First().Value);
                this.isEndoSelected = true;
                base.Apply(target, dest);
                return;
            }

            // 绘制菜单
            foreach (var xeno_ in endoGenes)
            {
                var xeno = xeno_;
                if (xeno.Value.defName == DefsOf.Flm_FacelessMan.defName)
                {
                    continue;
                }
                else if (xeno.Value.inheritable == false)
                {
                    continue;
                }
#if DEBUG
                Log.Message("flm: draw menu xeno.Key: " + xeno.Key);
#endif
                var opt = new FloatMenuOption(xeno.Key,
                 () =>
                {
                    MorphEndotype(targetPawn, xeno.Value);
                    this.isEndoSelected = true;
                    base.Apply(target, dest);
                },
                iconColor: Color.white,
                iconTex: xeno.Value.Icon
                );
                selectEndoMenu.Add(opt);
            }

            // 显示 FloatMenu
            FloatMenu menu = new FloatMenu(selectEndoMenu)
            {
                vanishIfMouseDistant = false,
                // 弹出时暂停游戏
                forcePause = true,


                onCloseCallback = () =>
                {
                    // 如果未选择任何选项, 则移除CD
                    if (isEndoSelected == false)
                    {
                        // 在左上角输出内容
                        Messages.Message("nzflm.no_endotype_selected".Translate(), MessageTypeDefOf.RejectInput);
                        this.parent.ResetCooldown();
                    }
#if DEBUG
                    Log.Message("flm: no select option");
#endif

                }
            };

            Find.WindowStack.Add(menu);
        }

        /// <summary>
        /// 从施放者身上, 移除一个基因, 并将其移植到目标身上
        /// </summary>
        public static void MorphEndotype(Pawn target, XenotypeDef xeno)
        {
            // 清除旧基因
            CleanOldEndotype(target);
            // 添加新基因
            AddNewEndotypeGenes(target, xeno);
            // 同步种族身份(名字/图标)
            UpdateXenotypeIdentity(target, xeno);
            // 播放声音
            DefsOf.FoamSpray_Resolve.PlayOneShot(new TargetInfo(target.Position, target.Map, false));
        }

        /// <summary>
        /// 添加新基因
        /// 根据xenoType的内源性添加谱系/异种基因
        /// </summary>
        public static void AddNewEndotypeGenes(Pawn target, XenotypeDef xenotype)
        {
#if DEBUG
            Log.Message("flm: Add endogene: " + xenotype.label);
#endif
            bool keepPhenotype = MorphUtil.HasDominantPhenotype(target);

            var excludedGenes = DefsOf.Flm_MorphingE.GetModExtension<AbilityDefExt>()?.excludedMorphGenes;
            foreach (GeneDef gene in xenotype.AllGenes)
            {
                if (excludedGenes?.Contains(gene) == true)
                {
                    continue;
                }
#if DEBUG
                Log.Message("flm: Add gene: " + gene.label);
#endif
                MorphUtil.AddGene(target, gene, xenogene: false, keepPhenotype);
            }
        }


        /// <summary>
        /// 同步 Pawn_GeneTracker 上的种族身份字段，否则名字与图标会停留在变身前
        /// 注意：必须用 SetXenotypeDirect，SetXenotype 会 ClearXenogenes 清掉异种基因
        /// </summary>
        public static void UpdateXenotypeIdentity(Pawn target, XenotypeDef xeno)
        {
            if (target?.genes == null || xeno == null)
            {
                return;
            }

            target.genes.SetXenotypeDirect(xeno);

            // iconDef 的优先级高于 Xenotype.Icon，之前被其他能力(Evolve/Reimplant)设过就必须清掉，
            // 清空后 XenotypeIcon 会回落到 Xenotype.Icon，与变身菜单里显示的图标一致
            target.genes.iconDef = null;

            // hybrid 是原版生育系统专用的“可继承基因集拼不出任何单一 XenotypeDef”标记，
            // 原版唯一赋值点 PregnancyUtility.cs:261 必然同时给 Xenotype=Baseliner + xenotypeName="Hybrid"，三者是配套的。
            // 而 E 变身是 CleanOldEndotype 全删 + 遍历 xeno.AllGenes(=xeno.genes) 全加，
            // 结算后 endogene 集与目标 def 精确相等，属于可遗传纯种，不应带这个出身标记。
            // 必须显式清掉的原因：SetXenotype/SetXenotypeDirect 两个 setter 都不清 hybrid，
            // 出生时的混血标记会一直漂到 (Xenotype=Flm_Warrior, hybrid=true) 这种原版不存在的组合。
            // 再经 AbilityReimplantXeno 的 SetXenotype(Baseliner) 就会变成
            // (Baseliner, hybrid=true, xenotypeName=null)，名字显示“独特”、图标回落 Basic，与基因实际内容自相矛盾。
            target.genes.hybrid = false;
        }

        /// <summary>
        /// 移除旧的异种基因
        /// </summary>
        public static void CleanOldEndotype(Pawn target)
        {
            MorphUtil.CleanGenes(target, endogene: true, keepPhenotype: MorphUtil.HasDominantPhenotype(target));
        }
    }
}