using System;
using System.Collections;
using DisasterSafety.Core;
using UnityEngine;

namespace DisasterSafety.Game.UI
{
    [Serializable]
    public sealed class LevelStart
    {
        public string level;
        public GameObject cast;
        public float x;
        [Tooltip("The height of the Student's feet above the floor line at the start, such as on a bed, in art pixels. 0 keeps the Setting's startY.")]
        public float y;
        public StudentPose pose = StudentPose.Idle;
        [Tooltip("The Student starts facing left, such as toward the gate in Flood Normal 4, and faces left again after Try Again.")]
        public bool facingLeft;
        public Vector2 reactionPosition = new Vector2(0f, 8f);
        [Tooltip("The Reaction's size in this Level, UI units, such as the 67 x 26 art-pixel frame of the Typhoon Hard home Levels. Zero keeps the built size.")]
        public Vector2 reactionSize;
        [Tooltip("Place the Reaction on the other side of the Student if it would pass the right edge.")]
        public bool mirrorReactionAtRightEdge;
        public LevelProp[] props = Array.Empty<LevelProp>();
        public GrownUpActor[] grownUps = Array.Empty<GrownUpActor>();
        [Tooltip("The Fire effect a Fire \"during\" Level starts instead of a shake. Lives in the cast.")]
        public FireEffect fire;
        public bool smoke;
        [Tooltip("Named point at the base of the Flames, or empty for a Level without Flames.")]
        public RectTransform flamesAt;
        [Tooltip("The Typhoon effect a Typhoon Level starts: its Rain, Wind and Dark Sky layers. Lives in the cast.")]
        public TyphoonEffect typhoon;
        public TyphoonRain rain;
        public bool wind;
        public bool darkSky;
        [Tooltip("The Flood effect a Flood Level starts: its Rain and Dark Sky (the fields above) and its Floodwater. Lives in the cast.")]
        public FloodEffect flood;
        public Floodwater floodwater;
        [Tooltip("A Grown-up who walks in from arrivalFromX to its start place and waves before the Choices, or empty.")]
        public GrownUpActor arrival;
        [Tooltip("Where the arriving Grown-up starts its walk: the centre x in art pixels, at its start height.")]
        public float arrivalFromX;
        [Tooltip("Classmates that share the Student's art. Only the one of the other kind shows, so no classmate looks like the Student.")]
        public GameObject classmateBoy;
        public GameObject classmateGirl;
        [Tooltip("Things outside the cast that show only in this Level, such as the sleeve flame on the shared Student's arm.")]
        public GameObject[] shownOnlyHere = Array.Empty<GameObject>();
        [Tooltip("Moves the Caption and the Hint right by this many UI units in this Level, such as to keep a TV screen clear on a wide screen. 0 keeps them centred.")]
        public float captionShift;
    }

    /// <summary>Scene art and layout for one Scenario Setting.</summary>
    public sealed class LevelSetting : MonoBehaviour
    {
        public string key;
        public SceneShaker shaker;
        [Tooltip("Where the art sits on a screen wider than 16:9: 0 aligns its bottom, 1 its top.")]
        [Range(0f, 1f)] public float artAnchorY = 0.5f;
        public Font captionGoalFont;

        [Header("Student")]
        public StudentActor student;
        [Tooltip("Where the Student starts: the centre x and the height above the floor line, in art pixels.")]
        public float startX;
        public float startY;
        public StudentPose startPose = StudentPose.Idle;
        [Tooltip("The x to the left of a low start spot where the Student crouches on Try Again. A negative value keeps the full return upright.")]
        public float startCrouchFromX = -1f;
        [Tooltip("Try Again retraces the Act-out's walk and run destinations on the way back to the start.")]
        public bool retraceActOutOnRetry;
        [Tooltip("The Grown-ups of the Setting. They stand at their start place and pose, and return there on Try Again.")]
        public GrownUpActor[] grownUps = new GrownUpActor[0];
        [Tooltip("The props the Act-outs move. They return to their start place on Try Again.")]
        public LevelProp[] props = new LevelProp[0];
        [Tooltip("One Act-out per Choice action key that the Setting's Scenarios use.")]
        public ActOut[] actOuts = new ActOut[0];

        [Tooltip("Optional starts for the Levels that share this Setting.")]
        public LevelStart[] levelStarts = Array.Empty<LevelStart>();

        LevelStart selectedStart;
        Vector2 builtReactionSize = -Vector2.one;

        public float StartX => selectedStart?.x ?? startX;
        public float StartY => selectedStart != null && selectedStart.y != 0f ? selectedStart.y : startY;
        public StudentPose StartPose => selectedStart?.pose ?? startPose;
        public bool StartFacingLeft => selectedStart?.facingLeft ?? false;
        public LevelProp[] ActiveProps => selectedStart?.props ?? props;
        public GrownUpActor[] ActiveGrownUps => selectedStart?.grownUps ?? grownUps;
        public FireEffect ActiveFire => selectedStart?.fire;
        public GrownUpActor ActiveArrival => selectedStart?.arrival;
        public TyphoonEffect ActiveTyphoon => selectedStart?.typhoon;
        public FloodEffect ActiveFlood => selectedStart?.flood;
        public float ArrivalFromX => selectedStart?.arrivalFromX ?? 0f;

        /// <summary>How far right the Caption and the Hint move for this Level, in UI units (0 for most Levels).</summary>
        public float CaptionShiftFor(string level) =>
            Array.Find(levelStarts ?? Array.Empty<LevelStart>(), start => start.level == level)?.captionShift ?? 0f;

        /// <summary>The arriving Grown-up walks from arrivalFromX to its start place, faces the Student and waves.</summary>
        public IEnumerator PlayArrival()
        {
            var who = ActiveArrival;
            if (who == null) yield break;
            who.PlaceAt(ArrivalFromX, who.startY);
            yield return who.WalkTo(who.startX, who.startY);
            who.Face(who.startFacingLeft);
            who.Play(GrownUpPose.Wave);
            yield return new WaitForSeconds(0.8f);
            who.PlaceAtStart();
        }

        /// <summary>Places the Student and the cast for the selected Level, also used by the screenshot tool.</summary>
        public void PrepareStudentStart(string level, StudentKind kind)
        {
            selectedStart = Array.Find(levelStarts, start => start.level == level);
            // Levels may share a cast (Fire Hard 2 and 3), so hide every cast before showing the selected one.
            foreach (var start in levelStarts)
            {
                if (start.cast != null) start.cast.SetActive(false);
                foreach (var thing in start.shownOnlyHere ?? Array.Empty<GameObject>())
                    if (thing != null) thing.SetActive(false);
            }
            if (selectedStart?.cast != null) selectedStart.cast.SetActive(true);
            foreach (var thing in selectedStart?.shownOnlyHere ?? Array.Empty<GameObject>())
                if (thing != null) thing.SetActive(true);

            ActiveFire?.layers?.Select(selectedStart.smoke, selectedStart.flamesAt);
            ActiveTyphoon?.Select(selectedStart.rain, selectedStart.wind, selectedStart.darkSky);
            ActiveFlood?.Select(selectedStart.rain, selectedStart.darkSky, selectedStart.floodwater);
            student.SetKind(kind);
            if (selectedStart?.classmateBoy != null) selectedStart.classmateBoy.SetActive(student.Kind == StudentKind.Girl);
            if (selectedStart?.classmateGirl != null) selectedStart.classmateGirl.SetActive(student.Kind == StudentKind.Boy);
            student.PlaceAt(StartX, StartY);
            student.SetVisible(true);
            student.Face(StartFacingLeft);
            student.Play(StartPose);
            PositionReaction();
            foreach (var prop in ActiveProps)
                if (prop != null) prop.CaptureStart();
            foreach (var grownUp in ActiveGrownUps)
            {
                if (grownUp == null) continue;
                grownUp.SetVisible(true);
                grownUp.PlaceAtStart();
            }
        }

        /// <summary>
        /// Places the Reaction for the selected Level at the Student's current position. An Act-out with its
        /// own Reaction place (placeReaction) uses that place instead of the Level's.
        /// </summary>
        public void PositionReaction(ActOut actOut = null)
        {
            if (selectedStart == null) return;
            var bubble = (RectTransform)student.bubble.transform;
            if (builtReactionSize.x < 0f) builtReactionSize = bubble.sizeDelta;
            bubble.sizeDelta = selectedStart.reactionSize != Vector2.zero ? selectedStart.reactionSize : builtReactionSize;
            var position = actOut != null && actOut.placeReaction ? actOut.reactionPosition : selectedStart.reactionPosition;
            var right = student.X * student.unitsPerPixel + position.x + bubble.rect.width * 0.5f;
            if (selectedStart.mirrorReactionAtRightEdge && right > ((RectTransform)transform).rect.width)
                position.x = -position.x;
            bubble.anchoredPosition = position;
        }

        public ActOut ActOutFor(string action) => Array.Find(actOuts ?? new ActOut[0], a => a.key == action);
    }
}
