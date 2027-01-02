using System;
using System.Collections.Generic;
using Flyboyz.Core;
using Flyboyz.Presentation.Flight;
using Flyboyz.Runtime;
using UnityEngine;

namespace Flyboyz.Presentation.Combat
{
    /// <summary>
    /// Puts the selected weapon in the kid's hand, moves its loose parts and draws the fly paper. It also holds the
    /// weapon's guard and reel poses. Only the picture changes: PilotWeaponry, TargetLock and FlyPaperLine own the
    /// rules. StrikeAnimator adds it, and a character without the weapon models keeps the plain shapes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StrikeAnimator))]
    public sealed class WeaponAnimator : MonoBehaviour
    {
        private const string ReelStem = "Reel";
        private const string NunchuckStem = "Nunchuck";
        private const float ReelFireDone = 0.34f; // he braces after the shot, then starts to pull
        private const float GuardBelowSpeed = 1f;
        private const float GuardEndsAtSpeed = 2.5f;
        private const float SettleSeconds = 0.08f; // the loose part's blend into the next clip
        private const float HangSeconds = 0.12f;
        private const float HangLength = 0.45f;
        private const float ShortestThrow = 0.35f;

        // The start of the clip names, the held part, the loose part and its line.
        private static readonly string[][] Models =
        {
            new[] { "Needle", "Prop_Needle", null, null },
            new[] { NunchuckStem, "Prop_Nunchucks", "Prop_NunchucksFree", null },
            new[] { "Staff", "Prop_Staff", null, null },
            new[] { "Pebble", "Prop_PebbleGrip", "Prop_PebbleFree", "Prop_PebbleLine" },
            new[] { ReelStem, "Prop_FlyPaperReel", "Prop_FlyPaperHead", "Prop_FlyPaperLine" }
        };

        private readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        private readonly Dictionary<FlyPaperLine, Paper> papers = new Dictionary<FlyPaperLine, Paper>();
        private readonly List<FlyPaperLine> lines = new List<FlyPaperLine>();
        private readonly List<FlyPaperLine> ended = new List<FlyPaperLine>();

        private StrikeAnimator strikes;
        private FlightAnimator flightAnimator;
        private FlightController flight;
        private PilotWeaponry gear;
        private TargetLock targeting;
        private Animator character;
        private Model shown;
        private FlyPaperLine loadedLine; // still on the reel
        private string pose, lastClip, clipStem;
        private Vector3 direction = Vector3.down, settleFrom;
        private float length, settleLength, settle = 1f;
        private Vector3 throwAt;
        private bool throwing, landed;

        /// <summary>The start of the shown weapon's clip names, such as Staff. Null with empty hands.</summary>
        public string Shown => shown?.Stem;

        /// <summary>The charge for the weapon in his hand, or null when he has none of his own for it.</summary>
        public string ChargeClip
        {
            get
            {
                string stem = SelectedStem();
                return stem == ReelStem ? "ReelGuard" : stem != null ? stem + "Charge" : null; // he just aims the reel
            }
        }

        private void Awake()
        {
            strikes = GetComponent<StrikeAnimator>();
            flightAnimator = GetComponent<FlightAnimator>();
            flight = GetComponent<FlightController>();
        }

        private void OnDisable()
        {
            Hold(null, Vector3.zero);
            Show(null);
            foreach (KeyValuePair<FlyPaperLine, Paper> entry in papers)
            {
                Forget(entry.Key, entry.Value);
            }

            papers.Clear();
            loadedLine = null;
        }

        private void Update()
        {
            if (gear == null)
            {
                TryGetComponent(out gear);
            }

            if (targeting == null)
            {
                TryGetComponent(out targeting);
            }

            FollowLines();
            if (strikes.IsCharging)
            {
                pose = null; // the charge has taken over, maybe with the same clip
                return;
            }

            string wanted = Pose(out Vector3 facing);
            Hold(wanted, facing);
        }

        /// <summary>The clip he holds while nothing else plays, or null to leave him to the flight clips.</summary>
        private string Pose(out Vector3 facing)
        {
            facing = Vector3.zero;
            string stem = SelectedStem();
            if (stem == null || flight == null)
            {
                return null;
            }

            if (stem == ReelStem && loadedLine != null && loadedLine.Snared != null)
            {
                facing = loadedLine.Passive ? flight.Velocity : loadedLine.Snared.Aim.position - transform.position;
                return loadedLine.PilotLoop;
            }

            string guard = stem + "Guard";
            float limit = pose == guard ? GuardEndsAtSpeed : GuardBelowSpeed;
            Targetable locked = targeting != null ? targeting.Current : null;
            if ((locked == null && stem != NunchuckStem) || flight.IsGrounded || flightAnimator.InStance
                || flight.Velocity.sqrMagnitude > limit * limit)
            {
                return null;
            }

            facing = locked != null ? locked.Aim.position - transform.position : flightAnimator.Facing;
            return guard;
        }

        private void Hold(string wanted, Vector3 facing)
        {
            if (wanted == null)
            {
                if (pose != null)
                {
                    flightAnimator.EndMove(pose);
                    pose = null;
                }

                return;
            }

            string held = flightAnimator.Held;
            if (held != null && held != pose)
            {
                return; // a block or a charge
            }

            // Starting a hold cuts into the running move, so wait for that to end.
            bool fired = flightAnimator.Clip == "ReelFire" && loadedLine != null && ClipTime("ReelFire") >= ReelFireDone;
            if (held != wanted && flightAnimator.IsMoving && flightAnimator.Clip != held && !fired)
            {
                return;
            }

            pose = flightAnimator.HoldMove(wanted, facing) ? wanted : null;
        }

        private void LateUpdate()
        {
            if (character == null && !FindModels())
            {
                return;
            }

            string clip = flightAnimator.Clip;
            if (clip != lastClip)
            {
                lastClip = clip;
                clipStem = Array.Find(Models, row => clip != null && clip.StartsWith(row[0], StringComparison.Ordinal))?[0];
                settleFrom = direction;
                settleLength = length;
                settle = 0f;
            }

            string stem = clipStem ?? SelectedStem();
            Show(stem != null && models.TryGetValue(stem, out Model model) ? model : null);
            if (shown != null)
            {
                HidePlainShape();
                MoveLoosePart(clip);
            }

            foreach (KeyValuePair<FlyPaperLine, Paper> entry in papers)
            {
                Draw(entry.Key, entry.Value);
            }
        }

        private string SelectedStem() =>
            gear == null || !gear.isActiveAndEnabled ? null
            : gear.Selected == Weapon.Staff ? "Staff"
            : gear.Selected == Weapon.Pebble ? "Pebble"
            : gear.Selected == Weapon.Reel ? ReelStem
            : gear.Selected == Weapon.Needle ? "Needle"
            : gear.Selected == Weapon.Nunchucks ? NunchuckStem : null;

        /// <summary>The models come hidden inside the character, on his hand.</summary>
        private bool FindModels()
        {
            foreach (Animator found in GetComponentsInChildren<Animator>())
            {
                foreach (Transform part in found.GetComponentsInChildren<Transform>(true))
                {
                    foreach (string[] row in Models)
                    {
                        if (part.name == row[1])
                        {
                            models[row[0]] = new Model(row[0], part, Sibling(part, row[2]), Sibling(part, row[3]));
                            character = found;
                        }
                    }
                }
            }

            if (character == null)
            {
                enabled = false; // an export without weapons
            }

            return character != null;
        }

        private static Transform Sibling(Transform part, string name) => name != null ? part.parent.Find(name) : null;

        private void Show(Model model)
        {
            if (shown == model)
            {
                return;
            }

            shown?.SetVisible(false);
            shown = model;
            shown?.SetVisible(true);
            direction = settleFrom = Vector3.down;
            length = settleLength = HangLength;
        }

        /// <summary>PilotWeaponry makes a plain shape under the same hand. It is a new one after every change.</summary>
        private void HidePlainShape()
        {
            Transform plain = shown.Held.parent.Find(shown.Stem == NunchuckStem ? nameof(Weapon.Nunchucks) : shown.Stem);
            if (plain != null && plain.gameObject.activeSelf)
            {
                plain.gameObject.SetActive(false);
            }
        }

        private void MoveLoosePart(string clip)
        {
            if (shown.Loose == null)
            {
                return;
            }

            LooseTrack track = clipStem == shown.Stem ? LooseTrack.For(clip) : null;
            bool reel = shown.Stem == ReelStem;
            float reach = 0f;
            float seconds = ClipTime(clip);
            bool still = flight == null || flight.Velocity.sqrMagnitude < GuardEndsAtSpeed * GuardEndsAtSpeed;
            if (track == null && shown.Stem == NunchuckStem && still)
            {
                track = LooseTrack.For("NunchuckGuard"); // never idle in his hand, whatever the rest of him does
                seconds = Time.time;
            }

            bool tracked = track != null && track.Sample(seconds, out direction, out length, out reach);
            if (reel && (!tracked || loadedLine != null))
            {
                shown.Rest(loadedLine == null); // in the barrel, or out on the line that FlyPaperLine owns
                return;
            }

            Vector3 from = shown.Anchor;
            if (tracked)
            {
                direction = character.transform.rotation * direction;
            }
            else
            {
                // Hangs from the hand and trails behind him in flight.
                Vector3 pull = (Vector3.down * 6f - (flight != null ? flight.Velocity : Vector3.zero) * 0.5f).normalized;
                float follow = 1f - Mathf.Exp(-Time.deltaTime / HangSeconds);
                direction = Vector3.Slerp(direction, pull, follow).normalized;
                length = Mathf.Lerp(length, HangLength, follow);
            }

            if (tracked && settle < 1f && !reel)
            {
                settle = Mathf.Min(1f, settle + Time.deltaTime / SettleSeconds);
                direction = Vector3.Slerp(settleFrom, direction, settle).normalized;
                length = Mathf.Lerp(settleLength, length, settle);
            }

            Targetable target = strikes.Target;
            Vector3 way = direction;
            float line = length;
            if (reach <= 0f)
            {
                throwing = landed = false;
            }
            else if (target != null || throwing)
            {
                // The blow throws the target or knocks it down, so from then on the pebble keeps to where it hit.
                if (!landed && target != null && !(throwing && reach >= 1f))
                {
                    Vector3 to = target.Aim.position - from;
                    float ahead = Vector3.Dot(to, character.transform.forward);
                    throwAt = ahead < target.Radius + ShortestThrow
                        ? from + character.transform.forward * ShortestThrow // almost touching: no throw backwards
                        : from + to.normalized * (to.magnitude - target.Radius);
                }

                throwing = true;
                landed |= reach >= 1f;
                Vector3 tip = Vector3.Lerp(from + direction * length, throwAt, reach);
                way = (tip - from).normalized;
                line = Vector3.Distance(from, tip);
            }

            shown.Loose.gameObject.SetActive(true);
            if (shown.Line != null)
            {
                shown.Line.gameObject.SetActive(true);
                shown.Place(shown.Line, shown.LineScale, from, way, line);
                from += way * line;
            }

            shown.Place(shown.Loose, shown.LooseScale, from, way, 1f);
        }

        /// <summary>Seconds into a clip. 0 when the animator has not reached it.</summary>
        private float ClipTime(string clip)
        {
            if (character == null)
            {
                return 0f;
            }

            AnimatorStateInfo state = character.IsInTransition(0)
                ? character.GetNextAnimatorStateInfo(0) : character.GetCurrentAnimatorStateInfo(0);
            return !state.IsName(clip) ? 0f
                : (state.loop ? Mathf.Repeat(state.normalizedTime, 1f) : Mathf.Min(state.normalizedTime, 1f)) * state.length;
        }

        // ------------------------------------------------------------ fly paper

        /// <summary>A line lives on the pilot from the hit until it lets go. One hooked to something stays out by itself.</summary>
        private void FollowLines()
        {
            loadedLine = null;
            GetComponents(lines);
            foreach (FlyPaperLine line in lines)
            {
                if (line.Snared == null)
                {
                    continue;
                }

                if (!line.Loaded)
                {
                    loadedLine = line;
                }

                if (!papers.ContainsKey(line) && models.TryGetValue(ReelStem, out Model reel)
                    && reel.Loose != null && reel.Line != null)
                {
                    papers.Add(line, new Paper(Copy(reel.Loose), Copy(reel.Line)));
                    line.Hooked += PlayHook;
                }
            }

            foreach (KeyValuePair<FlyPaperLine, Paper> entry in papers)
            {
                if (entry.Key == null)
                {
                    ended.Add(entry.Key);
                }
            }

            foreach (FlyPaperLine line in ended)
            {
                Forget(line, papers[line]);
                papers.Remove(line);
            }

            ended.Clear();
        }

        private Transform Copy(Transform part)
        {
            Transform copy = Instantiate(part, transform);
            copy.name = part.name;
            copy.gameObject.SetActive(false); // Draw places it first
            return copy;
        }

        private void Forget(FlyPaperLine line, Paper paper)
        {
            if (!ReferenceEquals(line, null))
            {
                line.Hooked -= PlayHook;
            }

            if (line != null && line.Strip != null)
            {
                line.Strip.SetActive(true);
            }

            paper.Remove();
        }

        private void PlayHook(Vector3 at) => flightAnimator.PlayMove("ReelHook", at - transform.position);

        private void Draw(FlyPaperLine line, Paper paper)
        {
            bool visible = line != null && line.Snared != null;
            paper.Head.gameObject.SetActive(visible);
            paper.Line.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            if (line.Strip != null)
            {
                line.Strip.SetActive(false);
            }

            Model reel = models[ReelStem];
            Vector3 from = line.Loaded ? line.End : reel.Anchor;
            Vector3 to = line.Snared.Aim.position - from;
            float distance = Mathf.Max(0.01f, to.magnitude);
            reel.Place(paper.Line, reel.LineScale, from, to / distance, distance);
            reel.Place(paper.Head, reel.LooseScale, from + to, to / distance, 1f);
        }

        private sealed class Paper
        {
            public readonly Transform Head, Line;

            public Paper(Transform head, Transform line)
            {
                Head = head;
                Line = line;
            }

            public void Remove()
            {
                if (Head != null)
                {
                    Destroy(Head.gameObject);
                }

                if (Line != null)
                {
                    Destroy(Line.gameObject);
                }
            }
        }

        /// <summary>
        /// One weapon. The held part never moves in the hand. The loose part and the line start at the anchor, where
        /// the export leaves them, and point along the same mesh axis. The line mesh is one unit long.
        /// </summary>
        private sealed class Model
        {
            public readonly string Stem;
            public readonly Transform Held, Loose, Line;
            public readonly Vector3 LooseScale, LineScale; // in the world, at rest
            private readonly Vector3 axis = Vector3.up, anchor, restScale;
            private readonly Quaternion restRotation;

            public Model(string stem, Transform held, Transform loose, Transform line)
            {
                Stem = stem;
                Held = held;
                Loose = loose;
                Line = line;
                if (loose == null)
                {
                    return;
                }

                anchor = loose.localPosition;
                restRotation = loose.localRotation;
                restScale = loose.localScale;
                LooseScale = loose.lossyScale;
                LineScale = line != null ? line.lossyScale : Vector3.one;
                Vector3 center = (line != null ? line : loose).GetComponent<MeshFilter>().sharedMesh.bounds.center;
                Vector3 size = new Vector3(Mathf.Abs(center.x), Mathf.Abs(center.y), Mathf.Abs(center.z));
                axis = size.x > size.y && size.x > size.z ? Vector3.right * Mathf.Sign(center.x)
                    : size.y > size.z ? Vector3.up * Mathf.Sign(center.y) : Vector3.forward * Mathf.Sign(center.z);
            }

            public Vector3 Anchor => Held.parent.TransformPoint(anchor);

            public void SetVisible(bool visible)
            {
                Held.gameObject.SetActive(visible);
                if (!visible && Loose != null)
                {
                    Loose.gameObject.SetActive(false);
                }

                if (!visible && Line != null)
                {
                    Line.gameObject.SetActive(false);
                }
            }

            /// <summary>Puts the loose part back on the weapon.</summary>
            public void Rest(bool visible)
            {
                Loose.gameObject.SetActive(visible);
                Loose.localPosition = anchor;
                Loose.localRotation = restRotation;
                Loose.localScale = restScale;
                if (Line != null)
                {
                    Line.gameObject.SetActive(false);
                }
            }

            public void Place(Transform part, Vector3 scale, Vector3 from, Vector3 way, float stretch)
            {
                Vector3 up = Mathf.Abs(way.y) > 0.95f ? Vector3.forward : Vector3.up;
                Vector3 across = Mathf.Abs(axis.z) > 0.5f ? Vector3.up : Vector3.forward;
                part.SetPositionAndRotation(
                    from, Quaternion.LookRotation(way, up) * Quaternion.Inverse(Quaternion.LookRotation(axis, across)));
                Vector3 along = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
                float parent = Mathf.Max(1e-4f, Mathf.Abs(part.parent.lossyScale.x));
                part.localScale = Vector3.Scale(scale, Vector3.one + along * (stretch - 1f)) / parent;
            }
        }
    }
}
