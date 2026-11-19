using DuckWash.Items;
using UnityEngine;

namespace DuckWash.Gameplay
{
    /// <summary>
    /// The Mini Robot helper (a market facility): once bought it hovers around the duck in the tub and
    /// scrubs a random spot every tick, so ducks get cleaned even without the player. Robot Hızı sets Strength.
    /// </summary>
    public class MiniRobot : MonoBehaviour
    {
        [SerializeField] WashStation station;
        [SerializeField] ItemManager items;
        [SerializeField] ItemDefinition robotItem;
        [SerializeField, Tooltip("Placeholder or final robot model; must have no colliders.")] Transform model;
        [SerializeField] float tick = 0.2f;
        [SerializeField] float radius = 0.22f;
        [SerializeField] float orbitRadius = 0.95f;
        [SerializeField] float orbitSpeed = 1.2f;

        float timer;

        /// <summary>Cleaning per second at a spot (same unit as the brush strength).</summary>
        public float Strength { get; set; } = 1.5f;

        public bool IsOwned => items.IsOwned(robotItem);

        /// <summary>Rough ducks per minute the robot finishes alone; used for offline earnings.</summary>
        public float DucksPerMinute => IsOwned ? Strength * 0.35f : 0f;

        void OnEnable()
        {
            items.Changed += Refresh;
            Refresh();
        }

        void OnDisable() => items.Changed -= Refresh;

        void Refresh() => model.gameObject.SetActive(IsOwned);

        void Update()
        {
            if (!IsOwned) return;
            var duck = station.CurrentDuck;
            Vector3 center = duck != null ? duck.GetComponent<Renderer>().bounds.center : transform.position;

            float angle = Time.time * orbitSpeed;
            Vector3 target = center + new Vector3(Mathf.Cos(angle) * orbitRadius, 0.55f + Mathf.Sin(Time.time * 3f) * 0.06f, Mathf.Sin(angle) * orbitRadius - 0.3f);
            model.position = Vector3.Lerp(model.position, target, 1f - Mathf.Exp(-6f * Time.deltaTime));
            Camera view = Camera.main;
            if (view != null) model.rotation = Quaternion.LookRotation(view.transform.position - model.position);

            if (duck == null || duck.IsComplete) return;
            timer += Time.deltaTime;
            if (timer < tick) return;
            timer = 0f;

            // Aim at a random point of the duck from outside and scrub where the ray lands.
            Vector3 direction = Random.onUnitSphere;
            var ray = new Ray(center + direction * 2f, -direction);
            if (duck.GetComponent<Collider>().Raycast(ray, out RaycastHit hit, 4f))
                duck.Scrub(hit.point, hit.point, hit.normal, radius, Strength * tick);
        }
    }
}
