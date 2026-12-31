using static FaceHub.Editor.I18n;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaceHub.Editor
{
    internal sealed class WorkbenchPane : EditorWindow
    {
        [SerializeField] private PoseWorkbench _owner;
        [SerializeField] private int _index;

        internal void Attach(PoseWorkbench owner, int index, string title)
        {
            _owner = owner;
            _index = index;
            titleContent = new GUIContent(title);
            minSize = new Vector2(270, 200);
            Show();
        }

        private void OnEnable() => wantsMouseMove = wantsMouseEnterLeaveWindow = true;

        private void OnGUI()
        {
            if (_owner) _owner.DrawDetached(_index);
            else GUILayout.Label(T(Msg.Reopen));
        }

        private void OnDestroy()
        {
            if (_owner) _owner.Repaint();
        }
    }
}
