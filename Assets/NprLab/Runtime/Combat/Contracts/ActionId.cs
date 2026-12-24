namespace NprLab.Combat
{
    /// <summary>The action ids of Docs/combat/ficha.md, spelled exactly the same. E_BREAK is out: the demo has no stagger bar.</summary>
    public enum ActionId
    {
        H_IDLE, H_RUN, H_LIGHT_1, H_LIGHT_2, H_LIGHT_3, H_LIGHT_4, H_HEAVY, H_LAUNCH, H_AIR_1, H_AIR_2, H_SLAM,
        H_DODGE, H_COUNTER, H_PARRY, H_ULT, H_HIT_LIGHT, H_HIT_HEAVY, H_DEATH, H_CYCLONE, H_COMET,
        E_IDLE, E_MOVE, E_FAST, E_COMBO, E_HEAVY, E_AREA, E_PHASE2, E_HIT, E_LAUNCHED, E_PARRIED, E_DEATH
    }
}