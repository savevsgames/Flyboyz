using System;
using System.Collections.Generic;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Bind an isolated, unrotated SerumLab instance. Camera and flood visuals subscribe to Applied.
    [DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class RescueLevel : MonoBehaviour
    {
        private readonly RescuePassage passage = new RescuePassage();
        private readonly Transform[] pods = new Transform[5], holds = new Transform[4], panels = new Transform[4];
        private Transform staging, crossing, fork, reunion;
        private FlightController kid;
        private SquadFollow squad;
        private Transform[] veterans;
        private string key;
        internal VeteranExit Exit { get; set; }
        internal void FinishBrace()
        {
            if (Exit != null && Exit.Held >= VeteranExit.Hold) Commit(Mission.FinishBrace());
        }
        public bool Pending => waiting;
        private bool waiting;
        private float gathering;
        public RescueMission Mission { get; private set; }
        public event Action<RescueCheckpoint, bool> Applied;
        public SquadClearance ExtraClearance { get; set; }

        private static V Point(Vector3 p) => new V(p.x, p.y, p.z);
        private V Offset => Point(kid.transform.position - crossing.position);

        public void Bind(Transform lab, FlightController pilot, Transform[] team, string saveKey) =>
            Bind(lab, pilot, team, saveKey, null);

        public void Bind(Transform lab, FlightController pilot, Transform[] team, string saveKey, RescueMission shared)
        {
            if (Mission != null || lab == null || pilot == null || (shared == null && string.IsNullOrWhiteSpace(saveKey)) ||
                lab.rotation != Quaternion.identity || lab.lossyScale != Vector3.one)
                throw new ArgumentException("Bind once with a unit survey root, kid and distinct save key.");
            var marks = new Dictionary<string, Transform>();
            foreach (var t in lab.GetComponentsInChildren<Transform>(true))
            {
                string id = t.name;
                if (id.StartsWith("anchor.") || id.StartsWith("socket.") || id.StartsWith("leaf."))
                    marks.Add(id, t);
            }
            staging = marks["socket.staging"];
            crossing = marks["socket.crossing"];
            fork = marks["socket.far_fork"];
            reunion = marks["socket.reunion"];
            for (int i = 0; i < pods.Length; i++) pods[i] = marks["anchor.shiter.pod_0" + (i + 1)];
            for (int i = 0; i < holds.Length; i++) holds[i] = marks["socket.hold." + (i + 1)];
            int index = 0;
            foreach (string side in new[] { "upper", "lower", "north", "south" })
                panels[index++] = marks["leaf." + side];
            key = saveKey;
            kid = pilot;
            if (!kid.TryGetComponent(out squad)) squad = kid.gameObject.AddComponent<SquadFollow>();
            squad.Configure(team);
            veterans = (Transform[])team.Clone();
            squad.Permission = Allowed;
            kid.PoseReset += Placed;
            if (shared != null)
            {
                key = null;
                Mission = shared;
                return;
            }
            int saved = PlayerPrefs.GetInt(key, 0);
            Mission = new RescueMission(saved >= 0 && saved <= (int)RescueCheckpoint.Regrouped ?
                (RescueCheckpoint)saved : RescueCheckpoint.BeforeSeal);
            Apply(true);
        }

        private void OnDestroy()
        {
            if (kid != null) kid.PoseReset -= Placed;
            if (squad != null && squad.Permission == Allowed) squad.Permission = null;
        }

        private bool Allowed(string actor, V from, V to)
        {
            V origin = Point(crossing.position);
            return RescuePassage.MayPass(Mission, actor, from - origin, to - origin) &&
                (ExtraClearance == null || ExtraClearance(actor, from, to));
        }

        private void Placed()
        {
            waiting = false;
            passage.Reset(Offset);
        }

        public void RestorePlacement(Vector3? retry = null) => Apply(true, retry);

        public void Retry()
        {
            Mission.Retry();
            Apply(true);
        }

        public bool Seal(string actor, string pod) => Commit(Mission.Seal(actor, pod));
        public bool Rescue(string pod) => Commit(Mission.Rescue(pod));
        public bool UseFork() => (Exit == null || Exit.Count == 2) && !waiting && Vector3.Distance(kid.transform.position, fork.position) <= 1.25f &&
            Commit(Mission.UseFarFork(RescueMission.Kid));

        private bool Commit(bool changed)
        {
            if (!changed) return false;
            if (key != null)
            {
                PlayerPrefs.SetInt(key, (int)Mission.Checkpoint);
                PlayerPrefs.Save();
            }
            Apply(false);
            return true;
        }

        private void Apply(bool restoring, Vector3? retry = null)
        {
            foreach (var panel in panels) panel.gameObject.SetActive(!Mission.DoorOpen);
            squad.enabled = Mission.HandedOff;
            if (Mission.HandedOff)
            {
                if (Exit != null) squad.Follow(false);
                else if (Mission.DoorOpen) squad.Follow(true);
                else squad.HoldAt(holds);
            }
            // A live fork release must not warp the party across the door.
            if (Mission.SafePocket != RescuePocket.Ceremony && (restoring || !Mission.DoorOpen))
            {
                bool sealedPods = Mission.SafePocket == RescuePocket.Pod;
                var destination = sealedPods ? pods[4] : !Mission.DoorOpen ? staging :
                    Mission.Checkpoint == RescueCheckpoint.Released ? fork : reunion;
                for (int i = 0; i < veterans.Length; i++)
                {
                    veterans[i].position = sealedPods ? pods[i].position : Mission.DoorOpen ?
                        destination.position + new Vector3(i % 2 == 0 ? -1.8f : 1.8f, 0, i < 2 ? 1.8f : -1.8f) :
                        holds[i].position;
                }
                waiting = true;
                var at = retry ?? (Exit != null && Mission.Checkpoint == RescueCheckpoint.Rescued ?
                    new Vector3(VeteranExit.Wake.X,VeteranExit.Wake.Y,VeteranExit.Wake.Z) : destination.position);
                if (Exit != null && Mission.HandedOff)
                    for (int i = 0; i < veterans.Length; i++)
                        if (Exit.Joined(i)) veterans[i].position = at + new Vector3(i % 2 == 0 ? -1.8f : 1.8f,0,i < 2 ? 1.8f : -1.8f);
                kid.RequestSpawn(at, FlightBuild.Kid);
            }
            Applied?.Invoke(Mission.Checkpoint, restoring);
        }

        private void FixedUpdate()
        {
            if (Mission == null || waiting || !Mission.HandedOff) return;
            if (!Mission.DoorOpen)
            {
                passage.Sample(Mission, Offset);
                return;
            }
            if (Exit != null || Mission.Checkpoint != RescueCheckpoint.Released) return;
            int mask = 0;
            for (int i = 0; i <= veterans.Length; i++)
            {
                Transform root = i == veterans.Length ? kid.transform : veterans[i];
                if (root == null || !root.gameObject.activeInHierarchy) continue;
                var offset = Point(root.position - reunion.position);
                if (i == veterans.Length ? RescuePassage.KidAtLift(offset) : RescuePassage.InReunion(offset)) mask |= 1 << i;
            }
            gathering = (mask & 1 << veterans.Length) != 0 ? gathering + Time.fixedDeltaTime : 0;
            if (gathering >= RescuePassage.GatherSeconds) mask = (1 << (veterans.Length + 1)) - 1;
            Commit(RescuePassage.Occupancy(Mission, mask));
        }
    }
}
