using System.Collections.Generic;
using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>
    /// Shows owned items: the held tool rides on the brush point while scrubbing,
    /// owned facilities stand at their anchor in the scene.
    /// Models must have no colliders, or they would block the brush raycast.
    /// </summary>
    public class ItemVisuals : MonoBehaviour
    {
        [SerializeField] ItemManager manager;
        [SerializeField] CleaningBrush brush;
        [SerializeField, Tooltip("Where facility models are placed.")] Transform facilityAnchor;
        [SerializeField, Tooltip("How far the tool floats off the surface along its normal.")] float toolOffset = 0.06f;
        [SerializeField] float toolFollowSpeed = 25f;
        [SerializeField] float toolFadeSpeed = 10f;

        readonly Dictionary<ItemDefinition, GameObject> facilities = new Dictionary<ItemDefinition, GameObject>();
        ItemDefinition shownTool;
        Transform tool;
        float toolVisibility;

        void OnEnable()
        {
            manager.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            manager.Changed -= Refresh;
        }

        void Refresh()
        {
            if (shownTool != manager.EquippedTool)
            {
                if (tool != null) Destroy(tool.gameObject);
                tool = null;
                shownTool = manager.EquippedTool;
                if (shownTool != null && shownTool.Model != null)
                {
                    tool = Instantiate(shownTool.Model, transform).transform;
                    tool.localScale = Vector3.zero;
                }
            }

            foreach (ItemDefinition item in manager.Items)
            {
                if (item.Kind != ItemDefinition.ItemKind.Facility || item.Model == null || facilities.ContainsKey(item) || !manager.IsOwned(item)) continue;
                facilities[item] = Instantiate(item.Model, facilityAnchor.position, facilityAnchor.rotation, facilityAnchor);
            }
        }

        void LateUpdate()
        {
            if (tool == null) return;

            toolVisibility = Mathf.MoveTowards(toolVisibility, brush.IsScrubbing ? 1f : 0f, toolFadeSpeed * Time.deltaTime);
            tool.localScale = Vector3.one * toolVisibility;
            if (!brush.IsScrubbing) return;

            Vector3 target = brush.ScrubPoint + brush.ScrubNormal * toolOffset;
            // Tool's local +Y points away from the surface.
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, brush.ScrubNormal);
            bool snap = toolVisibility < 0.2f;
            float t = snap ? 1f : 1f - Mathf.Exp(-toolFollowSpeed * Time.deltaTime);
            tool.SetPositionAndRotation(Vector3.Lerp(tool.position, target, t), Quaternion.Slerp(tool.rotation, rotation, t));
        }
    }
}
