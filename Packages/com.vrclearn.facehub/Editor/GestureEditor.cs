using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaceHub.Editor
{
    internal sealed partial class FaceHubWindow
    {
        private UnityEditorInternal.ReorderableList _order;
        private AnimationClip _dragClip;
        private Vector2 _slots;
        private static string NameOf(Gesture value) => Choices[(int)value + 1];

        private void Assign(Gesture left, Gesture right, AnimationClip pose)
        {
            Change(T(Msg.Assign), c => StudioData.Assign(c, left, right, pose));
            _slotL = left;
            _slotR = right;
            if (pose != null) _selectedClip = pose;
            _order = null;
        }

        private void Gestures()
        {
            GUILayout.Space(6);
            int mode = GUILayout.Toolbar(_mode, new[] { T(Msg.SingleHand), T(Msg.Matrix), T(Msg.Rules) }, GUILayout.Width(315), GUILayout.Height(23));
            if (mode != _mode)
            {
                _mode = mode;
                _slots = Vector2.zero;
                if (_mode == 1)
                {
                    if (_slotL == Gesture.Any) _slotL = Gesture.Neutral;
                    if (_slotR == Gesture.Any) _slotR = Gesture.Neutral;
                }
                if (_mode == 0 && (_slotL == Gesture.Any) == (_slotR == Gesture.Any))
                {
                    _slotL = Gesture.Any;
                    if (_slotR == Gesture.Any) _slotR = Gesture.Victory;
                }
                if (_mode == 2)
                {
                    _left = _slotL == Gesture.Any ? Gesture.Neutral : _slotL;
                    _right = _slotR == Gesture.Any ? Gesture.Neutral : _slotR;
                }
                Navigate();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                float sidebar = position.width * .31f;
                float width = position.width - sidebar - 18;
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(width)))
                {
                    if (_mode == 2) RuleList();
                    else Slots(width);
                }
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(sidebar)))
                {
                    if (_mode == 2) Simulate();
                    else SlotInspector();
                }
            }
            if (_mode == 2 || Expressions.Count == 0) return;
            using var shelf = new EditorGUILayout.ScrollViewScope(_strip, GUILayout.Height(109));
            _strip = shelf.scrollPosition;
            using var line = new EditorGUILayout.HorizontalScope();
            GUILayout.Label(T(Msg.Assign), EditorStyles.boldLabel, GUILayout.Width(75));
            foreach (var pose in Expressions)
            {
                var rect = GUILayoutUtility.GetRect(92, 82, GUILayout.Width(92), GUILayout.Height(82));
                var e = Event.current;
                if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition)) _dragClip = pose;
                if (e.type == EventType.MouseDrag && _dragClip == pose)
                {
                    DragAndDrop.PrepareStartDrag();
                    DragAndDrop.objectReferences = new UnityEngine.Object[] { pose };
                    DragAndDrop.StartDrag(pose.name);
                    _dragClip = null;
                    GUIUtility.hotControl = 0;
                    e.Use();
                }
                if (e.type == EventType.MouseUp) _dragClip = null;
                if (GUI.Button(new Rect(rect.x, rect.y, 92, 64), new GUIContent(Image(pose), T(Msg.AssignNamed, pose.name))))
                {
                    Assign(_slotL, _slotR, pose);
                    Navigate();
                }
                GUI.Label(new Rect(rect.x, rect.y + 64, 92, 18), pose.name, EditorStyles.centeredGreyMiniLabel);
            }
        }

        private void Slots(float width)
        {
            bool matrix = _mode == 1;
            GUILayout.Space(5);
            GUILayout.Label(matrix ? T(Msg.MatrixHint) :
                T(Msg.GestureHint), EditorStyles.wordWrappedLabel);
            GUILayout.Space(5);
            using var scroll = new EditorGUILayout.ScrollViewScope(_slots);
            _slots = scroll.scrollPosition;
            if (matrix)
            {
                float cell = Mathf.Min((width - 112) / 8, Mathf.Max(46, (position.height - 265) / 8));
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(T(Msg.Axis), GUILayout.Width(70));
                    foreach (var label in Labels) GUILayout.Label(label, EditorStyles.centeredGreyMiniLabel, GUILayout.Width(cell));
                }
                for (int l = 0; l < 8; l++)
                {
                    using var row = new EditorGUILayout.HorizontalScope();
                    GUILayout.Label(Labels[l], GUILayout.Width(70), GUILayout.Height(cell));
                    for (int r = 0; r < 8; r++) Slot((Gesture)l, (Gesture)r, cell, cell);
                }
            }
            else
            {
                float tile = (width - 44) / 4;
                float height = Mathf.Clamp((position.height - 358) / 4, 52, 126);
                for (int hand = 0; hand < 2; hand++)
                {
                    GUILayout.Label(hand == 0 ? T(Msg.LeftHand) : T(Msg.RightHand), EditorStyles.boldLabel);
                    for (int row = 0; row < 2; row++)
                    {
                        using var line = new EditorGUILayout.HorizontalScope();
                        for (int col = 0; col < 4; col++)
                        {
                            var g = (Gesture)(row * 4 + col);
                            using var group = new EditorGUILayout.VerticalScope(GUILayout.Width(tile));
                            Slot(hand == 0 ? g : Gesture.Any, hand == 1 ? g : Gesture.Any, tile, height);
                            GUILayout.Label(NameOf(g), EditorStyles.centeredGreyMiniLabel, GUILayout.Width(tile));
                        }
                    }
                }
            }
        }

        private void Slot(Gesture l, Gesture r, float width, float height)
        {
            var exact = StudioData.Exact(_config, l, r);
            var rule = _mode == 1 ? StudioData.Winner(_config, l, r) : exact;
            var pose = rule?.clip;
            bool selected = _slotL == l && _slotR == r;
            string label = pose == null ? "+" : exact == rule ? "" : "↳";
            var rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            var e = Event.current;
            if (rect.Contains(e.mousePosition))
            {
                if ((e.type == EventType.DragUpdated || e.type == EventType.DragPerform) &&
                    DragAndDrop.objectReferences.FirstOrDefault() is AnimationClip dropped && IsFile(dropped))
                {
                    DragAndDrop.visualMode = DragAndDropVisualMode.Link;
                    if (e.type == EventType.DragPerform)
                    {
                        DragAndDrop.AcceptDrag();
                        Assign(l, r, dropped);
                    }
                    e.Use();
                }
                if (pose != null && e.type == EventType.MouseDown && e.button == 0 && e.clickCount == 2)
                {
                    _slotL = l;
                    _slotR = r;
                    Edit(pose);
                }
            }
            var content = new GUIContent(label, pose == null ? null : Image(pose), $"{NameOf(l)} / {NameOf(r)} · {pose?.name ?? T(Msg.Unassigned)}");
            if (GUI.Toggle(rect, selected, content, GUI.skin.button) != selected)
            {
                _slotL = l;
                _slotR = r;
                if (pose == null) Create(bind: true);
                Navigate();
            }
        }

        private void SlotInspector()
        {
            var exact = StudioData.Exact(_config, _slotL, _slotR);
            var applied = _mode == 1 ? StudioData.Winner(_config, _slotL, _slotR) : exact;
            var pose = applied?.clip;
            GUILayout.Space(4);
            string heading = _mode == 1 ? T(Msg.Pair, NameOf(_slotL), NameOf(_slotR)) :
                _slotL == Gesture.Any ? T(Msg.RightCaption, NameOf(_slotR)) : T(Msg.LeftCaption, NameOf(_slotL));
            GUILayout.Label(heading, EditorStyles.boldLabel);
            Viewer(pose);
            if (applied != exact)
                EditorGUILayout.HelpBox(exact == null ? T(Msg.Inherited) : T(Msg.Overridden), MessageType.Info);
            if (exact == null && GUILayout.Button(T(Msg.CreateForGesture), GUILayout.Height(28))) Create(bind: true);
            if (Expressions.Count == 0) return;
            if (applied != exact) GUILayout.Label(T(Msg.PreviewNamed, pose?.name ?? T(Msg.Rest)));
            var assigned = exact?.clip;
            var pick = PickExpression(assigned, T(Msg.SelectExpression));
            if (pick != assigned) { Assign(_slotL, _slotR, pick); Navigate(); }
            if (pose != null)
            {
                using var row = new EditorGUILayout.HorizontalScope();
                if (GUILayout.Button(T(Msg.EditExpression))) Edit(pose);
                if (exact != null && GUILayout.Button(T(Msg.ClearAssignment))) { Assign(_slotL, _slotR, null); Navigate(); }
            }
            if (_mode != 0) return;
            if (assigned != null)
                if (GUILayout.Button(T(Msg.MirrorAssignment)))
                {
                    Assign(_slotR, _slotL, assigned);
                    Navigate();
                }
            if (!Rules.Any(r => r.left != Gesture.Any && r.right == Gesture.Any) ||
                !Rules.Any(r => r.right != Gesture.Any && r.left == Gesture.Any)) return;
            GUILayout.Space(8);
            GUILayout.Label(T(Msg.BothActive), EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                using var disabled = new EditorGUI.DisabledScope(Rules.Count == 0);
                if (GUILayout.Button(T(Msg.LeftFirst))) Priority(true);
                if (GUILayout.Button(T(Msg.RightFirst))) Priority(false);
            }
            GUILayout.Label(T(Msg.PairPriority), EditorStyles.wordWrappedMiniLabel);
        }

        private void Priority(bool left)
        {
            Change(T(Msg.OrderGestures), c => c.bindings = c.bindings.OrderBy(r =>
                r.left != Gesture.Any && r.right != Gesture.Any ? 0 :
                (left ? r.left : r.right) != Gesture.Any ? 1 :
                (left ? r.right : r.left) != Gesture.Any ? 2 : 3).ToList());
            _order = null;
            Navigate();
        }

        private void RuleList()
        {
            GUILayout.Label(T(Msg.OrderHint), EditorStyles.wordWrappedMiniLabel);
            if (Expressions.Count == 0)
            {
                if (GUILayout.Button(T(Msg.AddExpression))) Create();
                GUILayout.FlexibleSpace();
                return;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(T(Msg.LeftShort), GUILayout.Width(20));
                _slotL = Pick(_slotL);
                GUILayout.Label(T(Msg.RightShort), GUILayout.Width(20));
                _slotR = Pick(_slotR);
                _selectedClip = PickExpression(Selected, T(Msg.ChooseExpression));
                bool used = StudioData.Exact(_config, _slotL, _slotR) != null;
                using var disabled = new EditorGUI.DisabledScope(Selected == null);
                if (GUILayout.Button(used ? T(Msg.ReplaceRule) : T(Msg.AddRule), GUILayout.Width(90)))
                {
                    Assign(_slotL, _slotR, Selected);
                    _left = _slotL == Gesture.Any ? Gesture.Neutral : _slotL;
                    _right = _slotR == Gesture.Any ? Gesture.Neutral : _slotR;
                    Navigate();
                }
            }
            if (_order == null || _order.count != Rules.Count || !Rules.SequenceEqual(_order.list.Cast<BindingRule>()))
            {
                _order = new UnityEditorInternal.ReorderableList(Rules.ToList(), typeof(BindingRule), true, true, false, false)
                {
                    elementHeight = 54,
                    drawHeaderCallback = rect => EditorGUI.LabelField(rect, T(Msg.RuleHeader)),
                    drawElementCallback = RuleRow,
                    onReorderCallback = list =>
                    {
                        Change(T(Msg.Reorder), c => c.bindings = list.list.Cast<BindingRule>().ToList());
                        Repaint();
                    }
                };
            }
            using var scroll = new EditorGUILayout.ScrollViewScope(_rules);
            _rules = scroll.scrollPosition;
            _order.DoLayoutList();
        }

        private void RuleRow(Rect rect, int i, bool active, bool focused)
        {
            var item = Rules[i];
            var pose = item.clip;
            float x = rect.x, y = rect.y + 17;
            float unit = (rect.width - 126) / 3;
            GUI.Label(new Rect(x, y, 24, 20), (i + 1).ToString());
            x += 25;
            var left = (Gesture)(EditorGUI.Popup(new Rect(x, y, unit, 20), (int)item.left + 1, Choices) - 1);
            x += unit + 4;
            var right = (Gesture)(EditorGUI.Popup(new Rect(x, y, unit, 20), (int)item.right + 1, Choices) - 1);
            x += unit + 4;
            if (pose != null) GUI.Label(new Rect(x, rect.y, 50, 50), new GUIContent(Image(pose), pose.name));
            x += 52;
            int index = EditorGUI.Popup(new Rect(x, y, unit, 20), Expressions.IndexOf(pose), Expressions.Select(p => p.name).ToArray());
            if (GUI.Button(new Rect(rect.xMax - 33, y, 31, 20), "−", EditorStyles.miniButton))
            {
                Assign(item.left, item.right, null);
                Navigate();
            }
            if (index < 0 || (left == item.left && right == item.right && index == Expressions.IndexOf(pose))) return;
            if (Rules.Any(other => other != item && other.left == left && other.right == right))
            {
                ShowNotification(new GUIContent(T(Msg.DuplicateRule)));
                return;
            }
            Change(T(Msg.EditRule), c =>
            {
                item.left = left;
                item.right = right;
                item.clip = Expressions[index];
            });
        }

        private void Simulate()
        {
            GUILayout.Label(T(Msg.TestGesture), EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(T(Msg.LeftShort), GUILayout.Width(18));
                _left = Pick(_left, false);
                GUILayout.Label(T(Msg.RightShort), GUILayout.Width(18));
                _right = Pick(_right, false);
            }
            var rule = StudioData.Winner(_config, _left, _right);
            var pose = rule?.clip;
            var plan = Plan();
            _view.Draw(() =>
            {
                _view.RestoreWeights();
                if (plan == null) return;
                foreach (var s in plan.Shapes)
                    _view.Set(s, s.Evaluate(_left, _right, _eyes, _face, _paused, _strength / 100) ?? s.Neutral);
            });
            GUILayout.Label(rule == null ? T(Msg.NoMatch) :
                T(Msg.RuleMatch, Rules.IndexOf(rule) + 1, pose?.name), EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _eyes = GUILayout.Toggle(_eyes, T(Msg.EyesInput));
                _face = GUILayout.Toggle(_face, T(Msg.FaceInput));
                _paused = GUILayout.Toggle(_paused, T(Msg.PauseGestures));
            }
            if (_eyes || _face) _strength = EditorGUILayout.Slider(_strength, 0, 100);
            using (new EditorGUI.DisabledScope(pose == null))
                if (GUILayout.Button(T(Msg.EditExpression))) Edit(pose);
        }

        private AvatarPlan Plan()
        {
            if (!_config) return null;
            try { return new AvatarPlan(_config, go => AnimationUtility.CalculateTransformPath(go.transform, _config.transform)); }
            catch (InvalidOperationException ex)
            {
                EditorGUILayout.HelpBox(ex.Message, MessageType.Error);
                return null;
            }
        }
    }
}
