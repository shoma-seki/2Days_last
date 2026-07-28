# Hammer camera integration

Add `CameraRig2D` to a camera rig root and assign the player target and Core event channels. Hammer-hit screen shake is emitted through a Cinemachine Impulse Source and applied by a Cinemachine External Impulse Listener on the camera; missing components are created and configured at runtime.

For a ready-to-wire prefab, run **Hammer Game > Camera > Create Camera Rig Prefab**. The builder writes `Assets/HammerGame/Prefabs/Camera/HammerCameraRig.prefab`. Assign scene targets and event-channel assets after creation.
