using System;
using System.Collections;
using DisasterSafety.Core;
using UnityEngine;
using UnityEngine.UI;

namespace DisasterSafety.Game.UI
{
    public enum StudentPose
    {
        Idle,
        Surprised,
        Walk,
        Duck,
        Wait,
        Happy,
        /// <summary>Knees bent and back hunched, shuffling in under the desk (side view).</summary>
        Crouch,
        /// <summary>Under the desk: one hand holds the desk leg, the other arm covers the head.</summary>
        Hold,
        /// <summary>Walking with something held in both arms (side view, 4 frames).</summary>
        Carry,
        /// <summary>One arm out forward at shoulder height (side view).</summary>
        Reach,
        /// <summary>On tiptoe with both arms up and forward (side view).</summary>
        ReachUp,
        /// <summary>Pushing with both hands, legs in a stride (side view).</summary>
        Push,
        /// <summary>Calling out, a hand at the mouth (side view).</summary>
        Call,
        /// <summary>Duck and cover without a desk: kneeling low, arms over the head and neck (side view).</summary>
        Cover,
        /// <summary>Hands at table height, packing or writing (front view).</summary>
        Pack,
        /// <summary>Holding a phone in both hands (front view).</summary>
        Phone,
        /// <summary>Sitting cross-legged (front view).</summary>
        Sit,
        WalkLow,
        Flashlight,
        /// <summary>Crawling low on hands and knees under Smoke (side view, 4 frames, mirrored).</summary>
        Crawl,
        /// <summary>Low by a door, the back of the hand on it to feel for heat (side view, 2 frames).</summary>
        FeelDoor,
        /// <summary>Waving a bright cloth at the window for help (front view, 2 frames).</summary>
        Signal,
        /// <summary>Stop, drop and cover the face, then roll on the ground (side view, 6 frames).</summary>
        StopDropRoll,
        /// <summary>Pouring clean water over the feet with the dipper, beside the basin (side view, 2 frames).</summary>
        Wash,
    }

    /// <summary>The pose frames of one Student (boy or girl).</summary>
    [Serializable]
    public sealed class StudentFrames
    {
        public Sprite[] idle;
        public Sprite[] surprised;
        public Sprite[] walk;
        public Sprite[] duck;
        public Sprite[] wait;
        public Sprite[] happy;
        public Sprite[] crouch;
        public Sprite[] hold;
        public Sprite[] carry;
        public Sprite[] reach;
        public Sprite[] reachUp;
        public Sprite[] push;
        public Sprite[] call;
        public Sprite[] cover;
        public Sprite[] pack;
        public Sprite[] phone;
        public Sprite[] sit;
        public Sprite[] walkLow;
        public Sprite[] flashlight;
        public Sprite[] crawl;
        public Sprite[] feelDoor;
        public Sprite[] signal;
        public Sprite[] stopDropRoll;
        public Sprite[] wash;
        public Sprite portrait;

        public Sprite[] For(StudentPose pose)
        {
            switch (pose)
            {
                case StudentPose.Surprised: return surprised;
                case StudentPose.Walk: return walk;
                case StudentPose.Flashlight: return flashlight;
                case StudentPose.WalkLow: return walkLow;
                case StudentPose.Crawl: return crawl;
                case StudentPose.FeelDoor: return feelDoor;
                case StudentPose.Signal: return signal;
                case StudentPose.StopDropRoll: return stopDropRoll;
                case StudentPose.Wash: return wash;
                case StudentPose.Duck: return duck;
                case StudentPose.Wait: return wait;
                case StudentPose.Happy: return happy;
                case StudentPose.Crouch: return crouch;
                case StudentPose.Hold: return hold;
                case StudentPose.Carry: return carry;
                case StudentPose.Reach: return reach;
                case StudentPose.ReachUp: return reachUp;
                case StudentPose.Push: return push;
                case StudentPose.Call: return call;
                case StudentPose.Cover: return cover;
                case StudentPose.Pack: return pack;
                case StudentPose.Phone: return phone;
                case StudentPose.Sit: return sit;
                default: return idle;
            }
        }
    }

    /// <summary>
    /// The Learner's Student: plays a pose, faces left or right, walks to a point and shows a Reaction
    /// in a speech bubble (see PoseActor). Positions are in art pixels, as in ArtSource/README.md.
    /// Everything follows Time.timeScale, so Pause freezes the Student.
    /// </summary>
    public sealed class StudentActor : PoseActor
    {
        /// <summary>Art pixels per second while shuffling in under the desk.</summary>
        public const float CrouchSpeed = 30f;
        /// <summary>Art pixels per second while crawling low under Smoke.</summary>
        public const float CrawlSpeed = 40f;

        // Frame durations in seconds, in StudentPose order, from the .aseprite files.
        static readonly float[] FrameSeconds = { 0.5f, 0.16f, 0.14f, 0.3f, 0.45f, 0.26f, 0.18f, 0.3f, 0.14f, 0.3f, 0.3f, 0.26f, 0.3f, 0.3f, 0.3f, 0.35f, 0.5f, 0.16f, 0.35f, 0.16f, 0.3f, 0.22f, 0.24f, 0.3f };

        public StudentFrames boy;
        public StudentFrames girl;
        public LevelProp sleeveFlame;

        const int FirstGroundRollFrame = 2;

        StudentKind kind = StudentKind.Boy;
        StudentPose pose = StudentPose.Idle;

        public StudentKind Kind => kind;
        public StudentPose Pose => pose;
        public StudentFrames Frames => kind == StudentKind.Girl ? girl : boy;

        protected override Sprite[] CurrentFrames => Frames?.For(pose);
        protected override float CurrentFrameSeconds => FrameSeconds[(int)pose];
        protected override float BlipPitch => kind == StudentKind.Girl ? 1.25f : 1f;

        /// <summary>The Student the Learner picked. None means the boy, until a pick exists.</summary>
        public void SetKind(StudentKind value)
        {
            kind = value == StudentKind.Girl ? StudentKind.Girl : StudentKind.Boy;
            Apply();
        }

        /// <summary>Plays a pose from its first frame.</summary>
        public void Play(StudentPose value)
        {
            RestoreBodyAnchor();
            pose = value;
            poseTime = 0f;
            frameRate = 1f;
            PositionSleeveFlame();
            Apply();
        }

        /// <summary>Shows one frame of a pose, for the screenshot tool, which does not run Update.</summary>
        public void ShowFrame(StudentPose value, int frame)
        {
            RestoreBodyAnchor();
            pose = value;
            poseTime = frame * FrameSeconds[(int)value];
            PositionSleeveFlame();
            Apply();
        }

        // A held prop with walk grips (Typhoon Hard 3's flashlight) sits on the hand of each walk frame. A held prop with
        // pose hands (Flood Easy 2's wrapper) sits on the hand of each frame of the poses it lists; in the walk, walk grips
        // come first. The parent Body mirrors it with the Student.
        protected override void OnFrameShown(int index)
        {
            if (body == null) return;
            var hands = body.transform;
            for (var i = 0; i < hands.childCount; i++)
            {
                var prop = hands.GetChild(i).GetComponent<LevelProp>();
                if (prop == null || !prop.gameObject.activeSelf) continue;
                var bodyHeight = body.rectTransform.rect.height / unitsPerPixel;
                if (pose == StudentPose.Walk && prop.HasWalkGrips)
                    prop.FollowWalkHand(kind, index, bodyHeight, unitsPerPixel);
                else if (prop.FollowsHandIn(pose))
                    prop.FollowHand(kind, pose, index, bodyHeight, unitsPerPixel);
            }
        }

        // Anchor to the same sleeve as the arm moves. The parent Body mirrors the overlay.
        void PositionSleeveFlame()
        {
            if (sleeveFlame == null) return;
            var anchor = pose switch
            {
                StudentPose.Walk => new Vector2(8f, -23f),
                StudentPose.ReachUp => new Vector2(11f, -20f),
                StudentPose.StopDropRoll => new Vector2(9f, -21f),
                _ => new Vector2(1f, -23f),
            };
            ((RectTransform)sleeveFlame.transform).anchoredPosition = anchor * unitsPerPixel;
        }

        void RestoreBodyAnchor()
        {
            if (pose == StudentPose.StopDropRoll && body != null)
                body.rectTransform.anchoredPosition = Vector2.zero;
        }

        protected override void Update()
        {
            // The roll changes pose and ground position together, once per frame of art.
            if (pose != StudentPose.StopDropRoll) base.Update();
        }

        /// <summary>Plays the six stop, drop, and roll frames once, moving away from the siga.</summary>
        public IEnumerator StopDropRollTo(float endX)
        {
            var startX = X;
            for (var frame = 0; frame < Frames.stopDropRoll.Length; frame++)
            {
                ShowRollFrame(frame, startX, endX);
                yield return new WaitForSeconds(CurrentFrameSeconds);
            }
        }

        /// <summary>Shows a registered roll frame for the Act-out or the screenshot tool.</summary>
        public void ShowRollFrame(int frame, float startX, float endX)
        {
            Face(endX < startX);
            var rollIntervals = Frames.stopDropRoll.Length - 1 - FirstGroundRollFrame;
            var progress = Mathf.Max(0, frame - FirstGroundRollFrame) / (float)rollIntervals;
            PlaceAt(Mathf.Lerp(startX, endX, progress));
            if (frame >= 1) sleeveFlame?.Hide();
            pose = StudentPose.StopDropRoll;
            body.sprite = Frames.stopDropRoll[frame];
            // Frames 2-5 register at the hip (8, 41), eight art pixels above the ground.
            var anchorShift = frame >= FirstGroundRollFrame ? 8f * unitsPerPixel : 0f;
            body.rectTransform.anchoredPosition = new Vector2(FacingLeft ? -anchorShift : anchorShift, 0f);
            if (frame == 0) PositionSleeveFlame();
        }

        /// <summary>Turns, walks to the x at WalkSpeed on the current level, then stands idle facing the front.</summary>
        public IEnumerator WalkTo(float artX) => WalkTo(artX, Y, WalkSpeed);

        /// <summary>
        /// Turns, walks to the point at the speed (WalkSpeed, FastWalkSpeed or RunSpeed; a changing height is
        /// a slope or stairs), then stands idle facing the front. Faster speeds play the walk frames faster.
        /// </summary>
        public IEnumerator WalkTo(float artX, float artY, float speed, StudentPose stride = StudentPose.Walk) =>
            Move(artX, artY, speed, () => { Play(stride); frameRate = speed / WalkSpeed; }, () => Play(StudentPose.Idle));

        /// <summary>
        /// Where a held prop goes: the body, which mirrors when the Student turns, so the prop stays in
        /// front of the Student whichever way it faces.
        /// </summary>
        public Transform Hands => body != null ? body.transform : transform;

        /// <summary>Walks to x in the carry pose, holding a prop in both arms, and keeps facing that way.</summary>
        public IEnumerator CarryTo(float artX) => CarryTo(artX, Y);

        /// <summary>Carries a prop to a point, such as a doorway behind the floor line.</summary>
        public IEnumerator CarryTo(float artX, float artY) =>
            Move(artX, artY, WalkSpeed, () => Play(StudentPose.Carry), null);

        /// <summary>
        /// Crawls low on hands and knees to the point, facing the way it goes (the frames mirror for left), and
        /// stays down on the last crawl frame, so the head never rises into the Smoke.
        /// </summary>
        public IEnumerator CrawlTo(float artX, float artY) =>
            Move(artX, artY, CrawlSpeed, () => Play(StudentPose.Crawl), () => { Play(StudentPose.Crawl); frameRate = 0f; });

        /// <summary>Crouches and shuffles to x, optionally looking that way before facing front.</summary>
        public IEnumerator CrouchTo(float artX, float lookSeconds = 0f)
        {
            Play(StudentPose.Crouch);
            yield return Move(artX, Y, CrouchSpeed, null, null);
            if (lookSeconds > 0f) yield return new WaitForSeconds(lookSeconds);
            Face(false);
        }
    }
}
