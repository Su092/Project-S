using UnityEngine;

namespace S.Battle
{
    public sealed class FocusRound : InstrumentRound
    {
        [Tooltip("Full width and height of the acquisition window, as fractions of the camera viewport.")]
        public Vector2 lockWindow = new Vector2(.175f, .26f);
        public Material beamMaterial, impactHaloMaterial;
    }
}
