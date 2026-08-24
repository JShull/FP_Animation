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
    using FuzzPhyte.Utility.Editor;
    using UnityEngine;

    [CustomEditor(typeof(FuzzPhyte.Utility.Animation.FPIKManager))]
    public class FPIKManagerEditor:Editor
    {
        private SerializedProperty ikActive,useIkbooleanGate;
        private SerializedProperty ikAnimator;
        private SerializedProperty ikScaleWeight, animatorLayer;
        private SerializedProperty hipRelativeForward;
        private SerializedProperty gizmoActive;
        private SerializedProperty headIKMode;

        // Hand IK properties
        private SerializedProperty useHandIK;
        private SerializedProperty useRightHandIK;
        private SerializedProperty rightHandTarget, rightHandHint, rightHandWeightScale, rightHandMechRef;
        private SerializedProperty useLeftHandIK;
        private SerializedProperty leftHandTarget, leftHandHint, leftHandWeightScale, leftHandMechRef;
        private SerializedProperty handIKSpeed, reachProximityMax;
        private SerializedProperty rightArmConstraint, leftArmConstraint;

        // Foot IK properties
        private SerializedProperty useFootIK, footIKSpeed, footReachProximityMax;
        private SerializedProperty useRightFootIK;
        private SerializedProperty rightFootTarget, rightFootHint, rightFootWeightScale, rightFootMechRef;
        private SerializedProperty useLeftFootIK;
        private SerializedProperty leftFootTarget, leftFootHint, leftFootWeightScale, leftFootMechRef;
        private SerializedProperty rightLegConstraint, leftLegConstraint;
        private SerializedProperty footRTOffsetPOS, footRTOffsetROT, footLFTOffsetPOS, footLFTOffsetROT;
        private SerializedProperty showRightFootGizmo, showLeftFootGizmo;

        // Head IK properties
        private SerializedProperty useHeadIK;
        private SerializedProperty headAimConstraint, neckAimConstraint,chestAimConstraint,spineAimConstraint;
        private SerializedProperty maintainOffset, handRTOffsetPOS, handRTOffsetROT, handLFTOffsetPOS,handLFTOffsetROT;
        private SerializedProperty trackingLookAtPosition, relativePivotPos;
        private SerializedProperty maxAngleDropoff, minAngleFullTracking, headIKSpeed;
        private SerializedProperty showLargeConeGizmo, showInteriorConeGizmo;
        private SerializedProperty showRightHandGizmo, showLeftHandGizmo;

        // Body IK Properties
        private SerializedProperty spineWeightMultiplier, chestWeightMultiplier, neckWeightMultiplier, bodyAssistStartAngle, bodyAssistFullAngle;
        
        private void OnEnable()
        {
            // General IK settings
            ikActive = serializedObject.FindProperty("IKActive");
            //useNewIkHeadFunction = serializedObject.FindProperty("UseNewIKHeadFunction");
            //useIkbooleanGate = serializedObject.FindProperty("IKBooleanGate");
            ikAnimator = serializedObject.FindProperty("IKAnimator");
            ikScaleWeight = serializedObject.FindProperty("IKScaleWeight");
            animatorLayer = serializedObject.FindProperty("AnimatorLayer");
            hipRelativeForward = serializedObject.FindProperty("HipRelativeForward");
            gizmoActive = serializedObject.FindProperty("ShowHeadIKGizmo");
            showLargeConeGizmo = serializedObject.FindProperty("ShowHeadLargeConeGizmo");
            showInteriorConeGizmo = serializedObject.FindProperty("ShowInteriorConeGizmo");
            showRightHandGizmo = serializedObject.FindProperty("ShowRightHandGizmo");
            showLeftHandGizmo = serializedObject.FindProperty("ShowLeftHandGizmo");
            headIKMode = serializedObject.FindProperty("IKProvider");
            // Hand IK
            useHandIK = serializedObject.FindProperty("UseHandIK");
            handIKSpeed = serializedObject.FindProperty("HandIKSpeed");
            reachProximityMax = serializedObject.FindProperty("ReachProximityMax");
            rightArmConstraint = serializedObject.FindProperty("RightArmConstraint");
            leftArmConstraint = serializedObject.FindProperty("LeftArmConstraint");
            handRTOffsetPOS = serializedObject.FindProperty("UseRtRigOffsetPos");
            handRTOffsetROT = serializedObject.FindProperty("UseRtRigOffsetRot");
            handLFTOffsetPOS = serializedObject.FindProperty("UseLftRigOffsetPos");
            handLFTOffsetROT = serializedObject.FindProperty("UseLftRigOffsetRot");
            rightHandMechRef = serializedObject.FindProperty("RightHandRef");
            leftHandMechRef = serializedObject.FindProperty("LeftHandRef");
            useRightHandIK = serializedObject.FindProperty("UseRightHandIK");
            rightHandTarget = serializedObject.FindProperty("RightHandTarget");
            rightHandHint = serializedObject.FindProperty("RightHandHint");
            rightHandWeightScale = serializedObject.FindProperty("RightHandWeightScale");

            useLeftHandIK = serializedObject.FindProperty("UseLeftHandIK");
            leftHandTarget = serializedObject.FindProperty("LeftHandTarget");
            leftHandHint = serializedObject.FindProperty("LeftHandHint");
            leftHandWeightScale = serializedObject.FindProperty("LeftHandWeightScale");

            // Foot IK
            useFootIK = serializedObject.FindProperty("UseFootIK");
            footIKSpeed = serializedObject.FindProperty("FootIKSpeed");
            footReachProximityMax = serializedObject.FindProperty("FootReachProximityMax");
            useRightFootIK = serializedObject.FindProperty("UseRightFootIK");
            rightFootTarget = serializedObject.FindProperty("RightFootTarget");
            rightFootMechRef = serializedObject.FindProperty("RightFootRef");
            rightFootHint = serializedObject.FindProperty("RightFootHint");
            rightFootWeightScale = serializedObject.FindProperty("RightFootWeightScale");
            footRTOffsetPOS = serializedObject.FindProperty("UseRtFootRigOffsetPos");
            footRTOffsetROT = serializedObject.FindProperty("UseRtFootRigOffsetRot");
            useLeftFootIK = serializedObject.FindProperty("UseLeftFootIK");
            leftFootTarget = serializedObject.FindProperty("LeftFootTarget");
            leftFootMechRef = serializedObject.FindProperty("LeftFootRef");
            leftFootHint = serializedObject.FindProperty("LeftFootHint");
            leftFootWeightScale = serializedObject.FindProperty("LeftFootWeightScale");
            footLFTOffsetPOS = serializedObject.FindProperty("UseLftFootRigOffsetPos");
            footLFTOffsetROT = serializedObject.FindProperty("UseLftFootRigOffsetRot");
            rightLegConstraint = serializedObject.FindProperty("RightLegConstraint");
            leftLegConstraint = serializedObject.FindProperty("LeftLegConstraint");
            showRightFootGizmo = serializedObject.FindProperty("ShowRightFootGizmo");
            showLeftFootGizmo = serializedObject.FindProperty("ShowLeftFootGizmo");

            // Head IK
            useHeadIK = serializedObject.FindProperty("UseHeadIK");
            headAimConstraint = serializedObject.FindProperty("HeadAimConstraint");
            maintainOffset = serializedObject.FindProperty("MaintainOffset");
            headIKSpeed = serializedObject.FindProperty("HeadIKSpeed");
            trackingLookAtPosition = serializedObject.FindProperty("TrackingLookAtPosition");
            relativePivotPos = serializedObject.FindProperty("RelativePivotPos");
            maxAngleDropoff = serializedObject.FindProperty("MaxAngleDropoff");
            minAngleFullTracking = serializedObject.FindProperty("MinAngleFullTracking");

            // Body IK
            spineWeightMultiplier = serializedObject.FindProperty("SpineWeightMultiplier");
            chestWeightMultiplier = serializedObject.FindProperty("ChestWeightMultiplier");
            neckWeightMultiplier = serializedObject.FindProperty("NeckWeightMultiplier");
            bodyAssistStartAngle = serializedObject.FindProperty("BodyAssistStartAngle");
            bodyAssistFullAngle = serializedObject.FindProperty("BodyAssistFullAngle");
            neckAimConstraint = serializedObject.FindProperty("NeckAimConstraint");
            chestAimConstraint = serializedObject.FindProperty("ChestAimConstraint");
            spineAimConstraint = serializedObject.FindProperty("SpineAimConstraint");
            
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            float inspectorWidth = EditorGUIUtility.currentViewWidth;
            float dynamicSingleLineHeight = 2f + (EditorGUIUtility.singleLineHeight); // Example: extra height for content
            EditorGUILayout.PropertyField(ikActive);
            
            if (ikActive.boolValue)
            {
                //EditorGUILayout.PropertyField(useNewIkHeadFunction);
                //EditorGUILayout.PropertyField(useIkbooleanGate);
                EditorGUILayout.PropertyField(ikAnimator);
                EditorGUILayout.PropertyField(hipRelativeForward);
                EditorGUILayout.PropertyField(headIKMode);
                EditorGUILayout.PropertyField(ikScaleWeight);
                if ((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimatorIK)
                {
                    EditorGUILayout.PropertyField(animatorLayer);
                }
                FP_Utility_Editor.DrawUILine(FP_Utility_Editor.OkayColor);
                // Hand IK
                
                //EditorGUILayout.LabelField("Hand IK Settings", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(useHandIK);
                EditorGUILayout.LabelField("Hand IK Settings", EditorStyles.boldLabel);
                
                if (useHandIK.boolValue)
                {
                    EditorGUILayout.PropertyField(handIKSpeed);
                    EditorGUILayout.PropertyField(reachProximityMax);
                    EditorGUILayout.Space();

                    // Right Hand IK
                    EditorGUILayout.LabelField("RIGHT", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(useRightHandIK);
                    if (useRightHandIK.boolValue)
                    {
                        EditorGUILayout.PropertyField(showRightHandGizmo);
                        EditorGUILayout.PropertyField(rightHandTarget);
                        EditorGUILayout.PropertyField(rightHandHint);
                        EditorGUILayout.PropertyField(rightHandWeightScale);
                        if ((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimationRigging)
                        {
                            EditorGUILayout.PropertyField(rightArmConstraint);
                            EditorGUILayout.PropertyField(handRTOffsetPOS);
                            EditorGUILayout.PropertyField(handRTOffsetROT);
                        }
                        else
                        {
                            EditorGUILayout.PropertyField(rightHandMechRef);
                        }
                    }
                    else
                    {
                        FP_Utility_Editor.DrawUILine(FP_Utility_Editor.WarningColor);
                    }
                    EditorGUILayout.Space();
                    // Left Hand IK
                    EditorGUILayout.LabelField("LEFT", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(useLeftHandIK);
                    if (useLeftHandIK.boolValue)
                    {
                        EditorGUILayout.PropertyField(showLeftHandGizmo);
                        EditorGUILayout.PropertyField(leftHandTarget);
                        EditorGUILayout.PropertyField(leftHandHint);
                        EditorGUILayout.PropertyField(leftHandWeightScale);
                        if((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimationRigging)
                        {
                            EditorGUILayout.PropertyField(leftArmConstraint);
                            EditorGUILayout.PropertyField(handLFTOffsetPOS);
                            EditorGUILayout.PropertyField(handLFTOffsetROT);
                        }
                        else
                        {
                            EditorGUILayout.PropertyField(leftHandMechRef);
                        }
                    }
                    else
                    {
                        FP_Utility_Editor.DrawUILine(FP_Utility_Editor.WarningColor);
                    }
                    FP_Utility_Editor.DrawUILine(FP_Utility_Editor.OkayColor);
                }
                else
                {
                    var rect = EditorGUILayout.BeginHorizontal();
                    Rect responsiveRect = new Rect(rect.x, rect.y - dynamicSingleLineHeight, inspectorWidth, dynamicSingleLineHeight);
                    FP_Utility_Editor.DrawUIBox(responsiveRect, 0, FP_Utility_Editor.WarningColor, 0, -25);
                    EditorGUILayout.EndHorizontal();
                }

                // Foot IK
                EditorGUILayout.Space();
                EditorGUILayout.PropertyField(useFootIK);
                EditorGUILayout.LabelField("Foot IK Settings", EditorStyles.boldLabel);

                if (useFootIK.boolValue)
                {
                    EditorGUILayout.PropertyField(footIKSpeed);
                    if ((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimatorIK)
                    {
                        EditorGUILayout.PropertyField(footReachProximityMax);
                    }
                    EditorGUILayout.Space();

                    EditorGUILayout.LabelField("RIGHT", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(useRightFootIK);
                    if (useRightFootIK.boolValue)
                    {
                        EditorGUILayout.PropertyField(showRightFootGizmo);
                        EditorGUILayout.PropertyField(rightFootTarget);
                        EditorGUILayout.PropertyField(rightFootHint);
                        EditorGUILayout.PropertyField(rightFootWeightScale);
                        if ((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimationRigging)
                        {
                            EditorGUILayout.PropertyField(rightLegConstraint);
                            EditorGUILayout.PropertyField(footRTOffsetPOS);
                            EditorGUILayout.PropertyField(footRTOffsetROT);
                        }
                        else
                        {
                            EditorGUILayout.PropertyField(rightFootMechRef);
                        }
                    }
                    else
                    {
                        FP_Utility_Editor.DrawUILine(FP_Utility_Editor.WarningColor);
                    }

                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField("LEFT", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(useLeftFootIK);
                    if (useLeftFootIK.boolValue)
                    {
                        EditorGUILayout.PropertyField(showLeftFootGizmo);
                        EditorGUILayout.PropertyField(leftFootTarget);
                        EditorGUILayout.PropertyField(leftFootHint);
                        EditorGUILayout.PropertyField(leftFootWeightScale);
                        if ((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimationRigging)
                        {
                            EditorGUILayout.PropertyField(leftLegConstraint);
                            EditorGUILayout.PropertyField(footLFTOffsetPOS);
                            EditorGUILayout.PropertyField(footLFTOffsetROT);
                        }
                        else
                        {
                            EditorGUILayout.PropertyField(leftFootMechRef);
                        }
                    }
                    else
                    {
                        FP_Utility_Editor.DrawUILine(FP_Utility_Editor.WarningColor);
                    }
                    FP_Utility_Editor.DrawUILine(FP_Utility_Editor.OkayColor);
                }
                else
                {
                    var rect = EditorGUILayout.BeginHorizontal();
                    Rect responsiveRect = new Rect(rect.x, rect.y - dynamicSingleLineHeight, inspectorWidth, dynamicSingleLineHeight);
                    FP_Utility_Editor.DrawUIBox(responsiveRect, 0, FP_Utility_Editor.WarningColor, 0, -25);
                    EditorGUILayout.EndHorizontal();
                }

                    // Head IK
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("Head & Body IK Settings", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(useHeadIK);

                if (useHeadIK.boolValue)
                {
                    if((HeadIKProvider)headIKMode.enumValueIndex == HeadIKProvider.AnimationRigging)
                    {
                        EditorGUILayout.PropertyField(maintainOffset);
                        EditorGUILayout.PropertyField(headAimConstraint);
                        EditorGUILayout.PropertyField(neckAimConstraint);
                        EditorGUILayout.PropertyField(neckWeightMultiplier);
                        EditorGUILayout.PropertyField(chestAimConstraint);
                        EditorGUILayout.PropertyField(chestWeightMultiplier);
                        EditorGUILayout.PropertyField(spineAimConstraint);
                        EditorGUILayout.PropertyField(spineWeightMultiplier);

                    }
                    EditorGUILayout.Space();
                    EditorGUILayout.PropertyField(bodyAssistStartAngle);
                    EditorGUILayout.PropertyField(bodyAssistFullAngle);
                    EditorGUILayout.PropertyField(gizmoActive);
                    if (gizmoActive.boolValue)
                    {
                        var rect = EditorGUILayout.BeginHorizontal();
                        Rect responsiveRect = new Rect(rect.x, rect.y - (dynamicSingleLineHeight), inspectorWidth, dynamicSingleLineHeight*2);
                        FP_Utility_Editor.DrawUIBox(responsiveRect, 0, FP_Utility_Editor.OkayColor, 0, -25);
                        EditorGUILayout.PropertyField(showLargeConeGizmo);
                        EditorGUILayout.PropertyField(showInteriorConeGizmo);
                        EditorGUILayout.EndHorizontal();
                    }
                    EditorGUILayout.PropertyField(headIKSpeed);
                    EditorGUILayout.PropertyField(trackingLookAtPosition);
                    EditorGUILayout.Space();

                    if (GUILayout.Button("Sync TrackingLookAtPosition To Body Aim Constraints"))
                    {
                        SyncTrackingTargetToConstraints();
                    }
                    EditorGUILayout.PropertyField(relativePivotPos);
                    EditorGUILayout.PropertyField(maxAngleDropoff);
                    EditorGUILayout.PropertyField(minAngleFullTracking);
                    FP_Utility_Editor.DrawUILine(FP_Utility_Editor.OkayColor);
                }
                else
                {
                    var rect = EditorGUILayout.BeginHorizontal();
                    Rect responsiveRect = new Rect(rect.x, rect.y-dynamicSingleLineHeight, inspectorWidth, dynamicSingleLineHeight);
                    FP_Utility_Editor.DrawUIBox(responsiveRect, 0, FP_Utility_Editor.WarningColor,0,-25);
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                // Define a responsive Rect based on the Inspector width
                // Dynamic Height
                // Example: Calculate height based on content (modify this as needed)
                
                Rect responsiveRect = new Rect(0, 5, inspectorWidth - 3, dynamicSingleLineHeight); // Adjust the width dynamically
                FP_Utility_Editor.DrawUIBox(responsiveRect,0, FP_Utility_Editor.WarningColor);
            }

                serializedObject.ApplyModifiedProperties();
        }
        private void SyncTrackingTargetToConstraints()
        {
            serializedObject.ApplyModifiedProperties();

            FPIKManager manager =
                (FPIKManager)target;

            if (manager == null || manager.TrackingLookAtPosition == null)
            {
                Debug.LogWarning("TrackingLookAtPosition is not assigned.");
                return;
            }

            Transform tracking = manager.TrackingLookAtPosition;

            Undo.RecordObject(manager, "Sync Tracking Target");

            ApplyTrackingToConstraint(manager.HeadAimConstraint, tracking);
            ApplyTrackingToConstraint(manager.NeckAimConstraint, tracking);
            ApplyTrackingToConstraint(manager.ChestAimConstraint, tracking);
            ApplyTrackingToConstraint(manager.SpineAimConstraint, tracking);

            EditorUtility.SetDirty(manager);
        }
        private void ApplyTrackingToConstraint(
    UnityEngine.Animations.Rigging.MultiAimConstraint constraint,
    Transform tracking)
        {
            if (constraint == null)
                return;

            Undo.RecordObject(constraint, "Sync Tracking Target");

            var data = constraint.data;

            var newSources = new UnityEngine.Animations.Rigging.WeightedTransformArray();
            newSources.Add(new UnityEngine.Animations.Rigging.WeightedTransform(tracking, 1f));

            data.sourceObjects = newSources;
            constraint.data = data;

            EditorUtility.SetDirty(constraint);
        }
    }
}
