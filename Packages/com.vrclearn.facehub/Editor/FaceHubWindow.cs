using static FaceHub.Editor.I18n;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    internal sealed partial class FaceHubWindow : AvatarWorkspace
    {
        private VRCAvatarDescriptor[] _avatars = Array.Empty<VRCAvatarDescriptor>();
        private string[] _labels = Array.Empty<string>();
        private bool _refresh;

        internal static void Open()
        {
            OpenFor(null);
        }

        internal static void OpenFor(VRCAvatarDescriptor avatar)
        {
            bool first = !HasOpenInstances<FaceHubWindow>();
            var window = GetWindow<FaceHubWindow>("FaceHub");
            if (first && !window.docked)
            {
                var main = EditorGUIUtility.GetMainWindowPosition();
                var size = new Vector2(Mathf.Clamp(main.width - 64, 900, 1220), Mathf.Clamp(main.height - 96, 600, 780));
                window.position = new Rect(main.center - size * 0.5f, size);
            }
            window.Refresh(!avatar);
            if (avatar && window._avatars.Contains(avatar)) window.SwitchTo(avatar);
            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            wantsMouseMove = true;
            titleContent = new GUIContent("FaceHub");
            minSize = new Vector2(900, 600);
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.projectChanged += Invalidate;
            Undo.undoRedoPerformed += Invalidate;
            LanguageChanged += Repaint;
            _refresh = true;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.projectChanged -= Invalidate;
            LanguageChanged -= Repaint;
            Undo.undoRedoPerformed -= Invalidate;
            ReleaseView();
        }

        protected override void RefreshPanels() => Repaint();

        private void Invalidate()
        {
            _refresh = true;
            Repaint();
        }

        internal static VRCAvatarDescriptor Choose(VRCAvatarDescriptor[] avatars,
            GameObject selected, VRCAvatarDescriptor previous)
        {
            var candidate = selected ? selected.GetComponentInParent<VRCAvatarDescriptor>(true) : null;
            if (candidate && avatars.Contains(candidate)) return candidate;
            if (previous && avatars.Contains(previous)) return previous;
            return avatars.Length == 1 ? avatars[0] : null;
        }

        private void Refresh(bool followSelection)
        {
            _refresh = false;
            _avatars = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt)
                .Where(scene => scene.isLoaded && !EditorSceneManager.IsPreviewScene(scene))
                .SelectMany(scene => scene.GetRootGameObjects())
                .SelectMany(root => root.GetComponentsInChildren<VRCAvatarDescriptor>(true))
                .Where(d => (d.gameObject.hideFlags & HideFlags.DontSaveInEditor) == 0).ToArray();
            _labels = new[] { T(Msg.ChooseAvatar) }.Concat(_avatars.Select((d, index) =>
                $"{index + 1}   {d.name}    ·    {d.gameObject.scene.name}")).ToArray();
            var next = Choose(_avatars, followSelection || !_avatar ? Selection.activeGameObject : null, _avatar);
            SwitchTo(next);
        }

        private void SwitchTo(VRCAvatarDescriptor avatar)
        {
            if (avatar != _avatar)
            {
                _tab = _folder = 0;
                _selectedClip = null;
                _query = "";
                _eyes = _face = _paused = false;
                _mode = 0;
                _left = _right = Gesture.Neutral;
                _slotL = Gesture.Any;
                _slotR = Gesture.Victory;
            }
            if (avatar != _avatar || !avatar) ReleaseView();
            ClearImages();
            _order = null;
            _avatar = avatar;
            _source = avatar ? new AvatarSource(avatar) : null;
        }

        internal static FaceHubController EnableOn(VRCAvatarDescriptor avatar)
        {
            if (!avatar || EditorUtility.IsPersistent(avatar) || !avatar.gameObject.scene.isLoaded ||
                EditorSceneManager.IsPreviewScene(avatar.gameObject.scene) || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException(T(Msg.SceneAvatar));
            var existing = avatar.GetComponent<FaceHubController>();
            if (existing) return existing;
            return Undo.AddComponent<FaceHubController>(avatar.gameObject);
        }

        private void OnGUI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ReleaseView();
                EditorGUILayout.HelpBox(T(Msg.ExitForExpressions), MessageType.Info);
                return;
            }
            if (_refresh && Event.current.type == EventType.Layout) Refresh(false);
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_labels.Length > 0) _labels[0] = T(Msg.ChooseAvatar);
                GUILayout.Label(T(Msg.Avatar), EditorStyles.boldLabel, GUILayout.Width(48));
                int index = Array.IndexOf(_avatars, _avatar) + 1;
                int next = EditorGUILayout.Popup(index, _labels, EditorStyles.toolbarPopup, GUILayout.Width(Mathf.Min(280, position.width * .23f)));
                if (next != index) { SwitchTo(next == 0 ? null : _avatars[next - 1]); GUIUtility.ExitGUI(); }
                using (new EditorGUI.DisabledScope(!_avatar))
                    if (GUILayout.Button(T(Msg.Ping), EditorStyles.toolbarButton, GUILayout.Width(58)))
                    {
                        Selection.activeGameObject = _avatar.gameObject;
                        EditorGUIUtility.PingObject(_avatar.gameObject);
                    }
                if (GUILayout.Button(T(Msg.Refresh), EditorStyles.toolbarButton, GUILayout.Width(58)))
                {
                    ReleaseView();
                    Refresh(true);
                    Navigate();
                }
                GUILayout.FlexibleSpace();
                int tab = GUILayout.Toolbar(_tab, Tabs, EditorStyles.toolbarButton, GUILayout.Width(250));
                if (tab != _tab)
                {
                    _tab = tab;

                    Navigate();
                }
                GUILayout.FlexibleSpace();
                using (new EditorGUI.DisabledScope(!_avatar || _source == null || _source.Meshes.Length == 0))
                    if (GUILayout.Button(T(Msg.Sculptor), EditorStyles.toolbarButton, GUILayout.Width(100)))
                    {
                        PoseWorkbench.ShowFor(_avatar, true, origin: this);
                        Navigate();
                    }
                LanguagePicker();
            }

            if (!_avatar || _source == null)
            {
                ReleaseView();
                EditorGUILayout.HelpBox(_avatars.Length == 0
                    ? T(Msg.NoAvatar)
                    : T(Msg.SelectAvatarHint), MessageType.Info);
                return;
            }

            if (_source.Meshes.Length == 0)
            {
                EditorGUILayout.HelpBox(T(Msg.NoShapes), MessageType.Warning);
                return;
            }
            var config = _avatar.GetComponent<FaceHubController>();
            if (!config && _avatar.GetComponentInChildren<FaceHubController>(true) is FaceHubController other)
            {
                EditorGUILayout.HelpBox(T(Msg.MoveComponent, other.name), MessageType.Warning);
                if (GUILayout.Button(T(Msg.LocateComponent))) Selection.activeGameObject = other.gameObject;
                return;
            }
            DrawStudio(config);
        }
    }
}
