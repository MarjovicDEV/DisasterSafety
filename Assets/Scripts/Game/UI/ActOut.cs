using System;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    /// <summary>What one Act-out step does.</summary>
    public enum ActOutStepKind
    {
        /// <summary>Walk to (x, y).</summary>
        Walk,
        /// <summary>Walk fast to (x, y), such as up the path to high ground.</summary>
        FastWalk,
        /// <summary>Start to run to (x, y). Only Unsafe Act-outs run, and they stop soon after.</summary>
        Run,
        /// <summary>Crouch and shuffle to x, optionally looking in the direction of travel for the seconds.</summary>
        Crouch,
        /// <summary>Play a pose and hold it for the seconds.</summary>
        Pose,
        /// <summary>Say the line in the speech bubble for the seconds (at least 1).</summary>
        Say,
        /// <summary>Wait for the seconds.</summary>
        Wait,
        /// <summary>Calm the shaking (a "during" Scenario, once the Student is in cover).</summary>
        Calm,
        /// <summary>Show the target, a front overlay such as the front of the desk.</summary>
        Overlay,
        /// <summary>Show the target prop.</summary>
        PropShow,
        /// <summary>Hide the target prop.</summary>
        PropHide,
        /// <summary>The Student picks up the target prop; it moves with the Student's hands.</summary>
        PropPickUp,
        /// <summary>Put the target prop down at place (UI units in its own parent).</summary>
        PropPlace,
        /// <summary>Slide the target prop by x art pixels over the seconds (furniture being pushed).</summary>
        PropSlide,
        /// <summary>A Grown-up acts: see GrownUpAction.</summary>
        GrownUp,
        /// <summary>Walk to x holding the prop in both arms, and keep facing that way.</summary>
        Carry,
        /// <summary>The Student turns to face left or right, without moving.</summary>
        Face,
        /// <summary>Push the target prop by x art pixels over the seconds; the Student moves with it in the push pose.</summary>
        Push,
        /// <summary>Carry to (x, y), optionally alongside a Grown-up.</summary>
        CarryTo,
        /// <summary>Place an actor in the new view of an Act-out, or hide an actor who is offscreen.</summary>
        StageActor,
        /// <summary>Stop, drop, cover the face and roll to x, with the sleeve flame removed on the drop.</summary>
        StopDropRoll,
        /// <summary>The storm comes back after the calm of the eye of the storm (Typhoon Hard 4), fading back in.</summary>
        StormReturns,
    }

    /// <summary>What a GrownUp step makes the Grown-up do.</summary>
    public enum GrownUpAction
    {
        /// <summary>Walk to (x, y) and stand idle facing the front.</summary>
        Walk,
        /// <summary>Play a pose, and hold it for the seconds (0: carry on at once).</summary>
        Pose,
        /// <summary>Face left or right.</summary>
        Turn,
        Carry,
    }

    /// <summary>One step of an Act-out. Which fields count depends on the kind.</summary>
    [Serializable]
    public sealed class ActOutStep
    {
        public ActOutStepKind kind;
        [Tooltip("Walk, FastWalk, Run, Crouch, StopDropRoll: the Student's x in art pixels. PropSlide: the distance in art pixels.")]
        public float x;
        [Tooltip("Walk, FastWalk, Run, CarryTo: the height of the feet above the floor line, in art pixels.")]
        public float y;
        public StudentPose pose;
        [Tooltip("Crouch, Pose, Say, Wait, PropSlide: seconds.")]
        public float seconds;
        [Tooltip("Say: the line, from UIStrings. Said by the Grown-up when one is set, by the target's speech bubble when it has one (a thing such as the radio), else by the Student.")]
        public string line;
        [Tooltip("Overlay: the object shown. Prop steps: the object with the LevelProp.")]
        public GameObject target;
        [Tooltip("PropPlace: where the prop goes (its anchored position, UI units).")]
        public Vector2 place;

        [Tooltip("GrownUp: who acts. Walk or CarryTo: who walks alongside the Student, if anyone.")]
        public GrownUpActor grownUp;
        [Tooltip("Walk or carry with a Grown-up: their x and height above the floor line, in art pixels.")]
        public Vector2 grownUpDestination;
        [Tooltip("GrownUp: what the Grown-up does. Walk uses x and y; Pose uses grownUpPose and seconds; Turn uses faceLeft.")]
        public GrownUpAction grownUpAction;
        public GrownUpPose grownUpPose;
        [Tooltip("GrownUp, Turn: face left (true) or right.")]
        public bool faceLeft;
        [Tooltip("StageActor: true to place and show the actor in this view, false to hide them.")]
        public bool showActor;

        public Transform PropHolder(StudentActor student) =>
            grownUp != null ? grownUp.body.transform : student.Hands;

        /// <summary>True for the steps that move the Student.</summary>
        public bool Moves => kind == ActOutStepKind.Walk || kind == ActOutStepKind.FastWalk
                             || kind == ActOutStepKind.Run || kind == ActOutStepKind.Crouch
                             || kind == ActOutStepKind.Carry || kind == ActOutStepKind.CarryTo
                             || kind == ActOutStepKind.StopDropRoll
                             || (kind == ActOutStepKind.StageActor && grownUp == null && showActor);

        public void Stage(StudentActor student)
        {
            var actor = (PoseActor)grownUp ?? student;
            if (showActor)
            {
                actor.PlaceAt(x, y);
                actor.Face(false);
            }
            actor.SetVisible(showActor);
        }

        public static ActOutStep Walk(float x, float y = 0f) => new ActOutStep { kind = ActOutStepKind.Walk, x = x, y = y };
        public static ActOutStep WalkWith(GrownUpActor who, float x, float y, Vector2 destination, StudentPose stride = StudentPose.Walk) =>
            new ActOutStep { kind = ActOutStepKind.Walk, x = x, y = y, pose = stride, grownUp = who, grownUpDestination = destination };
        /// <summary>Crawl low under the Smoke to (x, y), on hands and knees.</summary>
        public static ActOutStep Crawl(float x, float y = 0f) =>
            new ActOutStep { kind = ActOutStepKind.Walk, x = x, y = y, pose = StudentPose.Crawl };
        public static ActOutStep StopDropRoll(float x) => new ActOutStep { kind = ActOutStepKind.StopDropRoll, x = x };
        public static ActOutStep FastWalk(float x, float y = 0f) => new ActOutStep { kind = ActOutStepKind.FastWalk, x = x, y = y };
        public static ActOutStep Run(float x, float y = 0f) => new ActOutStep { kind = ActOutStepKind.Run, x = x, y = y };
        public static ActOutStep Crouch(float x, float lookSeconds = 0f) =>
            new ActOutStep { kind = ActOutStepKind.Crouch, x = x, seconds = lookSeconds };
        public static ActOutStep Pose(StudentPose pose, float seconds = 0f) => new ActOutStep { kind = ActOutStepKind.Pose, pose = pose, seconds = seconds };
        public static ActOutStep Say(string line, float seconds = 1f) => new ActOutStep { kind = ActOutStepKind.Say, line = line, seconds = seconds };
        /// <summary>A Grown-up says the line in its own bubble. The Student's bubble hides first, so one speaks at a time.</summary>
        public static ActOutStep GrownUpSay(GrownUpActor who, string line, float seconds = 1f) =>
            new ActOutStep { kind = ActOutStepKind.Say, grownUp = who, line = line, seconds = seconds };
        /// <summary>A thing such as the radio says the line in its own bubble, the target. The Student's bubble hides first.</summary>
        public static ActOutStep ThingSay(SpeechBubble bubble, string line, float seconds = 1f) =>
            new ActOutStep { kind = ActOutStepKind.Say, target = bubble.gameObject, line = line, seconds = seconds };
        /// <summary>The storm fades back in after the calm (Typhoon Hard 4).</summary>
        public static ActOutStep StormReturns() => new ActOutStep { kind = ActOutStepKind.StormReturns };
        public static ActOutStep Wait(float seconds) => new ActOutStep { kind = ActOutStepKind.Wait, seconds = seconds };
        public static ActOutStep Calm() => new ActOutStep { kind = ActOutStepKind.Calm };
        public static ActOutStep Overlay(GameObject target) => new ActOutStep { kind = ActOutStepKind.Overlay, target = target };
        public static ActOutStep PropShow(GameObject prop) => new ActOutStep { kind = ActOutStepKind.PropShow, target = prop };
        public static ActOutStep PropHide(GameObject prop) => new ActOutStep { kind = ActOutStepKind.PropHide, target = prop };
        public static ActOutStep PropPickUp(GameObject prop) => new ActOutStep { kind = ActOutStepKind.PropPickUp, target = prop };
        public static ActOutStep PropPlace(GameObject prop, Vector2 place) => new ActOutStep { kind = ActOutStepKind.PropPlace, target = prop, place = place };
        public static ActOutStep GrownUpPickUp(GrownUpActor who, GameObject prop) =>
            new ActOutStep { kind = ActOutStepKind.PropPickUp, grownUp = who, target = prop };
        public static ActOutStep GrownUpCarry(GrownUpActor who, float x, float y) =>
            new ActOutStep { kind = ActOutStepKind.GrownUp, grownUp = who, grownUpAction = GrownUpAction.Carry, x = x, y = y };
        public static ActOutStep GrownUpWalk(GrownUpActor who, float x, float y = 0f) => new ActOutStep { kind = ActOutStepKind.GrownUp, grownUp = who, grownUpAction = GrownUpAction.Walk, x = x, y = y };
        public static ActOutStep GrownUpPoseStep(GrownUpActor who, GrownUpPose pose, float seconds = 0f) => new ActOutStep { kind = ActOutStepKind.GrownUp, grownUp = who, grownUpAction = GrownUpAction.Pose, grownUpPose = pose, seconds = seconds };
        public static ActOutStep GrownUpTurn(GrownUpActor who, bool left) => new ActOutStep { kind = ActOutStepKind.GrownUp, grownUp = who, grownUpAction = GrownUpAction.Turn, faceLeft = left };
        public static ActOutStep PropSlide(GameObject prop, float artPixels, float seconds) => new ActOutStep { kind = ActOutStepKind.PropSlide, target = prop, x = artPixels, seconds = seconds };
        public static ActOutStep Carry(float x) => new ActOutStep { kind = ActOutStepKind.Carry, x = x };
        public static ActOutStep CarryTo(float x, float y) => new ActOutStep { kind = ActOutStepKind.CarryTo, x = x, y = y };
        public static ActOutStep CarryWith(GrownUpActor who, float x, float y, Vector2 destination) =>
            new ActOutStep { kind = ActOutStepKind.CarryTo, x = x, y = y, grownUp = who, grownUpDestination = destination };
        public static ActOutStep Face(bool left) => new ActOutStep { kind = ActOutStepKind.Face, faceLeft = left };
        public static ActOutStep StageActor(GrownUpActor who, float x, float y) =>
            new ActOutStep { kind = ActOutStepKind.StageActor, grownUp = who, x = x, y = y, showActor = true };
        public static ActOutStep StageStudent(float x, float y) => StageActor(null, x, y);
        public static ActOutStep HideActor(GrownUpActor who = null) =>
            new ActOutStep { kind = ActOutStepKind.StageActor, grownUp = who };
        public static ActOutStep Push(GameObject prop, float artPixels, float seconds) => new ActOutStep { kind = ActOutStepKind.Push, target = prop, x = artPixels, seconds = seconds };
    }

    /// <summary>
    /// How the Student acts out one Choice in a Setting, step by step (see CONTEXT.md, Act-out). A Safe
    /// Choice plays every step; an Unsafe Choice plays up to stopAfter, then the Student says "Hmm, wait...".
    /// </summary>
    [Serializable]
    public sealed class ActOut
    {
        [Tooltip("The Choice's action key in the Scenario file.")]
        public string key;
        public ActOutStep[] steps = new ActOutStep[0];
        [Tooltip("An Unsafe Choice plays the steps up to and including this index, then stops. Below 0: every step.")]
        public int stopAfter = -1;
        [Tooltip("The pose for the Unsafe Reaction. Use a low pose if the Student is still under cover.")]
        public StudentPose stopPose = StudentPose.Wait;
        [Tooltip("Place the Reaction at reactionPosition for this Act-out instead of the Level's place, so it leaves the thing the Choice is about in view.")]
        public bool placeReaction;
        [Tooltip("With placeReaction: the Reaction's anchored position in the Student, UI units.")]
        public Vector2 reactionPosition;

        /// <summary>The index of the last step a Safe (false) or Unsafe (true) Choice plays.</summary>
        public int LastStep(bool stops) =>
            stops && stopAfter >= 0 ? Mathf.Min(stopAfter, steps.Length - 1) : steps.Length - 1;

        /// <summary>Where the Student stands after the steps up to and including last, starting from startX.</summary>
        public float XAfter(int last, float startX)
        {
            var x = startX;
            for (var i = 0; i <= last && i < steps.Length; i++)
            {
                if (steps[i].kind == ActOutStepKind.Push) x += steps[i].x;
                else if (steps[i].Moves) x = steps[i].x;
            }
            return x;
        }

        /// <summary>
        /// Where an Unsafe stop that ends crouched under cover crouches back to on Try Again: the place before
        /// its last Crouch step. -1 when the stop has no Crouch step.
        /// </summary>
        public float CrouchBackX(float startX)
        {
            for (var i = LastStep(true); i >= 0; i--)
                if (steps[i].kind == ActOutStepKind.Crouch) return XAfter(i - 1, startX);
            return -1f;
        }

        /// <summary>Where a Safe Choice ends.</summary>
        public float EndX(float startX) => XAfter(LastStep(false), startX);

        /// <summary>Where an Unsafe Choice stops.</summary>
        public float StopX(float startX) => XAfter(LastStep(true), startX);

        /// <summary>The last pose a Safe Choice plays or ends a crawl in (Idle when it plays none).</summary>
        public StudentPose EndPose
        {
            get
            {
                for (var i = steps.Length - 1; i >= 0; i--)
                {
                    if (steps[i].kind == ActOutStepKind.Pose) return steps[i].pose;
                    // A crawl stays down at its end (StudentActor.CrawlTo).
                    if (steps[i].kind == ActOutStepKind.Walk && steps[i].pose == StudentPose.Crawl) return StudentPose.Crawl;
                }
                return StudentPose.Idle;
            }
        }

        /// <summary>The first front overlay the Act-out shows, or null.</summary>
        public GameObject FirstOverlay =>
            Array.Find(steps, s => s.kind == ActOutStepKind.Overlay)?.target;
    }
}
