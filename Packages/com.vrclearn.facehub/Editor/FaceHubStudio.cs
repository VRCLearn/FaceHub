using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaceHub.Editor
{
    internal sealed partial class FaceHubWindow
    {
        private static string[] Tabs => I18n.Current.Tabs;
        [SerializeField] private int _tab, _folder, _mode;
        private bool _eyes, _face, _paused;
        private float _strength = 70;
        private string _query = "";
        [SerializeField] private Gesture _left, _right, _slotL = Gesture.Any, _slotR = Gesture.Victory;
        private Vector2 _library, _options, _rules;
        private static string[] Choices => I18n.GestureChoices;
        private static string[] Pauses => I18n.Current.Pauses;

        protected override void Edit(AnimationClip pose)
        {
            _selectedClip = pose;
            PoseWorkbench.ShowFor(_avatar, false, pose, _tab == 0 ? _slotL : Gesture.Any,
                _tab == 0 ? _slotR : Gesture.Any, origin: this);
            Navigate();
        }

        private void Create(AnimationClip from = null, bool bind = false)
        {
            var clip = CreateFile(from, bind ? _slotL : Gesture.Any, bind ? _slotR : Gesture.Any);
            if (!clip) return;
            Change(T(Msg.AddFile), c =>
            {
                c.clips.Add(clip);
                if (bind) StudioData.Assign(c, _slotL, _slotR, clip);
            });
            _selectedClip = clip;
            PoseWorkbench.ShowFor(_avatar, false, clip, bind ? _slotL : Gesture.Any,
                bind ? _slotR : Gesture.Any, this);
            Navigate();
        }

        private void AddFile()
        {
            GUILayout.Label(T(Msg.AddClip), EditorStyles.boldLabel);
            var clip = (AnimationClip)EditorGUILayout.ObjectField(null, typeof(AnimationClip), false);
            if (!clip) return;
            if (!IsFile(clip)) { ShowNotification(new GUIContent(T(Msg.StandaloneClip))); return; }
            if (!Expressions.Contains(clip)) Change(T(Msg.AddFile), c => c.clips.Add(clip));
            _selectedClip = clip;
            _folder = 0;
            _query = "";
            Navigate();
        }

        private static string Folder(AnimationClip clip)
        {
            var path = AssetDatabase.GetAssetPath(clip);
            int slash = path.LastIndexOf('/');
            return slash < 0 ? "" : path.Substring(0, slash);
        }

        private void DrawStudio(FaceHubController config)
        {
            _config = config;
            _rendered = false;
            _view ??= new ShapePreview(_avatar);
            if (Event.current.type == EventType.MouseMove) Repaint();
            if (Selected == null)
            {
                _selectedClip = Expressions.FirstOrDefault();
            }
            if (config && !config.enabled) EditorGUILayout.HelpBox(T(Msg.Disabled), MessageType.Warning);
            EditorGUI.BeginChangeCheck();
            if (_tab == 0) Gestures();
            else if (_tab == 1) Library();
            else Settings();
            if (EditorGUI.EndChangeCheck()) Repaint();
        }

        private void Viewer(AnimationClip pose)
        {
            _view.Draw(() => _view.Apply(Profile, StudioData.ReadClip(_avatar.transform, pose)));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(T(Msg.Front), EditorStyles.miniButton, GUILayout.Width(54))) _view.ResetCamera();
                GUILayout.Label(T(Msg.CameraHint), EditorStyles.centeredGreyMiniLabel);
            }
        }

        private static Gesture Pick(Gesture value, bool any = true)
        {
            return any ? (Gesture)(EditorGUILayout.Popup((int)value + 1, Choices) - 1) :
                (Gesture)EditorGUILayout.Popup((int)value, Labels);
        }

        private void Settings()
        {
            using var scroll = new EditorGUILayout.ScrollViewScope(_options);
            _options = scroll.scrollPosition;
            GUILayout.Label(T(Msg.Build), EditorStyles.boldLabel);
            if (_config)
            {
                bool active = EditorGUILayout.ToggleLeft(T(Msg.EnableBuild), _config.enabled);
                if (active != _config.enabled) Change(T(Msg.ToggleBuild), c => c.enabled = active);
            }
            EditorGUILayout.HelpBox(T(Msg.Ownership), MessageType.Info);
            GUILayout.Label(T(Msg.NativeTracking), EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(_avatar.enableFaceTracking ? T(Msg.TrackingPriority) :
                T(Msg.TrackingOff), MessageType.Info);
            if (_avatar.enableFaceTracking && GUILayout.Button(T(Msg.ManageTracking)))
                Change(T(Msg.ClaimTracking), c =>
                {
                    foreach (var mesh in _source.Meshes)
                        for (int i = 0; i < mesh.sharedMesh.blendShapeCount; i++)
                        {
                            var key = mesh.sharedMesh.GetBlendShapeName(i);
                            if (AvatarPlan.IsNative(_avatar, mesh, key)) Policy(c, mesh, key);
                        }
                });
            if (!_config) return;
            bool eyes = EditorGUILayout.ToggleLeft(T(Msg.ClearEyes), _config.clearEyeCommands);
            bool mouth = EditorGUILayout.ToggleLeft(T(Msg.ClearMouth), _config.clearMouthCommands);
            if (eyes != _config.clearEyeCommands || mouth != _config.clearMouthCommands)
                Change(T(Msg.EditCommands), c => { c.clearEyeCommands = eyes; c.clearMouthCommands = mouth; });
            GUILayout.Label(T(Msg.Managed), EditorStyles.boldLabel);
            if (Plan() == null) return;
            foreach (var channel in StudioData.Resolve(_config))
            {
                using var line = new EditorGUILayout.HorizontalScope();
                var mesh = channel.renderer;
                var key = channel.shape;
                GUILayout.Label($"{(mesh ? mesh.name : T(Msg.LostMesh))} / {key}");
                if (channel.poses.Count > 0 && !AvatarPlan.IsNative(_avatar, mesh, key))
                {
                    var pause = (PauseWhen)EditorGUILayout.Popup((int)channel.pauseWhen, Pauses, GUILayout.Width(178));
                    if (pause != channel.pauseWhen)
                        Change(T(Msg.GestureResponse), c => Policy(c, mesh, key).pauseWhen = pause);
                }
                var item = _config.policies.Find(p => p.renderer == mesh && p.shape == key);
                if (item != null && GUILayout.Button(T(Msg.ClearPolicy), GUILayout.Width(110)))
                {
                    Change(T(Msg.ClearPolicy), c => c.policies.Remove(item));
                    Navigate();
                }
            }
        }

        private static ChannelPolicy Policy(FaceHubController c, SkinnedMeshRenderer mesh, string key)
        {
            var item = c.policies.Find(p => p.renderer == mesh && p.shape == key);
            if (item != null) return item;
            item = new ChannelPolicy { renderer = mesh, shape = key };
            c.policies.Add(item);
            return item;
        }
        private void Library()
        {
            GUILayout.Space(6);
            using var body = new EditorGUILayout.HorizontalScope();
            if (Expressions.Count == 0)
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(position.width * .36f)))
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.Label(T(Msg.FirstExpression), EditorStyles.boldLabel);
                    GUILayout.Space(6);
                    GUILayout.Label(T(Msg.StartFile), EditorStyles.wordWrappedLabel);
                    GUILayout.Space(12);
                    if (GUILayout.Button(T(Msg.NewExpression), GUILayout.Height(28))) Create();
                    AddFile();
                    GUILayout.FlexibleSpace();
                }
                using (new EditorGUILayout.VerticalScope()) Viewer(null);
                return;
            }
            var labels = new[] { T(Msg.AllExpressions), T(Msg.Assigned), T(Msg.Unassigned) }.Concat(Expressions.Select(Folder)
                .Where(x => !string.IsNullOrWhiteSpace(x)).Distinct().OrderBy(x => x)).ToArray();
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(145)))
            {
                GUILayout.Label(T(Msg.Library), EditorStyles.boldLabel);
                if (GUILayout.Button(T(Msg.AddExpression), GUILayout.Height(26))) Create();
                AddFile();
                _folder = Mathf.Clamp(_folder, 0, labels.Length - 1);
                for (int i = 0; i < labels.Length; i++)
                {
                    if (i == 3) GUILayout.Label(T(Msg.Groups), EditorStyles.boldLabel);
                    if (GUILayout.Toggle(_folder == i, labels[i], EditorStyles.miniButton) && _folder != i)
                    {
                        _folder = i;
                        _library = Vector2.zero;
                        Navigate();
                    }
                }
                GUILayout.FlexibleSpace();
            }
            float sidebar = position.width * .31f;
            float width = position.width - sidebar - 195;
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(width + 26)))
            {
                _query = EditorGUILayout.TextField(_query, EditorStyles.toolbarSearchField);
                using var scroll = new EditorGUILayout.ScrollViewScope(_library);
                _library = scroll.scrollPosition;
                var items = Expressions.Where(p => p.name.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (_folder == 0 || (_folder == 1 && Rules.Any(r => r.clip == p)) ||
                     (_folder == 2 && Rules.All(r => r.clip != p)) ||
                     (_folder >= 3 && Folder(p) == labels[_folder]))).ToArray();
                if (items.Length == 0)
                    EditorGUILayout.HelpBox(Expressions.Count == 0 ? T(Msg.ChooseFile) : T(Msg.NoExpressions), MessageType.Info);
                int cols = Mathf.Max(2, (int)(width / 142));
                float tile = width / cols - 5;
                for (int i = 0; i < items.Length; i += cols)
                {
                    using var line = new EditorGUILayout.HorizontalScope();
                    for (int j = i; j < Math.Min(items.Length, i + cols); j++)
                    {
                        var item = items[j];
                        if (Tile(item, item.name, item == Selected, tile, tile))
                        {
                            _selectedClip = item;
                            Navigate();
                        }
                    }
                    GUILayout.FlexibleSpace();
                }
            }
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(sidebar)))
            {
                var pose = Selected;
                GUILayout.Label(pose?.name ?? T(Msg.CurrentAvatar), EditorStyles.boldLabel);
                Viewer(pose);
                if (pose == null) return;
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(T(Msg.Edit))) Edit(pose);
                    if (GUILayout.Button(T(Msg.Copy))) Create(pose);
                    if (GUILayout.Button(T(Msg.RemoveLibrary)) && EditorUtility.DisplayDialog(T(Msg.RemoveTitle),
                        T(Msg.RemovePrompt, pose.name), T(Msg.ConfirmRemove), T(Msg.Cancel)))
                    {
                        Change(T(Msg.RemoveTitle), c => { c.clips.Remove(pose); c.bindings.RemoveAll(r => r.clip == pose); });
                        _order = null;
                        Navigate();
                    }
                }
                EditorGUILayout.SelectableLabel(AssetDatabase.GetAssetPath(pose), EditorStyles.miniLabel, GUILayout.Height(20));
                GUILayout.Label(T(Msg.AssignGesture), EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(T(Msg.LeftHand), GUILayout.Width(32));
                    _slotL = Pick(_slotL);
                    GUILayout.Label(T(Msg.RightHand), GUILayout.Width(42));
                    _slotR = Pick(_slotR);
                }
                var existing = StudioData.Exact(_config, _slotL, _slotR);
                if (existing != null) GUILayout.Label(T(Msg.CurrentBinding, existing.clip ? existing.clip.name : T(Msg.Unassigned)));
                if (GUILayout.Button(T(Msg.ApplyBinding), GUILayout.Height(26)))
                {
                    Assign(_slotL, _slotR, pose);
                    _tab = 0;
                    _mode = _slotL == Gesture.Any && _slotR == Gesture.Any ? 2 :
                        _slotL == Gesture.Any || _slotR == Gesture.Any ? 0 : 1;
                    _left = _slotL == Gesture.Any ? Gesture.Neutral : _slotL;
                    _right = _slotR == Gesture.Any ? Gesture.Neutral : _slotR;
                    Navigate();
                }
            }
        }
    }
}
