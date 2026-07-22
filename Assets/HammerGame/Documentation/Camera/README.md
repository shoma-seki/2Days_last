# Hammer camera integration

Add `CameraRig2D` to a camera rig root and assign the player target, optional player `Rigidbody2D`, and Core event channels. Hammer-hit screen shake is emitted through a Cinemachine Impulse Source and applied by a Cinemachine External Impulse Listener on the camera; missing components are created and configured at runtime. Add `LandingCrosshair2D` to a world-space child with a `SpriteRenderer`; a small runtime crosshair is generated when no replacement sprite is assigned.

For a ready-to-wire prefab, run **Hammer Game > Camera > Create Camera Rig Prefab**. The builder writes `Assets/HammerGame/Prefabs/Camera/HammerCameraRig.prefab`. Assign scene targets and event-channel assets after creation.

The throw event's `Source` is treated as the hammer when it has a `Rigidbody2D`. Use the Inspector override fields when the producer uses a different source object.
