using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaceHub.Editor
{
    internal sealed partial class PoseWorkbench
    {
        private int _hover = -1;
        private Vector2 _origin;
        internal Rect ListArea { get; private set; }
        internal Rect FirstSlider { get; private set; }

        private void Sculpt(bool profile)
        {
            GUILayout.Space(5);
            _origin = GUIUtility.GUIToScreenPoint(Vector2.zero);
            var pose = profile ? Profile : _frame;
            if (profile)
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(T(Msg.Profile), EditorStyles.boldLabel, GUILayout.Width(70));
                if (pose != null)
                {
                    string name = EditorGUILayout.DelayedTextField(pose.name, GUILayout.Width(163)).Trim();
                    if (name.Length > 0 && name != pose.name)
                    {
                        var list = _config.profiles;
                        Change(T(Msg.Rename), c => pose.name = ObjectNames.GetUniqueName(list.Where(p => p != pose)
                            .Select(p => p.name).ToArray(), name));
                    }
                    if (GUILayout.Button(T(Msg.SaveAs), GUILayout.Width(65))) CreateProfile(pose);
                    if (GUILayout.Button(T(Msg.Delete), GUILayout.Width(56)) &&
                        EditorUtility.DisplayDialog(T(Msg.DeleteProfile), T(Msg.DeleteProfilePrompt), T(Msg.Delete), T(Msg.Cancel)))
                    {
                        Change(T(Msg.DeleteProfile), c => { c.profiles.Remove(pose); c.activeProfile = ""; });
                        Navigate();
                    }
                }
                else
                {
                    GUILayout.Label(T(Msg.Original), GUILayout.Width(50));
                    if (GUILayout.Button(T(Msg.NewProfile), GUILayout.Width(86))) CreateProfile();
                }
                GUILayout.FlexibleSpace();
                if (Expressions.Count > 0)
                {
                    GUILayout.Label(T(Msg.TryClip), GUILayout.Width(58));
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(155)))
                    {
                        _testClip = PickExpression(_testClip, T(Msg.Rest));
                    }
                }
            }
            GUILayout.Space(5);
            using (new EditorGUILayout.HorizontalScope())
            {
                for (int i = 0; i < 3; i++)
                {
                    if (_panes[i]) continue;
                    var width = i == 1 || _panes[1] ? GUILayout.ExpandWidth(true) :
                        GUILayout.Width(position.width * (i == 0 ? .305f : .255f));
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, width))
                        DrawSection(i, profile, pose);
                }
                if (_panes.All(pane => pane)) GUILayout.Label(T(Msg.Detached));
            }
            if (!profile) return;
            if (!_config || _config.profiles.Count == 0) return;
            using (var scroll = new EditorGUILayout.ScrollViewScope(_strip, GUILayout.Height(119)))
            {
                _strip = scroll.scrollPosition;
                using var row = new EditorGUILayout.HorizontalScope();
                if (Tile(null, T(Msg.Original), pose == null, 98, 74) && pose != null)
                {
                    Change(T(Msg.UseOriginal), c => c.activeProfile = "");
                    Navigate();
                }
                foreach (var item in _config.profiles)
                    if (Tile(null, item.name, pose == item, 98, 74, item))
                    {
                        Change(T(Msg.SwitchProfile), c => c.activeProfile = item.id);
                        _values = Vector2.zero;
                        Navigate();
                    }
                if (GUILayout.Button(T(Msg.AddProfile), GUILayout.Width(98), GUILayout.Height(74))) CreateProfile();
            }
        }

        private void Catalog(bool profile, FacePose pose)
        {
            GUILayout.Space(4);
            GUILayout.Label(T(Msg.PickShape), EditorStyles.boldLabel);
            GUILayout.Space(3);
            int mesh = EditorGUILayout.Popup(_mesh, _source.MeshLabels);
            if (mesh != _mesh) { _mesh = mesh; _listDirty = true; _search = ""; _catalog = Vector2.zero; Navigate(); }
            IndexCatalog(Mesh.sharedMesh);
            using (new EditorGUILayout.HorizontalScope())
            {
                string search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
                if (search != _search)
                {
                    _search = search;
                    _listDirty = true;
                    _catalog = Vector2.zero;
                }
            }
            if (_search.Length > 0 && GUILayout.Button(T(Msg.ClearSearch), EditorStyles.miniButton))
            {
                _search = "";
                _listDirty = true;
                _catalog = Vector2.zero;
                Navigate();
            }
            RebuildRows();
            GUILayout.Space(4);
            if (_rows.Count == 0) GUILayout.Label(T(Msg.NoMatchShape), EditorStyles.centeredGreyMiniLabel);
            var rect = GUILayoutUtility.GetRect(120, 65, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type == EventType.Layout) return;
            ListArea = rect;
            bool inside = rect.Contains(Event.current.mousePosition);
            int previousHover = _hover;
            _hover = -1;
            const int h = 25;
            float width = rect.width - 18;
            _catalog = GUI.BeginScrollView(rect, _catalog, new Rect(0, 0, width, _rows.Count * h));
            try
            {
                for (int row = (int)(_catalog.y / h); row < _rows.Count && row * h < _catalog.y + rect.height; row++)
                {
                    var (i, group, count) = _rows[row];
                    var area = new Rect(4, row * h + 2, width - 6, h - 4);
                    if (i < 0)
                    {
                        bool open = _expanded.Contains(group);
                        bool next = EditorGUI.Foldout(area, open, $"{Parts[group]}    ({count})", true, EditorStyles.foldoutHeader);
                        if (open != next)
                        {
                            if (next) _expanded.Add(group);
                            else _expanded.Remove(group);
                            _listDirty = true;
                            Navigate();
                        }
                        continue;
                    }
                    string key = _keys[i];
                    var weight = StudioData.Find(pose, Mesh, key);
                    if (group != 0) area.xMin += 13;
                    bool hovered = inside && area.Contains(Event.current.mousePosition);
                    if (hovered && weight == null) _hover = i;
                    var caption = new GUIContent(key, _headings[i] + "  " + key);
                    GUI.Label(new Rect(area.xMax - 28, area.y, 28, area.height), weight == null ? "+" : T(Msg.InUse), EditorStyles.miniLabel);
                    EditorGUIUtility.AddCursorRect(area, MouseCursor.Link);
                    if (!GUI.Button(new Rect(area.x, area.y, area.width - 29, area.height), caption,
                        hovered ? EditorStyles.linkLabel : EditorStyles.label) &&
                        !GUI.Button(new Rect(area.xMax - 29, area.y, 29, area.height), GUIContent.none, GUIStyle.none)) continue;
                    if (weight == null)
                    {
                        if (!profile) Write(T(Msg.AddShape), pose, Mesh, key, 100);
                        else Change(T(Msg.AddShape), c =>
                        {
                            if (pose == null)
                            {
                                pose = new FacePose { name = ObjectNames.GetUniqueName(c.profiles.Select(x => x.name).ToArray(), T(Msg.Profile)) };
                                c.profiles.Add(pose);
                                c.activeProfile = pose.id;
                            }
                            StudioData.Set(pose, Mesh, key, StudioData.Base(Profile, Mesh, key));
                        });
                    }
                    var current = profile ? pose : _frame;
                    _values.y = current.weights.IndexOf(StudioData.Find(current, Mesh, key)) * 51;
                    Navigate();
                }
            }
            finally
            {
                GUI.EndScrollView();
                if (previousHover != _hover) RefreshPanels();
            }
        }

        private void Weights(bool profile, FacePose pose)
        {
            GUILayout.Space(4);
            GUILayout.Label(T(Msg.UsedCount, pose?.weights.Count ?? 0), EditorStyles.boldLabel);
            GUILayout.Space(5);
            using var scroll = new EditorGUILayout.ScrollViewScope(_values);
            _values = scroll.scrollPosition;
            if (pose == null || pose.weights.Count == 0)
            {
                GUILayout.Label(T(Msg.HoverHint), EditorStyles.wordWrappedLabel);
                if (profile && pose == null)
                    GUILayout.Label(T(Msg.AutoProfile), EditorStyles.wordWrappedMiniLabel);
                return;
            }
            foreach (var w in pose.weights)
            {
                GUILayout.Space(5);
                if (!w.renderer || !w.renderer.sharedMesh || w.renderer.sharedMesh.GetBlendShapeIndex(w.shape) < 0)
                    EditorGUILayout.HelpBox(T(Msg.LostShape), MessageType.Warning);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(new GUIContent(w.shape, w.renderer ? w.renderer.name + " / " + w.shape : T(Msg.LostMesh)), EditorStyles.label, GUILayout.MinWidth(40));
                    if (!profile)
                    {
                        var curve = _curves[(w.renderer, w.shape)];
                        bool keyed = StudioData.KeyAt(curve, _time) >= 0;
                        var label = keyed ? new GUIContent(T(Msg.DeleteKey), T(Msg.DeleteKeyHint)) : new GUIContent(T(Msg.AddKey), T(Msg.AddKeyHint));
                        if (GUILayout.Button(label, EditorStyles.miniButton, GUILayout.Width(44)))
                        {
                            Write(label.tooltip, pose, w.renderer, w.shape, w.value, keyed);
                            Navigate();
                        }
                    }
                    if (GUILayout.Button(T(Msg.Reset), EditorStyles.miniButton, GUILayout.Width(44)))
                        Write(T(Msg.ResetShape), pose, w.renderer, w.shape, StudioData.Base(profile ? null : Profile, w.renderer, w.shape));
                    if (GUILayout.Button(T(Msg.Remove), EditorStyles.miniButton, GUILayout.Width(54)))
                    {
                        if (!profile && !EditorUtility.DisplayDialog(T(Msg.RemoveShape), T(Msg.DeleteCurve, w.shape), T(Msg.Remove), T(Msg.Cancel))) return;
                        Write(T(Msg.RemoveShape), pose, w.renderer, w.shape, null);
                        Navigate();
                    }
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.BeginChangeCheck();
                    float slider = GUILayout.HorizontalSlider(w.value, 0, 100);
                    var sliderRect = GUILayoutUtility.GetLastRect();
                    var input = Event.current;
                    if (GUI.enabled && input.type == EventType.ScrollWheel &&
                        new Rect(sliderRect.x, sliderRect.center.y - 9, sliderRect.width, 18).Contains(input.mousePosition))
                    {
                        slider = Mathf.Clamp(w.value - Mathf.Sign(input.delta.y) * (input.shift ? 5 : 1),
                            0, 100);
                        GUI.changed = true;
                        input.Use();
                    }
                    if (Event.current.type == EventType.Repaint && w == pose.weights[0])
                        FirstSlider = new Rect(GUIUtility.GUIToScreenPoint(GUILayoutUtility.GetLastRect().position) - _origin,
                            GUILayoutUtility.GetLastRect().size);
                    bool moved = EditorGUI.EndChangeCheck();
                    float number = EditorGUILayout.FloatField(w.value, GUILayout.Width(56));
                    if (moved || number != w.value)
                        Write(T(Msg.Adjust, w.shape), pose, w.renderer, w.shape, moved ? slider : number);
                }
            }
        }

        private void Write(string label, FacePose pose, SkinnedMeshRenderer renderer, string key, float? value, bool removeKey = false)
        {
            void UpdateFrame()
            {
                if (value.HasValue) StudioData.Set(pose, renderer, key, value.Value);
                else pose.weights.Remove(StudioData.Find(pose, renderer, key));
            }
            if (_profile) { Change(label, c => UpdateFrame()); return; }
            if (_playing || !Writable()) return;
            var path = AnimationUtility.CalculateTransformPath(renderer.transform, _avatar.transform);
            Undo.RegisterCompleteObjectUndo(_clip, label);
            StudioData.WriteShape(_clip, path, key, value, _time, StudioData.Base(Profile, renderer, key), removeKey);
            EditorUtility.SetDirty(_clip);
            LoadTimeline();
            foreach (var workspace in Resources.FindObjectsOfTypeAll<AvatarWorkspace>())
                workspace.RefreshClip();
        }

        private static string[] Parts => I18n.Current.Parts;

        internal static int Part(string name)
        {
            string key = name.ToLowerInvariant();
            bool Has(params string[] words) => words.Any(key.Contains);
            if (Has("preset", "预设", "プリセット")) return 1;
            if (Has("brow", "眉")) return 3;
            if (Has("eye", "lid", "lash", "iris", "pupil", "catchlight", "blink", "眼", "瞳", "目", "まぶた")) return 2;
            if (Has("mouth", "teeth", "tongue", "lip", "jaw", "vrc.v_", "口", "牙", "舌", "歯", "嘴")) return 4;
            if (Has("face", "nose", "chin", "cheek", "contour", "輪郭", "鼻", "脸", "頬", "顎", "顔")) return 5;
            if (Has("ears", "ear_", "耳") || key == "ear") return 6;
            return 7;
        }

        private Mesh _indexed;
        private string[] _keys, _headings;
        private int[] _parts;
        private readonly HashSet<int> _expanded = new();
        private readonly List<(int key, int group, int count)> _rows = new();
        private bool _listDirty = true;

        private void IndexCatalog(Mesh mesh)
        {
            if (_indexed == mesh && _keys?.Length == mesh.blendShapeCount) return;
            _indexed = mesh;
            _expanded.Clear();
            _catalog = Vector2.zero;
            _listDirty = true;
            _keys = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            _parts = new int[_keys.Length];
            _headings = new string[_keys.Length];
            int section = 0;
            string heading = "";
            for (int i = 0; i < _keys.Length; i++)
            {
                var key = _keys[i];
                string title = key.Trim('-', '=', ' ', 'ー', '─', '_');
                if (title.Length > 0 && key.Length - title.Length >= 6 && !char.IsLetterOrDigit(key[0]) &&
                    !char.IsLetterOrDigit(key[key.Length - 1]))
                {
                    heading = title;
                    section = Part(title);
                }
                _headings[i] = heading;
                _parts[i] = section > 0 && section != 7 ? section : Part(key);
            }
        }

        internal static bool MatchesName(string key, string search)
        {
            if (key.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            var words = key.Split(new[] { '_', ' ', '-', '.' }, StringSplitOptions.RemoveEmptyEntries);
            var typed = search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (typed.Length == 0) return true;
            if (typed.Length == 1)
            {
                string initials = string.Concat(words.Where(word => !char.IsDigit(word[0])).Select(word => word[0]));
                return initials.IndexOf(typed[0], StringComparison.OrdinalIgnoreCase) >= 0;
            }
            int cursor = 0;
            foreach (string word in words)
                if (word.StartsWith(typed[cursor], StringComparison.OrdinalIgnoreCase) && ++cursor == typed.Length)
                    return true;
            return false;
        }

        private void RebuildRows()
        {
            if (!_listDirty) return;
            _listDirty = false;
            _rows.Clear();
            var matches = Enumerable.Range(0, _keys.Length).Where(i =>
                (MatchesName(_keys[i], _search) ||
                 _headings[i].IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0 ||
                 Parts[_parts[i]].IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0));
            if (_keys.Length <= 12 || _search.Length != 0)
            {
                foreach (int index in matches) _rows.Add((index, 0, 0));
                return;
            }
            foreach (var section in matches.GroupBy(i => _parts[i]).OrderBy(g => g.Key))
            {
                _rows.Add((-1, section.Key, section.Count()));
                if (_expanded.Contains(section.Key))
                    foreach (int index in section) _rows.Add((index, section.Key, 0));
            }
        }
    }
}
