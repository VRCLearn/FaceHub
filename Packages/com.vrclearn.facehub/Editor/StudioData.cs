using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;

namespace FaceHub.Editor
{
    // One resolved channel per binding, constructed only for preview and build.
    internal sealed class ShapeChannel
    {
        internal SkinnedMeshRenderer renderer;
        internal string shape;
        internal PauseWhen pauseWhen;
        internal bool sculpt;
        internal float neutral;
        internal readonly List<(BindingRule rule, AnimationCurve curve)> poses = new();
    }

    internal static class StudioData
    {
        internal static FacePose Profile(FaceHubController c) =>
            c ? c.profiles.Find(p => p.id == c.activeProfile) : null;

        internal static FacePose ReadClip(Transform root, AnimationClip clip, float time = 0)
        {
            if (!clip) return null;
            var result = new FacePose { name = clip.name };
            foreach (var pair in Curves(root, clip))
                Set(result, pair.Key.mesh, pair.Key.shape, pair.Value.Evaluate(time));
            return result;
        }

        internal static Dictionary<(SkinnedMeshRenderer mesh, string shape), AnimationCurve> Curves(Transform root, AnimationClip clip)
        {
            var result = new Dictionary<(SkinnedMeshRenderer, string), AnimationCurve>();
            foreach (var binding in AnimationUtility.GetCurveBindings(clip))
            {
                if (binding.type != typeof(SkinnedMeshRenderer) ||
                    !binding.propertyName.StartsWith("blendShape.", StringComparison.Ordinal)) continue;
                var node = binding.path.Length == 0 ? root : root.Find(binding.path);
                var mesh = node ? node.GetComponent<SkinnedMeshRenderer>() : null;
                var key = binding.propertyName.Substring("blendShape.".Length);
                if (!mesh || !mesh.sharedMesh || mesh.sharedMesh.GetBlendShapeIndex(key) < 0) continue;
                result[(mesh, key)] = AnimationUtility.GetEditorCurve(clip, binding);
            }
            return result;
        }

        internal static int KeyAt(AnimationCurve curve, float time)
        {
            for (int i = 0; i < curve.length; i++)
                if (Mathf.Abs(curve[i].time - time) < 0.00001f) return i;
            return -1;
        }

        internal static void WriteShape(AnimationClip clip, string path, string shape, float? value,
            float time = 0, float baseline = 0, bool removeKey = false)
        {
            var binding = EditorCurveBinding.FloatCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + shape);
            var curve = AnimationUtility.GetEditorCurve(clip, binding) ?? new AnimationCurve();
            int index = KeyAt(curve, time);
            if (removeKey)
            {
                if (index < 0) return;
                curve.RemoveKey(index);
            }
            else if (!value.HasValue) curve = null;
            else if (index >= 0)
            {
                var key = curve[index];
                key.value = value.Value;
                curve.MoveKey(index, key);
            }
            else
            {
                if (curve.length == 0 && time > 0) curve.AddKey(new Keyframe(0, baseline));
                curve.AddKey(new Keyframe(time, value.Value));
            }
            AnimationUtility.SetEditorCurve(clip, binding, curve?.length > 0 ? curve : null);
        }

        internal static BindingRule Winner(FaceHubController c, Gesture left, Gesture right) =>
            c ? c.bindings.Find(r => r.Matches(left, right)) : null;

        internal static BindingRule Exact(FaceHubController c, Gesture left, Gesture right) =>
            c ? c.bindings.Find(r => r.left == left && r.right == right) : null;

        internal static void Assign(FaceHubController c, Gesture left, Gesture right, AnimationClip clip)
        {
            var rule = Exact(c, left, right);
            if (!clip) { if (rule != null) c.bindings.Remove(rule); return; }
            if (!c.clips.Contains(clip)) c.clips.Add(clip);
            if (rule != null) { rule.clip = clip; return; }
            rule = new BindingRule { left = left, right = right, clip = clip };
            int index = c.bindings.FindIndex(r => (r.left == Gesture.Any || r.left == left) &&
                (r.right == Gesture.Any || r.right == right));
            c.bindings.Insert(index < 0 ? c.bindings.Count : index, rule);
        }

        internal static FacePose Copy(FacePose source, string name)
        {
            var dest = new FacePose { name = name };
            if (source != null)
                foreach (var w in source.weights)
                    Set(dest, w.renderer, w.shape, w.value);
            return dest;
        }

        internal static PoseWeight Find(FacePose p, SkinnedMeshRenderer mesh, string key) =>
            p?.weights.Find(w => w.renderer == mesh && w.shape == key);

        internal static void Set(FacePose pose, SkinnedMeshRenderer mesh, string key, float value)
        {
            var weight = Find(pose, mesh, key);
            if (weight == null)
            {
                weight = new PoseWeight { renderer = mesh, shape = key };
                pose.weights.Add(weight);
            }
            weight.value = value;
        }

        internal static float Base(FacePose profile, SkinnedMeshRenderer mesh, string key)
        {
            var weight = Find(profile, mesh, key);
            if (weight != null) return weight.value;
            int index = mesh && mesh.sharedMesh ? mesh.sharedMesh.GetBlendShapeIndex(key) : -1;
            return index >= 0 ? mesh.GetBlendShapeWeight(index) : 0;
        }

        internal static List<ShapeChannel> Resolve(FaceHubController c)
        {
            var map = new Dictionary<(SkinnedMeshRenderer, string), ShapeChannel>();
            ShapeChannel Get(SkinnedMeshRenderer renderer, string key)
            {
                if (!map.TryGetValue((renderer, key), out var entry))
                    map.Add((renderer, key), entry = new ShapeChannel { renderer = renderer, shape = key });
                return entry;
            }
            var profile = Profile(c);
            if (profile == null && !string.IsNullOrEmpty(c.activeProfile))
                throw new InvalidOperationException(T(Msg.MissingProfile));
            foreach (var w in profile?.weights ?? Enumerable.Empty<PoseWeight>())
            {
                var channel = Get(w.renderer, w.shape);
                if (channel.sculpt) throw new InvalidOperationException(T(Msg.DuplicateSculpt, w.shape));
                channel.neutral = w.value;
                channel.sculpt = true;
            }
            foreach (var policy in c.policies) Get(policy.renderer, policy.shape).pauseWhen = policy.pauseWhen;
            if (c.bindings.GroupBy(r => (r.left, r.right)).Any(g => g.Count() > 1))
                throw new InvalidOperationException(T(Msg.DuplicateCondition));
            var targets = new Dictionary<AnimationClip, Dictionary<(SkinnedMeshRenderer mesh, string shape), AnimationCurve>>();
            foreach (var rule in c.bindings)
            {
                if (!rule.clip) throw new InvalidOperationException(T(Msg.MissingExpression));
                if (targets.ContainsKey(rule.clip)) continue;
                var curves = Curves(c.transform, rule.clip);
                targets.Add(rule.clip, curves);
                foreach (var key in curves.Keys) Get(key.mesh, key.shape);
            }
            foreach (var channel in map.Values)
            {
                foreach (var rule in c.bindings)
                {
                    targets[rule.clip].TryGetValue((channel.renderer, channel.shape), out var curve);
                    channel.poses.Add((rule, curve));
                }
                if (channel.poses.All(p => p.curve == null)) channel.poses.Clear();
            }
            return map.Values.ToList();
        }
    }
}
