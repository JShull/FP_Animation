namespace FuzzPhyte.Utility.Animation
{
    using UnityEngine;
    using UnityEngine.Animations.Rigging;

    public enum HeadIKProvider { NA=0,AnimatorIK=1, AnimationRigging=2 }

    public class FPIKManager : MonoBehaviour
    {
        [Header("General IK Setting")]
        public HeadIKProvider IKProvider = HeadIKProvider.AnimatorIK;
        public bool MaintainOffset = true;

        [Range(-1f, 1f)]
        public float IKScaleWeight = 1;
        public bool IKActive = false;
        public Animator IKAnimator;
        [Tooltip("Fixed Hip forward position for lateral information")]
        public Transform HipRelativeForward;
        
        //right
        [Header("Hand IK Parameters")]
        public bool UseHandIK = false;
        public bool UseHeadIK = false;
        [Range(30, 100)]
        public float HandIKSpeed = 50;
        public float ReachProximityMax = 1.5f;
        public bool UseRightHandIK = false;
        [Tooltip("Right hand target?")]
        public Transform RightHandTarget;
        [Tooltip("Right Hand Reference for visual debugging")]
        public Transform RightHandRef;
        public Transform RightHandHint;
        [Range(0,1)]
        public float RightHandWeightScale;
        public bool UseRtRigOffsetPos = false;
        public bool UseRtRigOffsetRot = false;

        //left
        public bool UseLeftHandIK = false;
        [Tooltip("Left hand target?")]
        public Transform LeftHandTarget;
        [Tooltip("Left Hand Reference for visual debugging")]
        public Transform LeftHandRef;
        public Transform LeftHandHint;
        [Range(0, 1)]
        public float LeftHandWeightScale;
        public bool UseLftRigOffsetPos = false;
        public bool UseLftRigOffsetRot = false;

        [Header("Foot IK Parameters")]
        public bool UseFootIK = false;
        [Range(1, 100)]
        public float FootIKSpeed = 50;
        public float FootReachProximityMax = 1.5f;

        // right
        public bool UseRightFootIK = false;
        [Tooltip("Right foot target")]
        public Transform RightFootTarget;
        [Tooltip("Right foot reference for visual debugging when using Animator IK")]
        public Transform RightFootRef;
        [Tooltip("Right knee hint")]
        public Transform RightFootHint;
        [Range(0, 1)]
        public float RightFootWeightScale = 1f;
        public bool UseRtFootRigOffsetPos = false;
        public bool UseRtFootRigOffsetRot = false;

        // left
        public bool UseLeftFootIK = false;
        [Tooltip("Left foot target")]
        public Transform LeftFootTarget;
        [Tooltip("Left foot reference for visual debugging when using Animator IK")]
        public Transform LeftFootRef;
        [Tooltip("Left knee hint")]
        public Transform LeftFootHint;
        [Range(0, 1)]
        public float LeftFootWeightScale = 1f;
        public bool UseLftFootRigOffsetPos = false;
        public bool UseLftFootRigOffsetRot = false;

        //head
        [Header("Head IK Parameters")]
        [Tooltip("The item to look at")]
        public Transform TrackingLookAtPosition;
        [Tooltip("Fixed position relative rotation")]
        public Transform RelativePivotPos;

        [Tooltip("Angle diff between the relativePivot and the Tracking Look at")]
        public float MaxAngleDropoff = 60;
        [Tooltip("Min angle where head tracking is at full strength")]
        public float MinAngleFullTracking = 20f;
        
        [Tooltip("Speed of rotation blending")]
        [Range(1,100)]
        public float HeadIKSpeed = 50;
        [Tooltip("Layer of the Animator we want")]
        public int AnimatorLayer = 1;
        // Quaternion initialLocalBoneRotation;
        protected float legacyDistanceToTarget;
        protected float legacyHypotenuse;
        [Tooltip("Max Distance before character stops looking")]
        public float ConeHeight = 5f;
        [SerializeField]
        protected float legacyMeasuredWeight;

        // rig based
        public MultiAimConstraint HeadAimConstraint;
        // rig based
        public MultiAimConstraint NeckAimConstraint;
        public MultiAimConstraint ChestAimConstraint;
        public MultiAimConstraint SpineAimConstraint;
        //
        [Header("Body Distributions")]
        [Range(0f, 1f)] public float SpineWeightMultiplier = 0.35f;
        [Range(0f, 1f)] public float ChestWeightMultiplier = 0.6f;
        [Range(0f, 1f)] public float NeckWeightMultiplier = 0.8f;
        public float BodyAssistStartAngle = 15f;
        public float BodyAssistFullAngle = 60f;
        //
        public TwoBoneIKConstraint RightArmConstraint;
        public TwoBoneIKConstraint LeftArmConstraint;
        public TwoBoneIKConstraint RightLegConstraint;
        public TwoBoneIKConstraint LeftLegConstraint;
        #region Gizmo Parameters
        public bool ShowHeadIKGizmo = true;
        public bool ShowRightHandGizmo = true;
        public bool ShowLeftHandGizmo = true;
        public bool ShowRightFootGizmo = true;
        public bool ShowLeftFootGizmo = true;
        public bool ShowHeadLargeConeGizmo = true;
        public bool ShowInteriorConeGizmo = true;
        private Mesh coneMesh;
        private Mesh interiorConeMesh;
        public Color ConeColor = new Color(1f, 0.5f, 0f, 0.3f); // Orange semi-transparent
        public Color InteriorConeColor = new Color(1f, 1f, .2f,0.3f);
        public Color RightHandTargetColor = new Color(1f, 0f, 0f, .25f);
        public Color LeftHandTargetColor;
        public Color RightFootTargetColor = new Color(0.2f, 0.8f, 1f, 0.5f);
        public Color LeftFootTargetColor = new Color(0.2f, 1f, 0.5f, 0.5f);
        public Color HeadTargetColor = Color.aliceBlue;
        public int ConeSegments = 16;
        [Header("Body Aim Gizmo Colors")]
        public Color SpineColor = new Color(0.2f, 0.6f, 1f, 0.8f);
        public Color ChestColor = new Color(0.4f, 1f, 0.6f, 0.8f);
        public Color NeckColor = new Color(1f, 0.8f, 0.2f, 0.8f);
        public Color HeadColor = new Color(1f, 0.2f, 0.2f, 0.9f);

        public float AimRayLength = 0.5f;
        #endregion

        protected float _lastConeHeight, _lastMaxAngleDropoff, _lastMinAngleFullTracking, _headWeightSmoothed, _handWeightSmoothed;
        protected int _lastConeSegments;
        protected Vector3 leftHandPos;
        protected Vector3 rightHandPos;
        protected Vector3 leftFootPos;
        protected Vector3 rightFootPos;
        protected float _leftFootWeightSmoothed;
        protected float _rightFootWeightSmoothed;
        [SerializeField] private float RootTurnSpeedDeg = 180f;
        //[SerializeField] private float RootTurnOnAngle = 75f;   // turn ON when beyond this
        //[SerializeField] private float RootTurnOffAngle = 55f;  // turn OFF when below this
        [SerializeField] private float _bodyAssistSmoothed;
        [SerializeField] private float HeadEngageAngle = 70f;
        [SerializeField] private float HeadDisengageAngle = 85f;
        //[SerializeField] private float HeadMaxYaw = 85f;
        [SerializeField] private float RootTurnStartYaw = 65f;
        private bool _headActive;
        #region Unity Functions
        protected virtual void Start()
        {
            if (!IKActive)
            {
                return;
            }
            if(IKProvider == HeadIKProvider.AnimationRigging)
            {
                //all rigging related start up
                //hands setup
                if (UseHandIK)
                {
                    EnsureHandSetupRigging();
                }
                if (UseFootIK)
                {
                    EnsureFootSetupRigging();
                }
                //head setup
                if (UseHeadIK)
                {
                    EnsureDistributedHeadRigging();
                }
                //debugging?
                if (UseHandIK && UseLeftHandIK && ShowLeftHandGizmo && IsValidLimbSetup(LeftArmConstraint, LeftHandTarget))
                {
                    DebugLimbReach(LeftArmConstraint.data.root, LeftArmConstraint.data.mid, LeftArmConstraint.data.tip, LeftHandTarget);
                }
                if (UseHandIK && UseRightHandIK && ShowRightHandGizmo && IsValidLimbSetup(RightArmConstraint, RightHandTarget))
                {
                    DebugLimbReach(RightArmConstraint.data.root, RightArmConstraint.data.mid, RightArmConstraint.data.tip, RightHandTarget);
                }
                if (UseFootIK && UseLeftFootIK && ShowLeftFootGizmo && IsValidLimbSetup(LeftLegConstraint, LeftFootTarget))
                {
                    DebugLimbReach(LeftLegConstraint.data.root, LeftLegConstraint.data.mid, LeftLegConstraint.data.tip, LeftFootTarget);
                }
                if (UseFootIK && UseRightFootIK && ShowRightFootGizmo && IsValidLimbSetup(RightLegConstraint, RightFootTarget))
                {
                    DebugLimbReach(RightLegConstraint.data.root, RightLegConstraint.data.mid, RightLegConstraint.data.tip, RightFootTarget);
                }
            }
        }
        protected virtual void OnValidate()
        {
            // Detect changes in key parameters
            if (ConeHeight != _lastConeHeight || MaxAngleDropoff != _lastMaxAngleDropoff || ConeSegments != _lastConeSegments || MinAngleFullTracking!=_lastMinAngleFullTracking )
            {
                RegenerateConeMesh();
            }
        }
        
        protected virtual void Reset()
        {
            // If no animator is assigned, grab it from the same GameObject.
            if (IKAnimator == null)
            {
                IKAnimator = GetComponent<Animator>();
            }
            if(IKAnimator == null)
            {
                Debug.LogError($"Missing the animator! please make sure to assign the animator");
                IKActive = false;
            }
        }
        protected virtual void LateUpdate()
        {
            if (!IKActive || IKProvider != HeadIKProvider.AnimationRigging)
            {
                ClearLimbConstraintWeights(RightArmConstraint);
                ClearLimbConstraintWeights(LeftArmConstraint);
                ClearLimbConstraintWeights(RightLegConstraint);
                ClearLimbConstraintWeights(LeftLegConstraint);
                return;
            }
            if (UseHeadIK && HeadAimConstraint != null)
            {
                //float absYaw; fuck bounds
                //bool valid = IsTargetWithinHeadBounds(out absYaw);
                float desiredWeight = 0f;
                desiredWeight = NewComputeHeadWeight(useAnimatorIK: false, externalGate: 1f);
                
                float alpha = 1f - Mathf.Exp(-HeadIKSpeed * Time.deltaTime);
                //_headWeightSmoothed = Mathf.Lerp(_headWeightSmoothed, desiredWeight, alpha);
                if (desiredWeight < 0.01f)
                {
                    _headWeightSmoothed = 0f;
                }
                else
                {
                    _headWeightSmoothed = Mathf.Lerp(_headWeightSmoothed, desiredWeight, alpha);
                }
                ApplyDistributedHeadIK(_headWeightSmoothed);
                
            }
            if(UseHandIK && UseRightHandIK && IsValidLimbSetup(RightArmConstraint, RightHandTarget))
            {
                rightHandPos = RightArmConstraint.data.tip.position;
                UpdateArmIK(RightArmConstraint, RightHandTarget,RightHandHint,RightHandWeightScale,true);
            }
            else
            {
                ClearLimbConstraintWeights(RightArmConstraint);
            }
            if(UseHandIK && UseLeftHandIK && IsValidLimbSetup(LeftArmConstraint, LeftHandTarget))
            {
                leftHandPos = LeftArmConstraint.data.tip.position;
                UpdateArmIK(LeftArmConstraint, LeftHandTarget,LeftHandHint,LeftHandWeightScale,false);
            }
            else
            {
                ClearLimbConstraintWeights(LeftArmConstraint);
            }
            if (UseFootIK && UseRightFootIK && IsValidLimbSetup(RightLegConstraint, RightFootTarget))
            {
                rightFootPos = RightLegConstraint.data.tip.position;
                UpdateLegIK(RightLegConstraint, RightFootTarget, RightFootHint, RightFootWeightScale, true);
            }
            else
            {
                ClearLimbConstraintWeights(RightLegConstraint);
            }
            if (UseFootIK && UseLeftFootIK && IsValidLimbSetup(LeftLegConstraint, LeftFootTarget))
            {
                leftFootPos = LeftLegConstraint.data.tip.position;
                UpdateLegIK(LeftLegConstraint, LeftFootTarget, LeftFootHint, LeftFootWeightScale, false);
            }
            else
            {
                ClearLimbConstraintWeights(LeftLegConstraint);
            }
        }

        protected virtual void OnAnimatorIK(int layerIndex)
        {
            if (!IKActive || IKAnimator == null || IKProvider != HeadIKProvider.AnimatorIK)
                return;

            if (layerIndex != AnimatorLayer) return;
            if (UseHeadIK && TrackingLookAtPosition != null && RelativePivotPos != null)
            {
                ApplyHeadIKLook(layerIndex);
            }
            if (UseHandIK)
            {
                if (UseRightHandIK && RightHandTarget!=null)
                {
                    rightHandPos = IKAnimator.GetIKPosition(AvatarIKGoal.RightHand);
                    CheckHandIK(layerIndex, AvatarIKGoal.RightHand, RightHandTarget, RightHandHint, RightHandWeightScale);
                   
                }
                if(UseLeftHandIK && LeftHandTarget != null)
                {
                    leftHandPos = IKAnimator.GetIKPosition(AvatarIKGoal.LeftHand);
                    CheckHandIK(layerIndex, AvatarIKGoal.LeftHand, LeftHandTarget, LeftHandHint, LeftHandWeightScale);
                }
            }
            if (UseFootIK)
            {
                if (UseRightFootIK && RightFootTarget != null)
                {
                    rightFootPos = IKAnimator.GetIKPosition(AvatarIKGoal.RightFoot);
                    CheckFootIK(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, RightFootTarget, RightFootHint, RightFootWeightScale);
                }
                else
                {
                    ClearAnimatorLimbWeights(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee);
                }
                if (UseLeftFootIK && LeftFootTarget != null)
                {
                    leftFootPos = IKAnimator.GetIKPosition(AvatarIKGoal.LeftFoot);
                    CheckFootIK(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, LeftFootTarget, LeftFootHint, LeftFootWeightScale);
                }
                else
                {
                    ClearAnimatorLimbWeights(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee);
                }
            }
            else
            {
                ClearAnimatorLimbWeights(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee);
                ClearAnimatorLimbWeights(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee);
            }
        }
        protected virtual void ApplyDistributedHeadIK(float headBaseWeight)
        {
            if (TrackingLookAtPosition == null || RelativePivotPos == null)
                return;
            Vector3 toTargetFromPivot = (TrackingLookAtPosition.position - RelativePivotPos.position).normalized;
            float lookAngle = Vector3.Angle(RelativePivotPos.forward, toTargetFromPivot);

            //float bodyAssist = Mathf.InverseLerp(BodyAssistStartAngle, BodyAssistFullAngle, lookAngle);
            float bodyAssistTarget = Mathf.InverseLerp(BodyAssistStartAngle,BodyAssistFullAngle,lookAngle);
            bodyAssistTarget = Mathf.Clamp01(bodyAssistTarget);
            //smooth it
            float alpha = 1f - Mathf.Exp(-HeadIKSpeed * Time.deltaTime);
            _bodyAssistSmoothed = Mathf.Lerp(_bodyAssistSmoothed, bodyAssistTarget, alpha);
            float bodyAssist = _bodyAssistSmoothed;
            
            const float epsilon = 0.01f;

            bool enable = headBaseWeight > epsilon;

            if (HeadAimConstraint != null)
            {
                HeadAimConstraint.enabled = enable;
                HeadAimConstraint.weight = enable ? headBaseWeight : 0f;
            }

            if (NeckAimConstraint != null)
            {
                NeckAimConstraint.enabled = enable;
                NeckAimConstraint.weight = enable ? headBaseWeight * NeckWeightMultiplier * bodyAssist : 0f;
            }

            if (ChestAimConstraint != null)
            {
                ChestAimConstraint.enabled = enable;
                ChestAimConstraint.weight = enable ? headBaseWeight * ChestWeightMultiplier * bodyAssist : 0f;
            }

            if (SpineAimConstraint != null)
            {
                SpineAimConstraint.enabled = enable;
                SpineAimConstraint.weight = enable ? headBaseWeight * SpineWeightMultiplier * bodyAssist : 0f;
            }
            Vector3 flatToTarget = Vector3.ProjectOnPlane(
                TrackingLookAtPosition.position - transform.position,
                Vector3.up
            );

            if (flatToTarget.sqrMagnitude < 0.0001f)
                return;

            flatToTarget.Normalize();

            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;

            // signedYaw = Vector3.SignedAngle(flatForward, flatToTarget, Vector3.up);
            //float absYaw = Mathf.Abs(signedYaw);

            float signedYaw = Vector3.SignedAngle(flatForward, flatToTarget, Vector3.up);
            float absYaw = Mathf.Abs(signedYaw);

            bool shouldRootTurn = absYaw >= RootTurnStartYaw;

            if (shouldRootTurn)
            {
                float dir = Mathf.Sign(signedYaw);
                float step = RootTurnSpeedDeg * Time.deltaTime;
                //if (useRootTransformRotate)
                ///{
                //    transform.Rotate(Vector3.up, dir * step, Space.World);
                //}
            }
           
        }
        
        #endregion
        protected virtual void CheckHandIK(int layerIndex, AvatarIKGoal goal,Transform target, Transform hint, float weightScale)
        {
            var handDist = Vector3.Distance(IKAnimator.GetIKPosition(goal), target.position);
            if (handDist <= ReachProximityMax)
            {
                var normalizedHandWeight = 1f - Mathf.InverseLerp(0, ReachProximityMax, handDist);

                Vector3 toTarget = target.position - HipRelativeForward.position;
                var laterialBias = Vector3.Dot(HipRelativeForward.right, toTarget.normalized);
                //Adjust weight: If the object is too far left, reduce weight
                float lateralAdjustment = 0;
                if (goal == AvatarIKGoal.RightHand)
                {
                    lateralAdjustment = Mathf.Clamp01(1f - Mathf.Abs(-laterialBias)); // flip the sign
                }
                else
                {
                    lateralAdjustment = Mathf.Clamp01(1f - Mathf.Abs(laterialBias)); // 1 when centered, 0 when far left
                  
                }
                var handFinalWeight = Mathf.Lerp(IKAnimator.GetIKPositionWeight(goal), IKScaleWeight * normalizedHandWeight * lateralAdjustment, Time.deltaTime * HandIKSpeed)* weightScale;
               
                // Apply IK
                IKAnimator.SetIKPositionWeight(goal, handFinalWeight);
                IKAnimator.SetIKRotationWeight(goal, handFinalWeight);
                IKAnimator.SetIKPosition(goal, target.position);
                IKAnimator.SetIKRotation(goal, target.rotation);

                // Apply Hint (Elbow direction)
                if (hint != null)
                {
                    IKAnimator.SetIKHintPositionWeight(goal == AvatarIKGoal.RightHand ? AvatarIKHint.RightElbow : AvatarIKHint.LeftElbow, handFinalWeight);
                    IKAnimator.SetIKHintPosition(goal == AvatarIKGoal.RightHand ? AvatarIKHint.RightElbow : AvatarIKHint.LeftElbow, hint.position);
                }
            }
        }
        protected virtual void CheckFootIK(AvatarIKGoal goal, AvatarIKHint hintGoal, Transform target, Transform hint, float weightScale)
        {
            float footDistance = Vector3.Distance(IKAnimator.GetIKPosition(goal), target.position);
            float targetWeight = 0f;

            if (footDistance <= FootReachProximityMax)
            {
                float normalizedFootWeight = 1f - Mathf.InverseLerp(0f, FootReachProximityMax, footDistance);
                targetWeight = Mathf.Clamp01(IKScaleWeight * weightScale) * normalizedFootWeight;
            }

            float alpha = 1f - Mathf.Exp(-FootIKSpeed * Time.deltaTime);
            float finalWeight = Mathf.Lerp(IKAnimator.GetIKPositionWeight(goal), targetWeight, alpha);

            IKAnimator.SetIKPositionWeight(goal, finalWeight);
            IKAnimator.SetIKRotationWeight(goal, finalWeight);
            IKAnimator.SetIKPosition(goal, target.position);
            IKAnimator.SetIKRotation(goal, target.rotation);

            if (hint != null)
            {
                IKAnimator.SetIKHintPositionWeight(hintGoal, finalWeight);
                IKAnimator.SetIKHintPosition(hintGoal, hint.position);
            }
            else
            {
                IKAnimator.SetIKHintPositionWeight(hintGoal, 0f);
            }
        }
        protected void ClearAnimatorLimbWeights(AvatarIKGoal goal, AvatarIKHint hintGoal)
        {
            IKAnimator.SetIKPositionWeight(goal, 0f);
            IKAnimator.SetIKRotationWeight(goal, 0f);
            IKAnimator.SetIKHintPositionWeight(hintGoal, 0f);
        }
        void DebugLimbReach(Transform root, Transform mid, Transform tip, Transform target)
        {
            float l1 = Vector3.Distance(root.position, mid.position);
            float l2 = Vector3.Distance(mid.position, tip.position);
            float d = Vector3.Distance(root.position, target.position);
            float dMin = Mathf.Abs(l1 - l2);
            float dMax = l1 + l2;
            bool reachable = d >= dMin && d <= dMax;
            Debug.Log($"Reachable:{reachable}  d={d:F3}  range=[{dMin:F3},{dMax:F3}], l1={l1:F3}, l2={l2:F3}");
        }
        protected virtual float ComputeHandIK(TwoBoneIKConstraint constraint, Transform target, Transform hint, float weightScale, bool rightHand=false)
        {
            var handDist = Vector3.Distance(constraint.data.tip.position, target.position);
            if(handDist <= ReachProximityMax)
            {
                var normalizedHandWeight = 1f - Mathf.InverseLerp(0, ReachProximityMax, handDist);
                Vector3 toTarget = target.position - HipRelativeForward.position;
                var laterialBias = Vector3.Dot(HipRelativeForward.right, toTarget.normalized);
                float lateralAdjustment = 0;
                if (rightHand)
                {
                    lateralAdjustment = Mathf.Clamp01(1f - Mathf.Abs(-laterialBias)); // flip the sign
                    rightHandPos = constraint.data.tip.position;
                }
                else
                {
                    lateralAdjustment = Mathf.Clamp01(1f - Mathf.Abs(laterialBias)); // 1 when centered, 0 when far left
                    leftHandPos = constraint.data.tip.position;
                }
               
                var handFinalWeight = weightScale * normalizedHandWeight * lateralAdjustment;
                return handFinalWeight;
            }
            return 0;
        }
        protected virtual void UpdateArmIK(TwoBoneIKConstraint constraint,Transform target,Transform hint, float externalWeight,bool rightHand)
        {
            var data = constraint.data;

            // reach factors
            float l1 = Vector3.Distance(data.root.position, data.mid.position);
            float l2 = Vector3.Distance(data.mid.position, data.tip.position);
            float d = Vector3.Distance(data.root.position, target.position);
            float dMin = Mathf.Abs(l1 - l2);
            float dMax = l1 + l2;
            float pad = 0.05f;

            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dMin - pad, dMin, d));
            float far = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dMax, dMax + pad, d));
            float reachFactor = Mathf.Clamp01(near * far);     // 1 in the sweet spot, 0 near singularities

            // position weight: your existing hand weight (0..1)
            // method 1
            float posW = ComputeHandWeight(data.root, data.mid, data.tip, target, false,externalWeight);
            
            // method 2
            //float posW = ComputeHandIK(constraint, target, hint, externalWeight, rightHand);
            
            // rotation weight fades near singularities
            float baseRotW = 0.35f;                 // feel free to expose
            float rotW = baseRotW * (reachFactor * reachFactor); // square for stronger falloff

            // apply
            data.targetPositionWeight = posW;
            data.targetRotationWeight = rotW;
            data.hintWeight = 1f;
            constraint.data = data;

            // overall constraint weight (keep 1.0; let pos/rot weights do the gating)
            constraint.weight = 1f;
        }
        protected virtual void UpdateLegIK(TwoBoneIKConstraint constraint, Transform target, Transform hint, float externalWeight, bool rightFoot)
        {
            var data = constraint.data;
            float reachFactor = ComputeReachFactor(data.root, data.mid, data.tip, target);
            float targetWeight = Mathf.Clamp01(IKScaleWeight * externalWeight) * reachFactor;
            float alpha = 1f - Mathf.Exp(-FootIKSpeed * Time.deltaTime);

            if (rightFoot)
            {
                _rightFootWeightSmoothed = Mathf.Lerp(_rightFootWeightSmoothed, targetWeight, alpha);
                targetWeight = _rightFootWeightSmoothed;
            }
            else
            {
                _leftFootWeightSmoothed = Mathf.Lerp(_leftFootWeightSmoothed, targetWeight, alpha);
                targetWeight = _leftFootWeightSmoothed;
            }

            data.targetPositionWeight = targetWeight;
            data.targetRotationWeight = targetWeight;
            data.hintWeight = hint != null ? targetWeight : 0f;
            constraint.data = data;
            constraint.weight = 1f;
        }
        protected static float ComputeReachFactor(Transform root, Transform mid, Transform tip, Transform target, float reachPadMeters = 0.05f)
        {
            float firstBoneLength = Vector3.Distance(root.position, mid.position);
            float secondBoneLength = Vector3.Distance(mid.position, tip.position);
            float targetDistance = Vector3.Distance(root.position, target.position);
            float minimumReach = Mathf.Abs(firstBoneLength - secondBoneLength);
            float maximumReach = firstBoneLength + secondBoneLength;

            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(minimumReach - reachPadMeters, minimumReach, targetDistance));
            float far = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(maximumReach, maximumReach + reachPadMeters, targetDistance));
            return Mathf.Clamp01(near * far);
        }
        protected float ComputeHandWeight(Transform shoulder, Transform elbow, Transform wrist, Transform target,bool useAnimatorIK = false, float externalGate = 1f,float reachPadMeters = 0.05f, float ikSpeed = 12f)
        {
            // --- Distances / reach band ---
            float l1 = Vector3.Distance(shoulder.position, elbow.position);
            float l2 = Vector3.Distance(elbow.position, wrist.position);
            float d = Vector3.Distance(shoulder.position, target.position);
            float dMin = Mathf.Abs(l1 - l2);
            float dMax = l1 + l2;

            // Reach factor: ~1 inside [dMin,dMax], falls off smoothly outside
            float near = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dMin - reachPadMeters, dMin, d));
            float far = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(dMax, dMax + reachPadMeters, d));
            float reachFactor = Mathf.Clamp01(near * far);

            // --- Angular factor (same idea you used for head) ---
            Vector3 toTarget = (target.position - shoulder.position).normalized;
            Vector3 pivotFwd = (RelativePivotPos ? RelativePivotPos.forward : shoulder.forward);
            float angle = Vector3.Angle(pivotFwd, toTarget);
            float angularFactor = Mathf.Clamp01(1f - Mathf.InverseLerp(MinAngleFullTracking, MaxAngleDropoff, angle));

            // --- Gate by Animator layer when using Animator IK; otherwise use external rig gate (usually 1) ---
            float gate = useAnimatorIK
                ? (IKAnimator != null ? IKAnimator.GetLayerWeight(AnimatorLayer) : 1f)
                : Mathf.Clamp01(externalGate);

            // --- Target weight (pre-smoothing) ---
            float targetWeight = gate * IKScaleWeight * reachFactor * angularFactor;

            // --- Framerate-independent smoothing toward target ---
            float alpha = 1f - Mathf.Exp(-ikSpeed * Time.deltaTime);
            _handWeightSmoothed = Mathf.Lerp(_handWeightSmoothed, targetWeight, alpha);

            return _handWeightSmoothed;
        }
        /// <summary>
        /// Adjusts our head based on the parameters established and the layer index
        /// </summary>
        /// <param name="layerIndex"></param>
        protected virtual void ApplyHeadIKLook(int layerIndex)
        {
            legacyMeasuredWeight = NewComputeHeadWeight(true);
            IKAnimator.SetLookAtWeight(legacyMeasuredWeight);

            if (legacyMeasuredWeight > 0f)
            {
                IKAnimator.SetLookAtPosition(TrackingLookAtPosition.position);
            }
        }

        /// new IK Update
        protected virtual float NewComputeHeadWeight(bool useAnimatorIK = true, float externalGate = 1f)
        {
            // --- Distance ---
            float distanceToTarget = Vector3.Distance(
                RelativePivotPos.position,
                TrackingLookAtPosition.position);

            float distanceFactor = 1f - Mathf.InverseLerp(0f, ConeHeight, distanceToTarget);
            distanceFactor = Mathf.Clamp01(distanceFactor);

            // --- Angle ---
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 flatToTarget = Vector3.ProjectOnPlane(
                TrackingLookAtPosition.position - transform.position,
                Vector3.up).normalized;

            float angle = Vector3.Angle(flatForward, flatToTarget);
            //Vector3 toTarget = (TrackingLookAtPosition.position - RelativePivotPos.position).normalized;
            //float angle = Vector3.Angle(RelativePivotPos.forward, toTarget);
            float angularFactor = 1f;
            //float angularFactor = 1f - Mathf.InverseLerp(
            //    MinAngleFullTracking,
            //    MaxAngleDropoff,
            //    angle);

            angularFactor = Mathf.Clamp01(angularFactor);

            // --- Gate ---
            float gate = useAnimatorIK
                ? (IKAnimator != null ? IKAnimator.GetLayerWeight(AnimatorLayer) : 1f)
                : Mathf.Clamp01(externalGate);

            // --- Combine (MULTIPLY, not average) ---
            float target = gate * IKScaleWeight * angularFactor * distanceFactor;

            // --- Smooth ---
            float alpha = 1f - Mathf.Exp(-HeadIKSpeed * Time.deltaTime);
            
            _headWeightSmoothed = Mathf.Lerp(_headWeightSmoothed, target, alpha);

            return _headWeightSmoothed;
        }

        /// <summary>
        /// For rigging purposes
        /// </summary>
        protected virtual void EnsureDistributedHeadRigging()
        {
            SetupAimConstraint(HeadAimConstraint, MaxAngleDropoff);
            SetupAimConstraint(NeckAimConstraint, MaxAngleDropoff * 0.8f);
            SetupAimConstraint(ChestAimConstraint, MaxAngleDropoff * 0.6f);
            SetupAimConstraint(SpineAimConstraint, MaxAngleDropoff * 0.4f); 
        }

        /// <summary>
        /// Helper function for multi aim constraint
        /// </summary>
        /// <param name="constraint"></param>
        /// <param name="limit"></param>
        protected void SetupAimConstraint(MultiAimConstraint constraint, float limit)
        {
            if (constraint == null || TrackingLookAtPosition == null)
                return;

            var data = constraint.data;

            var sources = data.sourceObjects;
            sources.Clear();
            sources.Add(new WeightedTransform(TrackingLookAtPosition, 1f));
            data.sourceObjects = sources;

            /*
            if (HipRelativeForward != null)
            {
                data.worldUpType = MultiAimConstraintData.WorldUpType.ObjectRotationUp;
                data.worldUpObject = HipRelativeForward;
            }
            */
            data.worldUpType = MultiAimConstraintData.WorldUpType.SceneUp;
            //JOHN
            //data.limits = new Vector2(-120f,120f);
            data.maintainOffset = MaintainOffset;

            constraint.data = data;
        }
        protected virtual void EnsureHandSetupRigging()
        {
            if (UseRightHandIK && IsValidLimbSetup(RightArmConstraint, RightHandTarget))
            {
                ConfigureLimbConstraint(RightArmConstraint, RightHandTarget, RightHandHint, UseRtRigOffsetPos, UseRtRigOffsetRot);
                rightHandPos = RightArmConstraint.data.tip.position;
            }

            if (UseLeftHandIK && IsValidLimbSetup(LeftArmConstraint, LeftHandTarget))
            {
                ConfigureLimbConstraint(LeftArmConstraint, LeftHandTarget, LeftHandHint, UseLftRigOffsetPos, UseLftRigOffsetRot);
                leftHandPos = LeftArmConstraint.data.tip.position;
            }
        }
        protected virtual void EnsureFootSetupRigging()
        {
            if (UseRightFootIK && IsValidLimbSetup(RightLegConstraint, RightFootTarget))
            {
                ConfigureLimbConstraint(RightLegConstraint, RightFootTarget, RightFootHint, UseRtFootRigOffsetPos, UseRtFootRigOffsetRot);
                rightFootPos = RightLegConstraint.data.tip.position;
            }

            if (UseLeftFootIK && IsValidLimbSetup(LeftLegConstraint, LeftFootTarget))
            {
                ConfigureLimbConstraint(LeftLegConstraint, LeftFootTarget, LeftFootHint, UseLftFootRigOffsetPos, UseLftFootRigOffsetRot);
                leftFootPos = LeftLegConstraint.data.tip.position;
            }
        }
        protected void ConfigureLimbConstraint(TwoBoneIKConstraint constraint, Transform target, Transform hint, bool maintainPositionOffset, bool maintainRotationOffset)
        {
            var data = constraint.data;
            data.target = target;
            data.hint = hint;
            data.maintainTargetPositionOffset = maintainPositionOffset;
            data.maintainTargetRotationOffset = maintainRotationOffset;
            constraint.data = data;
        }
        protected bool IsValidLimbSetup(TwoBoneIKConstraint constraint, Transform target)
        {
            if (constraint == null || target == null)
                return false;

            var data = constraint.data;
            return data.root != null && data.mid != null && data.tip != null;
        }
        protected void ClearLimbConstraintWeights(TwoBoneIKConstraint constraint)
        {
            if (constraint == null)
                return;

            var data = constraint.data;
            if (data.targetPositionWeight == 0f && data.targetRotationWeight == 0f && data.hintWeight == 0f)
                return;

            data.targetPositionWeight = 0f;
            data.targetRotationWeight = 0f;
            data.hintWeight = 0f;
            constraint.data = data;
        }

        protected bool IsTargetWithinHeadBounds(out float absYaw)
        {
            absYaw = 0f;

            if (TrackingLookAtPosition == null)
                return false;

            // Distance gate
            float dist = Vector3.Distance(transform.position, TrackingLookAtPosition.position);
            if (dist > ConeHeight)
                return false;

            // Horizontal yaw gate
            Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
            Vector3 flatToTarget = Vector3.ProjectOnPlane(
                TrackingLookAtPosition.position - transform.position,
                Vector3.up).normalized;

            if (flatToTarget.sqrMagnitude < 0.0001f)
                return false;

            float signedYaw = Vector3.SignedAngle(flatForward, flatToTarget, Vector3.up);
            absYaw = Mathf.Abs(signedYaw);
            
            // HARD cutoff
            if (!_headActive && absYaw <= HeadEngageAngle)
                _headActive = true;
            else if (_headActive && absYaw >= HeadDisengageAngle)
                _headActive = false;

            return _headActive; 
        }
        #region Gizmos & Visualizations

        protected virtual void OnDrawGizmos()
        {
            if (ShowHeadIKGizmo && ConeSegments > 1 && RelativePivotPos!=null && TrackingLookAtPosition!=null)
            {
                //show head gizmo
                if (coneMesh == null)
                {
                    RegenerateConeMesh();
                }
                Gizmos.color = ConeColor;
                Vector3 coneStart = RelativePivotPos.transform.position;
                if (ShowHeadLargeConeGizmo)
                {
                    Gizmos.DrawMesh(coneMesh, RelativePivotPos.position, Quaternion.LookRotation(RelativePivotPos.forward));
                }
                if (ShowInteriorConeGizmo)
                {
                    Gizmos.color = InteriorConeColor;
                    Gizmos.DrawMesh(interiorConeMesh, RelativePivotPos.position, Quaternion.LookRotation(RelativePivotPos.forward));
                }
                if(IKProvider == HeadIKProvider.AnimationRigging)
                {
                    DrawAimConstraintGizmo(HeadAimConstraint, HeadColor);
                    DrawAimConstraintGizmo(NeckAimConstraint, NeckColor);
                    DrawAimConstraintGizmo(ChestAimConstraint, ChestColor);
                    DrawAimConstraintGizmo(SpineAimConstraint, SpineColor);
                }
                Vector3 toTarget = (TrackingLookAtPosition.position - RelativePivotPos.position).normalized;
                float angle = Vector3.Angle(RelativePivotPos.forward, toTarget);


        #if UNITY_EDITOR
                UnityEditor.Handles.color = Color.white;
                UnityEditor.Handles.Label(
                    RelativePivotPos.position + Vector3.up * 0.2f,
                    $"Angle: {angle:F1}");
        #endif
                if (legacyDistanceToTarget > legacyHypotenuse)
                {
                    return;
                }
                Gizmos.color = HeadTargetColor;
                Gizmos.DrawWireSphere(TrackingLookAtPosition.position, 0.5f);
                
                Gizmos.DrawLine(RelativePivotPos.position, TrackingLookAtPosition.position);
            }
            if (UseRightHandIK && ShowRightHandGizmo && RightHandTarget!=null)
            {
                //right hand tracking addition
                var rightHandDist = Vector3.Distance(rightHandPos, RightHandTarget.position);
                Vector3 rightHandRef = this.transform.position;
                if (IKProvider== HeadIKProvider.AnimationRigging && RightArmConstraint!=null)
                {
                    rightHandRef = RightArmConstraint.data.tip.position;
                }
                if(IKProvider == HeadIKProvider.AnimatorIK && RightHandRef!=null)
                {
                    rightHandRef = RightHandRef.position;
                }
                float rtRadius = Mathf.Clamp(rightHandDist, .05f, .25f);
                if (rightHandDist <= ReachProximityMax)
                {
                    Gizmos.color = RightHandTargetColor;
                    Gizmos.DrawWireSphere(RightHandTarget.position, rtRadius);
                    Gizmos.DrawLine(rightHandRef, RightHandTarget.position);
                }
                else
                {
                    Gizmos.color = HeadTargetColor;
                    Gizmos.DrawWireSphere(RightHandTarget.position, rtRadius);
                    Gizmos.DrawLine(rightHandRef, RightHandTarget.position);
                }
            }
            if (UseLeftHandIK && ShowLeftHandGizmo && LeftHandTarget != null)
            {
                var leftHandDist = Vector3.Distance(leftHandPos, LeftHandTarget.position);
                Vector3 leftHandRef = this.transform.position;
                if (IKProvider == HeadIKProvider.AnimationRigging && LeftArmConstraint != null)
                {
                    leftHandRef = LeftArmConstraint.data.tip.position;
                }
                if (IKProvider == HeadIKProvider.AnimatorIK && LeftHandRef != null)
                {
                    leftHandRef = LeftHandRef.position;
                }
                float lftRadius = Mathf.Clamp(leftHandDist, .05f, .25f);
                if (leftHandDist <= ReachProximityMax)
                {
                    Gizmos.color = LeftHandTargetColor;
                    Gizmos.DrawWireSphere(LeftHandTarget.position, lftRadius);
                    Gizmos.DrawLine(leftHandRef, LeftHandTarget.position);
                }
                else
                {
                    Gizmos.color = HeadTargetColor;
                    Gizmos.DrawWireSphere(LeftHandTarget.position, lftRadius);
                    Gizmos.DrawLine(leftHandRef, LeftHandTarget.position);
                }
            }
            if (UseFootIK && UseRightFootIK && ShowRightFootGizmo && RightFootTarget != null)
            {
                Vector3 rightFootReference = transform.position;
                if (IKProvider == HeadIKProvider.AnimationRigging && RightLegConstraint != null && RightLegConstraint.data.tip != null)
                {
                    rightFootReference = RightLegConstraint.data.tip.position;
                }
                if (IKProvider == HeadIKProvider.AnimatorIK && RightFootRef != null)
                {
                    rightFootReference = RightFootRef.position;
                }

                DrawLimbTargetGizmo(rightFootReference, rightFootPos, RightFootTarget, RightFootTargetColor);
            }
            if (UseFootIK && UseLeftFootIK && ShowLeftFootGizmo && LeftFootTarget != null)
            {
                Vector3 leftFootReference = transform.position;
                if (IKProvider == HeadIKProvider.AnimationRigging && LeftLegConstraint != null && LeftLegConstraint.data.tip != null)
                {
                    leftFootReference = LeftLegConstraint.data.tip.position;
                }
                if (IKProvider == HeadIKProvider.AnimatorIK && LeftFootRef != null)
                {
                    leftFootReference = LeftFootRef.position;
                }

                DrawLimbTargetGizmo(leftFootReference, leftFootPos, LeftFootTarget, LeftFootTargetColor);
            }
        }
        protected void DrawLimbTargetGizmo(Vector3 limbReference, Vector3 limbPosition, Transform target, Color reachableColor)
        {
            float distance = Vector3.Distance(limbPosition, target.position);
            float radius = Mathf.Clamp(distance, .05f, .25f);
            Gizmos.color = distance <= FootReachProximityMax ? reachableColor : HeadTargetColor;
            Gizmos.DrawWireSphere(target.position, radius);
            Gizmos.DrawLine(limbReference, target.position);
        }
        protected void RegenerateConeMesh()
        {
            var mesh = FPGizmoDraw.GenerateConeMesh(ConeSegments, ConeHeight, MaxAngleDropoff);
            if (mesh.Item2)
            {
                coneMesh = mesh.Item1;
            }
            var intMesh = FPGizmoDraw.GenerateConeMesh(ConeSegments, ConeHeight, MinAngleFullTracking);
            if (intMesh.Item2)
            {
                interiorConeMesh = intMesh.Item1;
            }
           
            _lastConeHeight = ConeHeight;
            _lastMaxAngleDropoff = MaxAngleDropoff;
            _lastConeSegments = ConeSegments;
            _lastMinAngleFullTracking = MinAngleFullTracking;
        }
        protected void DrawAimConstraintGizmo(MultiAimConstraint constraint, Color baseColor)
        {
            if (constraint == null || constraint.data.constrainedObject == null)
                return;

            Transform bone = constraint.data.constrainedObject;

            float w = constraint.weight;
            if (w <= 0.001f)
                return;

            // Fade color based on weight
            Color c = baseColor;
            c.a *= w;

            Gizmos.color = c;

            // Draw forward direction
            Gizmos.DrawLine(
                bone.position,
                bone.position + bone.forward * AimRayLength);

            // Draw line to target
            if (TrackingLookAtPosition != null)
            {
                Gizmos.DrawLine(
                    bone.position,
                    TrackingLookAtPosition.position);
            }

            // Draw small sphere at bone
            Gizmos.DrawWireSphere(bone.position, 0.03f + (0.05f * w));
        }
        #endregion
    }
}
