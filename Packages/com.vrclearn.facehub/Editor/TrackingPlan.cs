using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.animator;
using UnityEngine;
using VRC.SDKBase;
using Descriptor = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;
using Behavior = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.FaceTrackingParameterBehavior;
using Key = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.FaceTrackingKey;
using Target = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.ParameterBehaviorTargetMode;
using MappingSet = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.FaceTrackingBlendshapesSet;

namespace FaceHub.Editor
{
    // One SDK output can drive several shapes. Keep per-shape scaling in the Animator.
    internal sealed class TrackingSignal
    {
        internal readonly int[] Inputs;
        internal readonly string Gate;
        internal string Parameter { get; private set; }

        internal TrackingSignal(int[] inputs, string gate)
        {
            Inputs = inputs;
            Gate = gate;
        }

        internal void Allocate(HashSet<string> reserved)
        {
            string prefix = "FaceHub/FT/" + (Key)Inputs[0];
            Parameter = prefix;
            int index = 0;
            while (!reserved.Add(Parameter)) Parameter = prefix + "_" + ++index;
        }

        internal Behavior Forward() => new Behavior
        {
            targetMode = Target.ForwardToAnimator,
            outputParameterName = Parameter,
            combineMode = Descriptor.ParameterBehaviorCombineMode.Max,
            inputTrackingKeys = Inputs.ToArray(),
            inputTrackingKeyNames = Inputs.Select(input => ((Key)input).ToString()).ToArray(),
            inputInverted = new bool[Inputs.Length]
        };
    }

    internal sealed class TrackedShape
    {
        internal readonly TrackingSignal Signal;
        internal readonly float Multiplier;
        internal readonly float Weight;
        internal float FullInput => 1f / Mathf.Max(1f, Multiplier);
        internal float Evaluate(float input) => 100f * Weight * Mathf.Clamp01(input * Multiplier);

        internal TrackedShape(TrackingSignal signal, float multiplier, float weight)
        {
            Signal = signal;
            Multiplier = multiplier;
            Weight = weight;
        }
    }

    internal sealed class TrackingPlan
    {
        // Avatar SDK 3.10.6 limits from FaceTrackingDrawerUtility and FaceTrackingMappingValidator.
        private const int MaxBehaviors = 128;
        private const int MaxInputs = 32;
        private readonly Descriptor _descriptor;
        private readonly List<(MappingSet Set, int Index)> _remove = new();
        private readonly HashSet<string> _sets = new(StringComparer.Ordinal);
        private readonly List<TrackingSignal> _signals = new();
        internal IReadOnlyList<TrackingSignal> Signals => _signals;

        // Plan against the complete list before changing a single native mapping. SDK mappings
        // use names across meshes, while FX bindings address one renderer at a time.
        internal TrackingPlan(Descriptor descriptor, List<ManagedShape> shapes)
        {
            _descriptor = descriptor;
            if (!descriptor || !descriptor.enableFaceTracking) return;

            foreach (var group in shapes.Where(s => s.Source.poses.Count > 0 &&
                         AvatarPlan.IsNative(descriptor, s.Source.renderer, s.Source.shape))
                         .GroupBy(s => s.Source.shape))
            {
                var name = group.Key;
                foreach (var mesh in descriptor.faceTrackingMeshes.Where(r => r && r.sharedMesh))
                {
                    if (mesh.sharedMesh.GetBlendShapeIndex(name) >= 0 && !group.Any(s => s.Source.renderer == mesh))
                        throw new InvalidOperationException(T(Msg.SharedTracking, mesh.name, name));
                }
                var binding = Resolve(name);
                foreach (var shape in group) shape.Tracking = binding;
            }

            if (_signals.Count == 0) return;
            int used = descriptor.faceTrackingParameterBehaviors?.Count ?? 0;
            if (used + _signals.Count > MaxBehaviors)
                throw new InvalidOperationException(T(Msg.TrackingLimit, used, _signals.Count, MaxBehaviors));
        }

        private TrackedShape Resolve(string shape)
        {
            InvalidOperationException Conflict(string reason) =>
                new InvalidOperationException(T(Msg.TrackingConflict, shape, reason));

            if (_descriptor.faceTrackingParameterBehaviors?.Any(b => b != null &&
                b.targetBlendshapeName == shape && IsShapeTarget(b.targetMode)) == true)
                throw Conflict(T(Msg.Limited));

            var inputs = new SortedSet<int>();
            float multiplier = 0, weight = 0;
            string gate = null;
            foreach (var set in _descriptor.faceTrackingBlendshapesSetList ?? new List<MappingSet>())
            {
                if (set == null) continue;
                if (set.visemeBlendshapeNames?.Contains(shape) == true)
                    throw Conflict(T(Msg.Viseme));
                var names = set.faceTrackingBlendshapeNames;
                if (names == null || !names.Contains(shape)) continue;
                if (!float.IsFinite(set.setWeight) || set.setWeight <= 0 || set.setWeight > 1)
                    throw Conflict(T(Msg.InvalidSet));
                if (_descriptor.faceTrackingBlendshapesSetList.Count(s => s != null && s.setName == set.setName) > 1)
                    throw Conflict(T(Msg.DuplicateSet));
                if (_descriptor.faceTrackingParameterBehaviors?.Any(b => b != null &&
                    b.targetMode == Target.ApplyBlendSetWeight && b.targetBlendSetName == set.setName) == true)
                    throw Conflict(T(Msg.AnimatedSet));
                _sets.Add(set.setName);
                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i] != shape) continue;
                    if (i >= (int)Key.Max || !Enum.IsDefined(typeof(Key), i))
                        throw Conflict(T(Msg.InvalidInput));
                    if (!_descriptor.useAllTrackingKeys && !Descriptor.IsBasicFaceTrackingKey(i))
                        throw new InvalidOperationException(T(Msg.RequiresKey, shape, (Key)i));

                    float scale = set.faceTrackingBlendshapeMultipliers?.Length > i
                        ? set.faceTrackingBlendshapeMultipliers[i] : 1f;
                    if (!float.IsFinite(scale) || scale <= 0 || scale > 10)
                        throw Conflict(T(Msg.InvalidScale));
                    string source = ((Key)i).ToString().StartsWith("Eye", StringComparison.Ordinal)
                        ? AvatarPlan.Eyes : AvatarPlan.Face;
                    if (gate != null && (gate != source || multiplier != scale || weight != set.setWeight))
                        throw Conflict(T(Msg.MixedScale));
                    gate = source;
                    multiplier = scale;
                    weight = set.setWeight;
                    inputs.Add(i);
                    _remove.Add((set, i));
                }
            }

            if (inputs.Count == 0 || inputs.Count > MaxInputs)
                throw Conflict(T(Msg.InputRange, MaxInputs));
            var signal = _signals.FirstOrDefault(s => s.Inputs.SequenceEqual(inputs));
            if (signal == null)
            {
                signal = new TrackingSignal(inputs.ToArray(), gate);
                _signals.Add(signal);
            }
            return new TrackedShape(signal, multiplier, weight);
        }

        internal static bool IsShapeTarget(Target mode) =>
            mode == Target.ApplyToBlendshape || mode == Target.LimitBlendshapeMin || mode == Target.LimitBlendshapeMax;

        internal void Prepare(IEnumerable<VirtualAnimatorController> controllers)
        {
            if (_signals.Count == 0) return;
            var reserved = new HashSet<string>(StringComparer.Ordinal);
            if (_descriptor.expressionParameters && _descriptor.expressionParameters.parameters != null)
                foreach (var p in _descriptor.expressionParameters.parameters)
                    if (p != null) reserved.Add(p.name);
            if (_descriptor.faceTrackingParameterBehaviors != null)
                foreach (var behavior in _descriptor.faceTrackingParameterBehaviors)
                    if (behavior != null) reserved.Add(behavior.outputParameterName);

            foreach (var controller in controllers.Distinct())
            {
                reserved.UnionWith(controller.Parameters.Keys);
                foreach (var node in controller.AllReachableNodes())
                {
                    if (node is VirtualState state) Inspect(state.Behaviours);
                    if (node is VirtualStateMachine sm) Inspect(sm.Behaviours);
                    if (node is VirtualLayer layer)
                        foreach (var list in layer.SyncedLayerBehaviourOverrides.Values) Inspect(list);
                }
            }
            foreach (var signal in _signals) signal.Allocate(reserved);

            void Inspect(IEnumerable<StateMachineBehaviour> behaviors)
            {
                foreach (var control in behaviors.OfType<VRC_AnimatorFaceTrackingBlendshapesSet>())
                {
                    if (control.blendSets == null) continue;
                    foreach (var entry in control.blendSets)
                        if (entry != null && _sets.Contains(entry.blendshapesSetName))
                            throw new InvalidOperationException(T(Msg.SetAnimated, entry.blendshapesSetName));
                }
            }
        }

        // Called only on the build clone after both the tracking plan and FX graph succeeded.
        internal void Apply()
        {
            if (_signals.Count == 0) return;
            _descriptor.faceTrackingParameterBehaviors ??= new List<Behavior>();
            foreach (var signal in _signals)
                _descriptor.faceTrackingParameterBehaviors.Add(signal.Forward());
            foreach (var (set, index) in _remove) set.faceTrackingBlendshapeNames[index] = "";
        }
    }
}
