using UnityEditor;

namespace NNN.Editor
{
    /// <summary>Commentだけを読み取り専用にし、TextAreaを含む既存の属性表示を維持する。</summary>
    public abstract class PresentationMarkerInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var property = serializedObject.GetIterator();
            bool enterChildren = true;
            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;
                using (new EditorGUI.DisabledScope(property.propertyPath == "Comment" || property.propertyPath == "m_Script"))
                    EditorGUILayout.PropertyField(property, true);
            }
            serializedObject.ApplyModifiedProperties();
        }
    }

    [CustomEditor(typeof(ObservationLogMarker)), CanEditMultipleObjects]
    public sealed class ObservationLogMarkerInspector : PresentationMarkerInspector { }

    [CustomEditor(typeof(HumanLineMarker)), CanEditMultipleObjects]
    public sealed class HumanLineMarkerInspector : PresentationMarkerInspector { }
}
