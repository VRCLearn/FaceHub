using static FaceHub.Editor.I18n;
using System;
using System.Linq;
using nadena.dev.ndmf;
using nadena.dev.ndmf.animator;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

[assembly: ExportsPlugin(typeof(FaceHub.Editor.FaceHubPlugin))]

namespace FaceHub.Editor
{
    public sealed class FaceHubPlugin : Plugin<FaceHubPlugin>
    {
        public override string QualifiedName => "com.vrclearn.facehub";
        public override string DisplayName => "FaceHub";

        protected override void Configure()
        {
            InPhase(BuildPhase.Transforming)
                .AfterPlugin("nadena.dev.modular-avatar")
                .WithRequiredExtension(typeof(AnimatorServicesContext), sequence =>
                    sequence.Run(T(Msg.BuildPass), Process));
        }

        private static void Process(BuildContext context)
        {
            var root = context.AvatarRootObject;
            var configs = root.GetComponentsInChildren<FaceHubController>(true);
            if (configs.Length == 0) return;
            var active = configs.Where(c => c.enabled && c.gameObject.activeInHierarchy).ToArray();
            if (active.Length > 0)
            {
                if (active.Length != 1 || active[0].gameObject != root || !root.GetComponent<VRCAvatarDescriptor>())
                    throw new InvalidOperationException(T(Msg.SingleController));
                var config = active[0];
                Build(config, context.Extension<AnimatorServicesContext>());
            }

            foreach (var config in configs) UnityEngine.Object.DestroyImmediate(config);
        }

        private static void Build(FaceHubController config, AnimatorServicesContext animator)
        {
            var paths = animator.ObjectPathRemapper;
            var plan = new AvatarPlan(config, paths.GetVirtualPathForObject);
            if (plan.Shapes.Count == 0) return;
            var controllers = animator.ControllerContext.Controllers;
            const VRCAvatarDescriptor.AnimLayerType key = VRCAvatarDescriptor.AnimLayerType.FX;
            if (!controllers.TryGetValue(key, out var fx))
                throw new InvalidOperationException(T(Msg.MissingFX));

            // Run both operations in order in one pass. Layer and clip names are never used as provenance.
            var compiler = new GestureCompiler(fx);
            plan.Tracking.Prepare(animator.ControllerContext.GetAllControllers());
            compiler.Validate(plan);
            var report = FxIsolation.Apply(fx, plan, paths.GetObjectForPath, config, compiler);
            foreach (var item in plan.Shapes)
                item.Source.renderer.SetBlendShapeWeight(item.Index, item.Neutral);
            int groups = compiler.Generate(plan);
            plan.Tracking.Apply();
            string forwarding = string.Join("\n", plan.Shapes.Where(s => s.Tracking != null)
                .Select(s => $"  {s.Path} · {s.Source.shape} ← {s.Tracking.Signal.Parameter} ({s.Tracking.Signal.Gate})"));
            Debug.Log(T(Msg.BuildReport, plan.Shapes.Count, groups, plan.Tracking.Signals.Count) +
                report + forwarding, config);
        }
    }
}
