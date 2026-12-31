using System;
using System.Reflection;
using UnityEditor;

namespace FaceHub.Editor
{
    [InitializeOnLoad]
    internal static class FaceHubMenu
    {
        private static readonly (Msg title, Action open)[] Entries =
        {
            (Msg.Manager, FaceHubWindow.Open),
            (Msg.Editor, () => PoseWorkbench.FromSelection(false)),
            (Msg.Sculptor, () => PoseWorkbench.FromSelection(true))
        };

        // Unity 2022.3 exposes dynamic menu registration only through internal editor methods.
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly Action<string, string, bool, int, Action, Func<bool>> Add =
            Bind<Action<string, string, bool, int, Action, Func<bool>>>(typeof(Menu), "AddMenuItem");
        private static readonly Action<string> Remove = Bind<Action<string>>(typeof(Menu), "RemoveMenuItem");
        private static readonly Func<string, bool> Exists = Bind<Func<string, bool>>(typeof(Menu), "MenuItemExists");
        private static readonly Action Refresh = Bind<Action>(typeof(EditorUtility), "Internal_UpdateAllMenus");
        private static readonly string[] Registered = new string[Entries.Length];
        private static bool _updating;

        private static T Bind<T>(Type type, string method) where T : Delegate
        {
            var info = type.GetMethod(method, Static) ?? throw new MissingMethodException(type.FullName, method);
            return (T)info.CreateDelegate(typeof(T));
        }

        static FaceHubMenu()
        {
            I18n.LanguageChanged += Schedule;
            Bind<Action<Action>>(typeof(Menu), "add_menuChanged")(Schedule);
            AssemblyReloadEvents.beforeAssemblyReload += Unregister;
            Schedule();
        }

        private static void Schedule()
        {
            if (_updating) return;
            // Leave the current IMGUI event / Unity menu rebuild before changing native items.
            EditorApplication.delayCall -= Sync;
            EditorApplication.delayCall += Sync;
        }

        private static void Sync()
        {
            _updating = true;
            try
            {
                bool changed = false;
                for (int i = 0; i < Entries.Length; i++)
                {
                    string path = "FaceHub/" + I18n.T(Entries[i].title);
                    var previous = Registered[i];
                    if (previous == path && Exists(path)) continue;
                    if (previous != null && Exists(previous)) Remove(previous);
                    Add(path, "", false, i + 1, Entries[i].open, null);
                    Registered[i] = path;
                    changed = true;
                }
                if (changed) Refresh();
            }
            finally { _updating = false; }
        }

        private static void Unregister()
        {
            I18n.LanguageChanged -= Schedule;
            Bind<Action<Action>>(typeof(Menu), "remove_menuChanged")(Schedule);
            EditorApplication.delayCall -= Sync;
            foreach (var path in Registered)
                if (path != null && Exists(path)) Remove(path);
        }
    }
}
