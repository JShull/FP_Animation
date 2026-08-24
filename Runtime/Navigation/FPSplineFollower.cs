namespace FuzzPhyte.Utility.Animation
{
    using System.Collections.Generic;
    using FuzzPhyte.Utility;
    using UnityEngine;
    using UnityEngine.Events;
    using UnityEngine.Splines;
    using Unity.Mathematics;

    [System.Serializable]
    public enum FPSplineVehicleBumpAxle
    {
        Front,
        Rear,
        Both
    }

    [System.Serializable]
    public enum FPSplineVehicleWheelSpinSpeedMode
    {
        TireDiameter,
        DegreesPerWorldUnit
    }

    [System.Serializable]
    public enum FPSplineVehicleWheelLayout
    {
        FourWheel,
        TwoWheel
    }

    [System.Serializable]
    public class FPSplineVehicleBumpZone
    {
        public string Name = "Bump";
        [Range(0f, 1f)] public float CenterT = 0.5f;
        [Min(0.0001f)] public float HalfWidthT = 0.025f;
        public float HeightOffset = 0.1f;
        public FPSplineVehicleBumpAxle Axle = FPSplineVehicleBumpAxle.Both;
        public AnimationCurve Profile = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.5f, 1f),
            new Keyframe(1f, 0f));

        public bool AppliesToFront => Axle == FPSplineVehicleBumpAxle.Front || Axle == FPSplineVehicleBumpAxle.Both;
        public bool AppliesToRear => Axle == FPSplineVehicleBumpAxle.Rear || Axle == FPSplineVehicleBumpAxle.Both;
    }

    //Designer workflow: drop a FP_SplineFollowTrack, bind to your NPC (with FP_SplineFollower).
    //Add clips that move from startT → endT over each clip’s duration. Use the curve for ease-in/out, holds, etc.
    public class FPSplineFollower : MonoBehaviour
    {
        [Header("Path")]
        public SplineContainer TheSpline;
        public Transform TheTarget;
        [Tooltip("If you're using the command to pass animations")]
        public Animator TheAnimator;
        [Range(0f, 1f)] public float t = 0f;
        [Tooltip("If true, Timeline drives t via SetNormalizedT. If false, Update() advances t.")]
        public bool TimelineControl;

        [Header("Motion")]
        [Tooltip("Multiplier applied when clips drive t; useful for slow/fast motion.")]
        public float SpeedMultiplier = 1f;  // affects Timeline-driven movement
        public float NormalizedSpeedPerSecond = 0.2f; // used only when TimelineControl == false
        [Space]
        public bool PingPongSpeed = false;
        [Range(0,1f)]
        [SerializeField]protected float pingPongValue = 0.02f;
        [Space]
        public bool OrientToTangent = true;
        [Tooltip("If true, rotate to spline tangent but remove pitch (yaw-only) using TransformUp as the 'up' axis.")]
        public bool OrientToTangentYawOnly = false;
        
        [SerializeField, Tooltip("Used when tangent is nearly vertical and yaw-only forward would be zero.")]
        protected Vector3 _lastValidYawForward = Vector3.forward;

        public Vector3 TransformUp = Vector3.up;
        [Tooltip("Set this to true if you want to continue to walk the spline")]
        public bool LoopSpline = false;
        //Current runtime state
        public bool IsPaused => _paused;
        public bool IsStopped => _stopped;
        //When true, preview commands (e.g., from Timeline) will bypass pause/stop gates 
        public bool ForcePreviewIgnoreGates { get; set; }
        protected bool _paused;
        protected bool _stopped;

        [Header("Vehicle Visuals")]
        [Tooltip("If true, apply spline-derived vehicle visual steering and bump offsets after the target follows the spline.")]
        public bool VehicleMode = false;
        [Tooltip("FourWheel preserves the existing car behavior. TwoWheel enables optional fork steering and lean visuals.")]
        public FPSplineVehicleWheelLayout VehicleWheelLayout = FPSplineVehicleWheelLayout.FourWheel;
        [Tooltip("Front-left wheel visual. Only local Y rotation is modified.")]
        public Transform FrontLeftWheel;
        [Tooltip("Front-right wheel visual. Only local Y rotation is modified.")]
        public Transform FrontRightWheel;
        [Min(0f), Tooltip("Maximum absolute local Y steering angle applied to the front wheel visuals.")]
        public float MaxWheelSteerAngle = 35f;
        [Min(0.0001f), Tooltip("Spline-local lookahead distance used to estimate upcoming turn direction.")]
        public float WheelSteerLookAheadDistance = 0.75f;
        [Tooltip("Multiplier applied to the signed spline yaw delta before clamping to MaxWheelSteerAngle.")]
        public float WheelSteerSensitivity = 1f;
        [Tooltip("Multiplier for the left wheel's local Y steering. Use -1 if the wheel hierarchy is mirrored.")]
        public float FrontLeftWheelSteerMultiplier = 1f;
        [Tooltip("Multiplier for the right wheel's local Y steering. Defaults mirrored for reflected wheel visuals.")]
        public float FrontRightWheelSteerMultiplier = -1f;

        [Header("Two Wheel Vehicle Visuals")]
        [Tooltip("Optional fork/handlebar/front assembly root. Only used when VehicleWheelLayout is TwoWheel.")]
        public Transform TwoWheelFrontSteerRoot;
        [Tooltip("Local axis used by the two-wheel front steer root.")]
        public Vector3 TwoWheelFrontSteerAxis = Vector3.up;
        [Tooltip("Multiplier applied to spline steering before rotating the two-wheel front steer root.")]
        public float TwoWheelFrontSteerMultiplier = 1f;
        [Tooltip("Optional lean root. If null, VehicleBodyRoot is used when available.")]
        public Transform TwoWheelLeanRoot;
        [Tooltip("If true, two-wheel vehicles lean from spline steering.")]
        public bool UseTwoWheelLean = true;
        [Tooltip("Local axis used for two-wheel lean.")]
        public Vector3 TwoWheelLeanAxis = Vector3.forward;
        [Tooltip("Multiplier applied to spline steering before leaning. Use -1 if the lean direction is wrong.")]
        public float TwoWheelLeanMultiplier = -1f;
        [Min(0f), Tooltip("Maximum absolute lean angle for two-wheel vehicles.")]
        public float MaxTwoWheelLeanAngle = 18f;

        [Header("Vehicle Wheel Spin")]
        [Tooltip("Optional wheel/spinner visuals driven by FP_RotateAroundAxis degrees-per-second.")]
        public List<FP_RotateAroundAxis> VehicleWheelRotators = new();
        [Tooltip("If true, Vehicle Mode pushes visual spin speed into the listed FP_RotateAroundAxis components.")]
        public bool SyncVehicleWheelRotatorSpeed = true;
        [Tooltip("How the follower converts world movement into FP_RotateAroundAxis degrees-per-second.")]
        public FPSplineVehicleWheelSpinSpeedMode VehicleWheelSpinSpeedMode = FPSplineVehicleWheelSpinSpeedMode.TireDiameter;
        [Min(0.0001f), Tooltip("Visual tire diameter in world units. Used when spin speed mode is TireDiameter.")]
        public float VehicleWheelDiameter = 1f;
        [Min(0f), Tooltip("Degrees applied per world unit travelled. One full visual wheel turn per unit is 360.")]
        public float VehicleWheelDegreesPerWorldUnit = 360f;
        [Min(0f), Tooltip("Final multiplier applied after movement speed is converted into wheel rotation speed.")]
        public float VehicleWheelSpinSpeedMultiplier = 1f;
        [Tooltip("If true, listed rotators are switched to continuous speed mode when Vehicle Mode updates.")]
        public bool ForceWheelRotatorsContinuousSpeedMode = true;
        [Tooltip("If true, wheel rotator direction follows the spline travel direction.")]
        public bool SyncWheelRotatorDirection = true;
        [Tooltip("If true, reverses the direction sent to the listed wheel rotators.")]
        public bool InvertWheelRotatorDirection = false;

        [Header("Vehicle Axle Bumps")]
        [Tooltip("Optional front axle visual root. Only local Y position is modified.")]
        public Transform FrontAxleRoot;
        [Tooltip("Optional rear axle visual root. Only local Y position is modified.")]
        public Transform RearAxleRoot;
        [Tooltip("Spline-local distance from the follower center to the front axle sample.")]
        public float FrontAxleSplineOffset = 1f;
        [Tooltip("Spline-local distance from the follower center to the rear axle sample.")]
        public float RearAxleSplineOffset = -1f;
        [Tooltip("Global multiplier for all vehicle bump zone height offsets.")]
        public float VehicleBumpHeightMultiplier = 1f;
        [Header("Vehicle Body Bumps")]
        [Tooltip("Optional body visual root. Local Y position and local pitch are modified from front/rear axle bump offsets.")]
        public Transform VehicleBodyRoot;
        [Tooltip("If true, front/rear bump offsets also lift and pitch the body visual root.")]
        public bool UseVehicleBodyBumpMotion = true;
        [Tooltip("Wheelbase used for body pitch. Leave 0 to use the distance between FrontAxleSplineOffset and RearAxleSplineOffset.")]
        public float VehicleBodyWheelbase = 0f;
        [Tooltip("Local axis used for body pitch.")]
        public Vector3 VehicleBodyPitchAxis = Vector3.right;
        [Tooltip("Multiplier applied to body pitch. Use -1 if the body pitches in the wrong direction.")]
        public float VehicleBodyPitchMultiplier = 1f;
        [Min(0f), Tooltip("Maximum absolute pitch angle applied to the body visual root.")]
        public float MaxVehicleBodyPitchAngle = 12f;
        [Tooltip("Multiplier applied to average front/rear bump height before moving the body root on local Y.")]
        public float VehicleBodyHeightMultiplier = 1f;
        [Header("Vehicle Bump Events")]
        [Tooltip("Invoked once when the front axle enters an applicable bump zone.")]
        public UnityEvent OnFrontVehicleBump = new UnityEvent();
        [Tooltip("Invoked once when the rear axle enters an applicable bump zone.")]
        public UnityEvent OnRearVehicleBump = new UnityEvent();
        [Tooltip("Keeps bump zones ordered by CenterT when values change in the Inspector.")]
        public bool SortVehicleBumpZonesByT = true;
        public List<FPSplineVehicleBumpZone> VehicleBumpZones = new();

        [Header("Vehicle Gizmos")]
        public bool DrawVehicleBumpGizmos = true;
        public bool DrawVehicleAxleGizmos = true;
        [Min(2)] public int VehicleBumpGizmoSegments = 16;
        [Min(0.001f)] public float VehicleBumpGizmoSize = 0.25f;
        public Color VehicleBumpGizmoColor = new Color(0.1f, 0.75f, 1f, 0.85f);
        public Color VehicleAxleGizmoColor = new Color(1f, 0.85f, 0.15f, 0.9f);

        protected bool _vehicleVisualsCached;
        protected Transform _cachedFrontLeftWheel;
        protected Transform _cachedFrontRightWheel;
        protected Transform _cachedFrontAxleRoot;
        protected Transform _cachedRearAxleRoot;
        protected Transform _cachedVehicleBodyRoot;
        protected Transform _cachedTwoWheelFrontSteerRoot;
        protected Transform _cachedTwoWheelLeanRoot;
        protected Quaternion _frontLeftWheelBaseLocalRotation = Quaternion.identity;
        protected Quaternion _frontRightWheelBaseLocalRotation = Quaternion.identity;
        protected Quaternion _vehicleBodyBaseLocalRotation = Quaternion.identity;
        protected Quaternion _twoWheelFrontSteerBaseLocalRotation = Quaternion.identity;
        protected Quaternion _twoWheelLeanBaseLocalRotation = Quaternion.identity;
        protected Vector3 _frontAxleBaseLocalPosition;
        protected Vector3 _rearAxleBaseLocalPosition;
        protected Vector3 _vehicleBodyBaseLocalPosition;
        protected float _previousVehicleT;
        protected bool _hasPreviousVehicleT;
        protected float _vehicleTravelDirection = 1f;
        protected Vector3 _previousVehicleWheelRotatorWorldPosition;
        protected float _previousVehicleWheelRotatorSampleTime;
        protected bool _hasVehicleWheelRotatorSpeedSample;
        protected bool _frontVehicleBumpActive;
        protected bool _rearVehicleBumpActive;


        public virtual void HotSplineSwap(SplineContainer newContainer, float splineStartValue)
        {
            _paused = true;
            TheSpline = newContainer;
            float clampedValue = Mathf.Clamp01(splineStartValue);
            UpdateVehicleTravelDirection(clampedValue);
            ResetVehicleWheelRotatorSpeedSample();
            t = clampedValue;
            UpdateTransform();
            _paused = false;
        }
        public virtual void Update()
        {
            // If you also want free-run (not Timeline-driven), you can add optional logic here.
            // This follower is primarily driven by Timeline (SetNormalizedT).
            if (TimelineControl)
            {
                return;
            }
            // Free-run mode: we own advancing t here.
            if (_stopped || _paused) return;
            float addPingPong = 0;
            if (PingPongSpeed)
            {
                addPingPong = Mathf.PingPong(Time.time, pingPongValue);
                t += NormalizedSpeedPerSecond * (SpeedMultiplier+addPingPong) * Time.deltaTime;
            }
            else
            {
                t += NormalizedSpeedPerSecond * SpeedMultiplier * Time.deltaTime;
            }
            t = Mathf.Clamp01(t); // or Mathf.Repeat for looping
            if (t >= 1 && LoopSpline)
            {
                t = 0;
            }
            UpdateVehicleTravelDirection(t);
            UpdateTransform();
        }

        public void SetNormalizedT(float value)
        {
            // If forced preview override is active, ignore pause/stop gates
            if (!ForcePreviewIgnoreGates && (_stopped || _paused))
                return;

            float clampedValue = Mathf.Clamp01(value);
            UpdateVehicleTravelDirection(clampedValue);
            t = clampedValue;
            UpdateTransform();
        }

        public void WarpToNormalizedT(float value)  // ignores pause/stop; for teleports
        {
            float clampedValue = Mathf.Clamp01(value);
            UpdateVehicleTravelDirection(clampedValue);
            ResetVehicleWheelRotatorSpeedSample();
            t = clampedValue;
            UpdateTransform();
        }

        public virtual void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused)
            {
                ApplyVehicleWheelRotatorSpeed(0f);
            }
            else
            {
                ResetVehicleWheelRotatorSpeedSample();
            }
        }
        public virtual void Pause(AnimationClip clip, bool returnToClip)
        {
            _paused = true;
            ApplyVehicleWheelRotatorSpeed(0f);
            if (clip != null) { PassAnimationClip(clip, returnToClip); }
            
        }
        /// <summary>
        /// If we have a clip were going to use injection to do something
        /// </summary>
        /// <param name="clip"></param>
        /// <param name="returnToClip"></param>
        /// <param name="stopInjection"></param>
        public virtual void Resume(AnimationClip clip, bool returnToClip, bool stopInjection)
        {
            _paused = false;
            ResetVehicleWheelRotatorSpeedSample();
            if(clip!=null && stopInjection == true)
            {
                Debug.LogError($"We shouldn't be stopping an injection and passing a clip, just pass the clip (injection will automatically stop old one and start passed one");
                return;
            }
            if (clip != null) 
            { 
                PassAnimationClip(clip, returnToClip);
            }
            else if(stopInjection)
            {
                ResumeAnimationClip();
            }
        }
        public virtual void Stop(AnimationClip clip, bool returnToClip)
        {
            _stopped = true;
            ApplyVehicleWheelRotatorSpeed(0f);
            if (clip != null) { PassAnimationClip(clip, returnToClip); }
        }
        public virtual void Unstop()
        {
            _stopped = false;
            ResetVehicleWheelRotatorSpeedSample();
        }
        public virtual void SetSpeedMultiplier(float m) => SpeedMultiplier = Mathf.Max(0f, m);

        public virtual void CaptureVehicleVisualDefaults()
        {
            _vehicleVisualsCached = false;
            CacheVehicleVisualDefaults();
        }

        public virtual void SortVehicleBumpZones()
        {
            if (VehicleBumpZones == null) return;

            VehicleBumpZones.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;
                return a.CenterT.CompareTo(b.CenterT);
            });
        }

        protected virtual void PassAnimationClip(AnimationClip clip,bool returnToOriginalClip)
        {
            if (TheAnimator != null)
            {
                if (TheAnimator.GetComponent<FPAnimationInjector>())
                {
                    TheAnimator.GetComponent<FPAnimationInjector>().PlayClip(clip,fadeIn:-1,fadeOut:-1,targetWeight:-1,mask:null,additive:false,speed:1, returnToOriginalClip);
                }
            }
        }
        /// <summary>
        /// If we have an FPAnimationInjector and it happens to be active or running somethin
        /// </summary>
        protected virtual void ResumeAnimationClip()
        {
            if (TheAnimator != null)
            {
                if (TheAnimator.GetComponent<FPAnimationInjector>())
                {
                    TheAnimator.GetComponent<FPAnimationInjector>().StopActiveInjection();
                }
            }
        }
        protected void UpdateTransform()
        {
            if (TheSpline == null || TheSpline.Spline == null || TheTarget==null) return;

            var sp = TheSpline.Spline;

            Vector3 localPos = (Vector3) sp.EvaluatePosition(t);
            Vector3 worldPos = TheSpline.transform.TransformPoint(localPos);
            TheTarget.position = worldPos;

            Vector3 worldUp = TheSpline.transform.TransformDirection(TransformUp);
            if (worldUp.sqrMagnitude <= 1e-6f)
            {
                worldUp = Vector3.up;
            }

            Vector3 worldTan = Vector3.zero;
            bool hasWorldTangent = false;

            if (OrientToTangent || VehicleMode)
            {
                Vector3 localTan = (Vector3)sp.EvaluateTangent(t);
                worldTan = TheSpline.transform.TransformVector(localTan);
                hasWorldTangent = worldTan.sqrMagnitude > 1e-6f;

                if (OrientToTangent && hasWorldTangent)
                {
                    Vector3 forward = worldTan;

                    if (OrientToTangentYawOnly)
                    {
                        // Remove pitch by flattening the tangent onto the plane defined by 'worldUp'
                        Vector3 flattened = Vector3.ProjectOnPlane(worldTan, worldUp);

                        if (flattened.sqrMagnitude > 1e-6f)
                        {
                            forward = flattened;
                            _lastValidYawForward = flattened.normalized;
                        }
                        else
                        {
                            // Tangent is almost parallel to up (e.g., ladder straight up).
                            // Keep previous yaw forward so rotation doesn't explode / snap.
                            forward = _lastValidYawForward;
                        }
                    }

                    TheTarget.rotation = Quaternion.LookRotation(forward, worldUp);
                }
            }

            if (VehicleMode)
            {
                UpdateVehicleVisuals(sp, worldPos, worldUp, hasWorldTangent ? worldTan : TheTarget.forward);
            }
        }

        protected virtual void UpdateVehicleTravelDirection(float nextT)
        {
            if (!_hasPreviousVehicleT)
            {
                _previousVehicleT = nextT;
                _hasPreviousVehicleT = true;
                return;
            }

            float delta = nextT - _previousVehicleT;
            if (LoopSpline)
            {
                if (delta > 0.5f)
                {
                    delta -= 1f;
                }
                else if (delta < -0.5f)
                {
                    delta += 1f;
                }
            }

            if (Mathf.Abs(delta) > 0.0001f)
            {
                _vehicleTravelDirection = Mathf.Sign(delta);
            }

            _previousVehicleT = nextT;
        }

        protected virtual void UpdateVehicleVisuals(Spline sp, Vector3 worldPosition, Vector3 worldUp, Vector3 worldTangent)
        {
            CacheVehicleVisualDefaults();

            float steerAngle = CalculateVehicleSteerAngle(sp, worldUp, worldTangent);
            ApplyVehicleWheelSteer(steerAngle);
            ApplyVehicleBumps(sp);
            ApplyTwoWheelLean(steerAngle);
            UpdateVehicleWheelRotatorSpeed(worldPosition);
        }

        protected virtual void CacheVehicleVisualDefaults()
        {
            bool sameReferences =
                _vehicleVisualsCached &&
                _cachedFrontLeftWheel == FrontLeftWheel &&
                _cachedFrontRightWheel == FrontRightWheel &&
                _cachedFrontAxleRoot == FrontAxleRoot &&
                _cachedRearAxleRoot == RearAxleRoot &&
                _cachedVehicleBodyRoot == VehicleBodyRoot &&
                _cachedTwoWheelFrontSteerRoot == TwoWheelFrontSteerRoot &&
                _cachedTwoWheelLeanRoot == TwoWheelLeanRoot;

            if (sameReferences)
            {
                return;
            }

            _cachedFrontLeftWheel = FrontLeftWheel;
            _cachedFrontRightWheel = FrontRightWheel;
            _cachedFrontAxleRoot = FrontAxleRoot;
            _cachedRearAxleRoot = RearAxleRoot;
            _cachedVehicleBodyRoot = VehicleBodyRoot;
            _cachedTwoWheelFrontSteerRoot = TwoWheelFrontSteerRoot;
            _cachedTwoWheelLeanRoot = TwoWheelLeanRoot;

            if (FrontLeftWheel != null)
            {
                _frontLeftWheelBaseLocalRotation = FrontLeftWheel.localRotation;
            }

            if (FrontRightWheel != null)
            {
                _frontRightWheelBaseLocalRotation = FrontRightWheel.localRotation;
            }

            if (FrontAxleRoot != null)
            {
                _frontAxleBaseLocalPosition = FrontAxleRoot.localPosition;
            }

            if (RearAxleRoot != null)
            {
                _rearAxleBaseLocalPosition = RearAxleRoot.localPosition;
            }

            if (VehicleBodyRoot != null)
            {
                _vehicleBodyBaseLocalPosition = VehicleBodyRoot.localPosition;
                _vehicleBodyBaseLocalRotation = VehicleBodyRoot.localRotation;
            }

            if (TwoWheelFrontSteerRoot != null)
            {
                _twoWheelFrontSteerBaseLocalRotation = TwoWheelFrontSteerRoot.localRotation;
            }

            if (TwoWheelLeanRoot != null)
            {
                _twoWheelLeanBaseLocalRotation = TwoWheelLeanRoot.localRotation;
            }

            _vehicleVisualsCached = true;
        }

        protected virtual float CalculateVehicleSteerAngle(Spline sp, Vector3 worldUp, Vector3 worldTangent)
        {
            if (sp == null || worldTangent.sqrMagnitude <= 1e-6f)
            {
                return 0f;
            }

            Vector3 currentForward = Vector3.ProjectOnPlane(worldTangent, worldUp);
            if (currentForward.sqrMagnitude <= 1e-6f)
            {
                return 0f;
            }

            float travelSign = Mathf.Approximately(_vehicleTravelDirection, 0f) ? 1f : Mathf.Sign(_vehicleTravelDirection);
            float lookAheadT = GetTAtSplineDistanceOffset(sp, t, WheelSteerLookAheadDistance * travelSign);
            Vector3 lookAheadLocalTan = (Vector3)sp.EvaluateTangent(lookAheadT);
            Vector3 lookAheadWorldTan = TheSpline.transform.TransformVector(lookAheadLocalTan);
            Vector3 lookAheadForward = Vector3.ProjectOnPlane(lookAheadWorldTan, worldUp);

            if (lookAheadForward.sqrMagnitude <= 1e-6f)
            {
                return 0f;
            }

            float signedYaw = Vector3.SignedAngle(currentForward.normalized, lookAheadForward.normalized, worldUp.normalized);
            return Mathf.Clamp(signedYaw * WheelSteerSensitivity, -MaxWheelSteerAngle, MaxWheelSteerAngle);
        }

        protected virtual void ApplyVehicleWheelSteer(float steerAngle)
        {
            if (VehicleWheelLayout == FPSplineVehicleWheelLayout.FourWheel && FrontLeftWheel != null)
            {
                FrontLeftWheel.localRotation = _frontLeftWheelBaseLocalRotation *
                                               Quaternion.AngleAxis(steerAngle * FrontLeftWheelSteerMultiplier, Vector3.up);
            }

            if (VehicleWheelLayout == FPSplineVehicleWheelLayout.FourWheel && FrontRightWheel != null)
            {
                FrontRightWheel.localRotation = _frontRightWheelBaseLocalRotation *
                                                Quaternion.AngleAxis(steerAngle * FrontRightWheelSteerMultiplier, Vector3.up);
            }

            ApplyTwoWheelFrontSteer(steerAngle);
        }

        protected virtual void ApplyTwoWheelFrontSteer(float steerAngle)
        {
            if (TwoWheelFrontSteerRoot == null)
            {
                return;
            }

            if (VehicleWheelLayout != FPSplineVehicleWheelLayout.TwoWheel)
            {
                TwoWheelFrontSteerRoot.localRotation = _twoWheelFrontSteerBaseLocalRotation;
                return;
            }

            Vector3 steerAxis = TwoWheelFrontSteerAxis.sqrMagnitude > 1e-6f
                ? TwoWheelFrontSteerAxis.normalized
                : Vector3.up;

            TwoWheelFrontSteerRoot.localRotation = _twoWheelFrontSteerBaseLocalRotation *
                                                   Quaternion.AngleAxis(steerAngle * TwoWheelFrontSteerMultiplier, steerAxis);
        }

        protected virtual void ApplyTwoWheelLean(float steerAngle)
        {
            Transform leanRoot = TwoWheelLeanRoot != null ? TwoWheelLeanRoot : VehicleBodyRoot;
            if (leanRoot == null)
            {
                return;
            }

            if (VehicleWheelLayout != FPSplineVehicleWheelLayout.TwoWheel || !UseTwoWheelLean)
            {
                if (TwoWheelLeanRoot != null)
                {
                    TwoWheelLeanRoot.localRotation = _twoWheelLeanBaseLocalRotation;
                }
                return;
            }

            Vector3 leanAxis = TwoWheelLeanAxis.sqrMagnitude > 1e-6f
                ? TwoWheelLeanAxis.normalized
                : Vector3.forward;

            float leanAngle = Mathf.Clamp(
                steerAngle * TwoWheelLeanMultiplier,
                -MaxTwoWheelLeanAngle,
                MaxTwoWheelLeanAngle);

            if (TwoWheelLeanRoot != null)
            {
                TwoWheelLeanRoot.localRotation = _twoWheelLeanBaseLocalRotation *
                                                 Quaternion.AngleAxis(leanAngle, leanAxis);
            }
            else
            {
                leanRoot.localRotation = leanRoot.localRotation * Quaternion.AngleAxis(leanAngle, leanAxis);
            }
        }

        protected virtual void UpdateVehicleWheelRotatorSpeed(Vector3 worldPosition)
        {
            if (!VehicleMode || !SyncVehicleWheelRotatorSpeed || VehicleWheelRotators == null)
            {
                return;
            }

            if (_paused || _stopped)
            {
                ApplyVehicleWheelRotatorSpeed(0f);
                ResetVehicleWheelRotatorSpeedSample();
                return;
            }

            float now = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;
            if (!_hasVehicleWheelRotatorSpeedSample)
            {
                _previousVehicleWheelRotatorWorldPosition = worldPosition;
                _previousVehicleWheelRotatorSampleTime = now;
                _hasVehicleWheelRotatorSpeedSample = true;
                ApplyVehicleWheelRotatorSpeed(0f);
                return;
            }

            float deltaTime = now - _previousVehicleWheelRotatorSampleTime;
            float degreesPerSecond = 0f;
            if (deltaTime > 0.0001f)
            {
                float worldUnitsPerSecond = Vector3.Distance(worldPosition, _previousVehicleWheelRotatorWorldPosition) / deltaTime;
                degreesPerSecond = worldUnitsPerSecond * CalculateVehicleWheelDegreesPerWorldUnit() * VehicleWheelSpinSpeedMultiplier;
            }

            _previousVehicleWheelRotatorWorldPosition = worldPosition;
            _previousVehicleWheelRotatorSampleTime = now;

            ApplyVehicleWheelRotatorSpeed(degreesPerSecond);
        }

        protected virtual float CalculateVehicleWheelDegreesPerWorldUnit()
        {
            if (VehicleWheelSpinSpeedMode == FPSplineVehicleWheelSpinSpeedMode.TireDiameter)
            {
                float circumference = Mathf.PI * Mathf.Max(0.0001f, VehicleWheelDiameter);
                return 360f / circumference;
            }

            return Mathf.Max(0f, VehicleWheelDegreesPerWorldUnit);
        }

        protected virtual void ApplyVehicleWheelRotatorSpeed(float degreesPerSecond)
        {
            if (!VehicleMode || !SyncVehicleWheelRotatorSpeed || VehicleWheelRotators == null)
            {
                return;
            }

            float clampedSpeed = Mathf.Max(0f, degreesPerSecond);
            bool movingForward = _vehicleTravelDirection >= 0f;
            if (InvertWheelRotatorDirection)
            {
                movingForward = !movingForward;
            }

            for (int i = 0; i < VehicleWheelRotators.Count; i++)
            {
                var rotator = VehicleWheelRotators[i];
                if (rotator == null) continue;

                if (ForceWheelRotatorsContinuousSpeedMode)
                {
                    rotator.SetContinuousSpeedMode(true);
                }

                if (SyncWheelRotatorDirection)
                {
                    rotator.SetDirection(movingForward);
                }

                rotator.SetDegreesPerSecond(clampedSpeed);
            }
        }

        protected virtual void ResetVehicleWheelRotatorSpeedSample()
        {
            _hasVehicleWheelRotatorSpeedSample = false;
            _previousVehicleWheelRotatorWorldPosition = Vector3.zero;
            _previousVehicleWheelRotatorSampleTime = 0f;
        }

        protected virtual void ApplyVehicleBumps(Spline sp)
        {
            if (sp == null) return;

            float frontOffset = 0f;
            float rearOffset = 0f;
            bool frontBumpActive = false;
            bool rearBumpActive = false;

            if (VehicleBumpZones != null && VehicleBumpZones.Count > 0)
            {
                float frontT = GetTAtSplineDistanceOffset(sp, t, FrontAxleSplineOffset);
                float rearT = GetTAtSplineDistanceOffset(sp, t, RearAxleSplineOffset);

                frontOffset = EvaluateVehicleBumpOffset(frontT, true, out frontBumpActive);
                rearOffset = EvaluateVehicleBumpOffset(rearT, false, out rearBumpActive);
            }

            UpdateVehicleBumpEvents(frontBumpActive, rearBumpActive);

            if (FrontAxleRoot != null)
            {
                FrontAxleRoot.localPosition = _frontAxleBaseLocalPosition + Vector3.up * frontOffset;
            }

            if (RearAxleRoot != null)
            {
                RearAxleRoot.localPosition = _rearAxleBaseLocalPosition + Vector3.up * rearOffset;
            }

            ApplyVehicleBodyBumpMotion(frontOffset, rearOffset);
        }

        protected virtual void ApplyVehicleBodyBumpMotion(float frontOffset, float rearOffset)
        {
            if (VehicleBodyRoot == null)
            {
                return;
            }

            if (!UseVehicleBodyBumpMotion)
            {
                VehicleBodyRoot.localPosition = _vehicleBodyBaseLocalPosition;
                VehicleBodyRoot.localRotation = _vehicleBodyBaseLocalRotation;
                return;
            }

            float averageLift = (frontOffset + rearOffset) * 0.5f * VehicleBodyHeightMultiplier;
            float wheelbase = GetVehicleBodyWheelbase();
            float pitchAngle = 0f;

            if (wheelbase > 0.0001f)
            {
                pitchAngle = Mathf.Atan2(frontOffset - rearOffset, wheelbase) * Mathf.Rad2Deg;
                pitchAngle = Mathf.Clamp(
                    pitchAngle * VehicleBodyPitchMultiplier,
                    -MaxVehicleBodyPitchAngle,
                    MaxVehicleBodyPitchAngle);
            }

            Vector3 pitchAxis = VehicleBodyPitchAxis.sqrMagnitude > 1e-6f
                ? VehicleBodyPitchAxis.normalized
                : Vector3.right;

            VehicleBodyRoot.localPosition = _vehicleBodyBaseLocalPosition + Vector3.up * averageLift;
            VehicleBodyRoot.localRotation = _vehicleBodyBaseLocalRotation * Quaternion.AngleAxis(pitchAngle, pitchAxis);
        }

        protected virtual float GetVehicleBodyWheelbase()
        {
            if (VehicleBodyWheelbase > 0.0001f)
            {
                return VehicleBodyWheelbase;
            }

            return Mathf.Abs(FrontAxleSplineOffset - RearAxleSplineOffset);
        }

        protected virtual float EvaluateVehicleBumpOffset(float axleT, bool frontAxle)
        {
            return EvaluateVehicleBumpOffset(axleT, frontAxle, out _);
        }

        protected virtual float EvaluateVehicleBumpOffset(float axleT, bool frontAxle, out bool bumpActive)
        {
            float offset = 0f;
            bumpActive = false;

            for (int i = 0; i < VehicleBumpZones.Count; i++)
            {
                var zone = VehicleBumpZones[i];
                if (zone == null || zone.HalfWidthT <= 0f) continue;
                if (frontAxle && !zone.AppliesToFront) continue;
                if (!frontAxle && !zone.AppliesToRear) continue;

                float distanceT = Mathf.Abs(axleT - zone.CenterT);
                if (LoopSpline)
                {
                    distanceT = Mathf.Min(distanceT, 1f - distanceT);
                }

                if (distanceT > zone.HalfWidthT) continue;

                bumpActive = true;
                float profileT = GetVehicleBumpProfileT(zone, axleT);
                float profileValue = zone.Profile != null ? zone.Profile.Evaluate(profileT) : 1f;
                offset += profileValue * zone.HeightOffset * VehicleBumpHeightMultiplier;
            }

            return offset;
        }

        protected virtual void UpdateVehicleBumpEvents(bool frontBumpActive, bool rearBumpActive)
        {
            if (frontBumpActive && !_frontVehicleBumpActive)
            {
                OnFrontVehicleBump?.Invoke();
            }

            if (rearBumpActive && !_rearVehicleBumpActive)
            {
                OnRearVehicleBump?.Invoke();
            }

            _frontVehicleBumpActive = frontBumpActive;
            _rearVehicleBumpActive = rearBumpActive;
        }

        protected virtual float GetVehicleBumpProfileT(FPSplineVehicleBumpZone zone, float sampleT)
        {
            float centerT = Mathf.Clamp01(zone.CenterT);
            float shiftedSampleT = sampleT;

            if (LoopSpline)
            {
                float delta = Mathf.DeltaAngle(centerT * 360f, sampleT * 360f) / 360f;
                shiftedSampleT = centerT + delta;
            }

            return Mathf.InverseLerp(centerT - zone.HalfWidthT, centerT + zone.HalfWidthT, shiftedSampleT);
        }

        protected virtual float GetTAtSplineDistanceOffset(Spline sp, float fromT, float distanceOffset)
        {
            if (sp == null || Mathf.Approximately(distanceOffset, 0f))
            {
                return Mathf.Clamp01(fromT);
            }

            if (LoopSpline)
            {
                float length = sp.GetLength();
                if (length > 0.0001f)
                {
                    return Mathf.Repeat(fromT + distanceOffset / length, 1f);
                }
            }

            sp.GetPointAtLinearDistance(Mathf.Clamp01(fromT), distanceOffset, out float resultT);
            return Mathf.Clamp01(resultT);
        }

        protected virtual Vector3 EvaluateVehicleWorldPosition(float sampleT)
        {
            if (TheSpline == null || TheSpline.Spline == null)
            {
                return transform.position;
            }

            Vector3 localPos = (Vector3)TheSpline.Spline.EvaluatePosition(Mathf.Clamp01(sampleT));
            return TheSpline.transform.TransformPoint(localPos);
        }

        protected virtual void OnValidate()
        {
            t = Mathf.Clamp01(t);
            pingPongValue = Mathf.Max(0f, pingPongValue);
            MaxWheelSteerAngle = Mathf.Max(0f, MaxWheelSteerAngle);
            WheelSteerLookAheadDistance = Mathf.Max(0.0001f, WheelSteerLookAheadDistance);
            if (TwoWheelFrontSteerAxis.sqrMagnitude <= 1e-6f)
            {
                TwoWheelFrontSteerAxis = Vector3.up;
            }
            if (TwoWheelLeanAxis.sqrMagnitude <= 1e-6f)
            {
                TwoWheelLeanAxis = Vector3.forward;
            }
            MaxTwoWheelLeanAngle = Mathf.Max(0f, MaxTwoWheelLeanAngle);
            VehicleWheelDiameter = Mathf.Max(0.0001f, VehicleWheelDiameter);
            VehicleWheelDegreesPerWorldUnit = Mathf.Max(0f, VehicleWheelDegreesPerWorldUnit);
            VehicleWheelSpinSpeedMultiplier = Mathf.Max(0f, VehicleWheelSpinSpeedMultiplier);
            VehicleBodyWheelbase = Mathf.Max(0f, VehicleBodyWheelbase);
            MaxVehicleBodyPitchAngle = Mathf.Max(0f, MaxVehicleBodyPitchAngle);
            if (VehicleBodyPitchAxis.sqrMagnitude <= 1e-6f)
            {
                VehicleBodyPitchAxis = Vector3.right;
            }
            VehicleBumpGizmoSegments = Mathf.Max(2, VehicleBumpGizmoSegments);
            VehicleBumpGizmoSize = Mathf.Max(0.001f, VehicleBumpGizmoSize);

            if (VehicleBumpZones != null)
            {
                for (int i = 0; i < VehicleBumpZones.Count; i++)
                {
                    var zone = VehicleBumpZones[i];
                    if (zone == null) continue;

                    zone.CenterT = Mathf.Clamp01(zone.CenterT);
                    zone.HalfWidthT = Mathf.Max(0.0001f, zone.HalfWidthT);
                    if (zone.Profile == null)
                    {
                        zone.Profile = new AnimationCurve(
                            new Keyframe(0f, 0f),
                            new Keyframe(0.5f, 1f),
                            new Keyframe(1f, 0f));
                    }
                }
            }

            if (SortVehicleBumpZonesByT)
            {
                SortVehicleBumpZones();
            }

            _vehicleVisualsCached = false;
        }

        protected virtual void OnDrawGizmosSelected()
        {
            if (TheSpline == null || TheSpline.Spline == null) return;
            if (!VehicleMode) return;

            var sp = TheSpline.Spline;

            if (DrawVehicleBumpGizmos && VehicleBumpZones != null)
            {
                Gizmos.color = VehicleBumpGizmoColor;

                for (int zoneIndex = 0; zoneIndex < VehicleBumpZones.Count; zoneIndex++)
                {
                    var zone = VehicleBumpZones[zoneIndex];
                    if (zone == null) continue;

                    float startT = zone.CenterT - zone.HalfWidthT;
                    float endT = zone.CenterT + zone.HalfWidthT;
                    Vector3 previous = EvaluateVehicleWorldPosition(NormalizeGizmoT(startT));

                    for (int i = 1; i <= VehicleBumpGizmoSegments; i++)
                    {
                        float segmentT = Mathf.Lerp(startT, endT, i / (float)VehicleBumpGizmoSegments);
                        Vector3 current = EvaluateVehicleWorldPosition(NormalizeGizmoT(segmentT));
                        Gizmos.DrawLine(previous, current);
                        previous = current;
                    }

                    Vector3 center = EvaluateVehicleWorldPosition(zone.CenterT);
                    Vector3 worldUp = TheSpline.transform.TransformDirection(TransformUp);
                    if (worldUp.sqrMagnitude <= 1e-6f)
                    {
                        worldUp = Vector3.up;
                    }

                    Gizmos.DrawWireSphere(center, VehicleBumpGizmoSize);
                    Gizmos.DrawLine(center, center + worldUp.normalized * zone.HeightOffset * VehicleBumpHeightMultiplier);
                }
            }

            if (DrawVehicleAxleGizmos)
            {
                Gizmos.color = VehicleAxleGizmoColor;
                Vector3 front = EvaluateVehicleWorldPosition(GetTAtSplineDistanceOffset(sp, t, FrontAxleSplineOffset));
                Vector3 rear = EvaluateVehicleWorldPosition(GetTAtSplineDistanceOffset(sp, t, RearAxleSplineOffset));
                Gizmos.DrawWireSphere(front, VehicleBumpGizmoSize * 0.75f);
                Gizmos.DrawWireCube(rear, Vector3.one * VehicleBumpGizmoSize * 1.25f);
                Gizmos.DrawLine(front, rear);
            }
        }

        protected virtual float NormalizeGizmoT(float value)
        {
            return LoopSpline ? Mathf.Repeat(value, 1f) : Mathf.Clamp01(value);
        }
    }
}
