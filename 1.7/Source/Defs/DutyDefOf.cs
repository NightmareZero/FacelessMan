using Verse;
using RimWorld;
using Verse.AI;

namespace FacelessMan
{
    [DefOf]
    public static class FacelessManDefOf
    {
        static FacelessManDefOf()
        {
            DefOfHelper.EnsureInitializedInCtor(typeof(FacelessManDefOf));
        }
        
        // 自定义DutyDef
        public static DutyDef FacelessMan_Assault;
        public static DutyDef FacelessMan_Defend;
        public static DutyDef FacelessMan_Patrol;

        // 注意：不要再写 `= DutyDefOf.FleshbeastAssault;` 这种字段初始化器。
        // 一来 RebindAllDefOfs 会覆盖它，二来 FleshbeastAssault 是 Anomaly 的 DutyDef
        // （原版 DutyDefOf 里带 [MayRequireAnomaly]），没 Anomaly 时这里会直接报
        // "Failed to find DutyDef named FleshbeastAssault"。要用就直接调 DutyDefOf.FleshbeastAssault。
    }
}