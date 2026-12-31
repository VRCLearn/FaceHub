using System;
using System.Linq;
using FaceHub.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VRC.SDK3.Avatars.Components;

namespace FaceHub.Tests
{
    public sealed partial class AvatarTests
    {
        [Test]
        public void PickingAChildSelectsItsOwnAvatarWithoutEditingEitherRoot()
        {
            var first = _avatar.GetComponent<VRCAvatarDescriptor>();
            var other = Temp(new GameObject("Other avatar"));
            var second = other.AddComponent<VRCAvatarDescriptor>();
            Assert.AreSame(first, FaceHubWindow.Choose(new[] { first }, null, null));
            Assert.IsNull(FaceHubWindow.Choose(new[] { first, second }, null, null));
            Assert.AreSame(first, FaceHubWindow.Choose(new[] { first, second }, _body.gameObject, second));
            Assert.AreSame(second, FaceHubWindow.Choose(new[] { first, second }, other, first));
            Assert.IsNull(other.GetComponent<FaceHubController>());
            Assert.IsEmpty(new AvatarSource(second).Meshes);
        }

        [Test]
        public void EnablingDoesNotDuplicateAComponentAndCanBeUndone()
        {
            var go = Temp(new GameObject("Config"));
            var avatar = go.AddComponent<VRCAvatarDescriptor>();
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            var added = FaceHubWindow.EnableOn(avatar);
            Assert.AreSame(added, FaceHubWindow.EnableOn(avatar));
            Assert.IsEmpty(added.clips);
            Assert.AreEqual(1, go.GetComponents<FaceHubController>().Length);
            Undo.RevertAllDownToGroup(group);
            Assert.IsFalse(go.GetComponent<FaceHubController>());
        }

        [Test]
        public void CatalogMatchesInitialsWithoutAController()
        {
            _avatar.GetComponent<VRCAvatarDescriptor>().customizeAnimationLayers = false;
            var source = new AvatarSource(_avatar.GetComponent<VRCAvatarDescriptor>());
            Assert.Contains(_body, source.Meshes);
            Assert.IsTrue(PoseWorkbench.MatchesName("eye_brink_1_R", "ebr"));
            Assert.IsTrue(PoseWorkbench.MatchesName("eye_brink_1_R", "ey b r"));
            Assert.IsFalse(PoseWorkbench.MatchesName("eye_brink_1_L", "ebr"));
        }

        [Test]
        public void EditingFirstFramePreservesLaterKeysAndOtherCurves()
        {
            var clip = Temp(new AnimationClip());
            clip.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 0, 1, 90));
            clip.SetCurve("Tail", typeof(SkinnedMeshRenderer), "blendShape.Hat", AnimationCurve.Constant(0, 1, 30));
            StudioData.WriteShape(clip, "Body", "Smile", 55);
            var sample = StudioData.ReadClip(_avatar.transform, clip);
            Assert.AreEqual(55, StudioData.Find(sample, _body, "Smile").value);
            Assert.AreEqual(30, StudioData.Find(sample, _avatar.transform.Find("Tail").GetComponent<SkinnedMeshRenderer>(), "Hat").value);
            Assert.AreEqual(90, AnimationUtility.GetEditorCurve(clip, AnimationUtility.GetCurveBindings(clip).Single(b => b.path == "Body")).Evaluate(1));
        }

        [Test]
        public void ChangingRightPoseKeepsSculptAndLeftPose()
        {
            var c = _config.clips[1];
            StudioData.WriteShape(c, "Body", "Smile", 0);
            Assert.AreEqual(2, StudioData.ReadClip(_avatar.transform, c).weights.Count);
            var shape = Plan().Shapes[0];
            Assert.AreEqual(42, shape.Neutral);
            Assert.AreEqual(0, shape.Evaluate(Gesture.Neutral, Gesture.Fist, false, false, false));
            StudioData.WriteShape(c, "Body", "Smile", 50);
            shape = Plan().Shapes[0];
            Assert.AreEqual(50, shape.Evaluate(Gesture.Neutral, Gesture.Fist, false, false, false));
            Assert.AreEqual(0, shape.Evaluate(Gesture.Victory, Gesture.Fist, false, false, false));
            Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator LongCatalogStartsCollapsedAndOpensOnClick()
        {
            var mesh = _body.sharedMesh;
            for (int i = 0; i < 25; i++)
                mesh.AddBlendShapeFrame("Eye_" + i, 100, new[] { Vector3.zero, Vector3.right, Vector3.up }, null, null);
            var window = ScriptableObject.CreateInstance<PoseWorkbench>();
            window.Target(_avatar.GetComponent<VRCAvatarDescriptor>(), true);
            var fields = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            int Rows() => ((System.Collections.ICollection)typeof(PoseWorkbench).GetField("_rows", fields).GetValue(window)).Count;
            try
            {
                Selection.activeGameObject = _avatar;
                window.ShowUtility();
                yield return null;
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                int groups = Rows();
                Assert.That(groups, Is.InRange(1, 7));
                var point = window.ListArea.position + new Vector2(45, 12);
                foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                    window.SendEvent(new Event { type = type, button = 0, mousePosition = point });
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                Assert.GreaterOrEqual(Rows(), groups + 25);
                Assert.AreEqual(2, StudioData.Profile(_config).weights.Count);
            }
            finally { window.Close(); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator FirstSliderDragEditsOnlyTheComponentAndUndoes()
        {
            UnityEngine.Object.DestroyImmediate(_config);
            var descriptor = _avatar.GetComponent<VRCAvatarDescriptor>();
            var window = ScriptableObject.CreateInstance<PoseWorkbench>();
            window.Target(_avatar.GetComponent<VRCAvatarDescriptor>(), true);
            try
            {
                window.position = new Rect(50, 50, 1000, 680);
                window.ShowUtility();
                Selection.activeGameObject = descriptor.gameObject;
                window.Repaint();
                yield return null;
                yield return null;
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                window.SendEvent(new Event { type = EventType.Repaint });
                var area = window.ListArea;
                Assert.That(area.width / window.position.width, Is.InRange(.20f, .28f), window.position.ToString());
                void Send(EventType type, Vector2 point)
                {
                    window.SendEvent(new Event { type = type, button = 0, mousePosition = point });
                }
                var first = area.position + new Vector2(60, 10);
                Send(EventType.MouseDown, first);
                Send(EventType.MouseUp, first);
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                var slider = window.FirstSlider;
                Assert.Greater(slider.width, 50);
                Send(EventType.MouseDown, slider.center);
                Send(EventType.MouseDrag, slider.center + Vector2.right * slider.width * .3f);
                Send(EventType.MouseUp, slider.center + Vector2.right * slider.width * .3f);
                yield return null;
                var config = descriptor.GetComponent<FaceHubController>();
                Assert.IsTrue(config, area.ToString());
                Assert.AreEqual(1, config.profiles.Count);
                Assert.AreEqual(1, StudioData.Profile(config).weights.Count);
                Assert.Greater(StudioData.Profile(config).weights[0].value, 60, slider.ToString());
                Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
                Undo.RevertAllDownToGroup(group);
                Assert.IsFalse(descriptor.GetComponent<FaceHubController>());
            }
            finally { window.Close(); }
        }

        [Test]
        public void BrowsingDistinguishesBrowsFromEyesAndKeepsUnknownNames()
        {
            Assert.AreEqual(3, PoseWorkbench.Part("Eyebrows"));
            Assert.AreEqual(2, PoseWorkbench.Part("UpperLid"));
            Assert.AreEqual(5, PoseWorkbench.Part("Face_Contour"));
            Assert.AreEqual(7, PoseWorkbench.Part("Unknown"));
        }

        [Test]
        public void ReorderingChangesTheWholeGestureAndClearingExposesTheNextMatch()
        {
            StudioData.Assign(_config, Gesture.Victory, Gesture.Fist, null);
            var left = _config.clips[0];
            var right = _config.clips[1];
            Assert.AreEqual(left, StudioData.Winner(_config, Gesture.Victory, Gesture.Fist).clip);
            var blink = Plan().Shapes.Single(s => s.Source.shape == "Blink");
            Assert.AreEqual(3, blink.Evaluate(Gesture.Victory, Gesture.Fist, false, false, false));
            _config.bindings.Reverse();
            Assert.AreEqual(right, StudioData.Winner(_config, Gesture.Victory, Gesture.Fist).clip);
            var animator = Play(Build());
            animator.SetInteger("GestureLeft", 4);
            animator.SetInteger("GestureRight", 1);
            for (int i = 0; i < 6; i++) animator.Update(1f / 60);
            Assert.AreEqual(63, BuiltBody.GetBlendShapeWeight(0), .01f);
            Assert.AreEqual(6, BuiltBody.GetBlendShapeWeight(1), .01f);
            Assert.AreEqual(96, BuiltBody.GetBlendShapeWeight(2), .01f);
        }

        [Test]
        public void UnassignedExpressionsAndInactiveProfilesDoNotOwnAnything()
        {
            _config.bindings.Clear();
            _config.policies.Clear();
            _config.activeProfile = "";
            Assert.AreEqual(0, Plan().Shapes.Count);
        }

        [Test]
        public void SharedPoseAndProfilesAreResolvedWithoutBakingIntoSource()
        {
            var pose = _config.clips[1];
            StudioData.Assign(_config, Gesture.Open, Gesture.Open, pose);
            StudioData.WriteShape(pose, "Body", "Smile", 67);
            var profile = StudioData.Copy(StudioData.Profile(_config), "Round");
            StudioData.Set(profile, _body, "Smile", 50);
            _config.profiles.Add(profile);
            _config.activeProfile = profile.id;
            var s = Plan().Shapes[0];
            Assert.AreEqual(67, s.Evaluate(Gesture.Open, Gesture.Open, false, false, false));
            Assert.AreEqual(67, s.Evaluate(Gesture.Neutral, Gesture.Fist, false, false, false));
            Assert.AreEqual(42, _config.profiles[0].weights[0].value);
            Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
            StudioData.Assign(_config, Gesture.Open, Gesture.Open, null);
            Assert.AreEqual(50, Plan().Shapes[0].Evaluate(Gesture.Open, Gesture.Open, false, false, false));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator AllWorkspacesRenderWithARealPreview()
        {
            var window = ScriptableObject.CreateInstance<FaceHubWindow>();
            try
            {
                window.position = new Rect(50, 50, 1120, 720);
                Selection.activeGameObject = _avatar;
                window.ShowUtility();
                yield return null;
                yield return null;
                void Set(string key, object value) => typeof(FaceHubWindow).GetField(key,
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(window, value);
                for (int i = 0; i < 5; i++)
                {
                    Set("_tab", new[] { 0, 0, 0, 1, 2 }[i]);
                    Set("_mode", i % 3);
                    window.Repaint();
                    yield return null;
                    window.SendEvent(new Event { type = EventType.Repaint });
                }
                Assert.AreEqual(25, _body.GetBlendShapeWeight(0));
            }
            finally { window.Close(); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator WorkbenchAddsAtFullValueAndMaintainsGestureContext()
        {
            var window = ScriptableObject.CreateInstance<PoseWorkbench>();
            try
            {
                var pose = _config.clips[0];
                SaveFixture(pose);
                window.Target(_avatar.GetComponent<VRCAvatarDescriptor>(), false, pose, Gesture.Victory, Gesture.Any);
                window.ShowUtility();
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                StringAssert.Contains(I18n.T(Msg.LeftCaption, I18n.GestureLabels[(int)Gesture.Victory]), window.BindingCaption());
                var point = window.ListArea.position + new Vector2(55, 12 + 3 * 25);
                foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                    window.SendEvent(new Event { type = type, button = 0, mousePosition = point });
                yield return null;
                Assert.AreEqual(100, StudioData.Find(StudioData.ReadClip(_avatar.transform, pose), _body, "Hat").value);
                Assert.AreEqual(0, _body.GetBlendShapeWeight(3));
                for (int i = 0; i < 3; i++) window.TogglePane(i);
                yield return null;
                Assert.AreEqual(3, Resources.FindObjectsOfTypeAll<WorkbenchPane>().Length);
                foreach (var pane in Resources.FindObjectsOfTypeAll<WorkbenchPane>())
                    pane.SendEvent(new Event { type = EventType.Repaint });
                for (int i = 0; i < 3; i++) window.TogglePane(i);
                yield return null;
                Assert.IsEmpty(Resources.FindObjectsOfTypeAll<WorkbenchPane>());
                window.SwitchFile(null);
                window.SendEvent(new Event { type = EventType.Repaint });
                Assert.AreEqual(I18n.T(Msg.ChooseClip), window.BindingCaption());
            }
            finally { window.Close(); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator SwitchingExpressionsEditsOnlyTheSelectedPoseAndKeepsBindings()
        {
            var window = ScriptableObject.CreateInstance<PoseWorkbench>();
            try
            {
                var first = _config.clips[0];
                var second = new AnimationClip { name = "Second" };
                SaveFixture(second);
                var bindings = _config.bindings.Select(r => r.clip).ToArray();
                window.Target(_avatar.GetComponent<VRCAvatarDescriptor>(), false);
                window.ShowUtility();
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                Assert.Greater(window.FileArea.width, 100);
                DragAndDrop.PrepareStartDrag();
                DragAndDrop.objectReferences = new UnityEngine.Object[] { second };
                foreach (var type in new[] { EventType.DragUpdated, EventType.DragPerform })
                    window.SendEvent(new Event { type = type, mousePosition = window.FileArea.center });
                DragAndDrop.PrepareStartDrag();
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                Assert.AreEqual(I18n.T(Msg.NotAssigned), window.BindingCaption());
                var point = window.ListArea.position + new Vector2(55, 12 + 3 * 25);
                foreach (var type in new[] { EventType.MouseDown, EventType.MouseUp })
                    window.SendEvent(new Event { type = type, button = 0, mousePosition = point });
                yield return null;
                Assert.AreEqual(100, StudioData.Find(StudioData.ReadClip(_avatar.transform, second), _body, "Hat").value);
                Assert.IsFalse(_config.clips.Contains(second));
                Assert.IsTrue(EditorUtility.IsDirty(second));
                AssetDatabase.SaveAssetIfDirty(second);
                Assert.IsFalse(EditorUtility.IsDirty(second));
                Undo.PerformUndo();
                Assert.IsNull(StudioData.Find(StudioData.ReadClip(_avatar.transform, second), _body, "Hat"));
                Undo.PerformRedo();
                Assert.AreEqual(100, StudioData.Find(StudioData.ReadClip(_avatar.transform, second), _body, "Hat").value);
                Assert.IsNull(StudioData.Find(StudioData.ReadClip(_avatar.transform, first), _body, "Hat"));
                window.SwitchFile(first);
                StringAssert.Contains(I18n.T(Msg.LeftCaption, I18n.GestureLabels[(int)Gesture.Victory]), window.BindingCaption());
                CollectionAssert.AreEqual(bindings, _config.bindings.Select(r => r.clip));
            }
            finally { window.Close(); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator ScrubbingAndEditingPersistsOnlyTheSelectedFrame()
        {
            var clip = new AnimationClip { frameRate = 30 };
            clip.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 10, 1, 70));
            SaveFixture(clip);
            var window = ScriptableObject.CreateInstance<PoseWorkbench>();
            try
            {
                window.Target(_avatar.GetComponent<VRCAvatarDescriptor>(), false, clip);
                window.ShowUtility();
                yield return null;
                window.SendEvent(new Event { type = EventType.Repaint });
                void Drag(Rect area, float fraction)
                {
                    foreach (var type in new[] { EventType.MouseDown, EventType.MouseDrag, EventType.MouseUp })
                        window.SendEvent(new Event { type = type, button = 0, mousePosition = type == EventType.MouseDown
                            ? area.center : area.center + Vector2.right * area.width * fraction });
                }
                Drag(window.TimelineArea, 0);
                yield return null;
                Assert.AreEqual(.5f, window.CurrentTime, .001f);
                window.SendEvent(new Event { type = EventType.Repaint });
                Drag(window.FirstSlider, .3f);
                yield return null;
                AssetDatabase.SaveAssetIfDirty(clip);
                var path = AssetDatabase.GetAssetPath(clip);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var curve = Curve(AssetDatabase.LoadAssetAtPath<AnimationClip>(path), "Body", "Smile");
                Assert.AreEqual(3, curve.length);
                Assert.AreEqual(10, curve.Evaluate(0));
                Assert.Greater(curve.Evaluate(.5f), 60);
                Assert.AreEqual(70, curve.Evaluate(1));
            }
            finally { window.Close(); }
        }

        [Test]
        public void NewCurveStartsAtSculptAndSupportsDeletingOneKey()
        {
            var clip = Temp(new AnimationClip());
            StudioData.WriteShape(clip, "Body", "Smile", 96, 1, 42);
            StudioData.WriteShape(clip, "Body", "Smile", 0, .5f);
            Assert.AreEqual(0, Curve(clip, "Body", "Smile").Evaluate(.5f));
            StudioData.WriteShape(clip, "Body", "Smile", null, .5f, removeKey: true);
            var curve = Curve(clip, "Body", "Smile");
            Assert.AreEqual(2, curve.length);
            Assert.AreEqual(42, curve.Evaluate(0));
            Assert.AreEqual(96, curve.Evaluate(1));
        }

        [Test]
        public void GesturesPlayFullCurvesAndKeepLoopLengthAcrossLayers()
        {
            var clip = _config.clips[0];
            clip.frameRate = 30;
            clip.SetCurve("Body", typeof(SkinnedMeshRenderer), "blendShape.Smile", AnimationCurve.Linear(0, 0, 1, 100));
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            var fx = Build();
            var files = fx.animationClips.Where(c => c.name.Contains("Victory / Any")).ToArray();
            Assert.IsNotEmpty(files);
            foreach (var file in files)
            {
                Assert.AreEqual(1, file.length, .001, file.name);
                Assert.IsTrue(file.isLooping, file.name);
                Assert.AreEqual(30, file.frameRate);
            }
            var animator = Play(fx);
            animator.SetInteger("GestureLeft", 4);
            animator.Update(0);
            animator.Update(.25f);
            float first = BuiltBody.GetBlendShapeWeight(0);
            animator.Update(.5f);
            Assert.AreEqual(first + 50, BuiltBody.GetBlendShapeWeight(0), .2f);
            animator.Update(.5f);
            Assert.AreEqual(first, BuiltBody.GetBlendShapeWeight(0), .2f);
        }

        [Test]
        public void NewExpressionsAndCopiesSuggestUnusedAnimationNames()
        {
            var source = new AnimationClip { name = "Test" };
            SaveFixture(source);
            var time = new DateTime(2026, 1, 2, 23, 59, 59);
            foreach (var original in new AnimationClip[] { null, source })
            {
                string prefix = _fixtureFolder + (original ? "/" + I18n.T(Msg.CopyName, "Test") + "_" : "/NewExpression_");
                for (int i = 0; i < 3; i++)
                {
                    string next = AvatarWorkspace.SuggestedClipPath(_fixtureFolder, original, time);
                    Assert.AreEqual(prefix + "2026-01-02T23-59-59" + (i == 0 ? "" : "_" + i) + ".anim", next);
                    Assert.IsFalse(System.IO.File.Exists(next), next);
                    AssetDatabase.CreateAsset(new AnimationClip(), next);
                }
                Assert.AreEqual(prefix + "2026-01-03T00-00-00.anim",
                    AvatarWorkspace.SuggestedClipPath(_fixtureFolder, original, time.AddSeconds(1)));
            }
            string leftFirst = AvatarWorkspace.SuggestedClipPath(_fixtureFolder, null, time, Gesture.Victory, Gesture.Any);
            Assert.AreEqual(_fixtureFolder + "/Left_Victory_2026-01-02T23-59-59.anim", leftFirst);
            AssetDatabase.CreateAsset(new AnimationClip(), leftFirst);
            Assert.AreEqual(_fixtureFolder + "/Left_Victory_2026-01-02T23-59-59_1.anim",
                AvatarWorkspace.SuggestedClipPath(_fixtureFolder, null, time, Gesture.Victory, Gesture.Any));
            Assert.AreEqual(_fixtureFolder + "/Right_ThumbsUp_2026-01-02T23-59-59.anim",
                AvatarWorkspace.SuggestedClipPath(_fixtureFolder, null, time, Gesture.Any, Gesture.ThumbsUp));
            Assert.AreEqual(_fixtureFolder + "/Victory_Fist_2026-01-02T23-59-59.anim",
                AvatarWorkspace.SuggestedClipPath(_fixtureFolder, null, time, Gesture.Victory, Gesture.Fist));
            Assert.AreEqual(_fixtureFolder + "/" + I18n.T(Msg.CopyName, "Test") + "_2026-01-03T00-00-00.anim",
                AvatarWorkspace.SuggestedClipPath(_fixtureFolder, source, time.AddSeconds(1), Gesture.Victory, Gesture.Fist));
            Assert.AreEqual("Assets/FaceHub", AvatarWorkspace.DefaultFolder);
            Assert.AreEqual("Assets/FaceHub/MAYO", AvatarWorkspace.DefaultFolderFor("MAYO"));
            Assert.AreEqual("Assets/FaceHub/My_Avatar_1", AvatarWorkspace.DefaultFolderFor(" My:Avatar/1. "));
            Assert.AreEqual("Assets/FaceHub", AvatarWorkspace.DefaultFolderFor(null));
            Assert.AreEqual("Assets/FaceHub", AvatarWorkspace.DefaultFolderFor("   "));
            Assert.AreEqual("Assets/FaceHub", AvatarWorkspace.DefaultFolderFor("..."));
            Assert.AreEqual("Assets/FaceHub/CON_", AvatarWorkspace.DefaultFolderFor("CON"));
        }

        private void SaveFixture(AnimationClip clip)
        {
            _fixtureFolder = AssetDatabase.GUIDToAssetPath(AssetDatabase.CreateFolder("Assets", "FaceHubClip" + Guid.NewGuid().ToString("N")));
            AssetDatabase.CreateAsset(clip, _fixtureFolder + "/Test.anim");
        }

        [Test]
        public void LocaleCatalogsAreCompleteAndUseTheSameFormatArguments()
        {
            CollectionAssert.AreEqual(new[] { "en-US", "zh-CN" }, I18n.Languages.Select(l => l.Code));
            CollectionAssert.AreEqual(
                new[] { "Neutral", "Fist", "Open", "Point", "Victory", "Rock", "Gun", "ThumbsUp" },
                I18n.GestureLabels);
            CollectionAssert.AreEqual(
                new[] { "Any", "Neutral", "Fist", "Open", "Point", "Victory", "Rock", "Gun", "ThumbsUp" },
                I18n.GestureChoices);
            for (int i = 0; i < I18n.GestureChoices.Length; i++)
                Assert.AreEqual(((Gesture)(i - 1)).ToString(), I18n.GestureChoices[i]);
            var baseline = I18n.Languages.Single(l => l.Code == I18n.BaseLocale);
            foreach (var language in I18n.Languages)
            {
                CollectionAssert.AreEquivalent(Enum.GetValues(typeof(Msg)), language.Text.Keys);
                foreach (var pair in language.Text)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(pair.Value), pair.Key.ToString());
                    string[] Arguments(string format) => System.Text.RegularExpressions.Regex.Matches(format, @"\{\d+[^}]*\}")
                        .Cast<System.Text.RegularExpressions.Match>().Select(match => match.Value).ToArray();
                    CollectionAssert.AreEquivalent(Arguments(baseline.Text[pair.Key]), Arguments(pair.Value), pair.Key.ToString());
                    Assert.DoesNotThrow(() => string.Format(language.Culture, pair.Value, 1, 2, 3), pair.Key.ToString());
                }
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator SwitchingLanguagesUpdatesOpenWindowsWithoutChangingAvatarData()
        {
            var original = I18n.Current;
            var before = EditorJsonUtility.ToJson(_config);
            var workbench = ScriptableObject.CreateInstance<PoseWorkbench>();
            var manager = ScriptableObject.CreateInstance<FaceHubWindow>();
            try
            {
                Selection.activeGameObject = _avatar;
                manager.ShowUtility();
                workbench.Target(_avatar.GetComponent<VRCAvatarDescriptor>(), false, _config.clips[0], Gesture.Victory);
                workbench.ShowUtility();
                workbench.TogglePane(1);
                yield return null;
                foreach (var language in I18n.Languages)
                {
                    I18n.Select(language);
                    yield return null;
                    manager.SendEvent(new Event { type = EventType.Repaint });
                    workbench.SendEvent(new Event { type = EventType.Repaint });
                    bool english = language.Code == "en-US";
                    Assert.AreEqual(english ? "Expression Editor" : "表情制作台", workbench.titleContent.text);
                    Assert.AreEqual(english ? "Preview" : "模型预览", Resources.FindObjectsOfTypeAll<WorkbenchPane>().Single().titleContent.text);
                    StringAssert.Contains(english ? "Left · Victory" : "左手 · Victory", workbench.BindingCaption());
                    Assert.AreEqual(english ? "New Expression" : "新建表情", I18n.T(Msg.NewExpression));
                    Assert.AreEqual("Assets/NewExpression_2026-01-02T23-59-59.anim",
                        AvatarWorkspace.SuggestedClipPath("Assets", null, new DateTime(2026, 1, 2, 23, 59, 59)));
                    Assert.AreEqual(english ? "Eyes" : "眼睛", language.Parts[2]);
                    Assert.AreEqual(before, EditorJsonUtility.ToJson(_config));
                }
            }
            finally
            {
                I18n.Select(original);
                workbench.Close();
                manager.Close();
            }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator LocalizedMenuSwitchesAndOpensEachWindow()
        {
            Assert.IsEmpty(Resources.FindObjectsOfTypeAll<AvatarWorkspace>(), "Run in a clean editor.");
            var original = I18n.Current;
            var english = new[] { "Expression Manager", "Expression Editor", "Face Sculptor" };
            var chinese = new[] { "表情管理", "表情制作台", "捏脸制作台" };
            var exists = (Func<string, bool>)typeof(Menu).GetMethod("MenuItemExists",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .CreateDelegate(typeof(Func<string, bool>));
            try
            {
                Selection.activeGameObject = _avatar;
                foreach (var language in new[] { I18n.Languages[0], I18n.Languages[1], I18n.Languages[0] })
                {
                    I18n.Select(language);
                    bool refreshed = false;
                    EditorApplication.delayCall += () => refreshed = true;
                    double deadline = EditorApplication.timeSinceStartup + 5;
                    while (!refreshed && EditorApplication.timeSinceStartup < deadline) yield return null;
                    Assert.IsTrue(refreshed, "Unity did not process the delayed menu update.");
                    bool en = language.Code == "en-US";
                    var actual = string.Join(", ", english.Concat(chinese).Where(t => exists("FaceHub/" + t)));
                    foreach (var title in en ? chinese : english)
                        Assert.IsFalse(exists("FaceHub/" + title), language.Code + " menu: " + actual);
                    var titles = en ? english : chinese;
                    for (int i = 0; i < titles.Length; i++)
                    {
                        var path = "FaceHub/" + titles[i];
                        Assert.IsTrue(exists(path), path + " menu: " + actual);
                        Assert.IsTrue(EditorApplication.ExecuteMenuItem(path), path);
                        yield return null;
                        if (i == 0) Assert.IsTrue(EditorWindow.HasOpenInstances<FaceHubWindow>());
                        else Assert.AreEqual(titles[i], Resources.FindObjectsOfTypeAll<PoseWorkbench>().Single().titleContent.text);
                    }
                }
            }
            finally
            {
                I18n.Select(original);
                foreach (var window in Resources.FindObjectsOfTypeAll<AvatarWorkspace>()) window.Close();
            }
        }
    }
}
