using System.ComponentModel.DataAnnotations;

namespace TrailKeeper.GCommon;

public enum TrailCondition
{
    [Display(Name = "All clear")]
    AllClear,

    [Display(Name = "Snow")]
    Snow,

    [Display(Name = "Ice")]
    Ice,

    [Display(Name = "Mud")]
    Mud,

    [Display(Name = "Fallen trees")]
    FallenTrees,

    [Display(Name = "High water at crossings")]
    WaterCrossing,

    [Display(Name = "Hut closed")]
    HutClosed,

    [Display(Name = "Other")]
    Other
}