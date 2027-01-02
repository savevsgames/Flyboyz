using System;

namespace Flyboyz.Presentation.FlightCamera
{
    /// <summary>
    /// Trial values. One unit is one adult fly body length, angles are degrees, times are seconds.
    /// </summary>
    [Serializable]
    public sealed class FlightCameraTuning
    {
        // Framing
        public float BoomLength = 5f;
        public float FastBoomLength = 5.5f;
        public float Height = 0.9f;
        public float ZoomStep = 0.85f;
        public float ZoomNearest = 0.25f;
        public float ZoomFarthest = 2f;
        public float ZoomTime = 0.1f;
        public float FieldOfView = 60f;
        public float FastFieldOfView = 72f;

        // Speeds at which the boom and field of view start and finish widening.
        public float CruiseSpeed = 14f;
        public float FastSpeed = 34f;
        public float SpeedResponseTime = 0.2f;

        // The camera trails the pivot. MaxLag is a soft ceiling that is approached but never reached.
        public float LagTime = 0.04f;
        public float MaxLag = 2.3f;

        // Short of 90 so the horizon never flips and yaw always stays meaningful.
        public float MaxPitch = 80f;

        // Tips the view along a sustained climb or dive. Any look input cancels it. Zero angle disables it.
        public float ClimbAssistPitch = 50f;
        public float ClimbAssistDelay = 0.35f;
        public float ClimbAssistTime = 0.6f;
        public float ClimbAssistMinSpeed = 2f;

        // Near the ground. Heights are from the floor to the pivot, which sits about 0.7 up when he stands.
        public float GroundBoomLength = 4f;
        public float GroundFullHeight = 1f;
        public float GroundEndHeight = 2f;
        public float GroundBlendTime = 0.35f;

        // Close to a floor or ceiling the camera skims it, and lets the body drift this far toward the edge of
        // the frame before it moves in close. 1 is the edge.
        public float GroundFrameEdge = 0.7f;

        // Under a ceiling, looking down stops where the camera would have to come closer than this.
        public float CeilingMinDistance = 5f;

        // Obstruction. The radius must cover the corners of the near plane.
        public float ProbeRadius = 0.25f;
        public float ProbeSkin = 0.02f;
        public float ReturnDelay = 0.15f;
        public float ReturnTime = 0.3f;

        // Below FadeStart the body begins to fill the screen. At FadeEnd it should be hidden.
        public float FadeStart = 1.2f;
        public float FadeEnd = 0.6f;

        // Target tracking
        /// <summary>In free look with less room than this behind him, the camera starts to rise over his head.</summary>
        public float PeekStart = 3.4f;

        /// <summary>With this little room behind him it is all the way up.</summary>
        public float PeekEnd = 1.5f;

        /// <summary>How far above the pivot it rises. His helmet ends about 0.65 above it.</summary>
        public float PeekHeight = 0.72f;
        public float PeekTime = 0.1f;
        public float TrackTime = 0.2f;
        public float TrackMaxTurnRate = 270f;
        public float TrackPitchBias = 12f;
        public float TrackMinPitch = -65f;
        public float TrackShoulder = 2.1f;
        public float TrackBlendTime = 0.2f;

        // Going up and over him when a wall is close behind, in seconds and degrees per second.
        public float LiftTime = 0.15f;
        public float LiftMaxRate = 400f;
        public float LiftFieldOfView = 78f;

        // A larger single-step move is treated as a respawn or character switch and snaps.
        public float SnapDistance = 20f;
    }
}
