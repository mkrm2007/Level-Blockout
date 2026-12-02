using UnityEngine;

namespace EasyPeasyFirstPersonController
{
    public interface IInputManager
    {
        Vector2 moveInput { get; }
        Vector2 lookInput { get; }
        bool jump { get; }
        bool sprint { get; }
        /// <summary>Let go of a hang point / ledge (Left Ctrl or C).</summary>
        bool drop { get; }
    }
}