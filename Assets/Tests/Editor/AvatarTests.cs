using System;
using System.Collections.Generic;
using System.Linq;
using FaceHub.Editor;
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf;
using nadena.dev.ndmf.platform;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;
using Object = UnityEngine.Object;
using Layer = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.AnimLayerType;
using Tracking = VRC.SDKBase.VRC_AnimatorTrackingControl.TrackingType;

namespace FaceHub.Tests
{
    public sealed partial class AvatarTests
    {
        private GameObject _avatar;
        private GameObject _built;
        private FaceHubController _config;
        private SkinnedMeshRenderer _body;
        private AnimatorController _original;
        private string _fixtureFolder;
        private readonly List<Object> _temporary = new List<Object>();

        private T Temp<T>(T value) where T : Object
        {
            _temporary.Add(value);
            return value;
        }

        private GameObject Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_avatar.transform, false);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            _avatar = new GameObject("FaceHub test avatar");
            _avatar.AddComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var descriptor = _avatar.AddComponent<VRCAvatarDescriptor>();
            _config = _avatar.AddComponent<FaceHubController>();
            _body = Child("Body").AddComponent<SkinnedMeshRenderer>();
            var mesh = Temp(new Mesh { name = "Test mesh" });
            mesh.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up };
            mesh.triangles = new[] { 0, 1, 2 };
            foreach (var name in new[] { "Smile", "Blush", "Blink", "Hat", "Chin" })
                mesh.AddBlendShapeFrame(name, 100, new[] { Vector3.up, Vector3.zero, Vector3.right }, null, null);
            _body.sharedMesh = mesh;
            _body.SetBlendShapeWeight(0, 25);
            _body.SetBlendShapeWeight(1, 6);
            _body.SetBlendShapeWeight(2, 3);
            Child("Tail").AddComponent<SkinnedMeshRenderer>().sharedMesh = mesh;
            _original = Temp(new AnimatorController { name = "Original FX" });
            _original.AddLayer("Existing");
            _original.layers[0].stateMachine.AddState("Unused").writeDefaultValues = false;
            descriptor.customizeAnimationLayers = true;
            descriptor.baseAnimationLayers = new[]
            {
                new VRCAvatarDescriptor.CustomAnimLayer { type = Layer.FX, animatorController = _original }
            };
            descriptor.specialAnimationLayers = Array.Empty<VRCAvatarDescriptor.CustomAnimLayer>();

            var profile = new FacePose { name = "Base" };
            _config.profiles.Add(profile);
            _config.activeProfile = profile.id;
            StudioData.Set(profile, _body, "Smile", 42);
            StudioData.Set(profile, _body, "Chin", 37);
            _config.policies.Add(new ChannelPolicy { renderer = _body, shape = "Smile", pauseWhen = PauseWhen.Face });
            _config.policies.Add(new ChannelPolicy { renderer = _body, shape = "Blink", pauseWhen = PauseWhen.Eyes });
            var left = Temp(new AnimationClip { name = "Left" });
            StudioData.WriteShape(left, "Body", "Smile", 0);
            StudioData.WriteShape(left, "Body", "Blush", 85);
            var right = Temp(new AnimationClip { name = "Right" });
            StudioData.WriteShape(right, "Body", "Smile", 63);
            StudioData.WriteShape(right, "Body", "Blink", 96);
            var both = Temp(Object.Instantiate(left));
            StudioData.WriteShape(both, "Body", "Blink", 96);
            StudioData.Assign(_config, Gesture.Victory, Gesture.Any, left);
            StudioData.Assign(_config, Gesture.Any, Gesture.Fist, right);
            StudioData.Assign(_config, Gesture.Victory, Gesture.Fist, both);
        }

        [TearDown]
        public void TearDown()
        {
            if (_built) Object.DestroyImmediate(_built);
            if (_avatar) Object.DestroyImmediate(_avatar);
            foreach (var obj in _temporary)
                if (obj && !EditorUtility.IsPersistent(obj)) Object.DestroyImmediate(obj);
            _temporary.Clear();
            if (_fixtureFolder != null) AssetDatabase.DeleteAsset(_fixtureFolder);
            _fixtureFolder = null;
        }

        private AvatarPlan Plan() => new AvatarPlan(_config,
            go => AnimationUtility.CalculateTransformPath(go.transform, _avatar.transform));

        private AnimatorController Build()
        {
            _built = Object.Instantiate(_avatar);
            var context = AvatarProcessor.ProcessAvatar(_built, AmbientPlatform.DefaultPlatform);
            Assert.IsTrue(context.Successful, string.Join("\n", context.ErrorReport.Errors));
            Assert.IsFalse(_built.GetComponent<FaceHubController>());
            return (AnimatorController)_built.GetComponent<VRCAvatarDescriptor>().baseAnimationLayers
                .Single(layer => layer.type == Layer.FX).animatorController;
        }

        [Test]
        public void StudioAddsAKeyWithoutCopyingThePreviousSculptOrGestures()
        {
            var pose = new FacePose();
            StudioData.Set(pose, _body, "Blush", StudioData.Base(StudioData.Profile(_config), _body, "Blush"));
            Assert.AreEqual(1, pose.weights.Count);
            Assert.AreEqual(6, pose.weights[0].value);
            Assert.AreEqual(2, StudioData.ReadClip(_avatar.transform, _config.clips[0]).weights.Count);
        }

        [Test]
        public void PreviewLeavesSourceRenderersUntouched()
        {
            var plan = Plan();
            using (var preview = new ShapePreview(_avatar.GetComponent<VRCAvatarDescriptor>()))
                foreach (var shape in plan.Shapes) preview.Set(shape, shape.Target(-1));
            Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
            Assert.AreEqual(0, _body.GetBlendShapeWeight(4));
            Assert.AreEqual(2, _avatar.transform.childCount);
        }

        [Test]
        public void ExplicitZeroAndRelativeValuesAreNotRebasedTwice()
        {
            var shape = Plan().Shapes.First();
            Assert.AreEqual(42, shape.Evaluate(Gesture.Neutral, Gesture.Neutral, false, false, false));
            Assert.AreEqual(0, shape.Evaluate(Gesture.Victory, Gesture.Fist, false, false, false));
            Assert.AreEqual(63, shape.Evaluate(Gesture.Open, Gesture.Fist, false, false, false));
            Assert.IsNull(shape.Evaluate(Gesture.Open, Gesture.Fist, false, true, false));
            Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
        }

        [TestCase("duplicate")]
        [TestCase("ambiguous")]
        [TestCase("missing")]
        [TestCase("outside")]
        [TestCase("gesture")]
        [TestCase("invalid weight")]
        public void RejectsAmbiguousOrInvalidTargets(string reason)
        {
            var channel = _config.profiles[0].weights[0];
            switch (reason)
            {
                case "duplicate": _config.profiles[0].weights.Add(channel); break;
                case "ambiguous": Child("Body"); break;
                case "missing": channel.shape = "Missing"; break;
                case "outside": _body.transform.SetParent(null); Temp(_body.gameObject); break;
                case "gesture": _config.bindings.Add(_config.bindings[0]); break;
                case "invalid weight": channel.value = float.NaN; break;
            }
            Assert.Throws<InvalidOperationException>(() => Plan());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PreservesSharedMotionsObjectKeysTimingAndTrackingFields(bool writeDefaults)
        {
            var sm = _original.layers[0].stateMachine.AddStateMachine("Nested");
            var state = sm.AddState("Mixed");
            state.writeDefaultValues = writeDefaults;
            var control = state.AddStateMachineBehaviour<VRCAnimatorTrackingControl>();
            control.trackingEyes = Tracking.Animation;
            control.trackingMouth = Tracking.Tracking;
            control.trackingLeftHand = Tracking.Animation;
            _config.clearEyeCommands = true;
            var mixed = Temp(new AnimationClip { name = "MixedClip" });
            mixed.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 1, 3, 100));
            mixed.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Hat", AnimationCurve.Linear(0, 3, 1, 47));
            mixed.SetCurve("Tail", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 5, 2, 33));
            mixed.SetCurve("Tail", typeof(Transform), "m_LocalScale.x", AnimationCurve.Linear(0, 1, 1, 2));
            var swap = EditorCurveBinding.PPtrCurve("Tail", typeof(SkinnedMeshRenderer), "m_Materials.Array.data[0]");
            var material = Temp(new Material(Shader.Find("Standard")) { name = "Tail color", color = Color.cyan });
            _fixtureFolder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets",
                "FaceHubTest-" + Guid.NewGuid().ToString("N")));
            Assert.IsTrue(AssetDatabase.IsValidFolder(_fixtureFolder));
            AssetDatabase.CreateAsset(material, _fixtureFolder + "/Tail.mat");
            AnimationUtility.SetObjectReferenceCurve(mixed, swap, new[] { new ObjectReferenceKeyframe { value = material } });
            AssetDatabase.CreateAsset(mixed, _fixtureFolder + "/MixedClip.anim");
            _original.AddParameter("Amount", AnimatorControllerParameterType.Float);
            var tree = Temp(new BlendTree { name = "Shared", blendParameter = "Amount" });
            tree.AddChild(mixed, 0);
            tree.AddChild(mixed, 1);
            state.motion = tree;
            var next = sm.AddState("Next");
            next.motion = mixed;
            var transition = state.AddTransition(next);
            transition.hasExitTime = true;
            transition.exitTime = 0.75f;
            transition.duration = 0.2f;

            var fx = Build();
            var result = fx.animationClips.Distinct().Single(c => c.name == "MixedClip");
            Assert.AreNotSame(mixed, result);
            Assert.AreEqual(3, result.length, 0.0001);
            Assert.IsNull(Curve(result, "Body", "Smile"));
            Assert.AreEqual(47, Curve(result, "Body", "Hat").Evaluate(1));
            Assert.AreEqual(33, Curve(result, "Tail", "Smile").Evaluate(2));
            Assert.AreEqual(2, AnimationUtility.GetEditorCurve(result,
                EditorCurveBinding.FloatCurve("Tail", typeof(Transform), "m_LocalScale.x")).Evaluate(1));
            var swaps = AnimationUtility.GetObjectReferenceCurve(result, swap);
            Assert.AreEqual(1, swaps.Length);
            Assert.AreEqual(0, swaps[0].time);
            var builtMaterial = (Material)swaps[0].value;
            Assert.AreEqual(material.shader, builtMaterial.shader);
            Assert.AreEqual(material.color, builtMaterial.color);
            Assert.AreEqual(material, AnimationUtility.GetObjectReferenceCurve(mixed, swap)[0].value);
            Assert.AreEqual(material, builtMaterial);
            var states = fx.layers.SelectMany(l => l.stateMachine.stateMachines)
                .Single(s => s.stateMachine.name == "Nested").stateMachine.states;
            var builtState = states.Single(s => s.state.name == "Mixed").state;
            Assert.AreSame(result, states.Single(s => s.state.name == "Next").state.motion);
            Assert.AreEqual(writeDefaults, builtState.writeDefaultValues);
            Assert.AreEqual(0.75f, builtState.transitions.Single().exitTime);
            Assert.AreEqual(0.2f, builtState.transitions.Single().duration);
            Assert.IsTrue(((BlendTree)builtState.motion).children.All(c => c.motion == result));
            var updated = builtState.behaviours.OfType<VRC_AnimatorTrackingControl>().Single();
            Assert.AreEqual(Tracking.NoChange, updated.trackingEyes);
            Assert.AreEqual(Tracking.Tracking, updated.trackingMouth);
            Assert.AreEqual(Tracking.Animation, updated.trackingLeftHand);
            Assert.AreEqual(Tracking.Animation, control.trackingEyes);
            Assert.AreEqual(100, Curve(mixed, "Body", "Smile").Evaluate(3));
            Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
            Assert.AreEqual(42, BuiltBody.GetBlendShapeWeight(0));
            Assert.AreEqual(37, BuiltBody.GetBlendShapeWeight(4));
        }

        private SkinnedMeshRenderer BuiltBody => _built.transform.Find("Body").GetComponent<SkinnedMeshRenderer>();

        private static AnimationCurve Curve(AnimationClip clip, string path, string name) =>
            AnimationUtility.GetEditorCurve(clip, EditorCurveBinding.FloatCurve(path,
                typeof(SkinnedMeshRenderer), "blendShape." + name));

        [Test]
        public void MergedRelativeFxLosesOnlyOwnedKeysAndKeepsDuration()
        {
            var fx = Temp(new AnimatorController { name = "Contact animation" });
            fx.AddLayer("Contact");
            var clip = Temp(new AnimationClip { name = "ContactOnly" });
            clip.SetCurve("", typeof(SkinnedMeshRenderer), "blendShape.Chin", AnimationCurve.Linear(0, 0, 2.5f, 1));
            fx.layers[0].stateMachine.AddState("Contact").motion = clip;
            var merge = _body.gameObject.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = fx;
            merge.pathMode = MergeAnimatorPathMode.Relative;
            merge.layerType = Layer.FX;
            merge.matchAvatarWriteDefaults = false;
            var merged = Build();
            var result = merged.animationClips.Single(c => c.name == "ContactOnly");
            Assert.IsNull(Curve(result, "Body", "Chin"));
            Assert.AreEqual(2.5f, result.length, 0.001f);
            Assert.IsNotNull(Curve(clip, "", "Chin"));
            Assert.IsTrue(AnimationUtility.GetCurveBindings(result).All(b => b.type == typeof(Animator)));
        }

        [Test]
        public void DisabledComponentLeavesFxAndSculptUntouched()
        {
            _config.enabled = false;
            var clip = Temp(new AnimationClip { name = "Keep" });
            clip.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 0, 1, 100));
            _original.layers[0].stateMachine.defaultState.motion = clip;
            var fx = Build();
            Assert.IsFalse(fx.layers.Any(l => l.name.StartsWith("FaceHub", StringComparison.Ordinal)));
            Assert.IsNotNull(Curve(fx.animationClips.Single(c => c.name == "Keep"), "Body", "Smile"));
            Assert.AreEqual(25, BuiltBody.GetBlendShapeWeight(0));
        }

        [Test]
        public void SwitchingTrackingDuringGestureRestoresSculptAndResumes()
        {
            var fx = Build();
            var animator = _built.GetComponent<Animator>();
            animator.runtimeAnimatorController = fx;
            animator.Rebind();
            int layer = Array.FindIndex(fx.layers, l => l.name.StartsWith("FaceHub ") && l.name.EndsWith("Smile"));
            animator.SetInteger("GestureLeft", 4);
            animator.SetInteger("GestureRight", 1);
            Step();
            Assert.AreEqual(0, BuiltBody.GetBlendShapeWeight(0), 0.001f);
            animator.SetBool("UserFaceTracking", true);
            Step();
            Assert.AreEqual(42, BuiltBody.GetBlendShapeWeight(0), 0.001f);
            Assert.AreEqual(85, BuiltBody.GetBlendShapeWeight(1), 0.001f);
            Assert.AreEqual(96, BuiltBody.GetBlendShapeWeight(2), 0.001f);
            var yielded = animator.GetCurrentAnimatorClipInfo(layer).Single().clip;
            Assert.IsTrue(AnimationUtility.GetCurveBindings(yielded).All(b => b.type == typeof(Animator)));
            animator.SetBool("UserFaceTracking", false);
            Step();
            Assert.AreEqual(0, BuiltBody.GetBlendShapeWeight(0), 0.001f);
            animator.SetBool("FaceHub/Paused", true);
            Step();
            Assert.AreEqual(42, BuiltBody.GetBlendShapeWeight(0), 0.001f);
            Assert.AreEqual(6, BuiltBody.GetBlendShapeWeight(1), 0.001f);
            void Step()
            {
                for (int i = 0; i < 6; i++) animator.Update(1f / 60);
            }
        }

        [Test]
        public void NativeTrackingReservesMappedKeysWhileBlushStillPlays()
        {
            var descriptor = _avatar.GetComponent<VRCAvatarDescriptor>();
            descriptor.enableFaceTracking = true;
            descriptor.faceTrackingMeshes = new List<SkinnedMeshRenderer> { _body };
            descriptor.faceTrackingBlendshapesSetList = new List<VRCAvatarDescriptor.FaceTrackingBlendshapesSet>
            {
                new VRCAvatarDescriptor.FaceTrackingBlendshapesSet
                {
                    setName = "Native", faceTrackingBlendshapeNames = new[] { "Smile" }
                }
            };
            Assert.IsFalse(AvatarPlan.IsNative(descriptor,
                _avatar.transform.Find("Tail").GetComponent<SkinnedMeshRenderer>(), "Smile"));
            foreach (var file in _config.clips) StudioData.WriteShape(file, "Body", "Smile", null);
            var clip = Temp(new AnimationClip { name = "OldSmile" });
            clip.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 0, 1, 100));
            _original.layers[0].stateMachine.defaultState.motion = clip;
            var fx = Build();
            Assert.IsTrue(fx.animationClips.All(c => Curve(c, "Body", "Smile") == null));
            var animator = _built.GetComponent<Animator>();
            animator.runtimeAnimatorController = fx;
            animator.Rebind();
            animator.SetInteger("GestureLeft", 4);
            BuiltBody.SetBlendShapeWeight(0, 77);
            for (int i = 0; i < 6; i++) animator.Update(1f / 60);
            Assert.AreEqual(77, BuiltBody.GetBlendShapeWeight(0), 0.001f);
            Assert.AreEqual(85, BuiltBody.GetBlendShapeWeight(1), 0.001f);
        }

        [Test]
        public void DefaultFxAvatarAlsoBuilds()
        {
            var descriptor = _avatar.GetComponent<VRCAvatarDescriptor>();
            descriptor.customizeAnimationLayers = false;
            descriptor.baseAnimationLayers = Array.Empty<VRCAvatarDescriptor.CustomAnimLayer>();
            var fx = Build();
            Assert.AreEqual(3, fx.layers.Count(l => l.name.StartsWith("FaceHub ")));
        }

        [Test]
        public void AnimatorPlaysAllGesturesAndTrackingCombinations()
        {
            var fx = Build();
            var animator = _built.GetComponent<Animator>();
            animator.runtimeAnimatorController = fx;
            animator.Rebind();
            var body = BuiltBody;
            for (int mode = 0; mode < 5; mode++)
            {
                bool eyes = (mode & 1) != 0;
                bool face = (mode & 2) != 0;
                bool pause = mode == 4;
                animator.SetBool("UserEyeTracking", eyes);
                animator.SetBool("UserFaceTracking", face);
                animator.SetBool("FaceHub/Paused", pause);
                for (int left = 0; left < 8; left++)
                for (int right = 0; right < 8; right++)
                {
                    animator.SetInteger("GestureLeft", left);
                    animator.SetInteger("GestureRight", right);
                    for (int frame = 0; frame < 6; frame++) animator.Update(1f / 60);
                    var label = $"Mode {mode}, gestures {left}/{right}";
                    float smile = pause || face ? 42 : left == 4 ? 0 : right == 1 ? 63 : 42;
                    Assert.AreEqual(smile, body.GetBlendShapeWeight(0), 0.01f, label + " smile");
                    Assert.AreEqual(!pause && left == 4 ? 85 : 6, body.GetBlendShapeWeight(1), 0.01f, label + " blush");
                    Assert.AreEqual(!pause && !eyes && right == 1 ? 96 : 3, body.GetBlendShapeWeight(2), 0.01f, label + " blink");
                    Assert.AreEqual(37, body.GetBlendShapeWeight(4), 0.01f, label + " chin");
                }
            }
        }
    }
}
