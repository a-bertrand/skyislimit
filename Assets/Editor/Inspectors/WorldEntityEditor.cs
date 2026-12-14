using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(WorldEntity))]
public sealed class WorldEntityEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.HelpBox("La position et les collisions se règlent sur cet objet dans la scène. Pour dupliquer un objet de gameplay avec une nouvelle identité, utilise le bouton ci-dessous.", MessageType.Info);
        using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            if (GUILayout.Button("Dupliquer avec une nouvelle identité"))
            {
                var source = (WorldEntity)target;
                var copy = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
                copy.name = source.name + " (copie)";
                foreach (var entity in copy.GetComponentsInChildren<WorldEntity>(true)) entity.SetIdentity(entity.typeId, Guid.NewGuid().ToString());
                copy.transform.position += Vector3.right;
                Undo.RegisterCreatedObjectUndo(copy, "Dupliquer un objet du niveau");
                Selection.activeGameObject = copy;
            }
    }
}
