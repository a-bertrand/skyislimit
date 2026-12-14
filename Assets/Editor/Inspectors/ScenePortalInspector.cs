using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(ScenePortal))]
public sealed class ScenePortalInspector : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var destination = serializedObject.FindProperty("destinationScene");
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(destination.stringValue);
        EditorGUI.BeginChangeCheck();
        var selected = (SceneAsset)EditorGUILayout.ObjectField("Scene de destination", scene, typeof(SceneAsset), false);
        if (EditorGUI.EndChangeCheck()) destination.stringValue = AssetDatabase.GetAssetPath(selected);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("arrivalId"), new GUIContent("Id du point d'arrivee"));
        EditorGUILayout.HelpBox("Placez un SceneSpawnPoint avec cet Id dans la destination. Le Box Collider 2D doit etre en mode Is Trigger.", MessageType.Info);
        serializedObject.ApplyModifiedProperties();
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    static void DrawPortal(ScenePortal portal, GizmoType type)
    {
        Handles.Label(portal.transform.position + Vector3.up * .6f, portal.name);
    }

    [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
    static void DrawArrival(SceneSpawnPoint point, GizmoType type)
    {
        Handles.Label(point.transform.position + Vector3.up * .35f, "Arrivee " + point.Id);
    }
}
