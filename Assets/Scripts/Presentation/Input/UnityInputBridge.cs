using Overload.Core;
using UnityEngine;

namespace Overload.Presentation
{
    public sealed class UnityInputBridge
    {
        PlayerInput pending;

        public void Sample(Camera camera, Vec2 position)
        {
            int x = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0)
                  - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
            int y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                  - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            pending.Move = new Vec2(x,y);
            Vector3 mouse = camera.ScreenToWorldPoint(Input.mousePosition);
            pending.Aim = new Vec2(mouse.x * 100, mouse.y * 100) - position;
            pending.Dash |= Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);
            pending.Pulse |= Input.GetKeyDown(KeyCode.E) || Input.GetMouseButtonDown(1);
        }
        public PlayerInput Consume()
        {
            var input = pending;
            pending.Dash = pending.Pulse = false;
            return input;
        }
    }
}
