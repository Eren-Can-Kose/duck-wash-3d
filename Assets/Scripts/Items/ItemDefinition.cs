using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>
    /// A one-time purchase in the market. Tools are mutually exclusive (one is held at a time);
    /// facilities are permanent and all owned facilities stack.
    /// </summary>
    [CreateAssetMenu(menuName = "Duck Wash/Item Definition", fileName = "Item")]
    public class ItemDefinition : ScriptableObject
    {
        public enum ItemKind { Tool, Facility }

        [SerializeField, Tooltip("Stable save key. Do not change after release.")] string id = "item";
        [SerializeField] string title = "Item";
        [SerializeField, TextArea] string description = "";
        [SerializeField] Sprite icon;
        [SerializeField] ItemKind kind = ItemKind.Tool;
        [SerializeField, Min(0), Tooltip("0 = owned from the start.")] int cost = 100;

        [Header("Effect (multiplies the upgraded brush values)")]
        [SerializeField, Min(0f)] float strengthMultiplier = 1f;
        [SerializeField, Min(0f)] float radiusMultiplier = 1f;

        [Header("Auto-feed (facilities)")]
        [SerializeField, Tooltip("≥ 0: after a hand wash the next duck comes from the glass by itself after this many seconds. -1 = not an auto-feed item.")]
        float feedDelay = -1f;

        [Header("Auto-spin (facilities)")]
        [SerializeField, Min(0f), Tooltip("> 0: while hand washing the duck turns by itself at this many degrees per second.")]
        float spinSpeed;

        [Header("Carry equipment (facilities)")]
        [SerializeField, Min(0), Tooltip("> 0: sets the player character's manual carry capacity (bag, basket, cart).")]
        int carryCapacity;
        [SerializeField, Min(0f), Tooltip("Extra walk speed fraction while owned (e.g. 0.15 = +15%).")]
        float moveSpeedBonus;

        [Header("Visual")]
        [SerializeField, Tooltip("Tools: held at the brush point while scrubbing. Facilities: placed in the scene once owned.")]
        GameObject model;

        [Header("Feel (tools)")]
        [SerializeField, Tooltip("Optional loop played while scrubbing with this tool; empty = the default scrub sound.")] AudioClip scrubLoop;
        [SerializeField, Min(0.02f), Tooltip("Seconds between light haptic taps while scrubbing.")] float hapticInterval = 0.09f;

        public string Id => id;
        public string Title => title;
        public string Description => description;
        public Sprite Icon => icon;
        public ItemKind Kind => kind;
        public int Cost => cost;
        public float StrengthMultiplier => strengthMultiplier;
        public float RadiusMultiplier => radiusMultiplier;
        public GameObject Model => model;
        public AudioClip ScrubLoop => scrubLoop;
        public float HapticInterval => hapticInterval;
        public float FeedDelay => feedDelay;
        public bool IsAutoFeed => feedDelay >= 0f;
        public float SpinSpeed => spinSpeed;
        public int CarryCapacity => carryCapacity;
        public float MoveSpeedBonus => moveSpeedBonus;
    }
}
