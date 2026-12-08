using System;
using System.Collections;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    /// <summary>The Grown-ups of the Earthquake Levels (art in Assets/Art/GrownUp).</summary>
    public enum GrownUpKind
    {
        Teacher,
        Mom,
        Dad,
        /// <summary>A Firefighter in full gear, the mask at the neck so the face shows (Fire Hard 3 and 7).</summary>
        Firefighter,
        /// <summary>The Barangay Tanod: cap, yellow vest and a megaphone, his face friendly and in view (Typhoon).</summary>
        Tanod
    }

    public enum GrownUpPose
    {
        /// <summary>Standing, facing the front.</summary>
        Idle,
        /// <summary>Waving with one arm (the Teacher).</summary>
        Wave,
        /// <summary>Walking (side view, 4 frames).</summary>
        Walk,
        /// <summary>Both arms up, glad (Mom).</summary>
        Happy,
        /// <summary>Sitting cross-legged on the floor (Mom).</summary>
        Sit,
        /// <summary>Sitting on the floor and holding her leg (Mom).</summary>
        HurtSit,
        /// <summary>Kneeling on one knee, reaching down to someone (Dad, side view).</summary>
        Kneel,
        Count,
        Reach,
        OfferFlashlight,
        /// <summary>Sliding the lid over the pan (Mom, Fire Normal 4).</summary>
        CoverPan,
        /// <summary>A hand on the stove knob, turning the heat down or off (Mom, Fire Easy 3 and Normal 4).</summary>
        TurnOffStove,
        /// <summary>Walking sideways with the lit candle held out in one hand (Mom, Fire Easy 2).</summary>
        CarryCandle,
        /// <summary>Calling for help from outside (Mom, Fire Normal 5).</summary>
        Phone,
        /// <summary>Using a fire extinguisher away from the Student (Dad, Fire Normal 5).</summary>
        UseExtinguisher,
        /// <summary>Walking sideways with a light thing held in both arms (Dad and the plastic chair, Typhoon Easy 2).</summary>
        Carry,
        /// <summary>Calling a warning through the megaphone, facing the front (the Barangay Tanod, Typhoon Normal 5).</summary>
        Megaphone,
        /// <summary>A hand on the lever of the switch box, turning off the main switch (Dad, Flood Normal 2).</summary>
        TurnOffSwitch
    }

    /// <summary>The pose frames of one Grown-up. A pose with no frames (Dad has no idle) shows a standing frame of the walk.</summary>
    [Serializable]
    public sealed class GrownUpFrames
    {
        public Sprite[] idle;
        public Sprite[] wave;
        public Sprite[] walk;
        public Sprite[] happy;
        public Sprite[] sit;
        public Sprite[] hurtSit;
        public Sprite[] kneel;
        public Sprite[] count;
        public Sprite[] reach;
        public Sprite[] offerFlashlight;
        public Sprite[] coverPan;
        public Sprite[] turnOffStove;
        public Sprite[] carryCandle;
        public Sprite[] phone;
        public Sprite[] useExtinguisher;
        public Sprite[] carry;
        public Sprite[] megaphone;
        public Sprite[] turnOffSwitch;

        Sprite[] standing;

        public Sprite[] For(GrownUpPose pose)
        {
            Sprite[] frames;
            switch (pose)
            {
                case GrownUpPose.Wave: frames = wave; break;
                case GrownUpPose.Walk: frames = walk; break;
                case GrownUpPose.Happy: frames = happy; break;
                case GrownUpPose.Sit: frames = sit; break;
                case GrownUpPose.HurtSit: frames = hurtSit; break;
                case GrownUpPose.Kneel: frames = kneel; break;
                case GrownUpPose.Reach: frames = reach; break;
                case GrownUpPose.OfferFlashlight: frames = offerFlashlight; break;
                case GrownUpPose.CoverPan: frames = coverPan; break;
                case GrownUpPose.TurnOffStove: frames = turnOffStove; break;
                case GrownUpPose.CarryCandle: frames = carryCandle; break;
                case GrownUpPose.Phone: frames = phone; break;
                case GrownUpPose.UseExtinguisher: frames = useExtinguisher; break;
                case GrownUpPose.Count: frames = count; break;
                case GrownUpPose.Carry: frames = carry; break;
                case GrownUpPose.Megaphone: frames = megaphone; break;
                case GrownUpPose.TurnOffSwitch: frames = turnOffSwitch; break;
                default: frames = idle; break;
            }
            if (frames != null && frames.Length > 0) return frames;
            if (standing == null && walk != null && walk.Length > 1) standing = new[] { walk[1] };
            return standing;
        }
    }

    /// <summary>
    /// A Teacher, Mom, Dad, Firefighter or Barangay Tanod in a Level scene: plays a pose, faces left or right, walks to a point and
    /// goes back to its start place and pose on Try Again (see PoseActor). Grown-ups only act as an
    /// Act-out's steps say; they never judge a Choice. Everything follows Time.timeScale.
    /// </summary>
    public sealed class GrownUpActor : PoseActor
    {
        // Frame durations in seconds, in GrownUpPose order, from the .aseprite files.
        static readonly float[] FrameSeconds = { 0.5f, 0.26f, 0.14f, 0.26f, 0.5f, 0.45f, 0.4f, 0.35f, 0.4f, 0.4f, 0.4f, 0.4f, 0.16f, 0.35f, 0.18f, 0.14f, 0.35f, 0.3f };

        public GrownUpKind kind;
        public GrownUpFrames frames;
        [Header("Start (the Level starts, and Try Again returns, here)")]
        [Tooltip("The centre x and the height above the floor line, in art pixels.")]
        public float startX;
        public float startY;
        public GrownUpPose startPose = GrownUpPose.Idle;
        public bool startFacingLeft;

        GrownUpPose pose = GrownUpPose.Idle;

        public GrownUpPose Pose => pose;
        /// <summary>
        /// The pose for carrying a prop: Carry when its frames draw the thing carried (Dad and the chair), the candle
        /// walk when this Grown-up has its frames, else Reach.
        /// </summary>
        public GrownUpPose CarryPose => CarriesInFrames ? GrownUpPose.Carry
            : frames?.carryCandle?.Length > 0 ? GrownUpPose.CarryCandle : GrownUpPose.Reach;

        // The Carry frames draw the thing in both arms, so they mirror with the walk and need no held prop.
        bool CarriesInFrames => frames?.carry?.Length > 0;

        /// <summary>Whether the Grown-up faces left while carrying to that X: Carry frames face the way he goes, the candle walk faces right.</summary>
        public bool CarryFacesLeft(float artX) => CarriesInFrames && artX < X;

        /// <summary>True when the Grown-up stands at its start place, facing and posing as it did.</summary>
        public bool AtStart => !IsWalking && Mathf.Approximately(X, startX) && Mathf.Approximately(Y, startY)
                               && pose == startPose && FacingLeft == startFacingLeft;

        protected override Sprite[] CurrentFrames => frames?.For(pose);
        protected override float CurrentFrameSeconds => FrameSeconds[(int)pose];
        protected override float BlipPitch => kind == GrownUpKind.Dad ? 0.8f : kind == GrownUpKind.Mom ? 1.15f
            : kind == GrownUpKind.Tanod ? 0.9f : 1.05f;

        /// <summary>Plays a pose from its first frame.</summary>
        public void Play(GrownUpPose value)
        {
            pose = value;
            poseTime = 0f;
            Apply();
        }

        /// <summary>Stands at the start place in the start pose, without walking.</summary>
        public void PlaceAtStart()
        {
            PlaceAt(startX, startY);
            Face(startFacingLeft);
            Play(startPose);
        }

        /// <summary>Turns, walks to the point at WalkSpeed (a changing height is a slope), then stands idle facing the front.</summary>
        public IEnumerator WalkTo(float artX, float artY) =>
            Move(artX, artY, WalkSpeed, () => Play(GrownUpPose.Walk), () => Play(GrownUpPose.Idle));

        // Keep the prop in the same hand as Mom steps sideways: she faces right whichever way she moves. Carry
        // frames hold the thing in both arms, so Dad walks at his usual pace and faces the way he goes.
        public IEnumerator CarryTo(float artX, float artY) => CarriesInFrames
            ? Move(artX, artY, WalkSpeed, () => Play(GrownUpPose.Carry), null)
            : Move(artX, artY, WalkSpeed / 2f, () => { Face(false); Play(CarryPose); }, null);

        /// <summary>Walks back to the start place and takes the start pose and facing.</summary>
        public IEnumerator ReturnToStart()
        {
            yield return WalkTo(startX, startY);
            Face(startFacingLeft);
            Play(startPose);
        }
    }
}
