using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    internal sealed partial class PoseWorkbench : AvatarWorkspace
    {
        [SerializeField] private bool _profile;
        [SerializeField] private Gesture _left = Gesture.Any, _right = Gesture.Any;
        private bool _compare, _dirty = true;
        private int _mesh;
        private string _search = "";
        private AnimationClip _testClip;
        private FacePose _frame;
        private float _split = .5f;
        [SerializeField] private AnimationClip _clip;
        private Vector2 _catalog, _values;
        private SkinnedMeshRenderer Mesh => _source.Meshes[_mesh];
        [SerializeField] private WorkbenchPane[] _panes = new WorkbenchPane[3];
        private static string[] PanelNames => I18n.Current.PanelNames;

        internal static void FromSelection(bool profile)
        {
            var avatar = Selection.activeGameObject ? Selection.activeGameObject.GetComponentInParent<VRCAvatarDescriptor>(true) : null;
            var available = Resources.FindObjectsOfTypeAll<VRCAvatarDescriptor>().Where(a =>
                a.gameObject.scene.isLoaded && !UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(a.gameObject.scene)).ToArray();
            if (!available.Contains(avatar)) avatar = available.Length == 1 ? available[0] : null;
            var clip = Selection.activeObject as AnimationClip;
            ShowFor(avatar, profile, !profile && IsFile(clip) ? clip : null);
        }

        [SerializeField] private FaceHubWindow _originWindow;

        internal static PoseWorkbench ShowFor(VRCAvatarDescriptor avatar, bool profile, AnimationClip clip = null,
            Gesture left = Gesture.Any, Gesture right = Gesture.Any, FaceHubWindow origin = null)
        {
            bool first = !HasOpenInstances<PoseWorkbench>();
            var window = GetWindow<PoseWorkbench>();
            if (first && !window.docked)
            {
                var main = EditorGUIUtility.GetMainWindowPosition();
                var size = new Vector2(Mathf.Clamp(main.width - 70, 810, 1140), Mathf.Clamp(main.height - 110, 460, 700));
                window.position = new Rect(main.center - size * .5f, size);
            }
            window._originWindow = origin;
            window.Target(avatar, profile, clip, left, right);
            window.Show();
            window.Focus();
            return window;
        }

        internal void Target(VRCAvatarDescriptor avatar, bool profile, AnimationClip clip = null,
            Gesture left = Gesture.Any, Gesture right = Gesture.Any)
        {
            if (_avatar != avatar)
            {
                ReleaseView();
                _mesh = 0;
                _indexed = null;
                _source = null;
            }
            _avatar = avatar;
            _profile = profile;
            _playing = false;
            _time = 0;
            _clip = clip;
            _left = left;
            _right = right;
            _testClip = null;
            _search = "";
            _compare = false;
            _catalog = _values = _strip = Vector2.zero;
            _hover = -1;
            RefreshLanguage();
            Invalidate();
        }

        private void RefreshLanguage()
        {
            titleContent = new GUIContent(_profile ? T(Msg.Sculptor) : T(Msg.Editor));
            _listDirty = true;
            for (int i = 0; i < _panes.Length; i++)
                if (_panes[i]) _panes[i].titleContent = new GUIContent(PanelNames[i]);
            RefreshPanels();
        }

        private void OnEnable()
        {
            minSize = new Vector2(810, 460);
            wantsMouseMove = wantsMouseEnterLeaveWindow = true;
            EditorApplication.hierarchyChanged += Invalidate;
            EditorApplication.projectChanged += Invalidate;
            LanguageChanged += RefreshLanguage;
            RefreshLanguage();
            Undo.undoRedoPerformed += Invalidate;
            _dirty = true;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= Invalidate;
            EditorApplication.projectChanged -= Invalidate;
            LanguageChanged -= RefreshLanguage;
            Undo.undoRedoPerformed -= Invalidate;
            _playing = false;
            ReleaseView();
        }

        private void OnDestroy()
        {
            foreach (var pane in _panes) if (pane) pane.Close();
        }

        private void Invalidate()
        {
            _playing = false;
            _dirty = _listDirty = true;
            ClearImages();
            RefreshPanels();
        }

        protected override void RefreshPanels()
        {
            Repaint();
            foreach (var pane in _panes) if (pane) pane.Repaint();
        }

        private bool Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ReleaseView();
                EditorGUILayout.HelpBox(T(Msg.ExitPlay), MessageType.Info);
                return false;
            }
            if (!_avatar || !_avatar.gameObject.scene.isLoaded)
            {
                EditorGUILayout.HelpBox(T(Msg.SelectInHierarchy), MessageType.Info);
                var model = (VRCAvatarDescriptor)EditorGUILayout.ObjectField(T(Msg.Avatar), null, typeof(VRCAvatarDescriptor), true);
                if (GUILayout.Button(T(Msg.UseSelected)) && Selection.activeGameObject)
                    model = Selection.activeGameObject.GetComponentInParent<VRCAvatarDescriptor>(true);
                if (model && model.gameObject.scene.isLoaded) { Target(model, _profile, _clip); Navigate(); }
                return false;
            }
            if (_dirty || _source == null)
            {
                _dirty = false;
                _source = new AvatarSource(_avatar);
                LoadTimeline();
                _hover = -1;
            }
            _config = _avatar.GetComponent<FaceHubController>();
            if (!_config && _avatar.GetComponentInChildren<FaceHubController>(true))
            {
                EditorGUILayout.HelpBox(T(Msg.MoveRoot), MessageType.Error);
                return false;
            }
            if (_source.Meshes.Length == 0)
            {
                EditorGUILayout.HelpBox(T(Msg.NoAvailableShapes), MessageType.Warning);
                return false;
            }
            _mesh = Mathf.Clamp(_mesh, 0, _source.Meshes.Length - 1);
            if (!Mesh || !Mesh.sharedMesh) { Invalidate(); return false; }
            _view ??= new ShapePreview(_avatar);
            _rendered = false;
            if (Event.current.type == EventType.MouseLeaveWindow && _hover >= 0)
            {
                _hover = -1;
                RefreshPanels();
            }
            return true;
        }

        internal string BindingCaption()
        {
            if (_profile) return T(Msg.BaseFace);
            if (!_clip) return T(Msg.ChooseClip);
            var bindings = Rules.Where(r => r.clip == _clip)
                .OrderByDescending(r => r.left == _left && r.right == _right).ToArray();
            if (bindings.Length == 0) return T(Msg.NotAssigned);
            var b = bindings[0];
            string label = b.left == Gesture.Any && b.right == Gesture.Any ? T(Msg.AllGestures) :
                b.left == Gesture.Any ? T(Msg.RightCaption, Labels[(int)b.right]) :
                b.right == Gesture.Any ? T(Msg.LeftCaption, Labels[(int)b.left]) :
                T(Msg.BothHands, Labels[(int)b.left], Labels[(int)b.right]);
            return bindings.Length == 1 ? label : T(Msg.SharedRules, label, bindings.Length);
        }

        private void OnGUI()
        {
            if (!_profile) FileBar();
            if (!Prepare())
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
                {
                    GUILayout.FlexibleSpace();
                    LanguagePicker();
                }
                return;
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label(_avatar.name, EditorStyles.boldLabel, GUILayout.MaxWidth(180));
                GUILayout.Label(BindingCaption(), EditorStyles.boldLabel, GUILayout.MaxWidth(position.width - 460));
                GUILayout.FlexibleSpace();
                LanguagePicker();
                if (GUILayout.Button(T(Msg.Panels), EditorStyles.toolbarDropDown))
                {
                    var menu = new GenericMenu();
                    for (int i = 0; i < 3; i++)
                    {
                        int index = i;
                        menu.AddItem(new GUIContent(T(_panes[i] ? Msg.Dock : Msg.Detach, PanelNames[i])), false, () => TogglePane(index));
                    }
                    menu.ShowAsContext();
                }
                if (GUILayout.Button(T(Msg.Done), EditorStyles.toolbarButton, GUILayout.Width(60)))
                {
                    GUI.FocusControl(null);
                    var origin = _originWindow;
                    Close();
                    if (origin) origin.Focus();
                    GUIUtility.ExitGUI();
                }
            }
            if (!_profile && !_clip)
            {
                EditorGUILayout.HelpBox(T(Msg.DropClip), MessageType.Info);
                return;
            }
            if (!_profile) Timeline();
            using (new EditorGUI.DisabledScope(!_profile && (!Writable() || _playing))) Sculpt(_profile);
        }

        private void FileBar()
        {
            using var row = new EditorGUILayout.HorizontalScope(EditorStyles.helpBox);
            GUILayout.Label(T(Msg.Clip), EditorStyles.boldLabel, GUILayout.Width(62));
            var next = (AnimationClip)EditorGUILayout.ObjectField(_clip, typeof(AnimationClip), false, GUILayout.MinWidth(175));
            if (Event.current.type == EventType.Repaint) FileArea = GUILayoutUtility.GetLastRect();
            if (next != _clip)
            {
                if (next && !IsFile(next)) ShowNotification(new GUIContent(T(Msg.StandaloneClip)));
                else { SwitchFile(next); Navigate(); }
            }
            if (GUILayout.Button(T(Msg.New), GUILayout.Width(54))) NewFile(null);
            using (new EditorGUI.DisabledScope(!_clip))
            {
                if (GUILayout.Button(T(Msg.SaveAs), GUILayout.Width(64))) NewFile(_clip);
                using (new EditorGUI.DisabledScope(!Writable()))
                    if (GUILayout.Button(T(Msg.Save), GUILayout.Width(54))) AssetDatabase.SaveAssetIfDirty(_clip);
            }
            if (_clip && !Writable()) GUILayout.Label(T(Msg.ReadOnly), GUILayout.Width(68));
        }

        internal Rect FileArea { get; private set; }

        private bool Writable() => IsFile(_clip) && AssetDatabase.IsOpenForEdit(_clip);

        private void NewFile(AnimationClip source)
        {
            var file = CreateFile(source);
            if (!file) return;
            SwitchFile(file);
            Navigate();
        }

        internal void SwitchFile(AnimationClip file)
        {
            _playing = false;
            _time = 0;
            _clip = file;
            _values = Vector2.zero;
            _hover = -1;
            LoadTimeline();
            RefreshPanels();
        }

        private void CreateProfile(FacePose from = null)
        {
            var name = ObjectNames.GetUniqueName((_config ? _config.profiles.Select(p => p.name) : Enumerable.Empty<string>()).ToArray(),
                from == null ? T(Msg.Profile) : T(Msg.CopyName, from.name));
            var pose = StudioData.Copy(from, name);
            Change(T(Msg.CreateProfile), c => { c.profiles.Add(pose); c.activeProfile = pose.id; });
            _values = Vector2.zero;
            Navigate();
        }

        internal void TogglePane(int index)
        {
            _hover = -1;
            if (_panes[index]) _panes[index].Close();
            else
            {
                var pane = CreateInstance<WorkbenchPane>();
                _panes[index] = pane;
                pane.Attach(this, index, PanelNames[index]);
            }
            RefreshPanels();
        }

        internal void DrawDetached(int index)
        {
            if (!Prepare() || (!_profile && !_clip)) return;
            GUILayout.Label((_profile ? Profile?.name ?? T(Msg.Original) : _clip.name) + "   /   " + BindingCaption(), EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(!_profile && (!Writable() || _playing))) DrawSection(index, _profile, _profile ? Profile : _frame);
        }

        private void DrawSection(int index, bool profile, FacePose pose)
        {
            if (Event.current.type == EventType.MouseMove) RefreshPanels();
            if (index == 0) Weights(profile, pose);
            if (index == 2) Catalog(profile, pose);
            if (index != 1) return;
            var test = profile ? StudioData.ReadClip(_avatar.transform, _testClip) : pose;
            _view.Draw(() =>
            {
                _view.Apply(Profile, test);
                if (!_playing && _hover >= 0 && _hover < Mesh.sharedMesh.blendShapeCount)
                    _view.Set(Mesh, Mesh.sharedMesh.GetBlendShapeName(_hover), 100);
            }, _compare ? _split : 0, () => _view.Apply(profile ? null : Profile, profile ? test : null));
            if (_compare)
            {
                using var row = new EditorGUILayout.HorizontalScope();
                GUILayout.Label(profile ? T(Msg.OriginalFace) : T(Msg.Sculpt), GUILayout.Width(54));
                _split = GUILayout.HorizontalSlider(_split, .01f, .99f);
                GUILayout.Label(T(Msg.Current), GUILayout.Width(54));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(T(Msg.Front), EditorStyles.miniButton)) _view.ResetCamera();
                _compare = GUILayout.Toggle(_compare, profile ? T(Msg.CompareOriginal) : T(Msg.CompareSculpt), EditorStyles.miniButton);
            }
        }
    }
}
