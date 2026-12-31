using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FaceHub.Editor
{
    internal static partial class I18n
    {
        internal const string BaseLocale = "en-US";
        private const string Preference = "com.vrclearn.facehub.editor.language";
        internal static readonly string[] GestureLabels =
            { "Neutral", "Fist", "Open", "Point", "Victory", "Rock", "Gun", "ThumbsUp" };
        internal static readonly string[] GestureChoices =
            { "Any", "Neutral", "Fist", "Open", "Point", "Victory", "Rock", "Gun", "ThumbsUp" };

        internal sealed class Language
        {
            internal readonly string Code;
            internal readonly string Name;
            internal readonly IReadOnlyDictionary<Msg, string> Text;
            internal readonly CultureInfo Culture;
            internal readonly string[] Tabs, Pauses, Parts, PanelNames;

            internal Language(string code, string name, Dictionary<Msg, string> text)
            {
                Code = code;
                Name = name;
                Culture = CultureInfo.GetCultureInfo(code);
                Text = text;
                string[] Group(params Msg[] keys) => keys.Select(key => text[key]).ToArray();
                Tabs = Group(Msg.Gestures, Msg.Library, Msg.Settings);
                Pauses = Group(Msg.Always, Msg.PauseEyes, Msg.PauseFace, Msg.PauseEither);
                Parts = Group(Msg.AllParts, Msg.Presets, Msg.Eyes, Msg.Brows, Msg.Mouth, Msg.Contour, Msg.Ears, Msg.Other);
                PanelNames = Group(Msg.Used, Msg.Preview, Msg.Shapes);
            }
        }

        internal static readonly Language[] Languages =
        {
            new(BaseLocale, "English (US)", English()),
            new("zh-CN", "简体中文", SimplifiedChinese())
        };

        private static readonly string[] Names = Languages.Select(l => l.Name).ToArray();
        internal static Language Current { get; private set; }
        internal static event Action LanguageChanged;

        static I18n()
        {
            var initial = Application.systemLanguage == SystemLanguage.ChineseSimplified ||
                CultureInfo.CurrentUICulture.Name == "zh-CN" ? "zh-CN" : BaseLocale;
            var saved = EditorPrefs.GetString(Preference, initial);
            Current = Languages.FirstOrDefault(l => l.Code == saved) ?? Languages[0];
        }

        internal static string T(Msg key) => Current.Text[key];
        internal static string T(Msg key, params object[] args) => string.Format(Current.Culture, T(key), args);

        internal static void Select(Language language)
        {
            if (Current == language) return;
            Current = language;
            LanguageChanged?.Invoke();
        }

        internal static void LanguagePicker()
        {
            int index = Array.IndexOf(Languages, Current);
            int next = EditorGUILayout.Popup(index, Names, EditorStyles.toolbarPopup, GUILayout.Width(105));
            if (next == index) return;
            Select(Languages[next]);
            EditorPrefs.SetString(Preference, Current.Code);
            GUIUtility.ExitGUI();
        }
    }
}
