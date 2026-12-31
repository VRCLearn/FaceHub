using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaceHub.Editor
{
    internal sealed partial class PoseWorkbench
    {
        private float _time;
        private double _started;
        private bool _playing;
        private Dictionary<(SkinnedMeshRenderer mesh, string shape), AnimationCurve> _curves;
        private float[] _keyTimes = Array.Empty<float>();
        internal Rect TimelineArea { get; private set; }
        internal float CurrentTime => _time;

        private void LoadTimeline()
        {
            _frame = null;
            _curves = null;
            _keyTimes = Array.Empty<float>();
            if (!_clip || !_avatar || _profile) return;
            _curves = StudioData.Curves(_avatar.transform, _clip);
            _keyTimes = _curves.Values.SelectMany(c => c.keys.Select(k => k.time)).Distinct().OrderBy(t => t).ToArray();
            _frame = new FacePose { name = _clip.name };
            foreach (var pair in _curves)
                StudioData.Set(_frame, pair.Key.mesh, pair.Key.shape, pair.Value.Evaluate(_time));
        }

        internal void Seek(float time)
        {
            _playing = false;
            SampleTime(Mathf.Max(0, time));
        }

        private void SampleTime(float time)
        {
            _time = time;
            _hover = -1;
            if (_frame != null)
                foreach (var w in _frame.weights) w.value = _curves[(w.renderer, w.shape)].Evaluate(time);
            RefreshPanels();
        }

        private void Update()
        {
            if (!_playing) return;
            if (!_clip || !_avatar || _clip.length <= 0 || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                _playing = false;
                return;
            }
            float elapsed = (float)(EditorApplication.timeSinceStartup - _started);
            if (elapsed >= _clip.length && !_clip.isLooping) Seek(_clip.length);
            else SampleTime(Mathf.Floor((elapsed % _clip.length) * _clip.frameRate) / _clip.frameRate);
        }

        private void Timeline()
        {
            float rate = _clip.frameRate;
            int frame = Mathf.RoundToInt(_time * rate);
            int end = Mathf.CeilToInt(_clip.length * rate);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_clip.length <= 0))
                    if (GUILayout.Button(_playing ? T(Msg.Pause) : T(Msg.Play), GUILayout.Width(55)))
                    {
                        _playing = !_playing;
                        if (_playing)
                        {
                            if (_time >= _clip.length) SampleTime(0);
                            _started = EditorApplication.timeSinceStartup - _time;
                        }
                    }
                using (new EditorGUI.DisabledScope(!Writable()))
                {
                    bool loop = GUILayout.Toggle(_clip.isLooping, T(Msg.Loop), GUILayout.Width(60));
                    if (loop != _clip.isLooping)
                    {
                        Undo.RegisterCompleteObjectUndo(_clip, T(Msg.ToggleLoop));
                        var settings = AnimationUtility.GetAnimationClipSettings(_clip);
                        settings.loopTime = loop;
                        AnimationUtility.SetAnimationClipSettings(_clip, settings);
                        EditorUtility.SetDirty(_clip);
                    }
                }
                if (GUILayout.Button(T(Msg.Previous), GUILayout.Width(56))) Seek((frame - 1) / rate);
                if (GUILayout.Button(T(Msg.Next), GUILayout.Width(56))) Seek((frame + 1) / rate);
                GUILayout.Label(T(Msg.Frame), GUILayout.Width(46));
                int next = EditorGUILayout.DelayedIntField(frame, GUILayout.Width(58));
                if (next != frame) Seek(next / rate);
                GUILayout.Label(T(Msg.Timing, end, _time, rate), GUILayout.Width(180));
                GUILayout.FlexibleSpace();
                if (_keyTimes.Length > 0)
                {
                    int index = Array.FindIndex(_keyTimes, t => Mathf.Abs(t - _time) < .00001f);
                    GUILayout.Label(T(Msg.Keyframes), GUILayout.Width(46));
                    int selected = EditorGUILayout.Popup(index, _keyTimes.Select(t => T(Msg.FrameNumber, t * rate)).ToArray(), GUILayout.Width(102));
                    if (selected >= 0 && selected != index) Seek(_keyTimes[selected]);
                }
            }
            float span = Mathf.Max(1, _clip.length, _time);
            EditorGUI.BeginChangeCheck();
            float time = GUILayout.HorizontalSlider(_time, 0, span);
            if (Event.current.type == EventType.Repaint) TimelineArea = GUILayoutUtility.GetLastRect();
            if (EditorGUI.EndChangeCheck()) Seek(Mathf.Round(time * rate) / rate);
        }
    }
}
