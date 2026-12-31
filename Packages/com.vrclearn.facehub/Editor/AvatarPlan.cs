using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace FaceHub.Editor
{
    // Resolve exactly once against the build clone. A zero in a pose is an explicit target.
    internal sealed class ManagedShape
    {
        internal readonly ShapeChannel Source;
        internal readonly int Index;
        internal readonly float Neutral;
        internal readonly string Property;
        internal readonly string Path;
        internal readonly string Rules;
        internal TrackedShape Tracking;
        internal bool IsEye => Tracking?.Signal.Gate == AvatarPlan.Eyes;

        internal ManagedShape(ShapeChannel source, int index, string path)
        {
            Source = source;
            Index = index;
            Neutral = source.sculpt ? source.neutral : source.renderer.GetBlendShapeWeight(index);
            Property = "blendShape." + source.shape;
            Path = path;
            Rules = string.Join("/", source.poses.Select(p => p.rule.left + "-" + p.rule.right));
        }

        internal float Target(int pose)
        {
            if (pose < 0) return Neutral;
            var rule = Source.poses[pose];
            return rule.curve?.Evaluate(0) ?? Neutral;
        }

        internal float? Evaluate(Gesture left, Gesture right, bool eyes, bool face, bool paused, float input = 0)
        {
            if (Source.poses.Count == 0) return Neutral;
            if (Tracking != null && (IsEye ? eyes : face)) return Tracking.Evaluate(input);
            if (paused || (Tracking == null && ((eyes && AvatarPlan.ChecksEyes(Source.pauseWhen)) ||
                (face && AvatarPlan.ChecksFace(Source.pauseWhen))))) return null;
            return Target(Source.poses.FindIndex(p => p.rule.Matches(left, right)));
        }
    }

    internal sealed class AvatarPlan
    {
        internal const string Pause = "FaceHub/Paused";
        internal const string Eyes = "UserEyeTracking";
        internal const string Face = "UserFaceTracking";
        internal const string Left = "GestureLeft";
        internal const string Right = "GestureRight";
        internal static bool ChecksEyes(PauseWhen mode) => mode == PauseWhen.Eyes || mode == PauseWhen.Either;
        internal static bool ChecksFace(PauseWhen mode) => mode == PauseWhen.Face || mode == PauseWhen.Either;

        internal readonly List<ManagedShape> Shapes = new List<ManagedShape>();
        internal readonly TrackingPlan Tracking;
        private readonly HashSet<(GameObject, string)> _owned = new HashSet<(GameObject, string)>();

        // Native Face Tracking matches a name on every renderer in the SDK mesh list.
        internal static bool IsNative(VRCAvatarDescriptor descriptor, SkinnedMeshRenderer mesh, string shape)
        {
            if (!descriptor || !descriptor.enableFaceTracking ||
                descriptor.faceTrackingMeshes?.Contains(mesh) != true || string.IsNullOrEmpty(shape)) return false;

            if (descriptor.faceTrackingBlendshapesSetList?.Any(set => set != null &&
                (set.faceTrackingBlendshapeNames?.Contains(shape) == true ||
                 set.visemeBlendshapeNames?.Contains(shape) == true)) == true) return true;

            return descriptor.faceTrackingParameterBehaviors?.Any(p => p != null &&
                p.targetBlendshapeName == shape && TrackingPlan.IsShapeTarget(p.targetMode)) == true;
        }

        internal bool Owns(EditorCurveBinding binding, Func<string, GameObject> resolve)
        {
            return binding.type == typeof(SkinnedMeshRenderer) &&
                binding.propertyName.StartsWith("blendShape.", StringComparison.Ordinal) &&
                _owned.Contains((resolve(binding.path), binding.propertyName));
        }

        internal AvatarPlan(FaceHubController config, Func<GameObject, string> pathForObject)
        {
            var descriptor = config.GetComponent<VRCAvatarDescriptor>();
            foreach (var source in StudioData.Resolve(config))
            {
                var renderer = source?.renderer;
                if (!renderer || !renderer.sharedMesh || !renderer.transform.IsChildOf(config.transform))
                    throw new InvalidOperationException(T(Msg.InvalidRenderer, Shapes.Count + 1));

                for (var t = renderer.transform; t != config.transform; t = t.parent)
                {
                    if (t.name.Contains("/") || string.IsNullOrEmpty(t.name) ||
                        t.parent.Cast<Transform>().Count(s => s.name == t.name) != 1)
                        throw new InvalidOperationException(T(Msg.AmbiguousPath, t.name));
                }

                var mesh = renderer.sharedMesh;
                int index = string.IsNullOrEmpty(source.shape) ? -1 : mesh.GetBlendShapeIndex(source.shape);
                if (index < 0)
                    throw new InvalidOperationException(T(Msg.MissingShape, renderer.name, source.shape));
                var shape = new ManagedShape(source, index, pathForObject(renderer.gameObject));
                if (string.IsNullOrEmpty(shape.Path) && renderer.gameObject != config.gameObject)
                    throw new InvalidOperationException(T(Msg.MissingPath, renderer.name));
                if (!_owned.Add((renderer.gameObject, shape.Property)))
                    throw new InvalidOperationException(T(Msg.DuplicateShape, renderer.name, source.shape));
                if (!float.IsFinite(shape.Neutral) || source.poses.Any(p =>
                        p.curve != null && p.curve.keys.Any(k => !float.IsFinite(k.value) || !float.IsFinite(k.time))))
                    throw new InvalidOperationException(T(Msg.InvalidWeight, source.shape));
                Shapes.Add(shape);
            }
            Tracking = new TrackingPlan(descriptor, Shapes);
        }
    }
}
