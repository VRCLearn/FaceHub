using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FaceHub.Editor
{
    internal sealed class GestureCompiler
    {
        private const float Frame = 1f / 60;
        private readonly VirtualAnimatorController _fx;
        private string _clock;

        internal GestureCompiler(VirtualAnimatorController fx) => _fx = fx;

        internal void Validate(AvatarPlan plan)
        {
            var needed = new Dictionary<string, AnimatorControllerParameterType>();
            foreach (var signal in plan.Tracking.Signals)
                needed.Add(signal.Parameter, AnimatorControllerParameterType.Float);
            foreach (var shape in plan.Shapes.Where(s => s.Source.poses.Count != 0))
            {
                needed[AvatarPlan.Left] = needed[AvatarPlan.Right] = AnimatorControllerParameterType.Int;
                foreach (var gate in Gates(shape))
                    needed[gate] = AnimatorControllerParameterType.Bool;
            }

            foreach (var entry in needed)
            {
                if (!_fx.Parameters.TryGetValue(entry.Key, out var existing)) continue;
                if (entry.Key == AvatarPlan.Pause || existing.type != entry.Value)
                    throw new InvalidOperationException(T(Msg.ParameterConflict, entry.Key));
            }
            foreach (var entry in needed) AddParameter(entry.Key, entry.Value);
        }

        private void AddParameter(string name, AnimatorControllerParameterType type)
        {
            if (!_fx.Parameters.ContainsKey(name))
                _fx.SetParameter(name, new AnimatorControllerParameter { name = name, type = type });
        }

        internal void KeepDuration(VirtualClip clip, float seconds)
        {
            if (_clock == null)
            {
                _clock = "FaceHub/Timing";
                int suffix = 0;
                while (_fx.Parameters.ContainsKey(_clock)) _clock = "FaceHub/Timing" + ++suffix;
                AddParameter(_clock, AnimatorControllerParameterType.Float);
            }

            var curve = seconds > 0 ? AnimationCurve.Constant(0, seconds, 0) : new AnimationCurve(new Keyframe(0, 0));
            clip.SetFloatCurve("", typeof(Animator), _clock, curve);
        }

        internal int Generate(AvatarPlan plan)
        {
            int count = 0;
            foreach (var group in plan.Shapes.Where(s => s.Source.poses.Count > 0).GroupBy(s =>
                (s.Rules, pause: s.Tracking == null ? s.Source.pauseWhen : PauseWhen.Never,
                 s.Tracking?.Signal, s.Tracking?.FullInput)))
            {
                if (!_fx.Layers.Any())
                {
                    var machine = _fx.AddLayer(LayerPriority.Default, "FaceHub · Base").StateMachine;
                    machine.DefaultState = State(machine, "Base", null, 0, 0);
                }
                GenerateGroup(++count, group.ToArray());
            }
            return count;
        }

        private void GenerateGroup(int id, ManagedShape[] shapes)
        {
            var layer = _fx.AddLayer(new LayerPriority(int.MaxValue), $"FaceHub {id} · {shapes[0].Source.shape}");
            var machine = layer.StateMachine;
            var rules = shapes[0].Source.poses;
            var gates = Gates(shapes[0]).ToArray();
            var tracking = shapes[0].Tracking;
            var poses = new List<VirtualState>();
            var neutral = State(machine, "Neutral", MakeClip("Neutral", -1), 300, 40);
            machine.DefaultState = neutral;
            for (int i = 0; i < rules.Count; i++)
            {
                string name = $"{rules[i].rule.left} / {rules[i].rule.right}";
                poses.Add(State(machine, name, MakeClip(name, i), 600, 40 + i * 65));
            }

            var sources = poses.Append(neutral);
            VirtualState tracked = null;
            VirtualState reset = null;
            if (tracking != null)
            {
                // The same layer always owns this binding. Transfer control directly, without
                // an empty state or a reset frame between the gesture and the tracked value.
                tracked = State(machine, "Tracking", TrackingTree(id, shapes), 300, 140);
                sources = sources.Append(tracked);
            }
            else
            {
                // WD off can latch the previous gesture when the next clip has no mesh curves.
                reset = State(machine, "Reset", neutral.Motion, 300, 140);
                var idleClip = VirtualClip.Create("Paused");
                KeepDuration(idleClip, Frame);
                var idle = State(machine, "Paused", idleClip, 300, 230);
                Connect(reset, idle, Array.Empty<AnimatorCondition>(), 1);
                Connect(idle, neutral, gates.Select(g => Bool(g, false)));
            }

            var partitions = Partitions(rules.Select(p => p.rule).ToList()).ToArray();
            foreach (var from in sources)
            {
                if (tracking != null)
                {
                    string gate = tracking.Signal.Gate;
                    if (from != tracked) Connect(from, tracked, new[] { Bool(gate, true) });
                    if (from != neutral)
                        Connect(from, neutral, new[] { Bool(gate, false), Bool(AvatarPlan.Pause, true) });
                }
                else
                {
                    foreach (string gate in gates)
                        Connect(from, reset, new[] { Bool(gate, true) });
                }
                var conditions = gates.Select(g => Bool(g, false)).ToList();
                foreach (var block in partitions)
                {
                    var dest = block.index < 0 ? neutral : poses[block.index];
                    if (from != dest) Connect(from, dest, conditions.Concat(block.tests));
                }
            }

            VirtualClip MakeClip(string label, int index)
            {
                var clip = VirtualClip.Create($"FaceHub {id} · {label}");
                var source = index < 0 ? null : rules[index].rule.clip;
                float duration = source && source.length > 0 ? source.length : Frame;
                float last = 0;
                foreach (var shape in shapes)
                {
                    var curve = index < 0 ? null : shape.Source.poses[index].curve;
                    curve ??= AnimationCurve.Constant(0, duration, shape.Neutral);
                    clip.SetFloatCurve(shape.Path, typeof(SkinnedMeshRenderer), shape.Property, curve);
                    last = Mathf.Max(last, curve[curve.length - 1].time);
                }
                // Layers split by tracking policy must all loop at the original clip boundary.
                if (last < duration) KeepDuration(clip, duration);
                if (source)
                {
                    clip.FrameRate = source.frameRate;
                    var settings = clip.Settings;
                    settings.loopTime = AnimationUtility.GetAnimationClipSettings(source).loopTime;
                    clip.Settings = settings;
                }
                return clip;
            }
        }

        private static VirtualBlendTree TrackingTree(int id, ManagedShape[] shapes)
        {
            var input = shapes[0].Tracking;
            var tree = VirtualBlendTree.Create($"FaceHub {id} · Tracking");
            tree.BlendType = BlendTreeType.Simple1D;
            tree.BlendParameter = input.Signal.Parameter;
            tree.UseAutomaticThresholds = false;
            tree.MinThreshold = 0;
            tree.MaxThreshold = input.FullInput;
            foreach (var threshold in new[] { 0, input.FullInput })
            {
                var clip = VirtualClip.Create($"FaceHub {id} · Tracking {tree.Children.Count}");
                foreach (var shape in shapes)
                    clip.SetFloatCurve(shape.Path, typeof(SkinnedMeshRenderer), shape.Property,
                        AnimationCurve.Constant(0, Frame, shape.Tracking.Evaluate(threshold)));
                tree.Children = tree.Children.Add(new VirtualBlendTree.VirtualChildMotion
                    { Motion = clip, Threshold = threshold, TimeScale = 1 });
            }
            return tree;
        }

        private static IEnumerable<string> Gates(ManagedShape shape)
        {
            yield return AvatarPlan.Pause;
            if (shape.Tracking != null)
            {
                yield return shape.Tracking.Signal.Gate;
                yield break;
            }
            var mode = shape.Source.pauseWhen;
            if (AvatarPlan.ChecksEyes(mode)) yield return AvatarPlan.Eyes;
            if (AvatarPlan.ChecksFace(mode)) yield return AvatarPlan.Face;
        }

        // Partition the 64 cells into disjoint rectangles. Equal rows share transitions.
        internal static IEnumerable<(int index, AnimatorCondition[] tests)> Partitions(List<BindingRule> rules)
        {
            var masks = new Dictionary<(int index, int left), int>();
            for (int l = 0; l < 8; l++)
                for (int r = 0; r < 8; r++)
                {
                    int index = rules.FindIndex(rule => rule.Matches((Gesture)l, (Gesture)r));
                    masks.TryGetValue((index, l), out int bits);
                    masks[(index, l)] = bits | (1 << r);
                }
            foreach (var group in masks.GroupBy(x => (x.Key.index, rights: x.Value)))
            {
                int lefts = group.Sum(x => 1 << x.Key.left);
                yield return (group.Key.index, Match(AvatarPlan.Left, lefts)
                    .Concat(Match(AvatarPlan.Right, group.Key.rights)).ToArray());
            }
        }

        private static IEnumerable<AnimatorCondition> Match(string input, int mask)
        {
            bool single = (mask & (mask - 1)) == 0;
            for (int i = 0; i < 8; i++)
                if (((mask & (1 << i)) != 0) == single)
                    yield return new AnimatorCondition
                    {
                        parameter = input, threshold = i,
                        mode = single ? AnimatorConditionMode.Equals : AnimatorConditionMode.NotEqual
                    };
        }

        private static AnimatorCondition Bool(string name, bool on) => new AnimatorCondition
        {
            parameter = name, mode = on ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot
        };

        private static VirtualState State(VirtualStateMachine machine, string name, VirtualMotion clip, int x, int y)
        {
            var state = machine.AddState(name, clip, new Vector3(x, y));
            state.WriteDefaultValues = false;
            return state;
        }

        private static void Connect(VirtualState from, VirtualState to,
            IEnumerable<AnimatorCondition> conditions, float? exit = null)
        {
            var transition = VirtualStateTransition.Create();
            transition.SetDestination(to);
            transition.CanTransitionToSelf = false;
            transition.Duration = 0;
            transition.HasFixedDuration = true;
            transition.ExitTime = exit;
            transition.Conditions = transition.Conditions.Clear().AddRange(conditions);
            from.Transitions = from.Transitions.Add(transition);
        }
    }
}
