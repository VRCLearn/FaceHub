using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    // Copy render data and bones only. An avatar clone would execute unrelated edit-mode scripts.
    internal sealed class ShapePreview : IDisposable
    {
        private readonly PreviewRenderUtility _preview;
        private readonly Dictionary<Transform, Transform> _bones = new Dictionary<Transform, Transform>();
        private readonly Dictionary<SkinnedMeshRenderer, SkinnedMeshRenderer> _copies =
            new Dictionary<SkinnedMeshRenderer, SkinnedMeshRenderer>();
        private readonly Vector3 _focus;
        private Vector2 _angle;
        private float _distance = 0.46f;
        private RenderTexture _reference;

        internal ShapePreview(VRCAvatarDescriptor avatar)
        {
            _preview = new PreviewRenderUtility();
            try
            {
                var root = EditorUtility.CreateGameObjectWithHideFlags("FaceHub Preview", HideFlags.HideAndDontSave);
                _preview.AddSingleGO(root);
                root.transform.localScale = avatar.transform.lossyScale;
                _bones.Add(avatar.transform, root.transform);
                _focus = root.transform.TransformPoint(avatar.ViewPosition);
                foreach (var src in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (!src.enabled || !src.sharedMesh) continue;
                    var dest = Bone(src.transform).gameObject.AddComponent<SkinnedMeshRenderer>();
                    dest.sharedMesh = src.sharedMesh;
                    dest.sharedMaterials = src.sharedMaterials;
                    dest.bones = src.bones.Select(Bone).ToArray();
                    dest.rootBone = Bone(src.rootBone);
                    dest.localBounds = src.localBounds;
                    dest.updateWhenOffscreen = true;
                    for (int i = 0; i < src.sharedMesh.blendShapeCount; i++)
                        dest.SetBlendShapeWeight(i, src.GetBlendShapeWeight(i));
                    _copies.Add(src, dest);
                }

                foreach (var src in avatar.GetComponentsInChildren<MeshRenderer>())
                {
                    if (!src.enabled || !src.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) continue;
                    var go = Bone(src.transform).gameObject;
                    go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = src.sharedMaterials;
                }

                var camera = _preview.camera;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.13f, 0.15f, 0.19f);
                camera.nearClipPlane = 0.005f;
                camera.farClipPlane = 40;
                camera.fieldOfView = 32;
                _preview.ambientColor = new Color(0.56f, 0.56f, 0.56f);
                _preview.lights[0].intensity = 1.1f;
                _preview.lights[0].transform.rotation = Quaternion.Euler(25, 155, 0);
                _preview.lights[1].intensity = 0.7f;
                _preview.lights[1].transform.rotation = Quaternion.Euler(20, -40, 0);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private Transform Bone(Transform original)
        {
            if (!original) return null;
            if (_bones.TryGetValue(original, out var existing)) return existing;
            var parent = Bone(original.parent);
            if (!parent) return null;
            var bone = EditorUtility.CreateGameObjectWithHideFlags(original.name, HideFlags.HideAndDontSave).transform;
            bone.SetParent(parent, false);
            bone.localPosition = original.localPosition;
            bone.localRotation = original.localRotation;
            bone.localScale = original.localScale;
            _bones.Add(original, bone);
            return bone;
        }

        internal void Set(ManagedShape shape, float weight)
        {
            if (_copies.TryGetValue(shape.Source.renderer, out var copy)) copy.SetBlendShapeWeight(shape.Index, weight);
        }

        internal void RestoreWeights()
        {
            foreach (var pair in _copies)
            {
                if (!pair.Key || !pair.Value || !pair.Value.sharedMesh || pair.Key.sharedMesh != pair.Value.sharedMesh) continue;
                for (int i = 0; i < pair.Value.sharedMesh.blendShapeCount; i++)
                    pair.Value.SetBlendShapeWeight(i, pair.Key.GetBlendShapeWeight(i));
            }
        }

        internal void ResetCamera()
        {
            _angle = Vector2.zero;
            _distance = 0.46f;
        }

        internal void Apply(FacePose profile, FacePose expression)
        {
            RestoreWeights();
            if (profile != null)
                foreach (var w in profile.weights) Set(w.renderer, w.shape, w.value);
            if (expression != null)
                foreach (var w in expression.weights)
                    Set(w.renderer, w.shape, w.value);
        }

        internal void Set(SkinnedMeshRenderer mesh, string key, float value)
        {
            if (!mesh || !_copies.TryGetValue(mesh, out var copy) || !copy.sharedMesh) return;
            int index = copy.sharedMesh.GetBlendShapeIndex(key);
            if (index >= 0) copy.SetBlendShapeWeight(index, value);
        }

        private Texture Render(Rect rect, Vector2 angle, float distance)
        {
            var rotation = Quaternion.Euler(angle.y, 180 - angle.x, 0);
            _preview.camera.transform.SetPositionAndRotation(_focus - rotation * Vector3.forward * distance, rotation);
            _preview.BeginPreview(rect, GUIStyle.none);
            try { _preview.Render(); }
            catch { _preview.EndPreview(); throw; }
            return _preview.EndPreview();
        }

        internal Texture2D Thumbnail(FacePose profile, FacePose expression)
        {
            Apply(profile, expression);
            var rect = new Rect(0, 0, 128, 128);
            var source = Render(rect, Vector2.zero, .44f);
            var old = RenderTexture.active;
            var temp = RenderTexture.GetTemporary(128, 128, 0);
            try
            {
                Graphics.Blit(source, temp);
                RenderTexture.active = temp;
                var image = new Texture2D(128, 128, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
                image.ReadPixels(rect, 0, 0);
                image.Apply(false, true);
                return image;
            }
            finally
            {
                RenderTexture.active = old;
                RenderTexture.ReleaseTemporary(temp);
            }
        }

        internal void Draw(Action apply, float split = 0, Action original = null)
        {
            var rect = GUILayoutUtility.GetRect(100, 120, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            var current = Event.current;
            if (rect.Contains(current.mousePosition))
            {
                if (current.type == EventType.MouseDrag && current.button == 0)
                {
                    _angle += current.delta * 0.7f;
                    _angle.y = Mathf.Clamp(_angle.y, -80, 80);
                    current.Use();
                    GUI.changed = true;
                }
                else if (current.type == EventType.ScrollWheel)
                {
                    _distance = Mathf.Clamp(_distance * Mathf.Exp(current.delta.y * 0.06f), 0.05f, 16f);
                    current.Use();
                    GUI.changed = true;
                }
            }
            if (current.type != EventType.Repaint || rect.width < 1) return;
            if (split > 0)
            {
                if (original != null) original();
                else RestoreWeights();
                var source = Render(rect, _angle, _distance);
                if (!_reference || _reference.width != source.width || _reference.height != source.height)
                {
                    if (_reference) UnityEngine.Object.DestroyImmediate(_reference);
                    _reference = new RenderTexture(source.width, source.height, 0) { hideFlags = HideFlags.HideAndDontSave };
                }
                Graphics.Blit(source, _reference);
                GUI.DrawTexture(rect, _reference);
            }
            apply();
            var part = new Rect(rect.x + rect.width * split, rect.y, rect.width * (1 - split), rect.height);
            GUI.DrawTextureWithTexCoords(part, Render(rect, _angle, _distance), new Rect(split, 0, 1 - split, 1), false);
            if (split > 0)
                GUI.Box(new Rect(part.x - 1, rect.y, 2, rect.height), GUIContent.none, EditorStyles.helpBox);
        }

        public void Dispose()
        {
            if (_reference) UnityEngine.Object.DestroyImmediate(_reference);
            _preview.Cleanup();
        }
    }
}
