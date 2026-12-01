using UnityEditor;
using UnityEngine;

namespace Showrunner.Player.Editor
{
    [CustomEditor(typeof(MovementProfile))]
    public class MovementProfileEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var p = (MovementProfile)target;

            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField("Level Metrics", EditorStyles.boldLabel);
            Row("Jump air time", p.JumpAirTime, "s");
            Row("Sprint jump gap", p.SprintJumpDistance, "m");
            Row("Slide-jump gap", p.SlideJumpDistance, "m");
            Row("Jump height", p.jumpHeight, "m");
            Row("Vaultable obstacle", p.vaultMaxHeight, "m");
            Row("Highest ledge (jump + mantle)", p.HighestLedgeFromJump, "m");
            Row("Slide distance (flat, from sprint)", p.slideDistance, "m");
            Row("Wall run distance (approx.)", p.WallRunDistance, "m");
            Row("Hard landing drop", p.hardLandingHeight, "m");

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Derived Physics", EditorStyles.boldLabel);
            Row("Jump velocity", p.JumpVelocity, "m/s");
            Row("Rise gravity", p.RiseGravity, "m/s²");
            Row("Fall gravity", p.FallGravity, "m/s²");
            Row("Acceleration", p.GroundAcceleration, "m/s²");
            Row("Braking", p.Braking, "m/s²");
            Row("Air acceleration", p.AirAcceleration, "m/s²");
            Row("Slide deceleration", p.SlideDeceleration, "m/s²");
            Row("Wall run gravity", p.WallRunGravity, "m/s²");
            Row("Wall jump velocity", p.WallJumpVelocity, "m/s");
            Row("Hard landing speed", p.HardLandingSpeed, "m/s");
        }

        static void Row(string label, float value, string unit) =>
            EditorGUILayout.LabelField(label, $"{value:0.##} {unit}");
    }
}
