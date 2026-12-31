using System;
using System.Collections.Generic;
using System.Linq;
using FaceHub.Editor;
using nadena.dev.ndmf.animator;
using NUnit.Framework;
using UnityEditor.Animations;
using UnityEngine;
using Descriptor = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor;
using Key = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.FaceTrackingKey;
using MappingSet = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.FaceTrackingBlendshapesSet;
using Behavior = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.FaceTrackingParameterBehavior;
using Target = VRC.SDK3.Avatars.Components.VRCAvatarDescriptor.ParameterBehaviorTargetMode;

namespace FaceHub.Tests
{
    public sealed partial class AvatarTests
    {
        private Descriptor DescriptorOnSource => _avatar.GetComponent<Descriptor>();
        private Descriptor DescriptorOnBuild => _built.GetComponent<Descriptor>();

        private MappingSet SetUpTracking()
        {
            var descriptor = DescriptorOnSource;
            descriptor.enableFaceTracking = true;
            descriptor.useAllTrackingKeys = true;
            descriptor.faceTrackingMeshes = new List<SkinnedMeshRenderer> { _body };
            descriptor.faceTrackingParameterBehaviors = new List<Behavior>();
            var set = new MappingSet
            {
                setName = "Main", setWeight = 1,
                faceTrackingBlendshapeNames = new string[(int)Key.Max],
                faceTrackingBlendshapeMultipliers = Enumerable.Repeat(1f, (int)Key.Max).ToArray()
            };
            set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullLeft] = "Smile";
            descriptor.faceTrackingBlendshapesSetList = new List<MappingSet> { set };
            return set;
        }

        private string Forwarded(Key key) => DescriptorOnBuild.faceTrackingParameterBehaviors
            .Single(p => p.targetMode == Target.ForwardToAnimator && p.inputTrackingKeys.Contains((int)key))
            .outputParameterName;

        private Animator Play(AnimatorController fx)
        {
            var animator = _built.GetComponent<Animator>();
            animator.runtimeAnimatorController = fx;
            animator.Rebind();
            animator.Update(0);
            return animator;
        }

        [Test]
        public void BuildReplacesOnlyRequestedSdkMappingsAndKeepsOriginalData()
        {
            var set = SetUpTracking();
            set.faceTrackingBlendshapeNames[(int)Key.JawOpen] = "Chin";
            set.faceTrackingBlendshapeNames[(int)Key.EyeLookUpRight] = "Hat";
            set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullRight] = "Smile";
            DescriptorOnSource.faceTrackingParameterBehaviors.Add(new Behavior
                { targetMode = Target.ForwardToAnimator, outputParameterName = "Other", inputTrackingKeys = new[] { (int)Key.JawOpen } });
            const string collision = "FaceHub/FT/MouthCornerPullLeft";
            _original.AddParameter(collision, AnimatorControllerParameterType.Bool);
            var old = Temp(new AnimationClip { name = "Shared smile" });
            old.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 1, 3, 5));
            old.SetCurve("Tail", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 0, 3, 55));
            _original.layers[0].stateMachine.defaultState.motion = old;
            var fx = Build();
            var built = DescriptorOnBuild;
            var map = built.faceTrackingBlendshapesSetList.Single().faceTrackingBlendshapeNames;
            Assert.IsEmpty(map[(int)Key.MouthCornerPullLeft]);
            Assert.IsEmpty(map[(int)Key.MouthCornerPullRight]);
            Assert.AreEqual("Chin", map[(int)Key.JawOpen]);
            Assert.AreEqual("Hat", map[(int)Key.EyeLookUpRight]);
            Assert.AreEqual(2, built.faceTrackingParameterBehaviors.Count);
            Assert.AreEqual("Other", built.faceTrackingParameterBehaviors[0].outputParameterName);
            var signal = built.faceTrackingParameterBehaviors[1];
            Assert.AreEqual(Target.ForwardToAnimator, signal.targetMode);
            Assert.AreEqual(Descriptor.ParameterBehaviorCombineMode.Max, signal.combineMode);
            Assert.AreEqual(new[] { (int)Key.MouthCornerPullRight, (int)Key.MouthCornerPullLeft }, signal.inputTrackingKeys);
            Assert.AreEqual(new[] { "MouthCornerPullRight", "MouthCornerPullLeft" }, signal.inputTrackingKeyNames);
            Assert.AreEqual(new[] { false, false }, signal.inputInverted);
            Assert.AreEqual(AnimatorControllerParameterType.Float, fx.parameters.Single(p => p.name == signal.outputParameterName).type);
            Assert.AreEqual(AnimatorControllerParameterType.Bool, fx.parameters.Single(p => p.name == collision).type);
            Assert.AreNotEqual(collision, signal.outputParameterName);
            Assert.AreEqual(1, DescriptorOnSource.faceTrackingParameterBehaviors.Count);
            Assert.AreEqual("Smile", set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullLeft]);
            Assert.AreEqual("Smile", set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullRight]);
            Assert.IsNotNull(Curve(old, "Body", "Smile"));
            var original = fx.animationClips.Distinct().Single(c => c.name == "Shared smile");
            Assert.IsNull(Curve(original, "Body", "Smile"));
            Assert.AreEqual(55, Curve(original, "Tail", "Smile").Evaluate(3));
            Assert.IsFalse(fx.animationClips.Any(c => Curve(c, "Body", "Chin") != null));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BuiltAnimatorSwitchesContinuouslyAndResumesCurrentHands(bool writeDefaults)
        {
            var set = SetUpTracking();
            set.faceTrackingBlendshapeNames[(int)Key.EyeClosedLeft] = "Blink";
            _original.layers[0].stateMachine.defaultState.writeDefaultValues = writeDefaults;
            // No hand-authored tracking switch: the mapped input determines the matching gate.
            _config.policies[0].pauseWhen = PauseWhen.Never;
            _config.policies[1].pauseWhen = PauseWhen.Never;
            var animator = Play(Build());
            var face = Forwarded(Key.MouthCornerPullLeft);
            var eyes = Forwarded(Key.EyeClosedLeft);
            var body = BuiltBody;
            void Tick(int frames = 3)
            {
                for (int i = 0; i < frames; i++) animator.Update(1f / 60);
            }
            void Check(float smile, float blush, float blink)
            {
                Assert.AreEqual(smile, body.GetBlendShapeWeight(0), 0.002f, "smile");
                Assert.AreEqual(blush, body.GetBlendShapeWeight(1), 0.002f, "blush");
                Assert.AreEqual(blink, body.GetBlendShapeWeight(2), 0.002f, "blink");
                Assert.AreEqual(37, body.GetBlendShapeWeight(4), 0.002f, "sculpt");
            }
            animator.SetInteger("GestureLeft", 4);
            animator.SetInteger("GestureRight", 1);
            Tick();
            Check(0, 85, 96);
            animator.SetFloat(face, 0.77f);
            animator.SetFloat(eyes, 0.23f);
            animator.SetBool("UserFaceTracking", true);
            Tick();
            Check(77, 85, 96);
            animator.SetBool("UserEyeTracking", true);
            Tick();
            Check(77, 85, 23);
            for (int i = 0; i < 202; i++)
            {
                int value = i <= 100 ? i : 201 - i;
                animator.SetFloat(face, value / 100f);
                animator.SetFloat(eyes, (100 - value) / 100f);
                Tick(1);
                Check(value, 85, 100 - value);
            }
            animator.SetBool("UserFaceTracking", false);
            Tick();
            Check(0, 85, 100);
            animator.SetBool("UserFaceTracking", true);
            animator.SetFloat(face, .77f);
            animator.SetBool("FaceHub/Paused", true);
            Tick();
            Check(77, 6, 100);
            animator.SetBool("UserEyeTracking", false);
            Tick();
            Check(77, 6, 3);
            animator.SetInteger("GestureLeft", 0);
            animator.SetBool("FaceHub/Paused", false);
            Tick();
            Check(77, 6, 96);
            animator.SetBool("UserFaceTracking", false);
            Tick();
            Check(63, 6, 96);
            animator.SetInteger("GestureRight", 0);
            Tick();
            Check(42, 6, 3);
        }

        [Test]
        public void DisablingFaceHubPreservesLiveSdkMappingsAndAddsNoParameters()
        {
            SetUpTracking();
            _config.enabled = false;
            var fx = Build();
            var descriptor = DescriptorOnBuild;
            Assert.IsTrue(descriptor.enableFaceTracking);
            Assert.AreSame(BuiltBody, descriptor.faceTrackingMeshes.Single());
            Assert.AreEqual("Smile", descriptor.faceTrackingBlendshapesSetList.Single()
                .faceTrackingBlendshapeNames[(int)Key.MouthCornerPullLeft]);
            Assert.IsEmpty(descriptor.faceTrackingParameterBehaviors);
            Assert.IsFalse(fx.parameters.Any(p => p.name.StartsWith("FaceHub/", StringComparison.Ordinal)));
            Assert.AreEqual(25, BuiltBody.GetBlendShapeWeight(0));
        }

        [Test]
        public void AnimatedSetWeightsAreDetectedEvenInAnotherController()
        {
            var set = SetUpTracking();
            var plan = Plan();
            var controller = Temp(new AnimatorController { name = "Other controller" });
            controller.AddLayer("Controls");
            var nested = controller.layers[0].stateMachine.AddStateMachine("Nested");
            var command = nested.AddState("Change set").AddStateMachineBehaviour<
                VRC.SDK3.Avatars.Components.VRCAnimatorFaceTrackingBlendshapesSet>();
            command.blendSets = new List<VRC.SDKBase.VRC_AnimatorFaceTrackingBlendshapesSet.BlendSet>
            {
                new VRC.SDKBase.VRC_AnimatorFaceTrackingBlendshapesSet.BlendSet
                    { blendshapesSetName = set.setName, weight = .25f }
            };
            var context = new CloneContext(VRChatPlatformAnimatorBindings.Instance);
            var controllers = new[] { context.Clone(_original), context.Clone(controller) };
            StringAssert.Contains(set.setName, Assert.Throws<InvalidOperationException>(() =>
                plan.Tracking.Prepare(controllers)).Message);
            Assert.AreEqual("Smile", set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullLeft]);
            Assert.IsEmpty(DescriptorOnSource.faceTrackingParameterBehaviors);
        }

        [Test]
        public void MappingScaleSaturatesAndSimulationMatchesBuiltLayer()
        {
            var set = SetUpTracking();
            _original.AddParameter("FaceHub/FT/MouthCornerPullLeft", AnimatorControllerParameterType.Float);
            set.setWeight = .8f;
            set.faceTrackingBlendshapeMultipliers[(int)Key.MouthCornerPullLeft] = 2f;
            var preview = Plan().Shapes[0];
            var animator = Play(Build());
            string name = Forwarded(Key.MouthCornerPullLeft);
            Assert.AreNotEqual("FaceHub/FT/MouthCornerPullLeft", name);
            animator.SetBool("UserFaceTracking", true);
            foreach (var input in new[] { 0f, .25f, .5f, .75f, 1f })
            {
                animator.SetFloat(name, input);
                for (int i = 0; i < 3; i++) animator.Update(1f / 60);
                float expected = Mathf.Min(80, input * 160);
                Assert.AreEqual(expected, BuiltBody.GetBlendShapeWeight(0), .002f);
                Assert.AreEqual(expected, preview.Evaluate(Gesture.Fist, Gesture.Open, false, true, false, input).Value, .002f);
            }
        }

        [Test]
        public void SharedNameRequiresAllAffectedMeshesAndSharesOneForwarder()
        {
            SetUpTracking();
            var tail = _avatar.transform.Find("Tail").GetComponent<SkinnedMeshRenderer>();
            DescriptorOnSource.faceTrackingMeshes.Add(tail);
            StringAssert.Contains("Tail", Assert.Throws<InvalidOperationException>(() => Plan()).Message);
            var extra = Temp(new AnimationClip());
            StudioData.WriteShape(extra, "Tail", "Smile", 17);
            StudioData.Assign(_config, Gesture.Any, Gesture.Open, extra);
            var animator = Play(Build());
            Assert.AreEqual(1, DescriptorOnBuild.faceTrackingParameterBehaviors.Count);
            animator.SetFloat(Forwarded(Key.MouthCornerPullLeft), .38f);
            animator.SetBool("UserFaceTracking", true);
            for (int i = 0; i < 3; i++) animator.Update(1f / 60);
            Assert.AreEqual(38, BuiltBody.GetBlendShapeWeight(0), .002f);
            var builtTail = _built.transform.Find("Tail").GetComponent<SkinnedMeshRenderer>();
            Assert.AreEqual(38, builtTail.GetBlendShapeWeight(0), .002f);
            animator.SetInteger("GestureRight", 2);
            animator.SetBool("UserFaceTracking", false);
            for (int i = 0; i < 3; i++) animator.Update(1f / 60);
            Assert.AreEqual(17, builtTail.GetBlendShapeWeight(0), .002f);
            Assert.AreEqual(42, BuiltBody.GetBlendShapeWeight(0), .002f);
        }

        [TestCase("viseme")]
        [TestCase("limit")]
        [TestCase("weight")]
        [TestCase("capacity")]
        [TestCase("disabled key")]
        [TestCase("different gains")]
        public void RejectsLossyConversionBeforeTouchingDescriptor(string reason)
        {
            var set = SetUpTracking();
            var behaviors = DescriptorOnSource.faceTrackingParameterBehaviors;
            switch (reason)
            {
                case "viseme": set.visemeBlendshapeNames = new[] { "Smile" }; break;
                case "limit": behaviors.Add(new Behavior { targetMode = Target.LimitBlendshapeMax, targetBlendshapeName = "Smile" }); break;
                case "weight": behaviors.Add(new Behavior { targetMode = Target.ApplyBlendSetWeight, targetBlendSetName = "Main" }); break;
                case "capacity":
                    for (int i = 0; i < 128; i++) behaviors.Add(new Behavior { outputParameterName = "B" + i });
                    break;
                case "disabled key": DescriptorOnSource.useAllTrackingKeys = false; break;
                case "different gains":
                    set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullRight] = "Smile";
                    set.faceTrackingBlendshapeMultipliers[(int)Key.MouthCornerPullRight] = .5f;
                    break;
            }
            int original = behaviors.Count;
            Assert.Throws<InvalidOperationException>(() => Plan());
            Assert.AreEqual(original, behaviors.Count);
            Assert.AreEqual("Smile", set.faceTrackingBlendshapeNames[(int)Key.MouthCornerPullLeft]);
            foreach (var file in _config.clips) StudioData.WriteShape(file, "Body", "Smile", null);
            Assert.IsEmpty(Plan().Tracking.Signals);
        }
    }
}
