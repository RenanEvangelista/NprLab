using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Source of commands: the player, or a script.</summary>
    public interface IFightCommands
    {
        /// <summary>Called once per frame, before the simulation.</summary>
        FightInput Read(float cameraYawDeg);

        /// <summary>Camera look of this frame, in Input Manager mouse units; zero while the cursor is free.</summary>
        Vector2 Look { get; }

        bool DebugPanel { get; }

        /// <summary>Camera reaction to the hits. Scripts keep it on.</summary>
        bool CameraImpact => true;

        /// <summary>Drawn effects of the hits. Scripts keep them on.</summary>
        bool Effects => true;

        /// <summary>True for one frame: practice only, fills the energy.</summary>
        bool FillEnergy => false;

        /// <summary>The player wants to see the keys again.</summary>
        bool ShowKeys => false;
    }
}
