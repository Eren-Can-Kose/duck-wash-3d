using UnityEngine;

namespace DuckWash.Locations
{
    /// <summary>
    /// Optional component on a location's environment prefab for environments that bring their own tub:
    /// hides the default tub and water, and moves the camera and the duck belt to poses inside the prefab.
    /// Leaving a pose empty keeps the scene's default for it.
    /// </summary>
    public class EnvironmentLayout : MonoBehaviour
    {
        [SerializeField, Tooltip("Hide the scene's default tub and water (this environment has its own).")] bool hideDefaultTub = true;
        [SerializeField, Tooltip("Camera position and rotation here (optional).")] Transform cameraPose;
        [SerializeField, Tooltip("Where the duck belt's root goes here (optional).")] Transform beltPose;
        [SerializeField, Tooltip("Hide the belt's track so the waiting ducks sit on the scenery instead.")] bool hideBeltTrack;

        public bool HideDefaultTub => hideDefaultTub;
        public Transform CameraPose => cameraPose;
        public Transform BeltPose => beltPose;
        public bool HideBeltTrack => hideBeltTrack;
    }
}
