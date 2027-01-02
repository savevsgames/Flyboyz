using System;
using Flyboyz.Core;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace Flyboyz.Runtime
{
    // Lock one of the recruits. The marksmen can scatter the queue on a real squad
    // action, or the kid can pick the moment in Fly Time. No kill gate.
    public sealed class RecruitmentLine : MonoBehaviour
    {
        private readonly MothEclipse focus = new MothEclipse();
        private readonly Targetable[] recruits = new Targetable[ClubApproach.Recruits];
        private readonly Transform[] posts = new Transform[2];
        private ClubApproach approach;
        private FlightController pilot;
        private SquadSupport squad;
        private SparringDefense defense;
        private TargetLock targeting;
        private EnemyGroup<PracticeEnemy> group;
        public float Focus => focus.Focus;
        public event Action EntranceRevealed;

        private static Vector3 World(V p) => new Vector3(p.X,p.Y,p.Z);

        public void Begin(ClubApproach plan)
        {
            approach = plan;
            pilot = GetComponent<FlightController>();
            defense = GetComponent<SparringDefense>();
            targeting = GetComponent<TargetLock>();
            squad = GetComponent<SquadSupport>();
            squad.Acted += Assist;
            posts[0] = Doorman("Smitty", World(plan.Post(false)), false);
            posts[1] = Doorman("Stiltz", World(plan.Post(true)), true);
            ResetLine();
        }

        private Transform Doorman(string name, Vector3 position, bool stick)
        {
            var root = new GameObject(name).transform;
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root.gameObject,gameObject.scene);
            root.position = position;
            var brown = stick ? new Color(.65f,.39f,.14f) : new Color(.15f,.25f,.31f);
            void Part(string label, Vector3 at, Vector3 size, float angle, Color color)
            {
                var piece = FlightPrimitive.Make(label == "Leg" ? PrimitiveType.Cube : PrimitiveType.Sphere,color);
                piece.name = label;
                piece.GetComponent<Collider>().enabled = false;
                piece.transform.SetParent(root,false);
                piece.transform.localPosition = at;
                piece.transform.localScale = size;
                piece.transform.localRotation = Quaternion.Euler(0,0,angle);
            }
            float height = stick ? 2.7f : 1.5f;
            Part("Body",Vector3.zero,new Vector3(stick ? .34f : 1.65f,height,stick ? .34f : 1.2f),0,brown);
            Part("Head",Vector3.up*height*.48f,Vector3.one*(stick ? .6f : .86f),0,brown);
            for (int sign=-1;sign<=1;sign+=2)
            {
                Part("Eye",new Vector3(sign*.16f,height*.5f,stick ? -.21f : -.36f),Vector3.one*.18f,0,Color.yellow);
                for (int i=-1;i<=1;i++)
                    Part("Leg",new Vector3(sign*(stick ? .56f : .87f),i*height*.3f,0),
                         new Vector3(stick ? 1.25f : .8f,.14f,.14f),sign*(i*30-10),brown);
            }
            return root;
        }

        public void ResetLine()
        {
            ClearRecruits();
            focus.Reset();
            for (int i=0;i<recruits.Length;i++)
            {
                var fly = new GameObject("Recruit " + (i+1));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(fly,gameObject.scene);
                fly.transform.position = World(approach.Recruit(i));
                BanditoEncounter.FruitFly(fly.transform);
                recruits[i] = fly.AddComponent<Targetable>();
            }
        }

        private void Assist(SupportMove move, Targetable mark)
        {
            if (move == SupportMove.Call) Check(mark,true);
        }

        private void LateUpdate()
        {
            if (approach == null || focus.Revealed || Time.timeScale == 0) return;
            Check(pilot.Clock.Active ? targeting.Current : null,false);
        }

        private void Check(Targetable mark, bool assisted)
        {
            if (focus.Revealed) return;
            if (!mark || Array.IndexOf(recruits,mark)<0)
            {
                if (!assisted) focus.Reset();
                return;
            }
            Vector3 target = mark.Aim.position;
            if (!focus.Step(assisted ? 0 : Time.deltaTime,!assisted,assisted,
                Vector3.Distance(transform.position,target),
                !Physics.Linecast(transform.position,target,1 << 6,QueryTriggerInteraction.Ignore))) return;
            var half = new V(19,12,22);
            group = new EnemyGroup<PracticeEnemy>(approach.Curtain-half,approach.Curtain+half,
                MothEclipse.RetreatSeconds) { IsSwarm = true };
            defense.EnterGroup(group,new Bounds(World(approach.Curtain),World(half)*2));
            for (int i=0;i<recruits.Length;i++)
            {
                var enemy = recruits[i].gameObject.AddComponent<PracticeEnemy>();
                enemy.IsLightweight = true;
                enemy.StartingHealth = FruitSwarm.Health(i);
                enemy.Configure(pilot,enemy.transform.position);
                group.Join(enemy);
                enemy.Hit += (_,__) => group?.Hurt(enemy,pilot.EnemyTime);
                enemy.KnockedOut += enemy.HideWhenLanded;
            }
            EntranceRevealed?.Invoke();
        }

        private void ClearRecruits()
        {
            if (group != null && defense) defense.ExitGroup(group);
            group = null;
            foreach (var actor in recruits)
                if (actor) { actor.gameObject.SetActive(false); Destroy(actor.gameObject); }
        }

        private void OnDisable()
        {
            if (squad) squad.Acted -= Assist;
            ClearRecruits();
            foreach (var post in posts)
                if (post) { post.gameObject.SetActive(false); Destroy(post.gameObject); }
        }
    }
}
