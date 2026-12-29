#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityStandardAssets._2D;

[CustomEditor(typeof(CameraFollow))]
internal sealed class CameraFollowEditor : Editor
{
    private const string SnapKey = "Game031.CameraBounds.Snap";
    private const string StepKey = "Game031.CameraBounds.Step";
    private bool snap;
    private float step;

    private void OnEnable()
    {
        snap = EditorPrefs.GetBool(SnapKey, true);
        step = EditorPrefs.GetFloat(StepKey, 1f);
    }

    private Vector2 Snap(Vector2 point)
    {
        if (!snap && !Event.current.control && !Event.current.command) return point;
        return new Vector2(Mathf.Round(point.x / step), Mathf.Round(point.y / step)) * step;
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Outer View Bounds", EditorStyles.boldLabel);
        EditorGUI.BeginChangeCheck();
        snap = EditorGUILayout.Toggle("Snap to Grid", snap);
        step = Mathf.Max(0.01f, EditorGUILayout.FloatField("Grid Step", step));
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool(SnapKey, snap);
            EditorPrefs.SetFloat(StepKey, step);
        }
        EditorGUILayout.HelpBox("Hold Ctrl/Cmd for temporary snapping. Drag a yellow vertex, click a cyan midpoint to add, or Shift-click a vertex to remove. Keep edges from crossing.", MessageType.Info);
    }

    private void OnSceneGUI()
    {
        serializedObject.Update();
        var camera = ((CameraFollow)target).GetComponent<Camera>();
        Handles.color = Color.green;
        Handles.DrawWireCube((Vector2)camera.transform.position,
            new Vector3(camera.aspect, 1f, 0f) * (2f * camera.orthographicSize));
        var points = serializedObject.FindProperty("limits");
        int count = points.arraySize;
        for (int i = 0; i < count; i++)
        {
            var vertex = points.GetArrayElementAtIndex(i);
            Vector3 a = vertex.vector2Value;
            Vector3 b = points.GetArrayElementAtIndex((i + 1) % count).vector2Value;
            Vector3 mid = (a + b) * 0.5f;
            float size = HandleUtility.GetHandleSize(a) * 0.08f;
            Handles.color = Color.yellow;
            Handles.DrawLine(a, b, 2f);
            if (Event.current.shift && count > 3)
            {
                Handles.color = Color.red;
                if (Handles.Button(a, Quaternion.identity, size, size, Handles.DotHandleCap))
                {
                    points.DeleteArrayElementAtIndex(i);
                    break;
                }
            }
            else
            {
                EditorGUI.BeginChangeCheck();
                Vector3 moved = Handles.Slider2D(a, Vector3.forward, Vector3.right,
                    Vector3.up, size, Handles.DotHandleCap, Vector2.zero);
                if (EditorGUI.EndChangeCheck())
                {
                    Vector2 next = Snap(moved);
                    if (next != (Vector2)b && next != points.GetArrayElementAtIndex((i + count - 1) % count).vector2Value)
                        vertex.vector2Value = next;
                }
            }

            Handles.color = Color.cyan;
            if (Handles.Button(mid, Quaternion.identity, size * 0.7f, size, Handles.DotHandleCap))
            {
                Vector2 added = Snap(mid);
                if (added == (Vector2)a || added == (Vector2)b) added = mid;
                points.InsertArrayElementAtIndex(i);
                points.GetArrayElementAtIndex(i).vector2Value = a;
                points.GetArrayElementAtIndex(i + 1).vector2Value = added;
                break;
            }
        }
        serializedObject.ApplyModifiedProperties();
    }
}
#endif
