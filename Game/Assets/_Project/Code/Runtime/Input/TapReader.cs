using System;
using UnityEngine;
using UnityEngine.InputSystem.EnhancedTouch;

namespace Game.Runtime.Input
{
    /// <summary>
    /// Reports every finger as it touches the screen. Events arrive per finger, so several thumbs in one
    /// frame and touches shorter than a frame all count.
    /// </summary>
    public sealed class TapReader : MonoBehaviour
    {
        /// <summary>The touched point in screen pixels.</summary>
        public event Action<Vector2> Tapped;

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
#if UNITY_EDITOR
            TouchSimulation.Enable(); // the mouse counts as a finger
#endif
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerDown += OnFingerDown;
        }

        private void OnDisable()
        {
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerDown -= OnFingerDown;
#if UNITY_EDITOR
            TouchSimulation.Disable();
#endif
            EnhancedTouchSupport.Disable();
        }

        private void OnFingerDown(Finger finger) => Tapped?.Invoke(finger.screenPosition);
    }
}
