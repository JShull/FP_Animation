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

    [CustomEditor(typeof(FPSplineFollower))]
    [CanEditMultipleObjects]
    public class FPSplineFollowerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            SerializedProperty property = serializedObject.GetIterator();
            bool enterChildren = true;
            bool drawVehicleFields = false;
            bool drawTwoWheelFields = true;

            while (property.NextVisible(enterChildren))
            {
                enterChildren = false;

                if (property.propertyPath == "m_Script")
                {
                    using (new EditorGUI.DisabledScope(true))
                    {
                        EditorGUILayout.PropertyField(property, true);
                    }

                    continue;
                }

                if (!drawTwoWheelFields && IsTwoWheelOnlyProperty(property.name))
                {
                    continue;
                }

                EditorGUILayout.PropertyField(property, true);

                if (property.name == nameof(FPSplineFollower.VehicleMode))
                {
                    drawVehicleFields = property.hasMultipleDifferentValues || property.boolValue;
                    if (!drawVehicleFields)
                    {
                        break;
                    }
                }
                else if (property.name == nameof(FPSplineFollower.VehicleWheelLayout))
                {
                    drawTwoWheelFields = property.hasMultipleDifferentValues ||
                                         property.enumValueIndex == (int)FPSplineVehicleWheelLayout.TwoWheel;
                }
            }

            serializedObject.ApplyModifiedProperties();
        }

        private static bool IsTwoWheelOnlyProperty(string propertyName)
        {
            return propertyName == nameof(FPSplineFollower.TwoWheelFrontSteerRoot) ||
                   propertyName == nameof(FPSplineFollower.TwoWheelFrontSteerAxis) ||
                   propertyName == nameof(FPSplineFollower.TwoWheelFrontSteerMultiplier) ||
                   propertyName == nameof(FPSplineFollower.TwoWheelLeanRoot) ||
                   propertyName == nameof(FPSplineFollower.UseTwoWheelLean) ||
                   propertyName == nameof(FPSplineFollower.TwoWheelLeanAxis) ||
                   propertyName == nameof(FPSplineFollower.TwoWheelLeanMultiplier) ||
                   propertyName == nameof(FPSplineFollower.MaxTwoWheelLeanAngle);
        }
    }
}
