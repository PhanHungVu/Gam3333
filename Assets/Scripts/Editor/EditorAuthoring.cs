using UnityEditor;
using UnityEngine;

// Small helpers shared by the authoring/setup tools (import with `using static EditorAuthoring;`).
public static class EditorAuthoring
{
    // Creates an asset folder and any missing parents.
    public static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/'); Folder(path.Substring(0, split)); AssetDatabase.CreateFolder(path.Substring(0, split), path.Substring(split + 1));
    }

    // Assigns an object reference to a serialized field by name.
    public static void Set(SerializedObject fields, string name, Object value) => fields.FindProperty(name).objectReferenceValue = value;

    // Stretches a rect between normalized anchors with no offsets.
    public static void Place(RectTransform rect, float x0, float y0, float x1, float y1)
    {
        rect.anchorMin = new Vector2(x0, y0); rect.anchorMax = new Vector2(x1, y1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
