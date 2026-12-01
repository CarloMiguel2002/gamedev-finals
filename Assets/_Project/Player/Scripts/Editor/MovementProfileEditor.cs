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
            Row("Jump height", p.jumpHeight, "m");
            Row("Height with air jumps", p.HeightWithAirJumps, "m");
            Row("Highest ledge (jumps + mantle)", p.HighestLedge, "m");
            Row("Jump air time", p.JumpAirTime, "s");
            Row("Running jump gap", p.RunJumpDistance, "m");
            Row("Slide jump gap", p.SlideJumpDistance, "m");
            Row("Stopping distance from run", p.StopDistance, "m");
            Row("Slide distance (flat)", p.SlideDistance, "m");
            Row("Vaultable obstacle", p.vaultMaxHeight, "m");

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Derived Physics", EditorStyles.boldLabel);
            Row("Jump velocity", p.JumpVelocity, "m/s");
            Row("Wall jump velocity", p.WallJumpVelocity, "m/s");
            Row("Roll impact speed", p.RollImpactSpeed, "m/s");
        }

        static void Row(string label, float value, string unit) =>
            EditorGUILayout.LabelField(label, $"{value:0.##} {unit}");
    }
}
