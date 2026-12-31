using static FaceHub.Editor.I18n;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    [CustomEditor(typeof(FaceHubController))]
    internal sealed class FaceHubInspector : UnityEditor.Editor
    {
        private void OnEnable() => LanguageChanged += Repaint;
        private void OnDisable() => LanguageChanged -= Repaint;

        public override void OnInspectorGUI()
        {
            var config = (FaceHubController)target;
            var avatar = config.GetComponent<VRCAvatarDescriptor>();
            if (!avatar || EditorUtility.IsPersistent(config))
            {
                EditorGUILayout.HelpBox(T(Msg.InspectorRoot), MessageType.Warning);
                return;
            }
            EditorGUILayout.LabelField(T(Msg.Summary, config.profiles.Count, config.clips.Count, config.bindings.Count));
            if (GUILayout.Button(T(Msg.OpenManager), GUILayout.Height(30)))
                FaceHubWindow.OpenFor(avatar);
        }
    }
}
