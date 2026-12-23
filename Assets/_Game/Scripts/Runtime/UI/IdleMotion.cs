using Template.Feel;
using UnityEngine;

namespace NightCourier.UI
{
    /// <summary>
    /// A slow sine loop on Home: bobbing down and back, or breathing in scale. It stops with its screen (Update
    /// doesn't run while hidden) and rests with Reduce motion.
    /// </summary>
    public sealed class IdleMotion : MonoBehaviour
    {
        private RectTransform _rect;
        private Vector2 _rest;
        private float _seconds;
        private float _bob;
        private float _grow;

        /// <param name="bob">Canvas units down at the low point.</param>
        /// <param name="grow">Extra scale at the high point.</param>
        public static void Add(RectTransform target, float seconds, float bob, float grow)
        {
            var motion = target.gameObject.AddComponent<IdleMotion>();
            motion._rect = target;
            motion._rest = target.anchoredPosition;
            motion._seconds = seconds;
            motion._bob = bob;
            motion._grow = grow;
        }

        private void Update()
        {
            float t = JuiceFx.ReduceMotion ? 0f : 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / _seconds);
            _rect.anchoredPosition = _rest + new Vector2(0f, -_bob * t);
            _rect.localScale = Vector3.one * (1f + _grow * t);
        }
    }
}
