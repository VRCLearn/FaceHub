using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    internal abstract class AvatarWorkspace : EditorWindow
    {
        [SerializeField] protected VRCAvatarDescriptor _avatar;
        [SerializeField] protected AnimationClip _selectedClip;
        protected FaceHubController _config;
        protected AvatarSource _source;
        protected ShapePreview _view;
        protected Vector2 _strip;
        protected bool _rendered;
        protected static string[] Labels => I18n.GestureLabels;
        protected virtual void Edit(AnimationClip clip) => _selectedClip = clip;
        protected abstract void RefreshPanels();
        internal void RefreshClip()
        {
            ClearImages();
            RefreshPanels();
        }

        protected void Notify()
        {
            foreach (var workspace in Resources.FindObjectsOfTypeAll<AvatarWorkspace>())
                if (workspace._avatar == _avatar)
                {
                    workspace._config = _config;
                    workspace.ClearImages();
                    workspace.RefreshPanels();
                }
        }

        protected FacePose Profile => StudioData.Profile(_config);
        protected AnimationClip Selected => _config && _config.clips.Contains(_selectedClip) ? _selectedClip : null;
        private readonly Dictionary<string, Texture2D> _images = new();
        protected List<AnimationClip> Expressions => _config ? _config.clips.Where(c => c).ToList() : new List<AnimationClip>();
        protected List<BindingRule> Rules => _config ? _config.bindings : new List<BindingRule>();

        protected void ClearImages()
        {
            foreach (var image in _images.Values) if (image) DestroyImmediate(image);
            _images.Clear();
        }

        protected Texture2D Image(AnimationClip clip, FacePose sculpt = null)
        {
            string key = clip ? "e" + clip.GetInstanceID() : "p" + sculpt?.id;
            if (_images.TryGetValue(key, out var image)) return image;
            if (Event.current.type != EventType.Repaint) return null;
            Repaint();
            if (_rendered) return null;
            _rendered = true;
            return _images[key] = _view.Thumbnail(clip ? Profile : sculpt, StudioData.ReadClip(_avatar.transform, clip));
        }

        protected void Change(string title, Action<FaceHubController> edit)
        {
            _config = FaceHubWindow.EnableOn(_avatar);
            Undo.RecordObject(_config, title);
            edit(_config);
            PrefabUtility.RecordPrefabInstancePropertyModifications(_config);
            EditorUtility.SetDirty(_config);
            Notify();
        }

        protected void Navigate()
        {
            GUI.FocusControl(null);
            Repaint();
            GUIUtility.ExitGUI();
        }

        protected void ReleaseView()
        {
            ClearImages();
            _view?.Dispose();
            _view = null;
        }

        protected AnimationClip PickExpression(AnimationClip value, string empty)
        {
            var all = Expressions;
            int index = EditorGUILayout.Popup(all.IndexOf(value) + 1,
                new[] { empty }.Concat(all.Select(p => p.name)).ToArray());
            return index == 0 ? null : all[index - 1];
        }

        protected bool Tile(AnimationClip clip, string label, bool selected, float width, float height, FacePose sculpt = null)
        {
            using var group = new EditorGUILayout.VerticalScope(GUILayout.Width(width));
            var image = Image(clip, sculpt);
            var content = new GUIContent(image, label);
            var origin = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            if (clip && this is FaceHubWindow && Event.current.type == EventType.MouseDown &&
                Event.current.clickCount == 2 && origin.Contains(Event.current.mousePosition)) Edit(clip);
            bool next = GUI.Toggle(origin, selected, content, GUI.skin.button);
            GUILayout.Label(new GUIContent(label, label), EditorStyles.centeredGreyMiniLabel, GUILayout.Width(width));
            return next != selected;
        }

        protected static bool IsFile(AnimationClip clip) => clip && AssetDatabase.IsMainAsset(clip) &&
            AssetDatabase.GetAssetPath(clip).EndsWith(".anim", StringComparison.OrdinalIgnoreCase);

        internal const string DefaultFolder = "Assets/FaceHub";
        private const string DefaultClipName = "NewExpression";

        internal static string SanitizeFolderName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            var invalid = Path.GetInvalidFileNameChars();
            var chars = name.Trim().Select(c => c == '/' || c == '\\' || Array.IndexOf(invalid, c) >= 0 ? '_' : c).ToArray();
            var clean = new string(chars).Trim().TrimEnd('.').Trim();
            if (string.IsNullOrEmpty(clean) || clean == "." || clean == "..") return "";
            if (System.Text.RegularExpressions.Regex.IsMatch(clean, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                clean += "_";
            return clean;
        }

        internal static string DefaultFolderFor(string avatarName)
        {
            var sub = SanitizeFolderName(avatarName);
            return string.IsNullOrEmpty(sub) ? DefaultFolder : $"{DefaultFolder}/{sub}";
        }

        internal static string SuggestedClipPath(string folder, AnimationClip source, DateTime localTime,
            Gesture left = Gesture.Any, Gesture right = Gesture.Any)
        {
            string name = source ? T(Msg.CopyName, source.name) :
                left != Gesture.Any && right != Gesture.Any ? $"{I18n.GestureLabels[(int)left]}_{I18n.GestureLabels[(int)right]}" :
                left != Gesture.Any ? "Left_" + I18n.GestureLabels[(int)left] :
                right != Gesture.Any ? "Right_" + I18n.GestureLabels[(int)right] :
                DefaultClipName;
            var stamp = localTime.ToString("yyyy-MM-dd'T'HH-mm-ss", System.Globalization.CultureInfo.InvariantCulture);
            var stem = $"{folder}/{name}_{stamp}";
            var path = stem + ".anim";
            for (int i = 1; File.Exists(path); i++)
                path = $"{stem}_{i}.anim";
            return path;
        }

        protected AnimationClip CreateFile(AnimationClip source,
            Gesture left = Gesture.Any, Gesture right = Gesture.Any)
        {
            var sub = SanitizeFolderName(_avatar ? _avatar.name : null);
            if (!AssetDatabase.IsValidFolder(DefaultFolder))
                AssetDatabase.CreateFolder("Assets", "FaceHub");
            var folder = DefaultFolder;
            if (!string.IsNullOrEmpty(sub))
            {
                var target = $"{DefaultFolder}/{sub}";
                if (AssetDatabase.IsValidFolder(DefaultFolder) && !AssetDatabase.IsValidFolder(target))
                    AssetDatabase.CreateFolder(DefaultFolder, sub);
                if (AssetDatabase.IsValidFolder(target)) folder = target;
            }
            if (!AssetDatabase.IsValidFolder(folder)) folder = "Assets";
            var suggestion = SuggestedClipPath(folder, source, DateTime.Now, left, right);
            var path = EditorUtility.SaveFilePanelInProject(T(Msg.SaveAnimation), Path.GetFileNameWithoutExtension(suggestion),
                "anim", T(Msg.ChoosePath), folder);
            if (string.IsNullOrEmpty(path)) return null;
            if (File.Exists(path))
            {
                EditorUtility.DisplayDialog(T(Msg.FileExists), T(Msg.ChooseAnotherName), T(Msg.OK));
                return null;
            }
            var clip = source ? Instantiate(source) : new AnimationClip();
            clip.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(clip, path);
            return AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        }
    }
}
