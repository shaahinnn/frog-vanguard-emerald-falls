using UnityEngine.InputSystem;

namespace EmeraldFalls
{
    public static class VanguardControls
    {
        public const Key Jump=Key.Space, Attack=Key.J, Dash=Key.LeftShift, Grapple=Key.E,
            Teleport=Key.Q, Slam=Key.S, Transform=Key.Tab, Pause=Key.Escape;
        public static readonly string[,] Rows={
            {"Move","A / D  or  Left / Right arrows"},
            {"Jump / Double jump","Space"},{"Sword attack","J  or  Left Mouse"},
            {"Dash","Left Shift"},{"Grapple","E  (hold)"},{"Teleport","Q"},
            {"Ground slam","S  or  Down, while airborne"},
            {"Shapeshift","Tab, when energy is full"},{"Pause","Esc"}};
        public static bool Held(Key key)=>Keyboard.current!=null&&Keyboard.current[key].isPressed;
        public static bool Pressed(Key key)=>Keyboard.current!=null&&Keyboard.current[key].wasPressedThisFrame;
        public static bool AttackPressed=>Pressed(Attack)||(Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame
            &&(!UnityEngine.EventSystems.EventSystem.current||!UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()));
    }
}
