# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [0.6.0] - 2026-12-10

### 0.6.0 Added

- Added Timeline event markers and a GameObject receiver with an Inspector-configurable UnityEvent.
- Added opt-in Play Mode notification logging for both activation receivers.
- `FPIKManager` and `FPIKManagerEditor` now support independently configurable
  left and right foot IK through Animator IK or Animation Rigging two-bone leg constraints.
- Added foot targets, knee hints, per-foot weights, rig offset controls, and foot gizmos.
- Documented bicycle pedal target and leg rig setup.

### 0.6.0 Changed

- Displayed Timeline event markers as yellow triangles.

### 0.6.0 Fixed

- Delivered activation markers during runtime playback when the bound receiver's GameObject is inactive.
- Restored GameObject activation state after leaving the inspected Timeline or entering Play Mode.

## [0.5.0] - 2026-07-07

### 0.5.0 Added

- [@JShull](https://github.com/jshull).
  - FPSplineFollower.cs
    - Added optional vehicle visual mode for spline followers
    - Added spline-derived front wheel steering controls
    - Added two-wheel vehicle layout support with optional fork steering and lean visuals
    - Prevented two-wheel layout from writing car-style front wheel steering rotations
    - Added `FP_RotateAroundAxis` wheel rotator speed sync driven by follower movement
    - Added tire-diameter based wheel spin conversion and rotator direction inversion
    - Added front/rear axle derived vehicle body lift and pitch controls
    - Added front and rear axle bump enter UnityEvents
    - Added ordered front/rear axle bump zones with configurable profiles
    - Added selected-object Gizmos for vehicle bump zones and axle sample locations
  - FP_RotateAroundAxis.cs
    - Added public setters for degrees-per-second and continuous-speed mode
  - FPSplineFollowerEditor.cs
    - Added a custom inspector that hides vehicle-only fields unless `VehicleMode` is enabled
    - Hid two-wheel-only fields unless `VehicleWheelLayout` is set to `TwoWheel`
  - README.md
    - Documented vehicle visual setup for spline followers

## [0.4.1] - 2026-03-24

### 0.4.1 Changed

- [@JShull](https://github.com/jshull).
  - FPActivationTimelineScrubDriver.cs
  - FP_EnvironmentBinder.cs
  - FPIKManager.cs
  - FPActivationReceiver.cs
    - Updated legacy object lookup calls to newer Unity search APIs
    - Switched activation receiver target tracking away from instance IDs to entity IDs
    - Removed obsolete and unused references tied to older Unity engine behavior

## [0.4.0] - 2026-01-23

### 0.4.0 Added

- [@JShull](https://github.com/jshull).
  - FP_EnvironmentBinder
  - FP_EnvironmentProfile
  - FP_EnvironmentSystem
  - FP_EnvironmentSystemData
  - FP_SkyboxBlender
  - Supporting a URP at runtime skybox blending system between two cubemap skyboxes
  
## [0.3.0] - 2025-12-18

### 0.3.0 Changed

- [@JShull](https://github.com/jshull).
  - FPActivationMarker.cs
  - FPActivationMarkerDrawer.cs
  - FPActivationMarkerEditor.cs
  - FPActivationTimelineScrubDriver.cs
  - FPActivationReceiver.cs
    - Support for custom timeline scrubber activation/deactivation marker
    - Similar to Unity's Activation Track, but marker based

## [0.2.0] - 2025-12-16

### 0.2.0 Changed

- [@JShull](https://github.com/jshull).
  - FPSplineFollower.cs
    - Support for Yaw Only rotation (no pitch) along a path

### 0.2.0 Fixed

- [@JShull](https://github.com/jshull).
  - FPSplineCommandMarkerEditor.cs
    - Fixed missing reference to icon, now just points to null

## [0.1.0] - 2025-09-20

### 0.1.0 Added

- [@JShull](https://github.com/jshull).
  - Moved all test files to a Unity Package Distribution
  - ASMDEF for Editor
    - FPIKManagerEditor
    - FPSplineCommandMarkerEditor
    - FPTimelineAutoRefresh
  - ASMDEF for Runtime
    - FPAnimationInjector
    - FPSplineCommandMarker
    - FPSplineFollowBehaviour
    - FPSplineFollowClip
    - FPSplineFollower
    - FPSplineFollowerReceiver
    - FPSplineFollowTrack
    - FPIKManager

### 0.1.0 Changed

- None... yet

### 0.1.0 Fixed

- Setup the contents to align with Unity naming conventions

### 0.1.0 Removed

- None... yet
