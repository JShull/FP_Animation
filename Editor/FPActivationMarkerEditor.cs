// Copyright (c) 2026 John B. Shull
// FuzzPhyte LLC is a company associated with John B. Shull
// This file is part of FP_Animation package.
//
// Public license: GNU GPLv3-or-later.
// Commercial/proprietary use requires a separate license from John B. Shull.
//
// See LICENSE.md COMMERCIAL-LICENSE.md, and NOTICE.md.

namespace FuzzPhyte.Utility.Animation.Editor
{
    using UnityEditor;
    using UnityEngine;

    [CustomEditor(typeof(FuzzPhyte.Utility.Animation.Timeline.FPActivationMarker))]
    public class FPActivationMarkerEditor:UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            EditorGUILayout.PropertyField(serializedObject.FindProperty("Command"));

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Targeting", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("UseTrackBindingTarget"));

            var useBinding = serializedObject.FindProperty("UseTrackBindingTarget").boolValue;
            if (!useBinding)
            {
                EditorGUILayout.PropertyField(serializedObject.FindProperty("OverrideTarget"));
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Track binding targeting is best handled per-track. For per-marker routing, disable this and set OverrideTarget.",
                    MessageType.Info
                );
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Behavior", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("Sticky"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("ApplyDuringEvaluate"));

            serializedObject.ApplyModifiedProperties();
        }
    }
}
