using System;
using System.Collections.Generic;
using UnityEngine;
using VRC.SDKBase;

namespace FaceHub
{
    [AddComponentMenu("FaceHub/FaceHub Controller")]
    [DisallowMultipleComponent]
    public sealed class FaceHubController : MonoBehaviour, IEditorOnly
    {
        public List<AnimationClip> clips = new();
        public List<FacePose> profiles = new();
        public string activeProfile;
        public List<BindingRule> bindings = new();
        public List<ChannelPolicy> policies = new();
        public bool clearEyeCommands;
        public bool clearMouthCommands;
    }

    public enum Gesture { Any = -1, Neutral, Fist, Open, Point, Victory, Rock, Gun, ThumbsUp }
    public enum PauseWhen { Never, Eyes, Face, Either }

    [Serializable]
    public sealed class FacePose
    {
        public string id = Guid.NewGuid().ToString("N");
        public string name;
        public List<PoseWeight> weights = new();
    }

    [Serializable]
    public sealed class PoseWeight
    {
        public SkinnedMeshRenderer renderer;
        public string shape;
        public float value;
    }

    [Serializable]
    public sealed class ChannelPolicy
    {
        public SkinnedMeshRenderer renderer;
        public string shape;
        public PauseWhen pauseWhen;
    }

    [Serializable]
    public sealed class BindingRule
    {
        public Gesture left = Gesture.Any;
        public Gesture right = Gesture.Any;
        public AnimationClip clip;

        public bool Matches(Gesture l, Gesture r) =>
            (left == Gesture.Any || left == l) && (right == Gesture.Any || right == r);
    }
}
