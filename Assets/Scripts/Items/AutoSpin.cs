using DuckWash.Cleaning;
using UnityEngine;

namespace DuckWash.Items
{
    /// <summary>
    /// Döner Tabla: while a duck is being hand washed (the brush has a turntable), the fastest owned spin item turns it
    /// around by itself. The player can still drag to turn or tilt it on top.
    /// </summary>
    public class AutoSpin : MonoBehaviour
    {
        [SerializeField] CleaningBrush brush;
        [SerializeField] ItemManager items;

        void Update()
        {
            DuckTurntable turntable = brush.Turntable;
            if (turntable == null) return;
            float speed = 0f;
            foreach (ItemDefinition item in items.Items)
                if (item.SpinSpeed > speed && items.IsOwned(item)) speed = item.SpinSpeed;
            if (speed > 0f) turntable.Spin(speed * Time.deltaTime);
        }
    }
}
