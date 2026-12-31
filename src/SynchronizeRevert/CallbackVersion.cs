namespace SynchronizeRevert;

/// <summary>
/// Historical Synchronize balance versions that can be selected in mod settings.
/// </summary>
public enum CallbackVersion
{
    /// <summary>
    /// v0.110.0 Beta / original Early Access form:
    /// "Gain 2 (3 upgraded) Focus this turn for each unique Orb you have." No Exhaust.
    /// </summary>
    V0_110 = 0,

    /// <summary>
    /// v0.104.0 - v0.109.x Beta / pre-v0.111.1 main form:
    /// "Gain 2 Focus this turn for each unique Orb you have. Exhaust."
    /// Upgrade: "Gain 2 Focus this turn for each unique Orb you have." (loses Exhaust).
    /// </summary>
    V0_104 = 1,

    /// <summary>
    /// Vanilla v0.111.1+ (current game):
    /// "Gain 1 (2 upgraded) Focus this turn for each unique Orb you have." No Exhaust.
    /// Included so the player can switch back without disabling the mod.
    /// </summary>
    Vanilla = 2,
}
