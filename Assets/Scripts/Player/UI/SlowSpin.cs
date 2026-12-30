using UnityEngine;

namespace Skybreak.Player.UI
{
    /// <summary>Turns a UI element slowly, in unscaled time.</summary>
    public sealed class SlowSpin : MonoBehaviour
    {
        public float degreesPerSecond = 2;
        void Update() => transform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * degreesPerSecond);
    }
}
