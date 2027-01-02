using Flyboyz.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Flyboyz.Runtime
{
    // One instance on the persistent StoryPlayer. A flight handoff invalidates distance only.
    [DisallowMultipleComponent, DefaultExecutionOrder(900)]
    public sealed class PlayRecordListener : MonoBehaviour
    {
        private string path;
        private bool tracking, loaded, sampled;
        private Scene scene;
        private FlightController pilot;
        private SparringDefense defense;
        private Vector3 previous;
        private int controlFrame = -1;
        public PlayRecord Record { get; private set; } = new PlayRecord();
        public bool WriteFailed { get; private set; }

        public void Open(string slot)
        {
            Quit();
            path = System.IO.Path.ChangeExtension(slot, ".stats");
            Record = PlayRecordFile.Load(path);
            WriteFailed = false;
        }

        public void Begin(string id, bool replay, CampaignProgress ledger)
        {
            Quit();
            Record.Begin(id, replay, ledger);
            tracking = true;
        }

        private void OnEnable() => SceneManager.sceneLoaded += Loaded;
        private void OnDisable()
        {
            SceneManager.sceneLoaded -= Loaded;
            Quit();
        }

        private void Loaded(Scene next, LoadSceneMode mode)
        {
            if (!tracking || mode != LoadSceneMode.Single) return;
            Unbind();
            scene = next;
            loaded = true;
        }

        private void Unbind()
        {
            if (pilot) pilot.PoseReset -= ResetDistance;
            if (defense)
            {
                defense.Dodged -= Dodged;
                defense.Resolved -= Resolved;
            }
            pilot = null;
            defense = null;
            controlFrame = -1;
            ResetDistance();
        }

        // The input driver calls only after its pause, menu and cinematic gates.
        public void Control(FlightController owner)
        {
            if (!tracking || !loaded || !owner || StoryPlayer.Active?.AcceptingInput != true || owner.gameObject.scene != scene ||
                Time.timeScale <= 0 || controlFrame == Time.frameCount) return;
            if (owner != pilot)
            {
                Unbind();
                pilot = owner;
                pilot.PoseReset += ResetDistance;
            }
            if (!defense && owner.TryGetComponent<SparringDefense>(out var combat))
            {
                defense = combat;
                defense.Dodged += Dodged;
                defense.Resolved += Resolved;
            }
            controlFrame = Time.frameCount;
            Record.Active(Time.unscaledDeltaTime, !defense || defense.HealthEnabled);
        }

        private void ResetDistance() => sampled = false;

        private void FixedUpdate()
        {
            if (!pilot || controlFrame < 0 || controlFrame < Time.frameCount - 1)
            {
                ResetDistance();
                return;
            }
            Vector3 at = pilot.transform.position;
            if (sampled && !pilot.IsGrounded) Record.Flew(Vector3.Distance(previous, at));
            previous = at;
            sampled = true;
        }

        private void Dodged(Vector3 direction) => Record.Dodged();
        private void Resolved(Targetable source, AttackOutcome outcome) => Record.Defended(outcome);
        internal void EnemyHit(FlightController owner, Weapon weapon)
        {
            if (pilot && owner == pilot) Record.Hit(weapon);
        }
        internal void EnemyDown(FlightController owner)
        {
            if (pilot && owner == pilot) Record.BeatEnemy();
        }
        public void BossBeaten() => Record.BeatEnemy();

        private void Flush(bool changed)
        {
            if ((changed || WriteFailed) && path != null) WriteFailed = !PlayRecordFile.TrySave(path, Record);
        }

        public void Checkpoint() => Flush(Record.Checkpoint());
        public void Retry()
        {
            ResetDistance();
            Flush(Record.Retry());
        }
        public void Finish()
        {
            Flush(Record.Finish());
            Quit();
        }
        public void Quit()
        {
            tracking = loaded = false;
            Record.Quit();
            Unbind();
        }
    }
}
