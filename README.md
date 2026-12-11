# FP Animation

FP Animation is a Unity package of animation utilities for FuzzPhyte projects.
It collects small runtime systems for clip injection, IK, spline movement, Timeline
markers, and environment profile blending.

The package was split out from FP Utility so animation-specific systems can evolve
without forcing every utility consumer to pull in animation, rigging, spline, and
Timeline dependencies.

## What It Provides

- `FPAnimationInjector`: Playables-based runtime animation clip injection.
- `IAnimInjection` and `FPAnimationData`: shared API/data for animation injection calls.
- `FPIKManager`: head, hand, and foot IK support using Animator IK or Unity Animation Rigging constraints.
- `FPSplineFollower`: moves a target along a `SplineContainer`.
- `FPSplineFollowTrack` and `FPSplineFollowClip`: Timeline track/clip support for spline movement.
- `FPSplineCommandMarker` and `FPSplineFollowerReceiver`: Timeline marker commands for pause, resume, speed, warp, and spline swaps.
- `FPActivationTrack`, `FPActivationMarker`, and `FPActivationReceiver`: marker-based GameObject activation/deactivation with editor scrub support.
- `FPActivationEventTrack`, `FPActivationEvent`, and `FPActivationEventReceiver`: Timeline markers that invoke a scene object's UnityEvent during playback.
- `FP_EnvironmentProfile`, `FP_EnvironmentSystem`, and `FP_EnvironmentBinder`: runtime environment profile application and blending.
- `FP_SkyboxBlender`: runtime cubemap skybox blending helper.
- Editor tooling for IK inspectors, Timeline marker visuals, and activation marker scrubbing.

## Requirements

- Unity `6000.3.0f1` or newer, based on `package.json`.
- `com.fuzzphyte.utility`.
- Unity packages listed in `package.json`:
  - `com.unity.mathematics`
  - `com.unity.textmeshpro`
  - `com.unity.shadergraph`
  - `com.unity.splines`
  - `com.unity.timeline`
  - `com.unity.animation.rigging`

See [Installation~/Dependencies.md](Installation~/Dependencies.md) for the FP Utility dependency note.

## Runtime Architecture

### Animation Injection

`FPAnimationInjector` injects one animation clip over an Animator's existing
controller by building a two-input PlayableGraph:

- input `0`: the Animator's current RuntimeAnimatorController
- input `1`: the injected `AnimationClipPlayable`

The injected layer can fade in/out, use an `AvatarMask`, run additively, play at a
custom speed, and either return to the original controller or hold/loop until stopped.

Use it when you want to temporarily play a gesture, reaction, command animation, or
Timeline-triggered clip without replacing the Animator Controller.

```csharp
using FuzzPhyte.Utility.Animation;
using UnityEngine;

public class WaveTrigger : MonoBehaviour
{
    public FPAnimationInjector Injector;
    public AnimationClip WaveClip;

    public void PlayWave()
    {
        Injector.PlayClip(WaveClip, fadeIn: 0.15f, fadeOut: 0.2f, targetWeight: 1f);
    }

    public void StopWave()
    {
        Injector.StopActiveInjection(0.1f);
    }
}
```

`FPAnimationData` can be used when a single struct is easier to pass around than
the full method argument list.

### IK Manager

`FPIKManager` supports two IK providers:

- `AnimatorIK`: uses Unity's `OnAnimatorIK` callbacks.
- `AnimationRigging`: uses Unity Animation Rigging constraints.

Feature areas:

- Head look-at tracking.
- Distributed body/head aim using spine, chest, neck, and head `MultiAimConstraint` references.
- Left and right hand IK.
- Left and right foot IK, including knee hints and independent foot weights.
- Two-bone arm and leg constraints for rigging-based setups.
- Reach, angular, distance, and lateral weighting.
- Scene gizmos for head cones, hand targets, and body aim weights.

Common setup:

1. Add `FPIKManager` to the animated character.
2. Assign `IKAnimator`.
3. Set `IKActive`.
4. Choose `IKProvider`.
5. Assign `TrackingLookAtPosition` and `RelativePivotPos` for head IK.
6. Assign hand targets/hints and constraints when using hand IK.
7. Assign foot targets/knee hints and constraints when using foot IK.
8. Use the custom inspector to reveal only the relevant sections.

For Animation Rigging mode, make sure your character has the relevant rig and
constraint components already set up in the scene.

Foot rigging setup:

1. Add one `Two Bone IK Constraint` for each leg under the character's `Rig`.
2. Set each constraint's Root/Mid/Tip to upper leg/lower leg/foot.
3. Create and assign a target and knee-hint transform on each constraint. For bicycle animation,
   parent each target to its matching pedal so it follows the crank, while keeping
   each knee hint in a stable forward-facing location relative to the rider or bicycle.
4. Enable `Use Foot IK`, then enable the required right and left feet.
5. Assign those same targets, knee hints, and leg constraints in `FPIKManager`.
6. Start with each foot weight at `1`, then tune `Foot IK Speed`, target orientation,
   and offset options for the animation blend you want. Animator IK setups can also
   tune `Foot Reach Proximity Max`.

The target transform controls both foot position and rotation. Use the rig offset
toggles when an authored foot-to-pedal pose should be retained instead of matching
the target transform exactly.

### Spline Movement

`FPSplineFollower` moves a target transform along a Unity `SplineContainer`.

Core fields:

- `TheSpline`: the spline container.
- `TheTarget`: the transform to move.
- `t`: normalized spline position from `0` to `1`.
- `TimelineControl`: if true, Timeline drives `t`; otherwise `Update()` advances it.
- `OrientToTangent`: rotates the target to face the spline tangent.
- `OrientToTangentYawOnly`: removes pitch from tangent rotation.
- `LoopSpline`: wraps back to zero when free-running reaches the end.
- `VehicleMode`: optionally applies spline-derived wheel steering and axle bump visuals.

Free-running setup:

```csharp
var follower = GetComponent<FPSplineFollower>();
follower.TimelineControl = false;
follower.NormalizedSpeedPerSecond = 0.2f;
follower.LoopSpline = true;
```

Timeline setup:

1. Add `FPSplineFollower` to the object or controller that owns the movement.
2. Assign `TheSpline` and `TheTarget`.
3. Add an `FP Spline Follow Track` to a Timeline.
4. Bind the track to the `FPSplineFollower`.
5. Add `FPSplineFollowClip` clips to drive `StartT`, `EndT`, and `ProgressCurve`.

Vehicle visual setup:

1. Enable `VehicleMode`.
2. Leave `VehicleWheelLayout` as `FourWheel` for the existing car behavior, or switch to `TwoWheel` for bicycle/moped visuals.
3. Assign `FrontLeftWheel` and `FrontRightWheel` if the front wheel visuals should steer.
4. For two-wheel vehicles, assign `TwoWheelFrontSteerRoot` for fork/handlebar steering and optionally `TwoWheelLeanRoot`.
5. Tune `WheelSteerLookAheadDistance`, `MaxWheelSteerAngle`, and the steer/lean multipliers.
6. Add any misc spinning wheel visuals to `VehicleWheelRotators` if they use `FP_RotateAroundAxis`.
7. Set `VehicleWheelSpinSpeedMode` to `TireDiameter` and enter `VehicleWheelDiameter` for physically scaled spin.
8. Use `InvertWheelRotatorDirection` if the visual wheel spin is backwards.
9. Tune `VehicleWheelSpinSpeedMultiplier` or switch to `VehicleWheelDegreesPerWorldUnit` for art-directed spin.
10. Assign `FrontAxleRoot` and/or `RearAxleRoot` if bump zones should offset axle visuals.
11. Assign `VehicleBodyRoot` if front/rear axle bump offsets should lift and pitch the vehicle body.
12. Tune `VehicleBodyPitchMultiplier`, `MaxVehicleBodyPitchAngle`, and `VehicleBodyHeightMultiplier`.
13. Wire `OnFrontVehicleBump` and/or `OnRearVehicleBump` if entering a bump zone should trigger effects.
14. Add `VehicleBumpZones`; zones are sorted by `CenterT` in the inspector.
15. Use the selected-object Gizmos to align bump zone centers/ranges and axle samples with scene geometry.

For two-wheel setups, place `FP_RotateAroundAxis` on wheel spin transforms that
are children of the fork/lean roots. Avoid assigning the same transform as both a
wheel rotator and `TwoWheelFrontSteerRoot`, `TwoWheelLeanRoot`, or
`VehicleBodyRoot`, because those roots receive steering/lean/body rotations.

Vehicle bump zones are pure follower-derived visuals. They do not move the target
off the spline and do not require Timeline marker commands; Timeline clips drive
`t` as usual, and steering/bumps are evaluated from that current spline position.
Listed `FP_RotateAroundAxis` wheel rotators receive a degrees-per-second value
derived from current world movement speed. In tire-diameter mode the conversion is
based on tire circumference, so held spline positions produce zero visual spin and
follower speed changes automatically update wheel rotation speed.
When `VehicleBodyRoot` is assigned, front and rear bump offsets also drive body
height and pitch, approximating front lift around the rear axle and rear lift
around the front axle.
`OnFrontVehicleBump` and `OnRearVehicleBump` fire once when their axle enters an
applicable bump zone, then arm again after that axle leaves all matching zones.
`VehicleWheelLayout` defaults to `FourWheel`; two-wheel fork steering and lean
only run when the layout is set to `TwoWheel`.

### Spline Timeline Commands

`FPSplineCommandMarker` sends marker commands to an `FPSplineFollowerReceiver`.

Supported commands:

- `Pause`
- `Resume`
- `Stop`
- `Unstop`
- `SetSpeedMultiplier`
- `WarpToT`
- `SetT`
- `NewSpline`

Markers can optionally pass an `AnimationClip` to the follower's Animator. If that
Animator has an `FPAnimationInjector`, the command can inject the clip while the
spline movement pauses, resumes, or stops.

For `NewSpline`, populate `FPSplineFollowerReceiver.OrderedSplineContainers` and
use `SplineContainerIndex` on the marker.

### Activation Timeline Markers

`FPActivationTrack` is a marker track for GameObject activation state.

- Add an `FPActivationTrack` to a Timeline.
- Add `FPActivationMarker` markers.
- Set each marker to `Activate` or `Deactivate`.
- Bind the target through the track binding or use `OverrideTarget`.
- Add an `FPActivationReceiver` and assign its `Director`.

During playback, an `FPActivationTrack` can deliver an `Activate` marker to an
inactive bound receiver. The receiver can live on the object it activates. The
Playable Director must stay active to advance the Timeline.

The editor scrub driver rebuilds target activation at the current playhead time.
Targets changed by the activation preview return to their pre-preview active state
when the Timeline switches away from the inspected director, closes, or enters Play Mode.

### Timeline Event Markers

1. Add `FP Activation Event Receiver` to the GameObject that should receive the event.
2. Configure the receiver's **On Activation Event** listeners in the Inspector.
3. Add an `FP Activation Event Track` to the Timeline and bind it to the receiver.
4. Add an `FP Activation Event` marker at each time the event should fire. It appears as a yellow triangle.

Each marker on the track invokes the same UnityEvent. Use a receiver and track for
each distinct callback setup. Markers fire when playback reaches them in Play Mode,
including on subsequent loops. Timeline scrubbing and editor preview leave the event alone.

### Diagnosing Activation During Play Mode

Enable **Log Notifications** on the corresponding receiver and play across the marker.
`FPActivationReceiver` reports the command, the resolved GameObject, and both `activeSelf`
and `activeInHierarchy`. If `activeSelf` is true and `activeInHierarchy` is false, check
the target's parents. With **Use Track Binding Target** enabled, the binding's GameObject
is the target. To activate a different object, disable it and assign **Override Target**.

`FPActivationEventReceiver` reports which binding it received and whether it invoked
**On Activation Event**. Its listener count covers the slots configured in the Inspector.
If you get no marker log, check that the track is unmuted and bound to the correct receiver
and that the Playable Director is playing across the marker rather than only evaluating a time.

### Environment Profiles

The environment system provides runtime rendering profile swaps and blends.

Create assets from:

- `FuzzPhyte/Utility/Rendering/Environment Profile`
- `FuzzPhyte/Utility/Rendering/SystemData`

`FP_EnvironmentProfile` contains:

- skybox cubemap or material
- ambient settings
- reflection settings
- optional fog
- key light definition
- additional light definitions
- optional global URP `VolumeProfile`

`FP_EnvironmentSystem` applies or blends profiles:

```csharp
using FuzzPhyte.Utility.Animation.Environment;
using UnityEngine;

public class EnvironmentSwapExample : MonoBehaviour
{
    public FP_EnvironmentSystem System;
    public FP_EnvironmentProfile DayProfile;
    public FP_EnvironmentProfile NightProfile;

    public void ApplyDay()
    {
        System.ApplyProfile(DayProfile);
    }

    public void BlendToNight()
    {
        System.BlendToProfile(NightProfile, 1.5f);
    }
}
```

`FP_EnvironmentBinder` can apply a profile when its GameObject is enabled, or blend
to an action profile through `TriggerApplyActionProfile()`.

For cubemap blending, assign `SkyboxSingleCubemapMaterial` and `SkyboxBlendMaterial`
on `FP_EnvironmentSystemData`. The blend shader/material must expose `_CubeA`,
`_CubeB`, and `_Blend`.

## Samples

Import `Samples~/SamplesURP` through Unity Package Manager.

Included sample areas:

- `IK`: test character, controllers, and `testAnim.unity`.
- `FollowSpline`: spline-follow Timeline sample and animation clips.
- `Environment`: environment profile assets, skybox materials, URP volume asset, and `EnvironmentSample.unity`.

The skybox sample readme credits original raw skybox images from the 3DWorld GitHub
repository by user `fegennari`.

## Editor Tools

Editor scripts include:

- `FPIKManagerEditor`: custom inspector for IK setup.
- `FPSplineCommandMarkerEditor`: color/icon Timeline marker drawing for spline commands.
- `FPActivationMarkerEditor`: custom marker inspector.
- `FPActivationMarkerDrawer`: Timeline marker drawing for activation commands.
- `FPActivationTimelineScrubDriver`: editor update hook that rebuilds activation state during Timeline scrubbing.

## Extending

Use the package as a set of focused building blocks:

- Add new command marker types when a Timeline needs to drive more than spline state.
- Derive custom spline followers if your path movement needs custom orientation or gating.
- Wrap `IAnimInjection` when higher-level systems need to request gestures without knowing about Playables.
- Create project-specific environment profiles and binders for scene regions, gameplay phases, or Timeline events.
- Keep environment profile assets data-only; place scene references on systems, binders, or receivers.

## Dependencies

Please see [package.json](package.json) for Unity package dependencies.

Runtime assembly references:

- `com.fuzzphyte.utility`
- `Unity.Animation.Rigging`
- `Unity.Splines`
- `Unity.Mathematics`
- `Unity.Timeline`
- `Unity.RenderPipelines.Core.Runtime`

Environment assembly references:

- `com.fuzzphyte.utility`
- `com.fuzzphyte.utility.fpsystem`
- `Unity.RenderPipelines.Core.Runtime`

## License Notes

See [LICENSE.md](LICENSE.md) for details.

## Contact

- [John Shull](mailto:JShull@fuzzphyte.com)
