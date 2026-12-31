using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using nadena.dev.ndmf.animator;
using UnityEditor;
using UnityEngine;
using VRC.SDKBase;

namespace FaceHub.Editor
{
    internal static class FxIsolation
    {
        internal static string Apply(VirtualAnimatorController fx, AvatarPlan plan,
            Func<string, GameObject> resolve, FaceHubController config, GestureCompiler compiler)
        {
            var report = new StringBuilder();
            int curves = 0;
            int commands = 0;
            // NDMF traverses sub-machines, shared trees and synced layer motion overrides exactly once.
            foreach (var node in fx.AllReachableNodes().ToList())
            {
                if (node is VirtualClip clip)
                {
                    var removed = clip.GetFloatCurveBindings().Where(b => plan.Owns(b, resolve)).ToArray();
                    if (removed.Length == 0) continue;
                    if (clip.IsMarkerClip)
                        throw new InvalidOperationException(T(Msg.ReadOnlyCurve, clip.Name));

                    float end = LastKey(clip);
                    foreach (var binding in removed)
                    {
                        clip.SetFloatCurve(binding, null);
                        report.AppendLine($"  {clip.Name} → {binding.path} · {binding.propertyName}");
                    }
                    curves += removed.Length;
                    // Preserve normalized time and exit time even for clips that lose their last key.
                    if (LastKey(clip) < end || (!clip.GetFloatCurveBindings().Any() && !clip.GetObjectCurveBindings().Any()))
                        compiler.KeepDuration(clip, end);
                }
                if (!config.clearEyeCommands && !config.clearMouthCommands) continue;
                if (node is VirtualState state) Clear(state.Behaviours);
                if (node is VirtualStateMachine machine) Clear(machine.Behaviours);
                if (node is VirtualLayer layer)
                    foreach (var list in layer.SyncedLayerBehaviourOverrides.Values) Clear(list);
            }
            return T(Msg.FilterReport, curves, commands, report);

            void Clear(IEnumerable<StateMachineBehaviour> behaviours)
            {
                const VRC_AnimatorTrackingControl.TrackingType keep = VRC_AnimatorTrackingControl.TrackingType.NoChange;
                foreach (var control in behaviours.OfType<VRC_AnimatorTrackingControl>())
                {
                    if (config.clearEyeCommands && control.trackingEyes != keep)
                    {
                        control.trackingEyes = keep;
                        commands++;
                    }
                    if (config.clearMouthCommands && control.trackingMouth != keep)
                    {
                        control.trackingMouth = keep;
                        commands++;
                    }
                }
            }
        }

        private static float LastKey(VirtualClip clip)
        {
            float end = 0;
            foreach (EditorCurveBinding binding in clip.GetFloatCurveBindings())
            {
                var curve = clip.GetFloatCurve(binding);
                if (curve != null && curve.length > 0) end = Mathf.Max(end, curve[curve.length - 1].time);
            }
            foreach (var binding in clip.GetObjectCurveBindings())
            {
                var keys = clip.GetObjectCurve(binding);
                if (keys != null && keys.Length > 0) end = Mathf.Max(end, keys[keys.Length - 1].time);
            }
            return end;
        }
    }
}
